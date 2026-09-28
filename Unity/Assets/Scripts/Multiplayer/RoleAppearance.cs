using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Werewolf.Game;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer
{
    // reference-plugin/04 §4: appearances are calculated per recipient, never from authority state.
    [DefaultExecutionOrder(100)]
    public sealed class RoleAppearance : MonoBehaviour
    {
        [Serializable] sealed class Asset { public Part[] parts; }
        [Serializable] sealed class Part
        {
            public string name; public float[] vertices, normals, color; public int[] triangles;
        }
        sealed class Outfit
        {
            public SeatInstance seat; public Transform head; public GameObject wolf, mayor;
            public Quaternion restHead; public bool captured;
        }
        LobbySession session;
        SeatRing ring;
        readonly List<Outfit> outfits = new List<Outfit>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        GameObject wolfTemplate, mayorTemplate;
        public void Initialize(LobbySession source, SeatRing seats)
        { session = source; ring = seats; }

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
        void LateUpdate()
        {
            var game=session?.LocalGameView;
            if(ring==null)return;
            foreach(var stale in outfits.Where(o=>o.seat==null || !ring.Seats.Contains(o.seat)).ToArray())
            { if(stale.wolf!=null)Destroy(stale.wolf);if(stale.mayor!=null)Destroy(stale.mayor);outfits.Remove(stale); }
            foreach(var seat in ring.Seats)
            {
                if(seat?.Avatar==null || seat==ring.LocalSeat)continue;
                var outfit=outfits.FirstOrDefault(o=>o.seat==seat);
                if(outfit==null)
                {
                    outfit=new Outfit { seat=seat,head=seat.Avatar.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Head") };
                    outfits.Add(outfit);
                }
                var visible=game!=null && Guid.TryParse(seat.PlayerId,out var id) &&
                    game.VisiblePlayerIds.Contains(id) && seat.Avatar.activeInHierarchy;
                var wolf=visible && game.Role==GameRole.Wolf && game.ScenePeriod==ScenePeriod.Night &&
                    game.WolfPartners.Any(p=>p.PlayerId.ToString("N")==seat.PlayerId && p.Alive && p.Connected);
                var mayor=visible && game.CaptainId?.ToString("N")==seat.PlayerId;
                if(wolf && outfit.wolf==null)
                {
                    if(wolfTemplate==null)wolfTemplate=Template("wolf-head");
                    if(wolfTemplate!=null)
                    { outfit.wolf=Instantiate(wolfTemplate,seat.Avatar.transform);outfit.wolf.transform.localScale=Vector3.one*.85f; }
                }
                if(mayor && outfit.mayor==null)
                {
                    if(mayorTemplate==null)mayorTemplate=Template("mayor-mantle");
                    if(mayorTemplate!=null)outfit.mayor=Instantiate(mayorTemplate,seat.Avatar.transform);
                }
                if(outfit.head!=null)
                {
                    var gaze=seat.Avatar.GetComponent<ExternalGaze>();
                    var facing=seat.Avatar.transform.rotation * Quaternion.Euler(gaze!=null?gaze.AppliedPitch:0,gaze!=null?gaze.AppliedYaw:0,0);
                    if(outfit.wolf!=null)outfit.wolf.transform.SetPositionAndRotation(outfit.head.position + Vector3.up*.025f,facing);
                    if(outfit.mayor!=null)outfit.mayor.transform.SetPositionAndRotation(outfit.head.position-Vector3.up*.20f,seat.Avatar.transform.rotation);
                }
                outfit.wolf?.SetActive(wolf && outfit.head!=null);
                outfit.mayor?.SetActive(mayor && outfit.head!=null);
            }
        }
        void OnDestroy() { foreach(var item in owned)if(item!=null)Destroy(item); }
    }
}
