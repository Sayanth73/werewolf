using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Werewolf.Game;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer
{
    public sealed partial class GameEvidence
    {
        // QA of the recipient's actual projection. Reference:
        // docs/reference-plugin/01-cycle-votes-et-victoire.md §4 and
        // 04-visibilite-chats-et-interactions.md §§1–2,4–5,8. Appearance never
        // grants visibility, a vote, a role identity, or a voice permission.
        async Task AuditAlma(MultiplayerBootstrap bootstrap, bool night)
        {
            var session = bootstrap?.Session;
            var menu = bootstrap?.Menu;
            var ring = FindFirstObjectByType<SeatRing>();
            var seated = FindFirstObjectByType<SeatedView>();
            var camera = Camera.main;
            if (session?.LocalGameView == null || menu == null || ring == null ||
                ring.LocalSeat == null || seated == null || camera == null ||
                seated.SeatAnchor != ring.LocalSeat.transform)
                throw new InvalidOperationException("Alma QA scene projection unavailable");
            // Callers have just closed Carte/Partie; permit the menu transition
            // without opening any UI or changing a game command here.
            for (var attempt = 0; attempt < 10 && menu.ScreenName != "Vue"; attempt++)
                await Task.Delay(40);
            if (menu.ScreenName != "Vue")
                throw new InvalidOperationException("Alma QA requires the normal scene view");

            var savedYaw = seated.Yaw;
            var savedPitch = seated.Pitch;
            try
            {
                // Let LobbyScenePresenter and RoleAppearance consume the same
                // projected game view before inspecting the rendered result.
                await Task.Delay(100);
                var view = session.LocalGameView;
                if (view == null || view.ScenePeriod != (night ? ScenePeriod.Night : ScenePeriod.Day))
                    throw new InvalidOperationException("Alma QA phase changed");
                var seat = ring.Seats.FirstOrDefault(s => s.Id == 0);
                var participant = seat == null ? null : view.Seats.FirstOrDefault(p =>
                    p.PlayerId.ToString("N") == seat.PlayerId && p.SeatIndex == 0);
                if (seat?.Avatar == null || participant == null)
                    throw new InvalidOperationException("First network seat missing");
                var appearance = seat.Avatar.GetComponentInChildren<AlmaAppearance>(true);
                if (appearance == null || !appearance.IsReady ||
                    seat.Avatar.GetComponent<StandingMotion>() == null ||
                    seat.Avatar.GetComponent<AvatarExpression>() == null)
                    throw new InvalidOperationException("First seat Alma driver missing");
                var surfaces = appearance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (surfaces.Length != 53 || !surfaces.Any(r => r.name == "Lucioles") ||
                    !surfaces.Any(r => r.name == "Lucioles.001") ||
                    surfaces.Any(r => r.sharedMaterial == null || r.sharedMaterial.shader == null ||
                        r.sharedMaterial.shader.name != "Werewolf/AlmaLit" ||
                        !r.sharedMaterial.shader.isSupported))
                    throw new InvalidOperationException("Alma surfaces or shader unavailable");

                var local = seat == ring.LocalSeat;
                if (surfaces.Any(r => r.gameObject.layer != (local ? 8 : 0)))
                    throw new InvalidOperationException("Alma public layer incorrect");
                var body = ring.LocalSeat.transform.Find("LocalBody");
                if (body == null) throw new InvalidOperationException("Local body missing");
                var bodyAlma = body.GetComponentInChildren<AlmaAppearance>(true);
                if (local)
                {
                    if (bodyAlma == null || !bodyAlma.IsReady) throw new InvalidOperationException("Alma local body missing");
                    var bodySurfaces = bodyAlma.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    if (bodySurfaces.Length != 53 || bodySurfaces.Count(r => Effective(r)) != 22 ||
                        bodySurfaces.Any(r => r.gameObject.layer != 9) ||
                        bodySurfaces.Any(r => r.enabled && (r.name == "Cou et clavicules" || r.name == "Masque")))
                        throw new InvalidOperationException("Alma local body visibility incorrect");
                }
                else if (bodyAlma != null)
                    throw new InvalidOperationException("Alma local body attached to another seat");

                // The visible and wolf sets are those of this client only. A
                // sleeping client must never uncover seat zero for a QA image.
                var visibleRemote = !local && participant.Alive && participant.Connected &&
                    view.VisiblePlayerIds.Contains(participant.PlayerId);
                var allowedWolf = !local && RoleAppearance.ShouldShowWolf(view, participant.PlayerId, visibleRemote);
                // Enforce the intended coverage independently of the renderers.
                // A test that never reached the partner view must not pass.
                bool twelve = view.Seats.Count == 12;
                bool awake = view.Role == GameRole.Wolf;
                if ((!twelve && view.Seats.Count != 6) ||
                    local != (!twelve && !awake) ||
                    visibleRemote != (!local && (!night || awake)) ||
                    allowedWolf != (twelve && night && awake))
                    throw new InvalidOperationException("Alma QA did not reach the required projection");
                var actualAlma = surfaces.Count(Effective);
                var wolf = seat.transform.Find("Wolf_0");
                var actualWolf = wolf != null && wolf.gameObject.activeInHierarchy;
                if (actualWolf && !wolf.GetComponentsInChildren<Renderer>().Any(r =>
                    Effective(r) && (camera.cullingMask & (1 << r.gameObject.layer)) != 0))
                    throw new InvalidOperationException("Alma QA wolf has no visible surface");
                if (local)
                {
                    if ((camera.cullingMask & (1 << 8)) != 0 ||
                        (camera.cullingMask & (1 << 9)) == 0)
                        throw new InvalidOperationException("Local camera layer mask incorrect");
                    if (!seat.Avatar.activeInHierarchy || actualAlma != 53 || actualWolf)
                        throw new InvalidOperationException("Local Alma presentation incorrect");
                }
                else if (allowedWolf)
                {
                    if (!seat.Avatar.activeInHierarchy || actualAlma != 0 || !actualWolf)
                        throw new InvalidOperationException("Wolf appearance leaked or missing");
                }
                else if (visibleRemote)
                {
                    if ((camera.cullingMask & 1) == 0)
                        throw new InvalidOperationException("Remote camera layer mask incorrect");
                    if (!seat.Avatar.activeInHierarchy || actualAlma != 53 || actualWolf)
                        throw new InvalidOperationException("Visible human Alma missing or wolf leaked");
                }
                else if (seat.Avatar.activeInHierarchy || actualAlma != 0 || actualWolf)
                    throw new InvalidOperationException("Hidden avatar leaked");

                if (local && !night) seated.SetOrientation(savedYaw, 58f);
                if (visibleRemote)
                {
                    Vector3 focus;
                    if (allowedWolf)
                        focus = seat.transform.position + Vector3.up * 1.25f;
                    else
                    {
                        var chest = appearance.GetComponentsInChildren<Transform>(true)
                            .FirstOrDefault(t => t.name == "Alma:Chest");
                        if (chest == null) throw new InvalidOperationException("Alma torso missing");
                        focus = chest.position;
                    }
                    var direction = focus - camera.transform.position;
                    var horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
                    if (horizontal.sqrMagnitude < .0001f)
                        throw new InvalidOperationException("Alma torso aim unavailable");
                    seated.SetOrientation(Vector3.SignedAngle(seated.SeatAnchor.forward, horizontal, Vector3.up),
                        -Mathf.Atan2(direction.y, horizontal.magnitude) * Mathf.Rad2Deg);
                }
                await Task.Delay(100);
                await MeasureAlmaFrames(night);
                if (menu.ScreenName != "Vue" || session.LocalGameView?.ScenePeriod != view.ScenePeriod)
                    throw new InvalidOperationException("Alma QA view changed before capture");
                await CaptureFrame(menu, night ? "alma-night.png" : "alma-day.png");
            }
            finally { seated.SetOrientation(savedYaw, savedPitch); }
        }

        static bool Effective(Renderer renderer) => renderer != null && renderer.enabled &&
            renderer.gameObject.activeInHierarchy && !renderer.forceRenderingOff;
    }
}
