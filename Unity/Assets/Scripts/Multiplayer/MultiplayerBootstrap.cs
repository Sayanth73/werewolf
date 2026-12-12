using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer
{
    public sealed class MultiplayerBootstrap : MonoBehaviour
    {
        [SerializeField] bool runInEditor;
        [SerializeField] PreviewControls preview;
        [SerializeField] SeatedView seatedView;
        [SerializeField] SeatRing seatRing;
        LobbySession session;
        LobbyMenu menu;
        LobbyScenePresenter presenter;
        GamePresenter gamePresenter;
        SceneVoteInteraction sceneVote;
        VoicePlayback voicePlayback;
        public Func<VoiceController> VoiceControllerFactory { get; set; } = () => new VoiceController();
        public VoiceController VoiceController { get; private set; }
        Guid playbackOwner;
        GameObject ownedEvents;
        bool started;
        public LobbySession Session => session;
        public LobbyMenu Menu => menu;
        public GamePresenter GamePresenter => gamePresenter;
        public SceneVoteInteraction SceneVote => sceneVote;
        public VoicePlayback VoicePlayback => voicePlayback;
        public void Configure(PreviewControls controls, SeatedView view, SeatRing ring)
        { preview = controls; seatedView = view; seatRing = ring; }

        void Awake()
        {
            if (SeatedDemo.Enabled) return;
            if ((!Application.isEditor || runInEditor) &&
                !Environment.GetCommandLineArgs().Contains("--qa-preview")) StartMultiplayer();
        }
        public void StartMultiplayer()
        {
            if (started) return;
            started = true;
            var qaArgs = Environment.GetCommandLineArgs();
            var scenarioIndex = Array.IndexOf(qaArgs, "--qa-scenario");
            if (qaArgs.Contains("--qa-game") && scenarioIndex >= 0 &&
                scenarioIndex + 1 < qaArgs.Length && qaArgs[scenarioIndex + 1].StartsWith("voice-", StringComparison.Ordinal))
                VoiceControllerFactory = VoiceEvidence.CreateController;
            // The host must keep accepting TLS peers and pumping authority events
            // while a friend's Player owns the foreground window.
            Application.runInBackground = true;
            if (preview == null) preview = FindFirstObjectByType<PreviewControls>();
            if (seatedView == null) seatedView = FindFirstObjectByType<SeatedView>();
            if (seatRing == null) seatRing = FindFirstObjectByType<SeatRing>();
            if (preview != null) { preview.ShutdownUi(); preview.enabled = false; }
            if (seatRing != null)
            {
                seatRing.SetNetworkManaged(true);
                seatRing.ClearParticipants();
                seatRing.gameObject.SetActive(true);
            }
            var existing = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            if (existing.Length == 0)
            {
                ownedEvents = new GameObject("LobbyEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                ownedEvents.transform.SetParent(transform, false);
            }
            else
            {
                for (var i = 1; i < existing.Length; i++) Destroy(existing[i].gameObject);
                if (existing[0].GetComponent<InputSystemUIInputModule>() == null)
                    existing[0].gameObject.AddComponent<InputSystemUIInputModule>();
            }
            session = new LobbySession();
            VoiceController = VoiceControllerFactory();
            voicePlayback = gameObject.AddComponent<VoicePlayback>();
            session.VoiceReceived += OnVoiceReceived;
            session.VoiceAccessChanged += OnVoiceAccessChanged;
            presenter = gameObject.AddComponent<LobbyScenePresenter>();
            presenter.Initialize(session, seatRing);
            var owner = new GameObject("LobbyMenu");
            owner.transform.SetParent(transform, false);
            menu = owner.AddComponent<LobbyMenu>();
            menu.Initialize(this, seatedView, new LobbyUiPreferences(
                Environment.GetCommandLineArgs().Contains("--qa-multiplayer") ||
                Environment.GetCommandLineArgs().Contains("--qa-game") ||
                Environment.GetCommandLineArgs().Contains("--qa-audio") ||
                Environment.GetCommandLineArgs().Contains("--bot-demo-smoke")));
            VoiceController.Initialize(session, menu.Preferences);
            gameObject.AddComponent<Werewolf.Audio.VillageSoundscape>().Initialize(session, menu.Preferences, voicePlayback, VoiceController);
            gameObject.AddComponent<Werewolf.Audio.AvatarFoley>().Initialize(session, seatRing, menu.Preferences);
            gamePresenter = gameObject.AddComponent<GamePresenter>();
            gamePresenter.Initialize(session, menu.Preferences);
            sceneVote = gameObject.AddComponent<SceneVoteInteraction>();
            sceneVote.Initialize(session, seatRing, seatedView, menu, menu.Preferences);
            menu.SetSceneVote(sceneVote);
            var chat = gameObject.AddComponent<CompactGameChat>();
            chat.Initialize(session, menu.Preferences, menu);
            menu.SetCompactChat(chat);
            var roleHud = gameObject.AddComponent<CompactRoleHud>();
            roleHud.Initialize(session, menu.Preferences, menu);
            gameObject.AddComponent<CompactSuccessionHud>().Initialize(session, menu.Preferences, menu);
            gameObject.AddComponent<RoleAppearance>().Initialize(session, seatRing);
            gameObject.AddComponent<AvatarSocialPresenter>().Initialize(this, seatRing, seatedView);
        }
        void Update()
        {
            session?.Pump();
            VoiceController?.Tick();
            EnsurePlayback();
        }
        void EnsurePlayback()
        {
            if (voicePlayback == null || session == null) return;
            if (session.State == LobbyState.Joined && session.LocalPlayerId != Guid.Empty &&
                playbackOwner != session.LocalPlayerId)
            {
                playbackOwner = session.LocalPlayerId;
                voicePlayback.Initialize(playbackOwner);
                if (session.VoiceEpoch > 0) voicePlayback.Reset(session.VoiceEpoch);
            }
            else if (session.State != LobbyState.Joined && playbackOwner != Guid.Empty)
            { voicePlayback.Stop(); playbackOwner = Guid.Empty; }
        }
        void OnVoiceAccessChanged(long epoch, bool canSend)
        {
            EnsurePlayback();
            voicePlayback?.Reset(epoch);
        }
        void OnVoiceReceived(Guid author, long epoch, uint sequence, byte[] block)
        {
            if (voicePlayback == null || playbackOwner == Guid.Empty || epoch != session.VoiceEpoch) return;
            try { voicePlayback.Enqueue(author, epoch, sequence, VoiceCodec.DecodeBlock(block)); }
            catch (ArgumentException) { /* Damaged audio is dropped without affecting the game. */ }
        }
        async void OnDestroy() { await Shutdown(); }
        async void OnApplicationQuit() { await Shutdown(); }
        async Task Shutdown()
        {
            VoiceController?.Stop();
            menu?.Stop();
            if (session != null)
            { session.VoiceReceived -= OnVoiceReceived; session.VoiceAccessChanged -= OnVoiceAccessChanged; }
            voicePlayback?.Stop();
            session?.Dispose(); session = null;
            if (ownedEvents != null) Destroy(ownedEvents);
            await Task.CompletedTask;
        }
    }
}
