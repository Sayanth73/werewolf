using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Werewolf.Phase01;
using Werewolf.Multiplayer;

namespace Werewolf.Phase02.Editor
{
    public static class Phase02Setup
    {
        [MenuItem("Werewolf/Phase 02/Integrate Lobby Menu")]
        public static void Integrate()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Campfire.unity", OpenSceneMode.Single);
            var anchor = GameObject.Find("SeatAnchor");
            var ring = GameObject.Find("SeatRing")?.GetComponent<SeatRing>();
            var controls = anchor?.GetComponent<PreviewControls>();
            var view = anchor?.GetComponentInChildren<SeatedView>();
            if (anchor == null || ring == null || controls == null || view == null)
                throw new InvalidOperationException("Campfire phase 1 scene is incomplete");
            var owner = GameObject.Find("MultiplayerBootstrap");
            if (owner == null) owner = new GameObject("MultiplayerBootstrap");
            var bootstrap = owner.GetComponent<MultiplayerBootstrap>() ?? owner.AddComponent<MultiplayerBootstrap>();
            bootstrap.Configure(controls, view, ring);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("PHASE02_LOBBY_INTEGRATED");
        }
    }
}
