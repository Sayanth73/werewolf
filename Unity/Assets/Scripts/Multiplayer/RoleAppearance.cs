using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Werewolf.Game;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer
{
    // reference-plugin/04 §4: appearances are calculated per recipient, never from authority state.
    [DefaultExecutionOrder(260)]
    public sealed class RoleAppearance : MonoBehaviour
    {
        [Serializable] sealed class Asset { public Part[] parts; }
        [Serializable] sealed class Part
        {
            public string name; public float[] vertices, normals, color; public int[] triangles;
        }
        sealed class Outfit
        {
            public SeatInstance seat; public Transform head, almaHead; public AlmaAppearance alma; public GameObject wolf, mayor;
            public GameObject avatar;
            public Renderer[] sourceRenderers;
            public bool[] previousForceOff;
            public WolfMotionRetarget retarget;
        }
        LobbySession session;
        SeatRing ring;
        readonly List<Outfit> outfits = new List<Outfit>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        GameObject wolfTemplate, mayorTemplate;
        public void Initialize(LobbySession source, SeatRing seats)
        {
            if (session != null) session.GameViewChanged -= OnGameViewChanged;
            session = source; ring = seats;
            if (session != null) session.GameViewChanged += OnGameViewChanged;
        }

        // Revocation is applied in the same game-view pump, before the next render.
        void OnGameViewChanged(GameView _) { if(isActiveAndEnabled)Refresh(); }

        GameObject Template(string key)
        {
            var data = Resources.Load<TextAsset>("RoleAccessories/" + key);
            if (data == null) return null;
            var asset = JsonUtility.FromJson<Asset>(data.text);
            var root = new GameObject(key + " template"); root.transform.SetParent(transform, false);
            root.SetActive(false);
            foreach (var part in asset.parts)
            {
                var vertices = new Vector3[part.vertices.Length / 3];
                var normals = new Vector3[vertices.Length];
                for (var i = 0; i < vertices.Length; i++)
                {
                    vertices[i] = new Vector3(part.vertices[i*3],part.vertices[i*3+1],part.vertices[i*3+2]);
                    normals[i] = new Vector3(part.normals[i*3],part.normals[i*3+1],part.normals[i*3+2]);
                }
                var triangles = part.triangles;
                for (var i=0;i<triangles.Length;i+=3)
                { var swap=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=swap; }
                var mesh = new Mesh { name = part.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.vertices=vertices;mesh.normals=normals;mesh.triangles=triangles;mesh.RecalculateBounds();
                owned.Add(mesh);
                var obj = new GameObject(part.name,typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(root.transform,false);obj.layer=2;
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor",new Color(part.color[0],part.color[1],part.color[2],1));
                mat.SetFloat("_Smoothness", .22f); mat.SetFloat("_Cull", 0);
                owned.Add(mat);obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
            }
            return root;
        }
        void LateUpdate() => Refresh();
        public static bool ShouldShowWolf(GameView game, Guid playerId, bool avatarVisible)
        {
            return avatarVisible && game != null && game.Role == GameRole.Wolf &&
                game.ScenePeriod == ScenePeriod.Night && game.VisiblePlayerIds.Contains(playerId) &&
                game.WolfPartners.Any(p => p.PlayerId == playerId && p.Alive && p.Connected);
        }
        // The public human silhouette owns the visual head. Wolf shape keeps the
        // original driver anchor; its own retarget and recipient rules stay intact.
        public static Transform MayorHead(Transform pilotHead, Transform almaHead, bool almaReady, bool wolfVisible) =>
            !wolfVisible && almaReady && almaHead != null ? almaHead : pilotHead;
        void Refresh()
        {
            var game=session?.LocalGameView;
            if(ring==null)return;
            foreach(var stale in outfits.Where(o=>o.seat==null || !ring.Seats.Contains(o.seat) || o.seat.Avatar!=o.avatar).ToArray())
            { Restore(stale);if(stale.wolf!=null)Destroy(stale.wolf);if(stale.mayor!=null)Destroy(stale.mayor);outfits.Remove(stale); }
            foreach(var seat in ring.Seats)
            {
                if(seat?.Avatar==null || seat==ring.LocalSeat)continue;
                var outfit=outfits.FirstOrDefault(o=>o.seat==seat);
                if(outfit==null)
                {
                    var alma=seat.Avatar.GetComponentInChildren<AlmaAppearance>(true);
                    var transforms=seat.Avatar.GetComponentsInChildren<Transform>(true);
                    outfit=new Outfit { seat=seat,avatar=seat.Avatar,alma=alma,
                        head=transforms.FirstOrDefault(t=>t.name=="Head"),
                        almaHead=transforms.FirstOrDefault(t=>t.name=="Alma:Head") };
                    outfits.Add(outfit);
                }
                var visible=game!=null && Guid.TryParse(seat.PlayerId,out var id) &&
                    game.VisiblePlayerIds.Contains(id) && seat.Avatar.activeInHierarchy;
                var wolf=Guid.TryParse(seat.PlayerId,out var wolfId) && ShouldShowWolf(game,wolfId,visible);
                var mayor=visible && game.CaptainId?.ToString("N")==seat.PlayerId;
                if(wolf && outfit.wolf==null)
                {
                    if(wolfTemplate==null)wolfTemplate=Resources.Load<GameObject>("StandingWolf");
                    if(wolfTemplate!=null)
                    {
                        var replacement=Instantiate(wolfTemplate,seat.transform);
                        replacement.name="Wolf_"+seat.Id;
                        var follow=replacement.GetComponent<WolfMotionRetarget>() ?? replacement.AddComponent<WolfMotionRetarget>();
                        if(follow.Configure(seat.Avatar)) { outfit.wolf=replacement;outfit.retarget=follow; }
                        else { replacement.SetActive(false);Destroy(replacement); } // Missing or incompatible resource fails closed.
                    }
                }
                if(mayor && outfit.mayor==null)
                {
                    if(mayorTemplate==null)mayorTemplate=Template("mayor-mantle");
                    if(mayorTemplate!=null)outfit.mayor=Instantiate(mayorTemplate,seat.Avatar.transform);
                }
                var showWolf=wolf && outfit.wolf!=null && outfit.retarget!=null && outfit.retarget.IsReady;
                var mantleHead=MayorHead(outfit.head,outfit.almaHead,outfit.alma!=null && outfit.alma.IsReady,showWolf);
                if(mantleHead!=null)
                {
                    if(outfit.mayor!=null)outfit.mayor.transform.SetPositionAndRotation(mantleHead.position-Vector3.up*.20f,seat.Avatar.transform.rotation);
                }
                if(showWolf)
                {
                    outfit.retarget.Follow();
                    Hide(outfit);
                }
                else Restore(outfit);
                outfit.wolf?.SetActive(showWolf);
                outfit.mayor?.SetActive(mayor && mantleHead!=null);
            }
        }
        static void Hide(Outfit outfit)
        {
            if(outfit.sourceRenderers==null)
            {
                outfit.sourceRenderers=outfit.avatar.GetComponentsInChildren<Renderer>(true)
                    .Where(r=>outfit.mayor==null || !r.transform.IsChildOf(outfit.mayor.transform)).ToArray();
                outfit.previousForceOff=outfit.sourceRenderers.Select(r=>r.forceRenderingOff).ToArray();
            }
            foreach(var renderer in outfit.sourceRenderers)if(renderer!=null)renderer.forceRenderingOff=true;
        }
        static void Restore(Outfit outfit)
        {
            if(outfit.sourceRenderers==null)return;
            for(var i=0;i<outfit.sourceRenderers.Length;i++)
                if(outfit.sourceRenderers[i]!=null)outfit.sourceRenderers[i].forceRenderingOff=outfit.previousForceOff[i];
            outfit.sourceRenderers=null;outfit.previousForceOff=null;
        }
        void OnDisable() { foreach(var outfit in outfits) { Restore(outfit);outfit.wolf?.SetActive(false); } }
        void OnDestroy()
        {
            if(session!=null)session.GameViewChanged-=OnGameViewChanged;
            foreach(var outfit in outfits) Restore(outfit);
            foreach(var item in owned)if(item!=null)Destroy(item);
        }
    }
}
