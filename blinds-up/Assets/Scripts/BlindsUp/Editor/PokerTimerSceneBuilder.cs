#if UNITY_EDITOR
using System.Collections.Generic;
using BlindsUp.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlindsUp.Editor {
    public static class PokerTimerSceneBuilder {
        public static void CreateMainScene() {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Main";

            var cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;

            new GameObject("TournamentTimerApp", typeof(TournamentTimerApp));

            const string scenePath = "Assets/Scenes/Main.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new List<EditorBuildSettingsScene> {
                new(scenePath, true)
            }.ToArray();
        }
    }
}
#endif
