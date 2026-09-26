using System;
using System.Collections.Generic;
using System.Linq;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // Menu-owned chat state. The panel has no keyboard or camera listener.
    public sealed class GameChatPanel : IDisposable
    {
        readonly LobbySession session;
        readonly Action changed;
        readonly Dictionary<ChatChannel, string> drafts = new Dictionary<ChatChannel, string>();
        Guid pending;
        ChatChannel pendingChannel;
        string pendingText;
        ChatChannel selected = ChatChannel.Common;
        ChatChannel unavailableChannel;
        public string Feedback { get; private set; } = "";
        public bool IsPending => pending != Guid.Empty;
        public ChatChannel Selected => selected;
        public IReadOnlyList<ChatEntry> Entries => selected == ChatChannel.Murmurs ?
            Array.Empty<ChatEntry>() : session.LocalChatEntries
                .Where(e => e.Channel == selected).ToArray();
        public IReadOnlyList<MurmurEntry> Murmurs => selected == ChatChannel.Murmurs ?
            session.LocalMurmurs : Array.Empty<MurmurEntry>();
        public string Draft => selected != ChatChannel.Murmurs &&
            drafts.TryGetValue(selected, out var text) ? text : "";
        public int ElementCount => GameChat.CountElements(Draft);
        public bool CanWrite => session.State == LobbyState.Joined &&
            session.LocalChatPermissions.CanWrite(selected);
        public ChatChannel Readable => session.LocalChatPermissions.Read;
        public GameChatPanel(LobbySession session, Action changed)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.changed = changed;
            session.ChatChanged += OnChanged;
            session.ChatAcknowledged += OnAcknowledged;
        }
        public bool Select(ChatChannel channel)
        {
            if (!session.LocalChatPermissions.CanRead(channel)) return false;
            selected = channel; unavailableChannel = ChatChannel.None;
            Feedback = ""; changed?.Invoke(); return true;
        }
        public void SetDraft(string text)
        { if (selected != ChatChannel.Murmurs) drafts[selected] = text ?? ""; }
        public bool Send()
        {
            if (pending != Guid.Empty) return false;
            if (!CanWrite) { Feedback = "Message non envoyé : vous ne pouvez plus écrire dans ce canal pendant cette phase."; changed?.Invoke(); return false; }
            if (!GameChat.TryNormalizeText(Draft, out _))
            { Feedback = GameChat.CountElements(Draft) > 240 ?
                "Raccourcissez votre message à 240 caractères." :
                "Saisissez un message de 1 à 240 caractères, sans caractères interdits.";
              changed?.Invoke(); return false; }
            // A local pending state appears at once; only the authority acknowledgement clears the draft.
            Feedback = "Envoi en cours…";
            pending = Guid.NewGuid();
            pendingChannel = selected;
            pendingText = Draft;
            var marker = pending;
            if (!session.TrySendChat(selected, Draft, out var commandId))
            {
                pending = Guid.Empty; Feedback = "Message non envoyé. Réessayez si vous le souhaitez.";
                changed?.Invoke(); return false;
            }
            if (pending == marker) pending = commandId;
            if (session.LastChatAck?.CommandId == commandId) OnAcknowledged(session.LastChatAck);
            changed?.Invoke(); return true;
        }
        void OnAcknowledged(ChatAck ack)
        {
            if (pending == Guid.Empty || ack.CommandId != pending) return;
            pending = Guid.Empty;
            switch (ack.Status)
            {
                case ChatStatus.Accepted:
                    if (drafts.TryGetValue(pendingChannel, out var current) && current == pendingText)
                        drafts[pendingChannel] = "";
                    Feedback = "Message envoyé."; break;
                case ChatStatus.RateLimited:
                    Feedback = "Patientez avant d’envoyer un autre message."; break;
                case ChatStatus.TooLong:
                    Feedback = "Saisissez un message de 1 à 240 caractères, sans caractères interdits."; break;
                default:
                    Feedback = "Message non envoyé : vous ne pouvez plus écrire dans ce canal pendant cette phase."; break;
            }
            pendingText = null;
            changed?.Invoke();
        }
        void OnChanged()
        {
            if (!session.LocalChatPermissions.CanRead(selected))
            { if (unavailableChannel == ChatChannel.None) unavailableChannel = selected;
              selected = ChatChannel.Common; pending = Guid.Empty;
              Feedback = "Ce canal n'est plus disponible."; }
            else if (unavailableChannel != ChatChannel.None &&
                session.LocalChatPermissions.CanRead(unavailableChannel))
            { unavailableChannel = ChatChannel.None;
              if (Feedback == "Ce canal n'est plus disponible.") Feedback = ""; }
            changed?.Invoke();
        }
        public void Dispose()
        { session.ChatChanged -= OnChanged; session.ChatAcknowledged -= OnAcknowledged; }
    }
}
