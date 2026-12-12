using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // Bottom-left scene feed. Only recipient-projected GameView and chat pages are read.
    // Reference: docs/reference-plugin/04-visibilite-chats-et-interactions.md §§3–5.
    public sealed class CompactGameChat : MonoBehaviour
    {
        sealed class Line
        {
            public string Key, Text;
            public ChatChannel Channel;
            public Color Color;
            public string[] Accents;
        }

        readonly List<Line> lines = new List<Line>();
        readonly HashSet<string> seen = new HashSet<string>();
        readonly Dictionary<Guid, Guid> lastBallots = new Dictionary<Guid, Guid>();
        LobbySession session;
        LobbyUiPreferences preferences;
        LobbyMenu menu;
        GameView lastView;
        GameObject canvasObject;
        RectTransform panel, entryRect, pillRect;
        Image entrySurface, fadeSurface, pillSurface, rule;
        Sprite fadeSprite;
        InputField input;
        Text placeholder, feedback, channelHint;
        Text[] rows;
        Guid pending;
        string pendingDraft;
        int lastWidth, lastHeight;
        bool isEditing;
        int historyOffset;
        float feedbackUntil;
        public bool IsEditing => isEditing;

        public void Initialize(LobbySession source, LobbyUiPreferences settings, LobbyMenu owner)
        {
            Unsubscribe();
            session = source; preferences = settings; menu = owner;
            if (session != null)
            {
                session.GameViewChanged += OnView;
                session.ChatChanged += OnChat;
                session.ChatAcknowledged += OnAck;
            }
            if (preferences != null) preferences.Changed += Restyle;
            if (canvasObject == null) Build();
            Restyle();
            OnView(session?.LocalGameView);
            OnChat();
        }

        void Build()
        {
            canvasObject = new GameObject("Chat compact de la scène", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 205;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var panelObject = new GameObject("Fil et saisie", typeof(RectTransform));
            panelObject.transform.SetParent(canvasObject.transform, false);
            panel = panelObject.GetComponent<RectTransform>();
            panel.anchorMin = panel.anchorMax = new Vector2(0, 0);
            panel.pivot = new Vector2(0, 0);
            fadeSurface = HudVisual.AddFade(panel);
            fadeSprite = fadeSurface.sprite;
            rows = new Text[6];
            for (var i = 0; i < rows.Length; i++) rows[i] = MakeText("Ligne " + i, panel);
            var ruleObject = new GameObject("Filet de saisie", typeof(RectTransform), typeof(Image));
            ruleObject.transform.SetParent(panel, false);
            rule = ruleObject.GetComponent<Image>();
            rule.raycastTarget = false;
            var entryObject = new GameObject("Saisie unique", typeof(RectTransform), typeof(Image), typeof(InputField));
            entryObject.transform.SetParent(panel, false);
            entryRect = entryObject.GetComponent<RectTransform>();
            entrySurface = entryObject.GetComponent<Image>();
            input = entryObject.GetComponent<InputField>();
            input.contentType = InputField.ContentType.Standard;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = 4096;
            input.textComponent = MakeText("Texte saisi", entryRect);
            placeholder = MakeText("Indication", entryRect);
            placeholder.text = "T · écrire  /  · commande";
            input.placeholder = placeholder;
            var pillObject = new GameObject("Canal courant", typeof(RectTransform), typeof(Image));
            pillObject.transform.SetParent(entryRect, false);
            pillRect = pillObject.GetComponent<RectTransform>();
            pillSurface = pillObject.GetComponent<Image>();
            pillSurface.raycastTarget = false;
            channelHint = MakeText("Destinataire", pillRect);
            input.onValueChanged.AddListener(_ =>
            {
                if (feedback != null && !string.IsNullOrEmpty(feedback.text)) feedback.text = "";
                UpdateChannelHint();
            });
            feedback = MakeText("Retour du chat", panel);
            canvasObject.SetActive(false);
        }

        static Text MakeText(string name, Transform parent)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            return obj.GetComponent<Text>();
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 0);
            rect.pivot = new Vector2(0, 0);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        void Restyle()
        {
            if (panel == null) return;
            var scale = preferences?.TextScale ?? 1f;
            var contrast = preferences?.HighContrast ?? false;
            var factor = Mathf.Sqrt(Mathf.Max(1, Screen.width) / 1280f *
                Mathf.Max(1, Screen.height) / 720f);
            var usable = Screen.width / Mathf.Max(.1f, factor);
            var choosingPotion = session?.LocalGameView?.Witch?.CanAct == true;
            var width = Mathf.Max(250, Mathf.Min(choosingPotion ? 315 * scale : 340 * scale,
                390, usable - 48));
            panel.anchoredPosition = new Vector2(32, 24);
            panel.sizeDelta = new Vector2(width, 40 * scale);
            for (var i = 0; i < rows.Length; i++)
            {
                HudVisual.Text(rows[i], Mathf.RoundToInt(16 * scale));
                rows[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                rows[i].supportRichText = true; // Generated tags only; text fragments are sanitized below.
            }
            Place(entryRect, 0, 0, width, 30 * scale);
            entrySurface.sprite = null;
            entrySurface.color = Color.clear;
            entrySurface.raycastTarget = isEditing;
            Place(rule.rectTransform, 0, 31 * scale, width, Mathf.Max(1, scale));
            rule.color = contrast ? new Color(.94f, .88f, .72f, .8f) :
                new Color(.95f, .91f, .81f, .47f);
            HudVisual.Text(input.textComponent, Mathf.RoundToInt(16 * scale));
            HudVisual.Text(placeholder, Mathf.RoundToInt(16 * scale), color:
                new Color(.89f, .85f, .78f, .78f));
            HudVisual.Text(channelHint, Mathf.RoundToInt(13 * scale), true,
                color: HudVisual.Gold);
            Place(pillRect, 0, 1 * scale, 76 * scale, 27 * scale);
            pillSurface.color = new Color(.075f, .055f, .035f, .76f);
            Place(channelHint.rectTransform, 8 * scale, 0, 68 * scale, 27 * scale);
            HudVisual.Text(feedback, Mathf.RoundToInt(14 * scale), color: UiStyle.Error);
            Place(feedback.rectTransform, 0, 35 * scale, width, 22 * scale);
            lastWidth = Screen.width; lastHeight = Screen.height;
            UpdateChannelHint();
            RefreshLines();
        }

        void UpdateChannelHint()
        {
            if (channelHint == null) return;
            var draft = input?.text?.TrimStart() ?? "";
            var command = draft.Split(' ')[0].ToLowerInvariant();
            var permissions = session?.LocalChatPermissions;
            var selected = draft.StartsWith("/", StringComparison.Ordinal) ?
                command == "/loup" ? ChatChannel.Wolves :
                command == "/morts" ? ChatChannel.Dead :
                command == "/village" ? ChatChannel.Common : ChatChannel.None :
                permissions?.CanWrite(ChatChannel.Common) == true ? ChatChannel.Common :
                permissions?.CanWrite(ChatChannel.Dead) == true ? ChatChannel.Dead :
                permissions?.CanWrite(ChatChannel.Wolves) == true ? ChatChannel.Wolves : ChatChannel.None;
            channelHint.text = selected == ChatChannel.Wolves ? "LOUPS" :
                selected == ChatChannel.Dead ? "MORTS" :
                selected == ChatChannel.Common ? "VILLAGE" :
                draft.StartsWith("/", StringComparison.Ordinal) ? "COMMANDE" : "FERMÉ";
            channelHint.color = selected != ChatChannel.None && permissions?.CanWrite(selected) == true ?
                HudVisual.Gold : UiStyle.Error;
            pillRect.gameObject.SetActive(isEditing);
            var scale = preferences?.TextScale ?? 1f;
            var left = isEditing ? 84 * scale : 0;
            foreach (var child in new[] { input.textComponent, placeholder })
            {
                var rect = child.rectTransform;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(left, 0);
                rect.offsetMax = new Vector2(-2 * scale, 0);
            }
            placeholder.text = "T · écrire  /  · commande";
        }

        public void OpenInput(string initialPrefix = "")
        {
            if (canvasObject == null || input == null || session?.LocalGameView == null ||
                menu != null && menu.ScreenName != "Vue") return;
            if (!canvasObject.activeSelf) canvasObject.SetActive(true);
            if (!isEditing)
            {
                isEditing = true;
                menu?.SetChatEditing(true);
            }
            input.interactable = true;
            if (!string.IsNullOrEmpty(initialPrefix) && string.IsNullOrEmpty(input.text))
                input.text = initialPrefix;
            input.ActivateInputField();
            input.MoveTextEnd(false);
            Restyle();
        }

        public void CloseInput()
        {
            if (!isEditing) return;
            isEditing = false;
            input?.DeactivateInputField();
            if(input != null) input.interactable = false;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == input?.gameObject)
                EventSystem.current.SetSelectedGameObject(null);
            menu?.SetChatEditing(false);
            historyOffset=0;Restyle();
        }

        public void HandleInput()
        {
            if (!isEditing || input == null || session == null) return;
            if (pending != Guid.Empty) { ShowFeedback("Envoi en cours…"); return; }
            if (!CompactChatCommand.TryParse(input.text, session.LocalChatPermissions,
                out var channel, out var message, out var error))
            { ShowFeedback(error); return; }
            var draft = input.text;
            if (!session.TrySendChat(channel, message, out var id))
            { ShowFeedback("Message non envoyé. Réessayez."); return; }
            pending = id; pendingDraft = draft;
            ShowFeedback("Envoi en cours…");
            if (session.LastChatAck?.CommandId == id) OnAck(session.LastChatAck);
        }

        void OnAck(ChatAck ack)
        {
            if (ack == null || pending == Guid.Empty || pending != ack.CommandId) return;
            pending = Guid.Empty;
            if (ack.Status == ChatStatus.Accepted)
            {
                if (input != null && input.text == pendingDraft) input.text = "";
                ShowFeedback("Message envoyé.");
                CloseInput();
            }
            else ShowFeedback(ack.Status == ChatStatus.RateLimited ?
                "Patientez avant un autre message." :
                ack.Status == ChatStatus.TooLong ? "Message trop long ou caractères interdits." :
                "Canal fermé : message non envoyé.");
            pendingDraft = null;
        }

        void ShowFeedback(string message)
        {
            if (feedback != null) feedback.text = message ?? "";
            feedbackUntil=Time.unscaledTime+4;
            RefreshLines();
        }

        void Add(string key, string text, ChatChannel channel, Color color,
            params string[] accents)
        {
            if (!seen.Add(key)) return;
            lines.Add(new Line { Key = key, Text = text, Channel = channel,
                Color = color, Accents = accents });
            while (lines.Count > 80) { seen.Remove(lines[0].Key); lines.RemoveAt(0); }
            RefreshLines();
        }

        void OnChat()
        {
            if (session == null || session.LocalGameView == null) return;
            UpdateChannelHint();
            foreach (var entry in session.LocalChatEntries)
            {
                var color = entry.Channel == ChatChannel.Wolves ? new Color(1f,.39f,.37f) :
                    entry.Channel == ChatChannel.Dead ? UiStyle.Muted : HudVisual.Gold;
                var prefix = entry.Channel == ChatChannel.Wolves ? "[Loups] " :
                    entry.Channel == ChatChannel.Dead ? "[Morts] " : "";
                Add("chat:" + (int)entry.Channel + ":" + entry.MessageId,
                    prefix + entry.DisplayName + " : " + entry.Text, entry.Channel, color,
                    prefix, entry.DisplayName);
            }
            foreach (var murmur in session.LocalMurmurs)
                Add("murmur:" + murmur.Order, "Murmure " + murmur.Alias + " : " + murmur.Text,
                    ChatChannel.Murmurs, UiStyle.Muted, "Murmure " + murmur.Alias);
            RefreshLines();
        }

        static string RoleName(GameRole role)
        {
            switch (role)
            {
                case GameRole.Wolf: return "Loup-Garou";
                case GameRole.Seer: return "Voyante";
                case GameRole.Witch: return "Sorcière";
                case GameRole.LittleGirl: return "Petite Fille";
                default: return "Villageois";
            }
        }

        static string Name(GameView view, Guid id) =>
            view.Seats?.FirstOrDefault(s => s.PlayerId == id)?.Name ?? "ce joueur";

        void OnView(GameView view)
        {
            if (view == null)
            {
                pending=Guid.Empty;pendingDraft=null;historyOffset=0;
                CloseInput(); lastView = null; lines.Clear(); seen.Clear(); lastBallots.Clear();
                if (canvasObject != null) canvasObject.SetActive(false);
                return;
            }
            if (lastView == null || lastView.GameId != view.GameId)
            {
                pending=Guid.Empty;pendingDraft=null;historyOffset=0;if(input!=null)input.text="";
                CloseInput(); lines.Clear(); seen.Clear(); lastBallots.Clear();
                Add("role", "Tu es " + RoleName(view.Role) + " · camp " +
                    (view.Camp == GameCamp.Wolves ? "Loups" : "Village"),
                    ChatChannel.None, HudVisual.Gold, RoleName(view.Role));
            }
            var sameTurn = lastView != null && lastView.GameId == view.GameId &&
                lastView.TurnId == view.TurnId;
            if (lastView == null || lastView.Phase != view.Phase || !sameTurn)
            {
                var phase = view.Phase == GamePhase.PreDay ? "Le village se réveille." :
                    view.Phase == GamePhase.VillageVote ? "Vote du village." :
                    view.Phase == GamePhase.CaptainElection ? "Élection du Capitaine." :
                    view.Phase == GamePhase.Wolves ? "Les Loups-Garous se réveillent." :
                    view.Phase == GamePhase.Dawn ? "L’aube se lève." :
                    view.Phase == GamePhase.Result ? "La partie est terminée." : null;
                if (phase != null) Add("phase:" + view.TurnId + ":" + (int)view.Phase,
                    phase, ChatChannel.None, UiStyle.Ivory);
            }
            if (lastView != null && lastView.GameId == view.GameId)
            {
                foreach (var seat in view.Seats.Where(s => !s.Alive))
                    if (lastView.Seats.Any(old => old.PlayerId == seat.PlayerId && old.Alive))
                        Add("death:" + seat.PlayerId, seat.Name + " est mort" +
                            (seat.RevealedRole.HasValue ? " · " + RoleName(seat.RevealedRole.Value) : "") + ".",
                            ChatChannel.None, HudVisual.Gold, seat.Name);
                if (view.CaptainId.HasValue && view.CaptainId != lastView.CaptainId)
                    Add("captain:" + view.TurnId + ":" + view.CaptainId,
                        Name(view, view.CaptainId.Value) + " est Capitaine.",
                        ChatChannel.None, HudVisual.Gold, Name(view, view.CaptainId.Value));
            }
            if (view.SeerLastResult != null &&
                (lastView?.SeerLastResult == null ||
                 lastView.SeerLastResult.NightNumber != view.SeerLastResult.NightNumber ||
                 lastView.SeerLastResult.TargetId != view.SeerLastResult.TargetId))
                Add("seer:" + view.SeerLastResult.NightNumber + ":" + view.SeerLastResult.TargetId,
                    "Vision : " + Name(view, view.SeerLastResult.TargetId) + " est " +
                    RoleName(view.SeerLastResult.Role) + ".", ChatChannel.None, HudVisual.Gold,
                    Name(view, view.SeerLastResult.TargetId), RoleName(view.SeerLastResult.Role));
            if (view.Witch?.CanAct == true && view.Witch.WolfVictimId.HasValue &&
                (lastView?.Witch?.WolfVictimId != view.Witch.WolfVictimId ||
                 lastView.Witch.NightNumber != view.Witch.NightNumber))
                Add("witch:" + view.Witch.NightNumber,
                    "Victime des loups : " + Name(view, view.Witch.WolfVictimId.Value) +
                    ". Potion de vie " + (view.Witch.LifeAvailable ? "disponible" : "épuisée") +
                    " · mort " + (view.Witch.DeathAvailable ? "disponible" : "épuisée") + ".",
                    ChatChannel.None, HudVisual.Gold, Name(view, view.Witch.WolfVictimId.Value));
            if (sameTurn && view.CanObserveVote && lastView.CanObserveVote)
            {
                foreach (var ballot in view.Ballots)
                {
                    if (lastBallots.TryGetValue(ballot.VoterId, out var old) && old == ballot.TargetId) continue;
                    Add("vote:" + view.TurnId + ":" + view.Revision + ":" + ballot.VoterId + ":" + ballot.TargetId,
                        Name(view, ballot.VoterId) + (lastBallots.ContainsKey(ballot.VoterId) ?
                            " a déplacé son vote vers " : " a voté pour ") +
                        Name(view, ballot.TargetId) + ".",
                        ChatChannel.None, HudVisual.Gold,
                        Name(view, ballot.VoterId), Name(view, ballot.TargetId));
                }
                foreach (var old in lastBallots)
                    if (!view.Ballots.Any(ballot => ballot.VoterId == old.Key))
                        Add("cancel:" + view.TurnId + ":" + old.Key + ":" + view.Revision,
                            Name(view, old.Key) + " a annulé son vote.",
                            ChatChannel.None, HudVisual.Gold, Name(view, old.Key));
            }
            lastBallots.Clear();
            if (view.CanObserveVote)
                foreach (var ballot in view.Ballots) lastBallots[ballot.VoterId] = ballot.TargetId;
            lastView = view;
            Restyle();
        }

        // Never pass raw player text through Unity rich text. Fullwidth angle brackets preserve
        // readability for a name if one reached this layer while preventing markup injection.
        static string SafeText(string value) => (value ?? "").Replace('<', '＜').Replace('>', '＞');

        static string FormatLine(Line line)
        {
            if (line.Accents == null || line.Accents.Length == 0) return SafeText(line.Text);
            var cursor = 0;
            var result = "";
            var tint = ColorUtility.ToHtmlStringRGB(line.Color);
            foreach (var accent in line.Accents)
            {
                if (string.IsNullOrEmpty(accent)) continue;
                var start = line.Text.IndexOf(accent, cursor, StringComparison.Ordinal);
                if (start < 0) continue;
                result += SafeText(line.Text.Substring(cursor, start - cursor));
                result += "<color=#" + tint + ">" + SafeText(accent) + "</color>";
                cursor = start + accent.Length;
            }
            return result + SafeText(line.Text.Substring(cursor));
        }

        void RefreshLines()
        {
            if (rows == null || session == null) return;
            var allowed = lines.Where(line => line.Channel == ChatChannel.None ||
                session.LocalChatPermissions.CanRead(line.Channel)).ToArray();
            historyOffset = Mathf.Clamp(historyOffset, 0, Mathf.Max(0, allowed.Length - 1));
            var visible = allowed.Take(allowed.Length - historyOffset).TakeLast(rows.Length).ToArray();
            var scale = preferences?.TextScale ?? 1f;
            var width = panel.sizeDelta.x;
            var y = 39 * scale + (string.IsNullOrEmpty(feedback.text) ? 0 : 26 * scale);
            var ceiling = Mathf.Min(245 * scale, 340);
            foreach (var row in rows) row.text = "";
            for (var i = visible.Length-1; i >= 0; i--)
            {
                var row = rows[i];
                row.text = FormatLine(visible[i]);
                row.color = HudVisual.Ivory;
                row.rectTransform.sizeDelta = new Vector2(width, 200 * scale);
                var height = Mathf.Max(21 * scale, row.preferredHeight + scale);
                if (y + height > ceiling && i != visible.Length - 1)
                { row.text = ""; continue; }
                Place(row.rectTransform, 0, y, width, height);
                y += height + 2 * scale;
            }
            panel.sizeDelta = new Vector2(width, y + 8 * scale);
            if (preferences?.HighContrast == true)
            {
                fadeSurface.sprite = null;
                fadeSurface.color = new Color(.025f, .02f, .018f, .96f);
            }
            else
            {
                fadeSurface.sprite = fadeSprite;
                fadeSurface.color = new Color(1, 1, 1, .88f);
            }
            entrySurface.raycastTarget = isEditing;
        }

        void Update()
        {
            if (canvasObject == null) return;
            var active = session?.LocalGameView != null && (menu == null || menu.ScreenName == "Vue");
            if (canvasObject.activeSelf != active)
            {
                if (!active) CloseInput();
                canvasObject.SetActive(active);
            }
            if (active && (Screen.width != lastWidth || Screen.height != lastHeight)) Restyle();
            if(input!=null && !isEditing)
            {
                input.interactable=false;
                if(input.isFocused)input.DeactivateInputField();
                if(EventSystem.current?.currentSelectedGameObject==input.gameObject)
                    EventSystem.current.SetSelectedGameObject(null);
            }
            if(feedbackUntil>0 && Time.unscaledTime>=feedbackUntil)
            { feedbackUntil=0;feedback.text="";RefreshLines(); }
            if(active && isEditing)
            {
                var movement=Mouse.current==null?0:Mouse.current.scroll.ReadValue().y;
                var keys=Keyboard.current;
                var delta=keys?.pageUpKey.wasPressedThisFrame==true?3:
                    keys?.pageDownKey.wasPressedThisFrame==true?-3:movement>0?1:movement<0?-1:0;
                if(delta!=0){historyOffset+=delta;RefreshLines();}
            }
        }

        void Unsubscribe()
        {
            if (session != null)
            {
                session.GameViewChanged -= OnView;
                session.ChatChanged -= OnChat;
                session.ChatAcknowledged -= OnAck;
            }
            if (preferences != null) preferences.Changed -= Restyle;
        }

        void OnDestroy() { CloseInput(); Unsubscribe(); }
    }
}
