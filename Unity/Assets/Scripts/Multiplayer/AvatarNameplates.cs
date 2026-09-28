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
        }

        void LateUpdate()
        {
            if (canvas == null) return;
            foreach (var name in names.Values) if (name != null) name.gameObject.SetActive(false);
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
                    UiStyle.Text(label, 17, true, TextAnchor.MiddleCenter, UiStyle.Ivory,
                        UiTextRole.Section);
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    var shadow = obj.AddComponent<Shadow>();
                    shadow.effectColor = new Color(0, 0, 0, .9f);
                    shadow.effectDistance = new Vector2(1, -2);
                    names.Add(id, label);
                }
                var fullName = menu.EvidenceRedacted ? "[nom masqué]" :
                    (view.CaptainId == id ? "Capitaine · " : "") + seat.Name;
                // WolfPartners is empty for every other role; never infer roles from the public seats.
                label.color = !menu.EvidenceRedacted && wolfIds.Contains(id) ? UiStyle.Error :
                    preferences?.HighContrast == true ? Color.white : UiStyle.Ivory;
                label.fontSize = Mathf.RoundToInt(17 * scale);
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
                    Mathf.Max(150 * scale, label.preferredWidth + 12 * scale)), 27 * scale);
                var halfWidth = label.rectTransform.sizeDelta.x / 2;
                var halfHeight = label.rectTransform.sizeDelta.y / 2;
                label.rectTransform.anchoredPosition = new Vector2(
                    Mathf.Clamp(position.x, root.rect.xMin + halfWidth + 8,
                        root.rect.xMax - halfWidth - 8),
                    Mathf.Clamp(position.y, root.rect.yMin + halfHeight + 8,
                        root.rect.yMax - halfHeight - 8));
                label.gameObject.SetActive(true);
            }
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
