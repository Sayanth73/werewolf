using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Werewolf.Game;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer
{
    // Presentation only: every private mark comes from the recipient's GameView.
    public sealed class AvatarNameplates : MonoBehaviour
    {
        LobbySession session;
        SeatRing ring;
        LobbyMenu menu;
        LobbyUiPreferences preferences;
        GameView view;
        Canvas canvas;
        Camera sceneCamera;
        readonly Dictionary<Guid, Text> names = new Dictionary<Guid, Text>();
        readonly Dictionary<Guid, Text> markers = new Dictionary<Guid, Text>();
        readonly Dictionary<Guid, RectTransform> chevrons = new Dictionary<Guid, RectTransform>();
        readonly Dictionary<Guid, Text> privateNotes = new Dictionary<Guid, Text>();

        public IReadOnlyDictionary<Guid, Text> Names => names;

        public void Initialize(LobbySession source, SeatRing seatRing, LobbyMenu owner,
            LobbyUiPreferences localPreferences)
        {
            session = source; ring = seatRing; menu = owner; preferences = localPreferences;
            view = session?.LocalGameView;
            if (session != null) session.GameViewChanged += OnView;
            var root = new GameObject("AvatarNameplatesCanvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 119;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
        }

        void OnDestroy()
        {
            if (session != null) session.GameViewChanged -= OnView;
        }

        void OnView(GameView next)
        {
            view = next;
            // Permission changes revoke rendered information in the same event pump.
            foreach (var pair in names)
                if (pair.Value != null && (next == null || next.IsAsleep ||
                    !next.VisiblePlayerIds.Contains(pair.Key)))
                    pair.Value.gameObject.SetActive(false);
            foreach (var pair in markers)
                if (pair.Value != null && (next == null || next.IsAsleep ||
                    !next.VisiblePlayerIds.Contains(pair.Key) ||
                    next.Witch?.CanAct != true || next.Witch.WolfVictimId != pair.Key))
                    pair.Value.gameObject.SetActive(false);
            foreach (var pair in chevrons)
                if (pair.Value != null && (next == null || next.IsAsleep ||
                    !next.VisiblePlayerIds.Contains(pair.Key) || !next.CanObserveVote ||
                    next.OwnVote != pair.Key))
                    pair.Value.gameObject.SetActive(false);
            foreach (var pair in privateNotes)
                if (pair.Value != null && (next == null || next.IsAsleep ||
                    !next.VisiblePlayerIds.Contains(pair.Key) || next.Witch?.CanAct != true ||
                    next.Witch.WolfVictimId != pair.Key))
                    pair.Value.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (canvas == null) return;
            foreach (var name in names.Values) if (name != null) name.gameObject.SetActive(false);
            foreach (var marker in markers.Values) if (marker != null) marker.gameObject.SetActive(false);
            foreach (var chevron in chevrons.Values) if (chevron != null) chevron.gameObject.SetActive(false);
            foreach (var note in privateNotes.Values) if (note != null) note.gameObject.SetActive(false);
            if (view == null || view.IsAsleep || menu == null || menu.ScreenName != "Vue" || ring == null)
                return;
            if (sceneCamera == null) sceneCamera = Camera.main;
            if (sceneCamera == null) return;
            var root = canvas.GetComponent<RectTransform>();
            var scale = preferences?.TextScale ?? 1f;
            var wolfIds = new HashSet<Guid>(view.WolfPartners.Select(p => p.PlayerId));
            foreach (var id in view.VisiblePlayerIds)
            {
                var seat = view.Seats.FirstOrDefault(s => s.PlayerId == id);
                if (seat == null || !seat.Alive || !seat.Connected) continue;
                var instance = ring.Seats.FirstOrDefault(s => s != null && s.PlayerId == id.ToString("N"));
                if (instance?.Avatar == null || !instance.Avatar.activeInHierarchy) continue;
                var head = instance.Avatar.GetComponentsInChildren<Transform>()
                    .FirstOrDefault(t => t.name == "Head");
                var renderers = instance.Avatar.GetComponentsInChildren<Renderer>()
                    .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
                if (renderers.Length == 0) continue;
                var top = renderers.Max(r => r.bounds.max.y);
                // Head transforms sit near the neck in the current character rig.
                // Use the visible mesh top for vertical placement at both text scales.
                var anchor = head != null ? new Vector3(head.position.x, top + .18f,
                    head.position.z) : new Vector3(instance.Avatar.transform.position.x,
                        top + .18f, instance.Avatar.transform.position.z);
                var viewport = sceneCamera.WorldToViewportPoint(anchor);
                if (viewport.z <= 0 || viewport.x < .03f || viewport.x > .97f ||
                    viewport.y < .03f || viewport.y > .97f || Occluded(anchor, instance)) continue;
                var screen = RectTransformUtility.WorldToScreenPoint(sceneCamera, anchor);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null,
                    out var position)) continue;
                if (!names.TryGetValue(id, out var label))
                {
                    var obj = new GameObject("Nom place " + (seat.SeatIndex + 1),
                        typeof(RectTransform), typeof(Text));
                    obj.transform.SetParent(canvas.transform, false);
                    label = obj.GetComponent<Text>();
                    HudVisual.Text(label, 18, false, TextAnchor.MiddleCenter, UiStyle.Ivory);
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    names.Add(id, label);
                }
                var fullName = menu.EvidenceRedacted ? "[nom masqué]" : seat.Name;
                // WolfPartners is empty for every other role; never infer roles from the public seats.
                label.color = !menu.EvidenceRedacted && wolfIds.Contains(id) ? UiStyle.Error :
                    preferences?.HighContrast == true ? Color.white : UiStyle.Ivory;
                label.fontSize = Mathf.RoundToInt(18 * scale);
                label.text = fullName;
                var limit = Mathf.Min(260 * scale, root.rect.width - 24);
                if (label.preferredWidth > limit)
                {
                    var prefix = fullName;
                    do { prefix = prefix.Substring(0, prefix.Length - 1); label.text = prefix + "…"; }
                    while (prefix.Length > 1 && label.preferredWidth > limit);
                }
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
                label.rectTransform.sizeDelta = new Vector2(Mathf.Min(limit,
                    Mathf.Max(150 * scale, label.preferredWidth + 12 * scale)), 26 * scale);
                var halfWidth = label.rectTransform.sizeDelta.x / 2;
                var halfHeight = label.rectTransform.sizeDelta.y / 2;
                label.rectTransform.anchoredPosition = new Vector2(
                    Mathf.Clamp(position.x, root.rect.xMin + halfWidth + 8,
                        root.rect.xMax - halfWidth - 8),
                    Mathf.Clamp(position.y, root.rect.yMin + halfHeight + 8,
                        root.rect.yMax - halfHeight - 8));
                label.gameObject.SetActive(true);

                var witchVictim = !menu.EvidenceRedacted && view.Witch?.CanAct == true &&
                    view.Witch.WolfVictimId == id;
                var ownVote = !menu.EvidenceRedacted && view.CanObserveVote &&
                    view.OwnVote == id;
                if (witchVictim)
                {
                    if (!markers.TryGetValue(id, out var marker))
                    {
                        marker = MakeCaption("Marque privée place " + (seat.SeatIndex + 1), 23);
                        markers.Add(id, marker);
                    }
                    marker.text = "♡";
                    marker.fontSize = Mathf.RoundToInt(23 * scale);
                    marker.color = new Color(1f, .34f, .32f);
                    marker.rectTransform.sizeDelta = new Vector2(50 * scale, 32 * scale);
                    marker.rectTransform.anchoredPosition = label.rectTransform.anchoredPosition +
                        new Vector2(0, -16 * scale);
                    marker.gameObject.SetActive(true);
                }
                if (ownVote)
                {
                    if (!chevrons.TryGetValue(id, out var chevron))
                    {
                        chevron = MakeChevron("Votre vote place " + (seat.SeatIndex + 1));
                        chevrons.Add(id, chevron);
                    }
                    chevron.anchoredPosition = label.rectTransform.anchoredPosition +
                        new Vector2(0, -16 * scale);
                    chevron.localScale = Vector3.one * scale;
                    chevron.gameObject.SetActive(true);
                }
                if (witchVictim)
                {
                    if (!privateNotes.TryGetValue(id, out var note))
                    {
                        note = MakeCaption("Victime privée place " + (seat.SeatIndex + 1), 14);
                        privateNotes.Add(id, note);
                    }
                    note.text = "Victime des loups";
                    note.fontSize = Mathf.RoundToInt(14 * scale);
                    note.color = new Color(1f, .34f, .32f);
                    note.rectTransform.sizeDelta = new Vector2(180 * scale, 24 * scale);
                    note.rectTransform.anchoredPosition = label.rectTransform.anchoredPosition +
                        new Vector2(0, 27 * scale);
                    note.gameObject.SetActive(true);
                }
            }
        }

        Text MakeCaption(string title, int size)
        {
            var obj = new GameObject(title, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(canvas.transform, false);
            var label = obj.GetComponent<Text>();
            HudVisual.Text(label, size, false, TextAnchor.MiddleCenter, UiStyle.Ivory);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
            label.rectTransform.sizeDelta = new Vector2(180, 30);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.gameObject.SetActive(false);
            return label;
        }

        RectTransform MakeChevron(string title)
        {
            var root = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas.transform, false);
            root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
            root.sizeDelta = new Vector2(24, 20);
            for (var i = 0; i < 2; i++)
            {
                var arm = new GameObject(i == 0 ? "Branche gauche" : "Branche droite",
                    typeof(RectTransform), typeof(Image));
                arm.transform.SetParent(root, false);
                var rect = arm.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.sizeDelta = new Vector2(16, 5);
                rect.anchoredPosition = new Vector2(i == 0 ? -5 : 5, 0);
                rect.localRotation = Quaternion.Euler(0, 0, i == 0 ? -42 : 42);
                var image = arm.GetComponent<Image>();
                image.color = UiStyle.Amber;
                image.raycastTarget = false;
            }
            root.gameObject.SetActive(false);
            return root;
        }

        bool Occluded(Vector3 point, SeatInstance target)
        {
            var delta = point - sceneCamera.transform.position;
            foreach (var hit in Physics.RaycastAll(sceneCamera.transform.position,
                delta.normalized, delta.magnitude))
            {
                if (hit.collider.isTrigger || hit.collider.gameObject.layer == 2 ||
                    hit.collider.transform.IsChildOf(target.transform) ||
                    ring.LocalSeat != null && hit.collider.transform.IsChildOf(ring.LocalSeat.transform))
                    continue;
                return true;
            }
            return false;
        }
    }
}
