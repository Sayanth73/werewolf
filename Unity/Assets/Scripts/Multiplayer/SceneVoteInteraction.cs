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
        Text reticle, detail;
        readonly Dictionary<Guid, Text> labels = new Dictionary<Guid, Text>();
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
        Func<double> clock = () => Time.realtimeSinceStartupAsDouble;

        public Guid? FocusedTargetId => focus;
        public bool HasPendingIntent => pendingCommand != Guid.Empty;
        public string Feedback => feedback;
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
        bool CanAct => SceneVotePhase(view) && view.CanVote && !view.IsAsleep &&
            menu != null && menu.SceneInputAllowed;
        bool CanShowCounts => SceneVotePhase(view) && view.CanObserveVote && !view.IsAsleep &&
            view.Phase != GamePhase.CaptainSuccession;

        void OnView(GameView next)
        {
            var contextChanged = view == null || next == null || next.GameId != view.GameId ||
                next.TurnId != view.TurnId || next.PermissionEpoch != view.PermissionEpoch;
            view = next;
            if (contextChanged || !SceneVotePhase(next) || !next.CanVote)
            { ClearIntent(); focus = null; keyboardFocus = false; feedback = ""; PurgeLabels(); }
            else if (HasPendingIntent && next.Revision > pendingRevision &&
                next.GameId == pendingGame && next.TurnId == pendingTurn &&
                next.PermissionEpoch == pendingEpoch && next.OwnVote == pendingChoice)
            { projected = true; TryFinishIntent(); }
            ApplyPermission();
            if (!CanShowCounts) PurgeLabels(); // Revoke before the night fade.
        }

        void OnResult(CommandResult result)
        {
            if (!HasPendingIntent || result == null || result.CommandId != pendingCommand) return;
            if (view == null || view.GameId != pendingGame || view.TurnId != pendingTurn ||
                view.PermissionEpoch != pendingEpoch) { ClearIntent(); return; }
            if (result.Status == GameCommandStatus.Rejected)
            { ClearIntent(); feedback = "Choix refusé"; feedbackUntil = clock() + 2; return; }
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
        void ApplyPermission()
        {
            seated?.SetSceneTargeting(SceneVotePhase(view) && view.CanVote &&
                view.EligibleTargets.Contains(view.SelfId));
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
            var now = clock();
            var cooled = now - lastAttempt > .2000001; // Avoid binary rounding accepting an exact 200 ms.
            lastAttempt = now; // Misses and pending attempts consume the same interval.
            if (!cooled || !CanAct || HasPendingIntent) return false;
            if (!keyboardFocus) focus = ResolveCenter();
            if (!focus.HasValue || !CurrentFocusAllowed(focus.Value)) return false;
            var chosen = focus.Value;
            var toggle = view.Phase != GamePhase.CaptainTieBreak &&
                view.Phase != GamePhase.CaptainSuccession;
            Guid? requested = toggle && view.OwnVote == chosen ? (Guid?)null : chosen;
            var before = view;
            pendingGame = before.GameId; pendingTurn = before.TurnId;
            pendingEpoch = before.PermissionEpoch; pendingRevision = before.Revision;
            pendingChoice = requested; pendingAt = now;
            feedback = requested.HasValue ? "Choix en cours d’envoi…" : "Annulation en cours d’envoi…";
            if (!session.TryVote(requested, out var id))
            { ClearIntent(); feedback = "Choix refusé"; feedbackUntil = now + 2; return false; }
            pendingCommand = id;
            // A local host can receive both callbacks before TryVote returns.
            if (session.LastGameResult?.CommandId == id) OnResult(session.LastGameResult);
            if (session.LocalGameView != null && session.LocalGameView.Revision > pendingRevision &&
                session.LocalGameView.OwnVote == requested)
            { projected = true; TryFinishIntent(); }
            return true;
        }

        bool EligibleVisible(Guid id)
        {
            if (view == null || !view.CanVote || !view.EligibleTargets.Contains(id)) return false;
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
            if (view == null || !view.CanVote || !view.EligibleTargets.Contains(id)) return false;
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
            if (view.EligibleTargets.Contains(view.SelfId) && seated != null && seated.Pitch > 60f)
                return view.SelfId;
            var camera = CameraForScene();
            if (camera == null) return null;
            var ray = new Ray(camera.transform.position, camera.transform.forward);
            var closest = 50f;
            Guid? resolved = null;
            foreach (var id in view.EligibleTargets)
            {
                if (id == view.SelfId || !view.VisiblePlayerIds.Contains(id)) continue;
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
            reticle = MakeText("Repère de vote", 22, new Vector2(54, 54));
            reticle.alignment = TextAnchor.MiddleCenter;
            reticle.rectTransform.anchorMin = reticle.rectTransform.anchorMax = new Vector2(.5f, .5f);
            reticle.text = "+";
            detail = MakeText("Cible et confirmation", 18, new Vector2(320, 78));
            detail.alignment = TextAnchor.MiddleCenter;
            detail.rectTransform.anchorMin = detail.rectTransform.anchorMax = new Vector2(.5f, .5f);
            detail.rectTransform.anchoredPosition = new Vector2(0, -84);
        }
        Text MakeText(string name, int size, Vector2 dimensions)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(canvas.transform, false);
            var rect = obj.GetComponent<RectTransform>(); rect.sizeDelta = dimensions;
            var label = obj.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size; label.raycastTarget = false;
            label.color = new Color(.96f, .91f, .77f, 1);
            var outline = obj.AddComponent<Outline>();
            outline.effectColor = new Color(.04f, .05f, .06f, .98f);
            outline.effectDistance = new Vector2(2, -2);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }
        void HideLabels()
        {
            foreach (var label in labels.Values) if (label != null) label.gameObject.SetActive(false);
            foreach (var line in connectors.Values) if (line != null) line.gameObject.SetActive(false);
            if (reticle != null) reticle.gameObject.SetActive(false);
            if (detail != null) detail.gameObject.SetActive(false);
        }
        void PurgeLabels()
        {
            HideLabels();
            foreach (var label in labels.Values) if (label != null) Destroy(label.gameObject);
            foreach (var line in connectors.Values) if (line != null) Destroy(line.gameObject);
            labels.Clear();
            connectors.Clear();
        }
        void LateUpdate()
        {
            if (canvas == null) return;
            var canAct = CanAct;
            var counts = CanShowCounts && menu != null && menu.ScreenName == "Vue";
            reticle.gameObject.SetActive(canAct);
            detail.gameObject.SetActive(canAct);
            var scale = preferences?.TextScale ?? 1f;
            reticle.fontSize = Mathf.RoundToInt(22 * scale);
            detail.fontSize = Mathf.RoundToInt(18 * scale);
            var color = preferences?.HighContrast == true ? Color.white :
                new Color(.96f, .91f, .77f, 1);
            reticle.color = detail.color = color;
            if (canAct)
            {
                var target = focus.HasValue ? view.Seats.FirstOrDefault(s => s.PlayerId == focus.Value) : null;
                detail.text = !string.IsNullOrEmpty(feedback) ? feedback : target == null ?
                    "Visez un personnage · clic pour voter" :
                    (focus == view.SelfId ? "Vous" : target.Name + " · place " + (target.SeatIndex + 1)) +
                    (view.OwnVote == focus ? "\n✓ Votre choix confirmé" : "\nClic pour choisir");
            }
            if (!counts) { HideCountLabels(); return; }
            var participants = view.Phase == GamePhase.Wolves ?
                view.WolfPartners.Count(p => p.Alive && p.Connected) + 1 :
                view.Seats.Count(s => s.Alive && s.Connected);
            var needed = new HashSet<Guid>(view.Ballots.Select(b => b.TargetId));
            if (focus.HasValue) needed.Add(focus.Value);
            if (view.OwnVote.HasValue) needed.Add(view.OwnVote.Value);
            foreach (var pair in labels) pair.Value.gameObject.SetActive(false);
            foreach (var pair in connectors) pair.Value.gameObject.SetActive(false);
            var occupied = new List<Rect>();
            foreach (var id in needed.OrderBy(id => view.Seats.First(s => s.PlayerId == id).SeatIndex).Take(12))
            {
                var seat = view.Seats.FirstOrDefault(s => s.PlayerId == id);
                if (seat == null || !seat.Alive || !seat.Connected) continue;
                if (id != view.SelfId && !view.VisiblePlayerIds.Contains(id)) continue;
                if (!labels.TryGetValue(id, out var label))
                { label = MakeText("Voix place " + (seat.SeatIndex + 1), 14, new Vector2(160, 48));
                  label.gameObject.SetActive(false); labels.Add(id, label); }
                var votes = view.Ballots.Count(b => b.TargetId == id);
                var percent = participants > 0 ? Mathf.FloorToInt(100f * votes / participants + .5f) : 0;
                label.text = (id == view.SelfId ? "Vous · " : "") + votes + "/" + participants + " · " + percent + "%" +
                    (view.OwnVote == id ? " ✓" : "");
                label.fontSize = Mathf.RoundToInt(14 * scale);
                label.color = color;
                if (id == view.SelfId)
                { label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 0);
                  label.rectTransform.anchoredPosition = new Vector2(0, 74); label.gameObject.SetActive(true); continue; }
                var instance = Instance(id);
                if (instance?.Avatar == null || !instance.Avatar.activeInHierarchy ||
                    !TryBounds(instance, out var bounds)) continue;
                var head = instance.Avatar.GetComponentsInChildren<Transform>()
                    .FirstOrDefault(t => t.name == "Head");
                var anchor = head != null ? head.position + Vector3.up * .28f :
                    new Vector3(bounds.center.x, bounds.max.y + .18f, bounds.center.z);
                if (Occluded(anchor, instance)) continue;
                var camera = CameraForScene();
                if (camera == null) continue;
                var viewport = camera.WorldToViewportPoint(anchor);
                if (viewport.z <= 0 || viewport.x < .03f || viewport.x > .97f ||
                    viewport.y < .03f || viewport.y > .97f) continue;
                var canvasRect = canvas.GetComponent<RectTransform>();
                var screenPoint = RectTransformUtility.WorldToScreenPoint(camera, anchor);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint,
                    null, out var point)) continue;
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
                var labelSize = new Vector2(160 * scale, 48 * scale);
                var offsets = new[] { new Vector2(0, 16), new Vector2(0, 40),
                    new Vector2(0, -16), new Vector2(0, -40), new Vector2(-48, 16),
                    new Vector2(48, 16), new Vector2(-48, -16), new Vector2(48, -16) };
                bool TryPosition(Vector2 size, out Vector2 placed, out Rect box)
                {
                    foreach (var offset in offsets)
                    {
                        var candidate = point + offset;
                        var rect = new Rect(candidate - size / 2, size);
                        if (rect.xMin < canvasRect.rect.xMin + 8 || rect.xMax > canvasRect.rect.xMax - 8 ||
                            rect.yMin < canvasRect.rect.yMin + 8 || rect.yMax > canvasRect.rect.yMax - 8)
                            continue;
                        if (occupied.Any(other => rect.Overlaps(other))) continue;
                        placed = candidate; box = rect; return true;
                    }
                    placed = default; box = default; return false;
                }
                if (!TryPosition(labelSize, out var position, out var chosenBox))
                {
                    // At dense angles preserve the vote number in a smaller anchored badge.
                    label.text = votes.ToString() + (view.OwnVote == id ? " ✓" : "");
                    labelSize = new Vector2(64 * scale, 30 * scale);
                    if (!TryPosition(labelSize, out position, out chosenBox))
                    {
                        // Search the rest of the safe canvas before dropping a vote count.
                        // Extreme crowding may detach a compact number from its head,
                        // but it remains visible and never covers another vote.
                        var found = false;
                        for (var radius = 72f; radius < Mathf.Max(canvasRect.rect.width,
                            canvasRect.rect.height) && !found; radius += 32f)
                        for (var angle = 0; angle < 360 && !found; angle += 15)
                        {
                            var radians = angle * Mathf.Deg2Rad;
                            var candidate = point + new Vector2(Mathf.Cos(radians),
                                Mathf.Sin(radians)) * radius;
                            var rect = new Rect(candidate - labelSize / 2, labelSize);
                            if (rect.xMin < canvasRect.rect.xMin + 8 ||
                                rect.xMax > canvasRect.rect.xMax - 8 ||
                                rect.yMin < canvasRect.rect.yMin + 8 ||
                                rect.yMax > canvasRect.rect.yMax - 8 ||
                                occupied.Any(other => rect.Overlaps(other))) continue;
                            position = candidate; chosenBox = rect; found = true;
                        }
                        if (!found)
                        {
                            // A small display can saturate; retain the number in a fixed
                            // two-row rail as a final, explicit fallback.
                            var columns = 6;
                            var cell = Mathf.Max(labelSize.x, (canvasRect.rect.width - 16) / columns);
                            position = new Vector2(canvasRect.rect.xMin + 8 +
                                cell * (seat.SeatIndex % columns + .5f),
                                canvasRect.rect.yMax - 24 - labelSize.y * (seat.SeatIndex / columns));
                            chosenBox = new Rect(position - labelSize / 2, labelSize);
                        }
                    }
                }
                label.rectTransform.sizeDelta = labelSize;
                label.rectTransform.anchoredPosition = position;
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
                label.gameObject.SetActive(true);
            }
            foreach (var stale in labels.Keys.Where(id => !view.Seats.Any(s => s.PlayerId == id)).ToArray())
            { Destroy(labels[stale].gameObject); labels.Remove(stale); }
            foreach (var stale in connectors.Keys.Where(id => !view.Seats.Any(s => s.PlayerId == id)).ToArray())
            { Destroy(connectors[stale].gameObject); connectors.Remove(stale); }
        }
        void HideCountLabels()
        {
            foreach (var label in labels.Values) if (label != null) label.gameObject.SetActive(false);
            foreach (var line in connectors.Values) if (line != null) line.gameObject.SetActive(false);
        }
    }
}
