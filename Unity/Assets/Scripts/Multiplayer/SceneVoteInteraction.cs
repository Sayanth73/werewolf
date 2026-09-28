using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Werewolf.Game;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer
{
    // The menu owns input. This component only resolves projected, visible seats and renders
    // projected facts; it never reads GameState or creates an authority shortcut.
    public sealed class SceneVoteInteraction : MonoBehaviour
    {
        LobbySession session;
        SeatRing ring;
        SeatedView seated;
        LobbyMenu menu;
        LobbyUiPreferences preferences;
        GameView view;
        Camera sceneCamera;
        Canvas canvas;
        RectTransform reticle;
        Image[] reticleMarks;
        Image detailSurface;
        Text detailTitle, detailHint;
        AvatarNameplates nameplates;
        readonly Dictionary<Guid, Text> labels = new Dictionary<Guid, Text>();
        readonly Dictionary<Guid, Image> plates = new Dictionary<Guid, Image>();
        readonly Dictionary<Guid, Image> connectors = new Dictionary<Guid, Image>();
        Guid? focus;
        bool keyboardFocus;
        Guid pendingCommand;
        Guid pendingGame;
        long pendingTurn, pendingEpoch, pendingRevision;
        Guid? pendingChoice;
        bool accepted, projected;
        double pendingAt, lastAttempt = double.NegativeInfinity;
        string feedback = "";
        double feedbackUntil;
        GameCommandKind? selectedPotion;
        GameCommandKind pendingKind;
        Func<double> clock = () => Time.realtimeSinceStartupAsDouble;

        public Guid? FocusedTargetId => focus;
        public bool HasPendingIntent => pendingCommand != Guid.Empty;
        public string Feedback => feedback;
        public GameCommandKind? SelectedPotion => selectedPotion;
        public IReadOnlyDictionary<Guid, Text> Labels => labels;
        public void SetClockForTests(Func<double> source) { clock = source ?? (() => Time.realtimeSinceStartupAsDouble); }

        public void Initialize(LobbySession source, SeatRing seatRing, SeatedView cameraView,
            LobbyMenu owner, LobbyUiPreferences localPreferences)
        {
            session = source; ring = seatRing; seated = cameraView; menu = owner;
            preferences = localPreferences;
            view = session?.LocalGameView;
            if (session != null)
            { session.GameViewChanged += OnView; session.GameResultChanged += OnResult; }
            BuildCanvas();
            nameplates = GetComponent<AvatarNameplates>();
            if (nameplates == null) nameplates = gameObject.AddComponent<AvatarNameplates>();
            nameplates.Initialize(session, ring, menu, preferences);
            ApplyPermission();
        }

        void OnDestroy()
        {
            if (session != null)
            { session.GameViewChanged -= OnView; session.GameResultChanged -= OnResult; }
        }

        static bool SceneVotePhase(GameView game) => game != null &&
            (game.Phase == GamePhase.Wolves || game.Phase == GamePhase.CaptainElection ||
             game.Phase == GamePhase.VillageVote || game.Phase == GamePhase.CaptainTieBreak ||
             game.Phase == GamePhase.CaptainSuccession && game.ScenePeriod == ScenePeriod.Day);
        bool ConsultMode => view != null && view.Phase == GamePhase.Seer && view.CanConsult;
        bool PotionMode => selectedPotion.HasValue && view?.Phase == GamePhase.Witch &&
            view.Witch?.CanAct == true;
        bool CanTarget => view != null && (SceneVotePhase(view) && view.CanVote || ConsultMode || PotionMode);
        bool CanAct => CanTarget && !view.IsAsleep &&
            menu != null && menu.SceneInputAllowed;
        bool CanShowCounts => SceneVotePhase(view) && view.CanObserveVote && !view.IsAsleep &&
            view.Phase != GamePhase.CaptainSuccession;

        void OnView(GameView next)
        {
            var contextChanged = view == null || next == null || next.GameId != view.GameId ||
                next.TurnId != view.TurnId || next.PermissionEpoch != view.PermissionEpoch;
            view = next;
            var consultationArrived = next?.SeerLastResult != null && pendingChoice.HasValue &&
                next.SeerLastResult.TargetId == pendingChoice.Value &&
                next.SeerLastResult.NightNumber == next.NightNumber;
            if (contextChanged || next?.Witch?.CanAct != true && next?.Phase == GamePhase.Witch ||
                selectedPotion.HasValue && !PotionAvailable(selectedPotion.Value))
            { selectedPotion = null; ClearIntent(); focus = null; keyboardFocus = false; feedback = ""; PurgeLabels(); }
            else if (!CanTarget && (!HasPendingIntent || pendingKind != GameCommandKind.PassWitch))
            { ClearIntent(); focus = null; keyboardFocus = false; PurgeLabels(); }
            else if (HasPendingIntent && next.Revision > pendingRevision &&
                next.GameId == pendingGame && next.TurnId == pendingTurn &&
                next.PermissionEpoch == pendingEpoch &&
                (pendingKind == GameCommandKind.PassWitch ? next.Witch?.CanAct == false :
                 pendingKind == GameCommandKind.ConsultRole ? consultationArrived :
                 IsWitchKind(pendingKind) ? next.Witch?.CanAct == false :
                 next.OwnVote == pendingChoice))
            { projected = true; TryFinishIntent(); }
            ApplyPermission();
            if (consultationArrived)
            { feedback = "Révélation disponible dans le menu"; feedbackUntil = clock() + 3; }
            if (!CanShowCounts) PurgeLabels(); // Revoke before the night fade.
        }

        void OnResult(CommandResult result)
        {
            if (!HasPendingIntent || result == null || result.CommandId != pendingCommand) return;
            if (view == null || view.GameId != pendingGame || view.TurnId != pendingTurn ||
                view.PermissionEpoch != pendingEpoch) { ClearIntent(); return; }
            if (result.Status == GameCommandStatus.Rejected)
            {
                var consult = pendingKind == GameCommandKind.ConsultRole;
                var witch = IsWitchKind(pendingKind);
                var witchError = result.Error == GameCommandError.TurnClosed ?
                    "Ce tour est terminé. Attendez la prochaine nuit." :
                    result.Error == GameCommandError.InvalidTarget ?
                    "Cette cible n’est plus disponible. Choisissez un autre joueur." :
                    result.Error == GameCommandError.AlreadyCondemned ?
                    "Cette potion ne peut pas agir sur cette cible. Choisissez un autre joueur ou passez ce tour." :
                    result.Error == GameCommandError.ResourceUnavailable ?
                    "Cette potion n’est plus disponible. Consultez vos ressources restantes." :
                    "Pouvoir indisponible.";
                ClearIntent();
                feedback = witch ? witchError : consult ? result.Error == GameCommandError.TurnClosed ? "Tour terminé" :
                    result.Error == GameCommandError.InvalidTarget ? "Cible indisponible" :
                    "Consultation indisponible" : "Choix refusé";
                feedbackUntil = clock() + 2;
                if (witch) menu?.OnWitchActionRejected(witchError, result.Error);
                return;
            }
            accepted = result.Status == GameCommandStatus.Accepted;
            TryFinishIntent();
        }

        void TryFinishIntent()
        {
            if (!accepted || !projected) return;
            ClearIntent();
            feedback = "";
        }
        void ClearIntent()
        {
            pendingCommand = Guid.Empty; pendingChoice = null;
            accepted = projected = false;
        }
        static bool IsWitchKind(GameCommandKind kind) => kind == GameCommandKind.HealWolfVictim ||
            kind == GameCommandKind.PoisonTarget || kind == GameCommandKind.PassWitch;
        bool PotionAvailable(GameCommandKind kind) => view?.Witch?.CanAct == true &&
            (kind == GameCommandKind.HealWolfVictim ? view.Witch.LifeAvailable &&
                view.Witch.WolfVictimId.HasValue : kind == GameCommandKind.PoisonTarget &&
                view.Witch.DeathAvailable);
        public bool SelectPotion(GameCommandKind kind)
        {
            if (!PotionAvailable(kind) || HasPendingIntent) return false;
            selectedPotion = kind; focus = null; keyboardFocus = false; feedback = "";
            ApplyPermission();
            return true;
        }
        public void CancelPotionSelection()
        { selectedPotion = null; focus = null; keyboardFocus = false; feedback = ""; ApplyPermission(); }
        public bool TryPassWitch()
        {
            if (view?.Witch?.CanAct != true || HasPendingIntent) return false;
            return SendWitch(GameCommandKind.PassWitch, null);
        }
        bool WitchTargetAllowed(Guid id)
        {
            if (!PotionMode || !view.EligibleTargets.Contains(id)) return false;
            var seat = view.Seats.FirstOrDefault(s => s.PlayerId == id);
            if (seat == null || !seat.Alive || !seat.Connected) return false;
            return selectedPotion == GameCommandKind.HealWolfVictim ?
                view.Witch.LifeAvailable && view.Witch.WolfVictimId == id :
                view.Witch.DeathAvailable && view.Witch.WolfVictimId != id;
        }
        bool TargetAllowed(Guid id) => PotionMode ? WitchTargetAllowed(id) :
            view != null && view.EligibleTargets.Contains(id);
        void ApplyPermission()
        {
            seated?.SetSceneTargeting(CanTarget && TargetAllowed(view.SelfId));
            if (view == null || !view.CanObserveVote) PurgeLabels();
        }

        void Update()
        {
            if (HasPendingIntent && clock() - pendingAt > 5)
            { ClearIntent(); feedback = "Choix non confirmé"; feedbackUntil = clock() + 2; }
            if (feedbackUntil > 0 && clock() >= feedbackUntil)
            { feedback = ""; feedbackUntil = 0; }
            if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > .01f)
                keyboardFocus = false;
            RefreshTarget();
        }

        public void RefreshTarget()
        {
            if (!CanAct) { focus = null; return; }
            if (keyboardFocus && focus.HasValue && EligibleVisible(focus.Value)) return;
            keyboardFocus = false;
            focus = ResolveCenter();
        }

        public void CycleTarget(int direction)
        {
            if (!CanAct) return;
            var candidates = VisibleCandidates();
            if (candidates.Count == 0) { focus = null; return; }
            var index = focus.HasValue ? candidates.IndexOf(focus.Value) : -1;
            focus = candidates[index < 0 ? direction < 0 ? candidates.Count - 1 : 0 :
                (index + (direction < 0 ? -1 : 1) + candidates.Count) % candidates.Count];
            keyboardFocus = true;
        }

        public bool ActivateFocusedTarget()
        {
            if (PotionMode && (!CanAct || HasPendingIntent)) return false;
            var now = clock();
            var cooled = PotionMode || now - lastAttempt > .2000001; // Potions use the first distinct click.
            if (!PotionMode) lastAttempt = now; // Plugin vote resolver retains its attempt spacing.
            if (!cooled || !CanAct || HasPendingIntent) return false;
            if (!keyboardFocus) focus = ResolveCenter();
            if (!focus.HasValue || !CurrentFocusAllowed(focus.Value)) return false;
            var chosen = focus.Value;
            if (PotionMode) return SendWitch(selectedPotion.Value, chosen);
            var consult = ConsultMode;
            var toggle = !consult && view.Phase != GamePhase.CaptainTieBreak &&
                view.Phase != GamePhase.CaptainSuccession;
            Guid? requested = toggle && view.OwnVote == chosen ? (Guid?)null : chosen;
            var before = view;
            pendingGame = before.GameId; pendingTurn = before.TurnId;
            pendingEpoch = before.PermissionEpoch; pendingRevision = before.Revision;
            pendingChoice = requested; pendingAt = now;
            pendingKind = consult ? GameCommandKind.ConsultRole : GameCommandKind.ToggleVote;
            feedback = consult ? "Révélation en cours…" :
                requested.HasValue ? "Choix en cours d’envoi…" : "Annulation en cours d’envoi…";
            var sent = consult ? session.TryConsultRole(chosen, out var id) : session.TryVote(requested, out id);
            if (!sent)
            { ClearIntent(); feedback = consult ? "Consultation indisponible" : "Choix refusé";
              feedbackUntil = now + 2; return false; }
            pendingCommand = id;
            // A local host can receive both callbacks before TryVote returns.
            if (session.LastGameResult?.CommandId == id) OnResult(session.LastGameResult);
            if (session.LocalGameView != null && session.LocalGameView.Revision > pendingRevision &&
                (consult ? session.LocalGameView.SeerLastResult?.TargetId == chosen &&
                    session.LocalGameView.SeerLastResult.NightNumber == before.NightNumber :
                    session.LocalGameView.OwnVote == requested))
            { projected = true; TryFinishIntent(); }
            return true;
        }
        bool SendWitch(GameCommandKind kind, Guid? target)
        {
            var before = view;
            if (before?.Witch?.CanAct != true || HasPendingIntent ||
                kind != GameCommandKind.PassWitch && (!target.HasValue || !WitchTargetAllowed(target.Value)))
                return false;
            pendingGame = before.GameId; pendingTurn = before.TurnId;
            pendingEpoch = before.PermissionEpoch; pendingRevision = before.Revision;
            pendingChoice = target; pendingKind = kind; pendingAt = clock();
            feedback = "Action en cours de validation…";
            if (!session.TryUseWitch(kind, target, out var id))
            {
                if (id != Guid.Empty && session.LastGameResult?.CommandId == id)
                { pendingCommand = id; OnResult(session.LastGameResult); }
                else
                { ClearIntent(); feedback = "Pouvoir indisponible."; feedbackUntil = clock() + 2;
                  menu?.OnWitchActionRejected(feedback, GameCommandError.Forbidden); }
                return false;
            }
            pendingCommand = id;
            if (session.LastGameResult?.CommandId == id) OnResult(session.LastGameResult);
            if (session.LocalGameView != null && session.LocalGameView.Revision > pendingRevision &&
                session.LocalGameView.Witch?.CanAct == false)
            { projected = true; TryFinishIntent(); }
            return true;
        }

        bool EligibleVisible(Guid id)
        {
            if (!CanTarget || !TargetAllowed(id)) return false;
            var seat = view.Seats.FirstOrDefault(s => s.PlayerId == id);
            if (seat == null || !seat.Alive || !seat.Connected) return false;
            if (id == view.SelfId) return seated != null && seated.Pitch > 60f &&
                ring?.LocalSeat != null;
            if (!view.VisiblePlayerIds.Contains(id)) return false;
            var instance = Instance(id);
            return instance != null && instance.Avatar != null && instance.Avatar.activeInHierarchy &&
                TryBounds(instance, out var bounds) && OnScreen(bounds.center) &&
                !Occluded(bounds.center, instance);
        }

        bool CurrentFocusAllowed(Guid id)
        {
            if (!CanTarget || !TargetAllowed(id)) return false;
            var seat = view.Seats.FirstOrDefault(s => s.PlayerId == id);
            if (seat == null || !seat.Alive || !seat.Connected) return false;
            if (id == view.SelfId) return seated != null && seated.Pitch > 60f &&
                ring?.LocalSeat != null;
            if (!view.VisiblePlayerIds.Contains(id) || Instance(id)?.Avatar?.activeInHierarchy != true)
                return false;
            // The ray may meet a visible shoulder while the bounds centre is behind a wall.
            // Re-resolve the current ray so a shown pointer always matches the submitted id.
            return keyboardFocus ? EligibleVisible(id) : ResolveCenter() == id;
        }

        Guid? ResolveCenter()
        {
            if (view == null || ring == null) return null;
            if (TargetAllowed(view.SelfId) && seated != null && seated.Pitch > 60f)
                return view.SelfId;
            var camera = CameraForScene();
            if (camera == null) return null;
            var ray = new Ray(camera.transform.position, camera.transform.forward);
            var closest = 50f;
            Guid? resolved = null;
            foreach (var id in view.EligibleTargets)
            {
                if (id == view.SelfId || !TargetAllowed(id) || !view.VisiblePlayerIds.Contains(id)) continue;
                var instance = Instance(id);
                if (instance?.Avatar == null || !instance.Avatar.activeInHierarchy ||
                    !TryBounds(instance, out var bounds)) continue;
                bounds.Expand(.24f);
                if (!bounds.IntersectRay(ray, out var distance) || distance < 0 || distance >= closest)
                    continue;
                var point = ray.GetPoint(distance);
                if (Occluded(point, instance)) continue;
                closest = distance; resolved = id;
            }
            return resolved;
        }

        List<Guid> VisibleCandidates()
        {
            var result = new List<Guid>();
            if (view == null) return result;
            foreach (var id in view.EligibleTargets)
            {
                if (!TargetAllowed(id)) continue;
                if (id == view.SelfId)
                { if (seated != null && seated.Pitch > 60f) result.Add(id); }
                else if (EligibleVisible(id)) result.Add(id);
            }
            return result;
        }
        SeatInstance Instance(Guid id) => ring?.Seats.FirstOrDefault(s => s != null &&
            s.PlayerId == id.ToString("N"));
        static bool TryBounds(SeatInstance seat, out Bounds bounds)
        {
            bounds = default;
            var renderers = seat.Avatar.GetComponentsInChildren<Renderer>()
                .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            if (renderers.Length == 0) return false;
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return true;
        }
        Camera CameraForScene()
        {
            if (sceneCamera == null) sceneCamera = Camera.main;
            return sceneCamera;
        }
        bool OnScreen(Vector3 point)
        {
            var camera = CameraForScene();
            if (camera == null) return false;
            var p = camera.WorldToViewportPoint(point);
            return p.z > 0 && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1;
        }
        bool Occluded(Vector3 point, SeatInstance target)
        {
            var camera = CameraForScene();
            if (camera == null) return true;
            var delta = point - camera.transform.position;
            var distance = delta.magnitude;
            foreach (var hit in Physics.RaycastAll(camera.transform.position, delta.normalized, distance))
            {
                if (hit.collider.isTrigger || hit.collider.transform.IsChildOf(target.transform) ||
                    ring?.LocalSeat != null && hit.collider.transform.IsChildOf(ring.LocalSeat.transform)) continue;
                if (hit.collider.gameObject.layer == 2) continue; // Ignore Raycast.
                return true;
            }
            return false;
        }

        void BuildCanvas()
        {
            var root = new GameObject("SceneVoteCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 120;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            var sight = new GameObject("Repère de vote", typeof(RectTransform));
            sight.transform.SetParent(canvas.transform, false);
            reticle = sight.GetComponent<RectTransform>();
            reticle.anchorMin = reticle.anchorMax = new Vector2(.5f, .5f);
            reticle.sizeDelta = new Vector2(32, 32);
            reticleMarks = new Image[4];
            var positions = new[] { new Vector2(-8, 0), new Vector2(8, 0),
                new Vector2(0, -8), new Vector2(0, 8) };
            for (var i = 0; i < reticleMarks.Length; i++)
            {
                var arm = new GameObject("Trait " + (i + 1), typeof(RectTransform), typeof(Image));
                arm.transform.SetParent(reticle, false);
                var rect = arm.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.anchoredPosition = positions[i];
                rect.sizeDelta = i < 2 ? new Vector2(10, 2) : new Vector2(2, 10);
                reticleMarks[i] = arm.GetComponent<Image>();
                reticleMarks[i].raycastTarget = false;
            }
            var card = new GameObject("Cible et confirmation", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(canvas.transform, false);
            detailSurface = card.GetComponent<Image>();
            detailSurface.raycastTarget = false;
            UiStyle.Surface(detailSurface, preferences?.HighContrast == true ?
                UiStyle.Panel(true) : Color.clear);
            var cardRect = detailSurface.rectTransform;
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(.5f, 0);
            cardRect.pivot = new Vector2(.5f, 0);
            cardRect.anchoredPosition = new Vector2(0, 22);
            cardRect.sizeDelta = new Vector2(320, 62);
            detailTitle = MakeText("Cible", 18, new Vector2(332, 28), card.transform);
            AddTextShadow(detailTitle);
            detailTitle.rectTransform.anchorMin = detailTitle.rectTransform.anchorMax = new Vector2(0, 1);
            detailTitle.rectTransform.pivot = new Vector2(0, 1);
            detailTitle.rectTransform.anchoredPosition = new Vector2(12, -5);
            detailHint = MakeText("Action", 14, new Vector2(332, 27), card.transform);
            AddTextShadow(detailHint);
            detailHint.rectTransform.anchorMin = detailHint.rectTransform.anchorMax = new Vector2(0, 1);
            detailHint.rectTransform.pivot = new Vector2(0, 1);
            detailHint.rectTransform.anchoredPosition = new Vector2(12, -33);
        }
        Text MakeText(string name, int size, Vector2 dimensions, Transform parent = null)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent != null ? parent : canvas.transform, false);
            var rect = obj.GetComponent<RectTransform>(); rect.sizeDelta = dimensions;
            var label = obj.GetComponent<Text>();
            UiStyle.Text(label, size, false, TextAnchor.MiddleCenter, UiStyle.Ivory,
                size >= 18 ? UiTextRole.Section : size <= 14 ? UiTextRole.Caption : UiTextRole.Body);
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }
        static void AddTextShadow(Text label)
        {
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .9f);
            shadow.effectDistance = new Vector2(1, -2);
            shadow.useGraphicAlpha = true;
        }
        void HideLabels()
        {
            foreach (var label in labels.Values) if (label != null) label.gameObject.SetActive(false);
            foreach (var plate in plates.Values) if (plate != null) plate.gameObject.SetActive(false);
            foreach (var line in connectors.Values) if (line != null) line.gameObject.SetActive(false);
            if (reticle != null) reticle.gameObject.SetActive(false);
            if (detailSurface != null) detailSurface.gameObject.SetActive(false);
        }
        void PurgeLabels()
        {
            HideLabels();
            foreach (var label in labels.Values) if (label != null) Destroy(label.gameObject);
            foreach (var plate in plates.Values) if (plate != null) Destroy(plate.gameObject);
            foreach (var line in connectors.Values) if (line != null) Destroy(line.gameObject);
            labels.Clear();
            plates.Clear();
            connectors.Clear();
        }
        void LateUpdate()
        {
            if (canvas == null) return;
            var canAct = CanAct;
            var counts = CanShowCounts && menu != null && menu.ScreenName == "Vue";
            reticle.gameObject.SetActive(canAct);
            detailSurface.gameObject.SetActive(canAct);
            var scale = preferences?.TextScale ?? 1f;
            var detailWidth = PotionMode ? 360 : 320;
            var detailHeight = PotionMode ? 86 : 62;
            detailTitle.fontSize = Mathf.RoundToInt(18 * scale);
            detailHint.fontSize = Mathf.RoundToInt(14 * scale);
            detailSurface.rectTransform.sizeDelta = new Vector2(detailWidth * scale, detailHeight * scale);
            detailTitle.rectTransform.sizeDelta = new Vector2((detailWidth - 24) * scale, 27 * scale);
            detailHint.rectTransform.sizeDelta = PotionMode ? new Vector2(336 * scale, 48 * scale) :
                new Vector2(296 * scale, 25 * scale);
            detailTitle.rectTransform.anchoredPosition = new Vector2(12 * scale, -5 * scale);
            detailHint.rectTransform.anchoredPosition = new Vector2(12 * scale, -33 * scale);
            UiStyle.Surface(detailSurface, preferences?.HighContrast == true ?
                UiStyle.Panel(true) : Color.clear);
            var color = preferences?.HighContrast == true ? Color.white : UiStyle.Ivory;
            foreach (var mark in reticleMarks) mark.color = focus.HasValue ? UiStyle.Amber :
                new Color(color.r, color.g, color.b, .65f);
            detailTitle.color = color;
            detailHint.color = preferences?.HighContrast == true ? Color.white : UiStyle.Muted;
            if (canAct)
            {
                var target = focus.HasValue ? view.Seats.FirstOrDefault(s => s.PlayerId == focus.Value) : null;
                var own = view.OwnVote.HasValue ?
                    view.Seats.FirstOrDefault(s => s.PlayerId == view.OwnVote.Value) : null;
                detailTitle.text = PotionMode ? selectedPotion == GameCommandKind.HealWolfVictim ?
                    "Potion de vie" : "Potion de mort" : ConsultMode ? "Consultation de la Voyante" :
                    view.Phase == GamePhase.CaptainTieBreak ? "Départage du Capitaine" :
                    view.Phase == GamePhase.CaptainSuccession ? "Succession du Capitaine" :
                    (view.Phase == GamePhase.Wolves ? "Vote des loups : " : "Votre vote : ") +
                    (own == null ? "aucun" : own.PlayerId == view.SelfId ?
                        "vous" : menu?.EvidenceRedacted == true ? "[nom masqué]" : own.Name);
                detailHint.text = !string.IsNullOrEmpty(feedback) ? feedback : target == null ?
                    PotionMode ? selectedPotion == GameCommandKind.HealWolfVictim ?
                        "Visez la victime · clic pour sauver · Échap : retour" :
                        "Visez un vivant · clic pour agir · Échap : retour" :
                    ConsultMode ? "Visez un autre vivant · clic pour consulter" :
                        "Visez un personnage · clic pour voter" :
                    PotionMode ? selectedPotion == GameCommandKind.HealWolfVictim ?
                        "Clic pour sauver · Échap : retour" : "Clic pour utiliser · Échap : retour" :
                    ConsultMode ? "Clic pour consulter son rôle" :
                        view.OwnVote == focus ? "Visez " + (focus == view.SelfId ? "vous" :
                            menu?.EvidenceRedacted == true ? "[cible masquée]" : target.Name) +
                            " · clic pour annuler" : "Visez " + (focus == view.SelfId ? "vous" :
                            menu?.EvidenceRedacted == true ? "[cible masquée]" : target.Name) +
                            " · clic pour voter";
            }
            if (!counts) { HideCountLabels(); return; }
            var participants = view.Phase == GamePhase.Wolves ?
                view.WolfPartners.Count(p => p.Alive && p.Connected) + 1 :
                view.Seats.Count(s => s.Alive && s.Connected);
            var needed = new HashSet<Guid>(view.Ballots.Select(b => b.TargetId));
            if (focus.HasValue) needed.Add(focus.Value);
            if (view.OwnVote.HasValue) needed.Add(view.OwnVote.Value);
            foreach (var pair in labels) pair.Value.gameObject.SetActive(false);
            foreach (var pair in plates) pair.Value.gameObject.SetActive(false);
            foreach (var pair in connectors) pair.Value.gameObject.SetActive(false);
            var canvasRect = canvas.GetComponent<RectTransform>();
            var occupied = new List<Rect>();
            var hudWidth = Mathf.Min(500 + 100 * (scale - 1), canvasRect.rect.width - 48);
            var hudHeight = 20 + 32 * scale;
            occupied.Add(new Rect(-hudWidth / 2, canvasRect.rect.yMax - 24 - hudHeight,
                hudWidth, hudHeight));
            if (canAct)
                occupied.Add(new Rect(-detailWidth * scale / 2, canvasRect.rect.yMin + 22,
                    detailWidth * scale, detailHeight * scale));
            if (needed.Contains(view.SelfId))
                occupied.Add(new Rect(-90 * scale,
                    canvasRect.rect.yMin + 22 + detailHeight * scale + 8,
                    180 * scale, 36 * scale));
            var headZones = new List<Rect>();
            var sceneViewCamera = CameraForScene();
            if (sceneViewCamera != null)
            foreach (var visibleId in view.VisiblePlayerIds)
            {
                var visible = Instance(visibleId);
                if (visible?.Avatar == null || !visible.Avatar.activeInHierarchy) continue;
                var visibleHead = visible.Avatar.GetComponentsInChildren<Transform>()
                    .FirstOrDefault(t => t.name == "Head");
                if (visibleHead == null) continue;
                var projected = sceneViewCamera.WorldToViewportPoint(visibleHead.position + Vector3.up * .28f);
                if (projected.z <= 0) continue;
                var px = RectTransformUtility.WorldToScreenPoint(sceneViewCamera,
                    visibleHead.position + Vector3.up * .28f);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, px,
                    null, out var center)) continue;
                headZones.Add(new Rect(center.x - 45 * scale, center.y - 80 * scale,
                    90 * scale, 84 * scale));
            }
            foreach (var id in needed.OrderBy(id => view.Seats.First(s => s.PlayerId == id).SeatIndex).Take(12))
            {
                var seat = view.Seats.FirstOrDefault(s => s.PlayerId == id);
                if (seat == null || !seat.Alive || !seat.Connected) continue;
                if (id != view.SelfId && !view.VisiblePlayerIds.Contains(id)) continue;
                if (!labels.TryGetValue(id, out var label))
                {
                    var badge = new GameObject("Fond voix place " + (seat.SeatIndex + 1),
                        typeof(RectTransform), typeof(Image));
                    badge.transform.SetParent(canvas.transform, false);
                    badge.transform.SetAsFirstSibling();
                    var plate = badge.GetComponent<Image>();
                    plate.raycastTarget = false;
                    UiStyle.Surface(plate, preferences?.HighContrast == true ?
                        UiStyle.Panel(true) : Color.clear);
                    plate.gameObject.SetActive(false);
                    plates.Add(id, plate);
                    label = MakeText("Voix place " + (seat.SeatIndex + 1), 16,
                        new Vector2(160, 44));
                    AddTextShadow(label);
                    label.gameObject.SetActive(false); labels.Add(id, label);
                }
                var background = plates[id];
                var votes = view.Ballots.Count(b => b.TargetId == id);
                var percent = participants > 0 ? Mathf.FloorToInt(100f * votes / participants + .5f) : 0;
                label.text = id == view.SelfId ? "Vous recevez " + votes + (votes == 1 ? " vote" : " votes") :
                    votes + (votes == 1 ? " vote" : " votes") + (view.OwnVote == id ? " ✓" : "");
                label.fontSize = Mathf.RoundToInt(16 * scale);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.color = id == view.SelfId ? color : UiStyle.Amber;
                background.color = preferences?.HighContrast == true ?
                    UiStyle.Panel(true) : Color.clear;
                if (id == view.SelfId)
                {
                    label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 0);
                    label.rectTransform.pivot = new Vector2(.5f, 0);
                    label.rectTransform.sizeDelta = new Vector2(180 * scale, 44 * scale);
                    label.rectTransform.anchoredPosition =
                        new Vector2(0, 22 + detailHeight * scale + 8);
                    background.rectTransform.anchorMin = background.rectTransform.anchorMax = new Vector2(.5f, 0);
                    background.rectTransform.pivot = new Vector2(.5f, 0);
                    background.rectTransform.sizeDelta = label.rectTransform.sizeDelta;
                    background.rectTransform.anchoredPosition = label.rectTransform.anchoredPosition;
                    background.gameObject.SetActive(true);
                    label.gameObject.SetActive(true);
                    continue;
                }
                var instance = Instance(id);
                if (instance?.Avatar == null || !instance.Avatar.activeInHierarchy ||
                    !TryBounds(instance, out var bounds)) continue;
                var head = instance.Avatar.GetComponentsInChildren<Transform>()
                    .FirstOrDefault(t => t.name == "Head");
                var anchor = head != null ? new Vector3(head.position.x, bounds.max.y + .18f,
                    head.position.z) : new Vector3(bounds.center.x, bounds.max.y + .18f,
                        bounds.center.z);
                if (Occluded(anchor, instance)) continue;
                var camera = CameraForScene();
                if (camera == null) continue;
                var viewport = camera.WorldToViewportPoint(anchor);
                if (viewport.z <= 0 || viewport.x < .03f || viewport.x > .97f ||
                    viewport.y < .03f || viewport.y > .97f) continue;
                var screenPoint = RectTransformUtility.WorldToScreenPoint(camera, anchor);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint,
                    null, out var point)) continue;
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
                var labelSize = new Vector2(Mathf.Ceil(label.preferredWidth) + 16 * scale,
                    28 * scale);
                bool Fits(Vector2 candidate, Vector2 size, out Rect rect)
                {
                    rect = new Rect(candidate - size / 2, size);
                    var aboveHead = rect.yMin >= point.y + 10;
                    var besideHead = rect.xMax <= point.x - 30 * scale ||
                        rect.xMin >= point.x + 30 * scale;
                    if (!aboveHead && !besideHead ||
                        rect.xMin < canvasRect.rect.xMin + 8 ||
                        rect.xMax > canvasRect.rect.xMax - 8 ||
                        rect.yMin < canvasRect.rect.yMin + 8 ||
                        rect.yMax > canvasRect.rect.yMax - 8) return false;
                    foreach (var other in occupied)
                        if (rect.Overlaps(other)) return false;
                    foreach (var headZone in headZones)
                        if (rect.Overlaps(headZone)) return false;
                    // A displaced count may use a connector, but it must never
                    // cross the phase HUD or obscure its title and timer.
                    if (Vector2.Distance(point, candidate) > 52)
                        for (var step = 1; step < 20; step++)
                            if (occupied[0].Contains(Vector2.Lerp(point, candidate, step / 20f)))
                                return false;
                    return true;
                }
                bool TryPosition(Vector2 size, out Vector2 placed, out Rect box)
                {
                    var candidates = new[]
                    {
                        point + new Vector2(0, size.y / 2 + 20 * scale),
                        point + new Vector2(-size.x / 2 - 34, 0),
                        point + new Vector2(size.x / 2 + 34, 0),
                        point + new Vector2(-size.x / 2 - 34, -size.y / 2 - 16),
                        point + new Vector2(size.x / 2 + 34, -size.y / 2 - 16),
                        point + new Vector2(-size.x / 2 - 34, size.y / 2 + 12),
                        point + new Vector2(size.x / 2 + 34, size.y / 2 + 12),
                        point + new Vector2(0, size.y / 2 + 28)
                    };
                    foreach (var candidate in candidates)
                    {
                        if (!Fits(candidate, size, out var rect)) continue;
                        placed = candidate; box = rect; return true;
                    }
                    placed = default; box = default; return false;
                }
                if (!TryPosition(labelSize, out var position, out var chosenBox))
                {
                    // Keep the full n/N and percentage at one readable size.
                    // Displaced counts remain linked to the target without
                    // covering any projected head or the phase HUD.
                    var found = false;
                    for (var radius = 56f; radius <= 320f && !found; radius += 24f)
                    for (var angle = 0; angle < 360 && !found; angle += 15)
                    {
                        var radians = angle * Mathf.Deg2Rad;
                        var candidate = point + new Vector2(Mathf.Cos(radians),
                            Mathf.Sin(radians)) * radius;
                        if (!Fits(candidate, labelSize, out var rect)) continue;
                        position = candidate; chosenBox = rect; found = true;
                    }
                    if (!found)
                    {
                        var safe = new List<Vector2>();
                        for (var y = canvasRect.rect.yMin + 8 + labelSize.y / 2;
                            y <= canvasRect.rect.yMax - 8 - labelSize.y / 2;
                            y += labelSize.y + 4)
                        for (var x = canvasRect.rect.xMin + 8 + labelSize.x / 2;
                            x <= canvasRect.rect.xMax - 8 - labelSize.x / 2;
                            x += labelSize.x + 4)
                            safe.Add(new Vector2(x, y));
                        foreach (var candidate in safe.OrderBy(c => Vector2.Distance(c, point)))
                        {
                            if (!Fits(candidate, labelSize, out chosenBox)) continue;
                            position = candidate; found = true; break;
                        }
                        if (!found) continue;
                    }
                }
                label.rectTransform.sizeDelta = labelSize;
                label.rectTransform.anchoredPosition = position;
                background.rectTransform.anchorMin = background.rectTransform.anchorMax =
                    new Vector2(.5f, .5f);
                background.rectTransform.pivot = new Vector2(.5f, .5f);
                background.rectTransform.sizeDelta = labelSize;
                background.rectTransform.anchoredPosition = position;
                if (Vector2.Distance(position, point) > 52)
                {
                    if (!connectors.TryGetValue(id, out var connector))
                    {
                        var line = new GameObject("Lien voix place " + (seat.SeatIndex + 1),
                            typeof(RectTransform), typeof(Image));
                        line.transform.SetParent(canvas.transform, false);
                        line.transform.SetAsFirstSibling();
                        connector = line.GetComponent<Image>();
                        connector.raycastTarget = false;
                        connectors.Add(id, connector);
                    }
                    connector.color = preferences?.HighContrast == true ? Color.white :
                        new Color(.96f, .76f, .42f, .9f);
                    var rect = connector.rectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                    rect.sizeDelta = new Vector2(Vector2.Distance(point, position), 2);
                    rect.anchoredPosition = (point + position) / 2;
                    var displacement = position - point;
                    rect.localRotation = Quaternion.Euler(0, 0,
                        Mathf.Atan2(displacement.y, displacement.x) * Mathf.Rad2Deg);
                    connector.gameObject.SetActive(true);
                }
                occupied.Add(chosenBox);
                background.gameObject.SetActive(true);
                label.gameObject.SetActive(true);
            }
            foreach (var stale in labels.Keys.Where(id => !view.Seats.Any(s => s.PlayerId == id)).ToArray())
            { Destroy(labels[stale].gameObject); labels.Remove(stale); }
            foreach (var stale in plates.Keys.Where(id => !view.Seats.Any(s => s.PlayerId == id)).ToArray())
            { Destroy(plates[stale].gameObject); plates.Remove(stale); }
            foreach (var stale in connectors.Keys.Where(id => !view.Seats.Any(s => s.PlayerId == id)).ToArray())
            { Destroy(connectors[stale].gameObject); connectors.Remove(stale); }
        }
        void HideCountLabels()
        {
            foreach (var label in labels.Values) if (label != null) label.gameObject.SetActive(false);
            foreach (var plate in plates.Values) if (plate != null) plate.gameObject.SetActive(false);
            foreach (var line in connectors.Values) if (line != null) line.gameObject.SetActive(false);
        }
        public static bool TryFindEmergencyBadgeSlot(Rect canvasRect, IReadOnlyList<Rect> occupied,
            Vector2 preferredSize, out Vector2 position, out Vector2 size)
        {
            size = preferredSize;
            var left = canvasRect.xMin + 8 + size.x / 2;
            var right = canvasRect.xMax - 8 - size.x / 2;
            var bottom = canvasRect.yMin + 8 + size.y / 2;
            if (left > right || bottom > canvasRect.yMax - 8 - size.y / 2)
            { position = default; size = default; return false; }
            for (var y = canvasRect.yMax - 8 - size.y / 2; y >= bottom; y -= size.y + 4)
            for (var x = left; x <= right; x += size.x + 4)
            {
                var candidate = new Rect(x - size.x / 2, y - size.y / 2, size.x, size.y);
                if (occupied.Any(other => candidate.Overlaps(other))) continue;
                position = new Vector2(x, y); return true;
            }
            position = default; size = default; return false;
        }
    }
}
