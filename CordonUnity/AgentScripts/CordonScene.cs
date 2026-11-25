using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CordonTools
{
    /// <summary>
    /// Builds a small preview scene for the three finished assets.
    /// Run with: tools.unity.script_run("AgentScripts/CordonScene.cs")
    /// </summary>
    public static class CordonScene
    {
        private const string ScenePath = "Assets/_Project/Scenes/Cordon_Interior.unity";
        private const string ModelRoot = "Assets/_Project/Art/Models";

        public static string Run()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(0.6f, 1f, 0.6f); // 6 x 6 m

            var backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backWall.name = "BackWall";
            backWall.transform.position = new Vector3(0f, 1.5f, 2.2f);
            backWall.transform.localScale = new Vector3(3.2f, 3f, 0.12f);

            var sideWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sideWall.name = "SideWall";
            sideWall.transform.position = new Vector3(-1.6f, 1.5f, 1.0f);
            sideWall.transform.localScale = new Vector3(0.12f, 3f, 2.4f);

            Instantiate("SM_RangerStove_01.fbx", "SM_RangerStove_01",
                new Vector3(0f, 0f, 0f), Quaternion.identity);

            Instantiate("SM_BirchLog_01.fbx", "SM_BirchLog_01",
                new Vector3(0.55f, 0f, -0.05f), Quaternion.Euler(0f, 35f, 0f));

            Instantiate("SM_WallThermometer_01.fbx", "SM_WallThermometer_01",
                new Vector3(0f, 1.40f, 2.12f), Quaternion.identity);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.color = new Color(1f, 0.95f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            var fill = new GameObject("CoolFill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.35f;
            fill.color = new Color(0.55f, 0.68f, 0.85f);
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(20f, 150f, 0f);

            var ember = new GameObject("StoveEmberLight").AddComponent<Light>();
            ember.type = LightType.Point;
            ember.intensity = 3f;
            ember.range = 2.5f;
            ember.color = new Color(1f, 0.42f, 0.12f);
            ember.shadows = LightShadows.None;
            ember.transform.position = new Vector3(0f, 0.5f, -0.35f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.19f, 0.24f);
            RenderSettings.fog = false;

            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.075f, 0.09f);
            camGo.transform.position = new Vector3(2.1f, 1.65f, -3.3f);
            camGo.transform.LookAt(new Vector3(0f, 1.0f, 0.2f));

            var cameraData = camGo.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;

            var thermCamGo = new GameObject("ThermoCamera");
            var thermCam = thermCamGo.AddComponent<Camera>();
            thermCam.fieldOfView = 35f;
            thermCam.nearClipPlane = 0.02f;
            thermCam.farClipPlane = 10f;
            thermCam.clearFlags = CameraClearFlags.SolidColor;
            thermCam.backgroundColor = new Color(0.06f, 0.075f, 0.09f);
            thermCamGo.transform.position = new Vector3(0.45f, 1.42f, 1.35f);
            thermCamGo.transform.LookAt(new Vector3(0f, 1.40f, 2.12f));
            thermCamGo.AddComponent<UniversalAdditionalCameraData>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            return "saved " + ScenePath + " | roots=" + scene.rootCount;
        }

        private static void Instantiate(string file, string name, Vector3 position, Quaternion rotation)
        {
            var path = ModelRoot + "/" + file;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new Exception("Model prefab not found: " + path);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.position = position;
            // Preserve the FBX root's axis-conversion rotation and add the requested world rotation.
            instance.transform.rotation = rotation * instance.transform.rotation;
        }
    }
}
