using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer.Tests
{
    // Reference: docs/reference-plugin/01-cycle-votes-et-victoire.md §4 and
    // 04-visibilite-chats-et-interactions.md §§1–2,4,5,8. Alma changes the
    // public body only; seat selection, role knowledge and visibility stay external.
    public class AlmaInGameTests
    {
        static readonly string[] MeshNames = {
            "Alma · Fer", "Alma · Ombre", "Alma · Nuit", "Alma · Indigo", "Alma · Cuir",
            "Alma · Cognac", "Alma · Lacet", "Alma · Talon", "Alma · Or", "Alma · Bleuet",
            "Alma · Lin", "Alma · Creme", "Cou et clavicules", "Alma · Liseron", "Jupon",
            "Alma · Bronze", "Lucioles", "Lucioles.001", "Main et avant-bras",
            "Main et avant-bras.001", "Alma · Ongle", "Phalène.001", "Torchon.001",
            "Masque", "Portrait · Porcelaine", "Portrait · Sépia", "Sourcil droit",
            "Sourcil gauche", "Conjonctive", "Regard · Cercle", "Regard · Iris",
            "Regard · Pupille", "Regard · Éclat", "Paupière", "Liseré inférieur",
            "Ligne des cils", "Pli de paupière", "Lèvre haute", "Muqueuse",
            "Liseré de bouche", "Lèvre basse", "Palais", "Portrait · Dents",
            "Dents basses", "Langue", "Portrait · Charbon", "Portrait · Brun",
            "Portrait · Safran", "Portrait · SafranOmbre", "Portrait · SafranClair",
            "Portrait · Reflet", "Portrait · Acajou", "Portrait · Encre"
        };

        [Test]
        public void ImportedDeboutKeepsMeshesLinearColorsAndShaderParameters()
        {
            var prefab = Resources.Load<GameObject>("AlmaDebout");
            Assert.IsNotNull(prefab, "ScriptedImporter must expose the real Debout.glb in Resources");
            var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.AreEqual(53, renderers.Length);
            CollectionAssert.AreEquivalent(MeshNames, renderers.Select(r => r.name).ToArray());
            var textiles = new[] { "Alma · Nuit", "Alma · Indigo", "Jupon", "Alma · Lin",
                "Alma · Creme", "Alma · Bleuet", "Torchon.001", "Alma · Liseron" };
            var colored = 0;
            var plain = 0;
            foreach (var renderer in renderers)
            {
                Assert.IsNotNull(renderer.sharedMesh, renderer.name);
                Assert.IsNotNull(renderer.sharedMaterial, renderer.name);
                var material = renderer.sharedMaterial;
                Assert.AreEqual("Werewolf/AlmaLit", material.shader.name, renderer.name);
                foreach (var property in new[] { "_UseVertexColor", "_BaseColor", "_Smoothness",
                    "_Metallic", "_EmissionColor" })
                    Assert.IsTrue(material.HasProperty(property), renderer.name + ": " + property);
                Assert.IsTrue(material.shader.isSupported, renderer.name);
                bool cloth = textiles.Contains(renderer.name);
                Assert.AreEqual(cloth, material.GetFloat("_WeaveStrength") > 0f, renderer.name);
                Assert.AreEqual(cloth, renderer.sharedMesh.HasVertexAttribute(
                    UnityEngine.Rendering.VertexAttribute.TexCoord3), renderer.name);
                var colors = renderer.sharedMesh.colors32;
                if (material.GetFloat("_UseVertexColor") > .5f)
                {
                    colored++;
                    Assert.AreEqual(renderer.sharedMesh.vertexCount, colors.Length, renderer.name);
                }
                else
                {
                    plain++;
                    Assert.AreEqual(renderer.sharedMesh.vertexCount, colors.Length, renderer.name);
                    Assert.IsTrue(colors.All(c => c.Equals(new Color32(255, 255, 255, 255))),
                        renderer.name + " must use explicit white for absent COLOR_0");
                }
            }
            Assert.AreEqual(607, renderers.Sum(r => r.sharedMesh.blendShapeCount));
            Assert.AreEqual(8, renderers.Count(r => r.sharedMesh.GetBlendShapeIndex("MouthOpen") >= 0));
            Assert.That(AlmaBone(prefab, "Alma:Head").localPosition.y,
                Is.EqualTo(.09287061f).Within(.00001f), "Keep the shortened neck");
            Assert.AreEqual(33, colored, "COLOR_0 primitives in Debout.glb");
            Assert.AreEqual(20, plain, "Primitives without COLOR_0");
            var mask = renderers.Single(r => r.name == "Masque").sharedMesh;
            Assert.AreEqual(new Color32(145, 114, 99, 255), mask.colors32[0],
                "glTF COLOR_0 is linear data and must not be gamma converted");
            AssertVector(renderers.Single(r => r.name == "Alma · Indigo").sharedMaterial,
                "_BaseColor", new Vector4(.099f, .078f, .191f, 1f));
            AssertVector(renderers.Single(r => r.name == "Cou et clavicules").sharedMaterial,
                "_BaseColor", new Vector4(.558f, .451f, .387f, 1f));
            AssertVector(renderers.Single(r => r.name == "Lucioles").sharedMaterial,
                "_EmissionColor", new Vector4(6f, 2.94f, .69f, 1f));
            Assert.IsTrue(prefab.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Alma:Head"));
            Assert.IsTrue(prefab.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Alma:Expression"));
        }

        [UnityTest]
        public IEnumerator MayorMantleUsesAlmaHeadOnlyForReadyHumanShape()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
            Assert.IsNotNull(ring);
            var remote = Guid.NewGuid().ToString("N");
            var local = Guid.NewGuid().ToString("N");
            Assert.IsTrue(ring.ConfigureParticipants(new[] { remote, local }, local));
            yield return null;
            var almaAvatar = ring.Seats[0].Avatar;
            var otherAvatar = ring.Seats[1].Avatar;
            var appearance = almaAvatar.GetComponentInChildren<AlmaAppearance>(true);
            Assert.IsTrue(appearance.IsReady);
            var almaHead = AlmaBone(almaAvatar, "Alma:Head");
            var pilotHead = almaAvatar.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Head");
            Assert.AreSame(almaHead, RoleAppearance.MayorHead(pilotHead, almaHead, appearance.IsReady, false),
                "Human mantle follows Alma after its LateUpdate");
            Assert.AreSame(pilotHead, RoleAppearance.MayorHead(pilotHead, almaHead, false, false),
                "Partially imported Alma must not displace the mantle");
            Assert.AreSame(pilotHead, RoleAppearance.MayorHead(pilotHead, almaHead, appearance.IsReady, true),
                "Visible wolf form keeps the pilot anchor");
            var otherHead = otherAvatar.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Head");
            Assert.AreSame(otherHead, RoleAppearance.MayorHead(otherHead, null, false, false),
                "Missing Alma keeps the original anchor");
        }

        [UnityTest]
        public IEnumerator SeatZeroUsesAlmaWhileLegacyControllersAndSeatPermissionsRemain()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
            Assert.IsNotNull(ring);
            var a = Guid.NewGuid().ToString("N");
            var b = Guid.NewGuid().ToString("N");
            Assert.IsTrue(ring.ConfigureParticipants(new[] { a, b }, b));
            yield return null;
            Assert.AreEqual(1, ring.LocalSeat.Id);
            AssertAlmaSeat(ring.Seats[0].Avatar, 0);
            Assert.AreEqual(0, AlmaRenderers(ring.Seats[1].Avatar).Length,
                "The first-seat model must not override another player's appearance");
            Assert.IsFalse(ring.Seats[0].Avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Any(r => r.enabled && !IsAlma(r)), "The legacy pilot remains a controller, not a second visible skin");

            Assert.IsTrue(ring.ConfigureParticipants(new[] { b, a }, b));
            yield return null;
            Assert.AreEqual(0, ring.LocalSeat.Id);
            AssertAlmaSeat(ring.Seats[0].Avatar, 8);
            var body = ring.LocalSeat.transform.Find("LocalBody");
            Assert.IsNotNull(body);
            Assert.IsNotNull(body.GetComponent<StandingMotion>());
            Assert.IsNotNull(body.GetComponent<AvatarExpression>());
            var bodyRenderers = AlmaRenderers(body.gameObject).Where(r => r.enabled).ToArray();
            Assert.AreEqual(22, bodyRenderers.Length, "First-person body excludes head and neck");
            Assert.IsTrue(bodyRenderers.All(r => r.gameObject.layer == 9));
            Assert.IsFalse(body.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Any(r => r.enabled && !IsAlma(r)));

            Assert.IsTrue(ring.ConfigureParticipants(new[] { a, b }, b));
            yield return null;
            Assert.AreEqual(1, ring.LocalSeat.Id);
            AssertAlmaSeat(ring.Seats[0].Avatar, 0);
            Assert.AreEqual(0, AlmaRenderers(ring.LocalSeat.transform.Find("LocalBody").gameObject).Length,
                "Moving the local player away from seat zero must remove the Alma first-person body");
        }

        [UnityTest]
        public IEnumerator GazeSpeechAndPointMoveTheActualAlmaRigWithoutLeavingItsSeat()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
            var local = Guid.NewGuid().ToString("N");
            var remote = Guid.NewGuid().ToString("N");
            Assert.IsTrue(ring.ConfigureParticipants(new[] { remote, local }, local));
            yield return null;
            var social = UnityEngine.Object.FindFirstObjectByType<AvatarSocialPresenter>();
            var socialWasEnabled = social != null && social.enabled;
            // Only this synthetic voice/gesture injection is isolated: the live
            // presenter otherwise supplies permitted speech levels every LateUpdate.
            // Campfire's bootstrap may be dormant in the editor. If running,
            // LobbyScenePresenter has no joined session and does not rebuild
            // the manual roster; other network tests keep both presenters live.
            if (social != null) social.enabled = false;
            try
            {
                var seat = ring.Seats[0];
                var motion = seat.Avatar.GetComponent<StandingMotion>();
                var expression = seat.Avatar.GetComponent<AvatarExpression>();
                Assert.IsNotNull(motion);
                Assert.IsNotNull(expression);
                Assert.IsTrue(motion.IsReady);
                var head = AlmaBone(seat.Avatar, "Alma:Head");
                var hand = AlmaBone(seat.Avatar, "Alma:Hand.R");
                var indexRoot = AlmaBone(seat.Avatar, "Alma:Index.01.R");
                var indexTip = AlmaBone(seat.Avatar, "Alma:Index.03.R");
                var mask = AlmaRenderers(seat.Avatar).Single(r => r.name == "Masque");
                var mouthIndex = Enumerable.Range(0, mask.sharedMesh.blendShapeCount)
                    .FirstOrDefault(i => mask.sharedMesh.GetBlendShapeName(i).EndsWith("MouthOpen", StringComparison.Ordinal));
                Assert.IsTrue(mask.sharedMesh.GetBlendShapeName(mouthIndex).EndsWith("MouthOpen", StringComparison.Ordinal));
                var origin = seat.transform.position;
                var baselineHead = head.localRotation;
                Assert.IsTrue(motion.SetLook(25f, 10f));
                yield return new WaitForSeconds(.5f);
                Assert.Greater(Quaternion.Angle(baselineHead, head.localRotation), 2f,
                    "StandingMotion gaze must reach Alma:Head");
                Assert.Less(Vector3.Distance(origin, seat.transform.position), .0001f);

                expression.SetSpeech(.8f);
                yield return new WaitForSeconds(.15f);
                Assert.Greater(mask.GetBlendShapeWeight(mouthIndex), 60f,
                    "AvatarExpression speech must reach the imported Alma mouth");
                expression.SetSpeech(0f);
                yield return new WaitForSeconds(.15f);
                Assert.Less(mask.GetBlendShapeWeight(mouthIndex), 1f);

                var handBefore = hand.position;
                var indexBefore = (indexTip.position - indexRoot.position).normalized;
                expression.PlayGesture(GestureKind.Point, 0f, 0f);
                yield return new WaitForSeconds(.7f);
                Assert.Greater(Vector3.Distance(handBefore, hand.position), .15f,
                    "Pointing must move the Alma skeleton, not only the hidden pilot");
                var indexDuring = (indexTip.position - indexRoot.position).normalized;
                Assert.Greater(Vector3.Angle(indexBefore, indexDuring), 10f);
                Assert.Greater(Vector3.Dot(indexDuring, seat.transform.forward), .65f,
                    "The imported index finger must point in the requested direction");
                Assert.Less(Vector3.Distance(origin, seat.transform.position), .0001f);

                var pointedPosition = hand.position;
                var deadline = Time.realtimeSinceStartup + 8f;
                while (expression.IsGesturing && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.IsFalse(expression.IsGesturing, "Point must finish without a visibility change");
                Assert.That(expression.PointWeight, Is.Zero);
                Assert.Less(Vector3.Distance(hand.position, handBefore),
                    Vector3.Distance(pointedPosition, handBefore) * .5f,
                    "The visible hand must return towards its idle position");
                Assert.Less(Vector3.Distance(origin, seat.transform.position), .0001f);

                expression.PlayGesture(GestureKind.Point, 0f, 0f);
                yield return null;
                Assert.Greater(expression.PointWeight, 0f);
                seat.Avatar.SetActive(false); // Visibility decision belongs to the caller.
                yield return null;
                Assert.IsTrue(AlmaRenderers(seat.Avatar).All(r => !r.gameObject.activeInHierarchy),
                    "A hidden avatar cannot leave an independently active Alma child behind");
                Assert.IsFalse(expression.IsGesturing);
                Assert.That(expression.MouthOpening, Is.Zero);
            }
            finally { if (social != null) social.enabled = socialWasEnabled; }
        }

        static void AssertVector(Material material, string property, Vector4 expected)
        {
            var actual = material.GetVector(property);
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(.001f), material.name + ": " + property + ".x");
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(.001f), material.name + ": " + property + ".y");
            Assert.That(actual.z, Is.EqualTo(expected.z).Within(.001f), material.name + ": " + property + ".z");
            Assert.That(actual.w, Is.EqualTo(expected.w).Within(.001f), material.name + ": " + property + ".w");
        }

        static SkinnedMeshRenderer[] AlmaRenderers(GameObject root) =>
            root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(IsAlma).ToArray();

        static bool IsAlma(SkinnedMeshRenderer renderer) =>
            renderer.sharedMaterial != null && renderer.sharedMaterial.shader != null &&
            renderer.sharedMaterial.shader.name == "Werewolf/AlmaLit";

        static Transform AlmaBone(GameObject root, string name)
        {
            var bone = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            Assert.IsNotNull(bone, name);
            return bone;
        }

        static void AssertAlmaSeat(GameObject avatar, int expectedLayer)
        {
            Assert.IsNotNull(avatar.GetComponent<StandingMotion>());
            Assert.IsNotNull(avatar.GetComponent<AvatarExpression>());
            var appearance = avatar.GetComponentInChildren<AlmaAppearance>(true);
            Assert.IsNotNull(appearance);
            Assert.IsTrue(appearance.IsReady);
            Assert.IsNotNull(appearance.GetComponent<AlmaBlink>());
            var renderers = AlmaRenderers(avatar);
            Assert.AreEqual(53, renderers.Length);
            Assert.IsTrue(renderers.All(r => r.enabled && r.gameObject.layer == expectedLayer));
            AlmaBone(avatar, "Alma:Head");
        }
    }
}
