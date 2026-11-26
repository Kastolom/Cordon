using System;
using System.Linq;
using Cordon.Core;
using Cordon.Player;
using Cordon.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CordonTools
{
    /// <summary>
    /// Wires the cabin prototype: player, viewmodel, stove parts, thermal zone
    /// and post-processing. Run with:
    /// tools.unity.script_run("AgentScripts/CordonGameplaySetup.cs")
    /// </summary>
    public static class CordonGameplaySetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Cordon_Interior.unity";
        private const string ProfilePath = "Assets/_Project/Data/CordonPostProcess.asset";
        private const string ModelRoot = "Assets/_Project/Art/Models";

        public static string Run()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath);

            var profile = EnsurePostProcessProfile();
            var volume = EnsureVolume(profile);
            EnsureHighlightMaterials();
            var weather = EnsureGameManager();
            var stove = EnsureStove();
            var player = EnsurePlayer(stove, weather, volume);
            EnsureThermalZone(stove);
            EnsureSmallProps();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return "saved " + ScenePath +
                   " | player=" + player.name +
                   " | stove=" + stove.name +
                   " | profile=" + profile.name;
        }

        private static VolumeProfile EnsurePostProcessProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            // Volume components are sub-assets. Older runs stored null
            // references when the components were not added to the asset.
            profile.components.RemoveAll(component => component == null);

            var vignette = profile.components.OfType<Vignette>().FirstOrDefault();
            if (vignette == null)
            {
                vignette = ScriptableObject.CreateInstance<Vignette>();
                vignette.name = "Vignette";
                vignette.hideFlags = HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(vignette, profile);
                profile.components.Add(vignette);
            }
            vignette.intensity.Override(0f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.55f, 0.75f, 1f));

            var color = profile.components.OfType<ColorAdjustments>().FirstOrDefault();
            if (color == null)
            {
                color = ScriptableObject.CreateInstance<ColorAdjustments>();
                color.name = "ColorAdjustments";
                color.hideFlags = HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(color, profile);
                profile.components.Add(color);
            }
            color.saturation.Override(0f);
            color.postExposure.Override(0f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void EnsureHighlightMaterials()
        {
            foreach (var name in new[] { "Mat_CastIron", "Mat_Steel_Handle" })
            {
                var path = "Assets/_Project/Art/Materials/" + name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                    continue;
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
                EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();
        }

        private static Volume EnsureVolume(VolumeProfile profile)
        {
            var go = GameObject.Find("GlobalPostProcess");
            if (go == null)
                go = new GameObject("GlobalPostProcess");

            var volume = go.GetComponent<Volume>();
            if (volume == null)
                volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
            return volume;
        }

        private static TimeAndWeatherSystem EnsureGameManager()
        {
            var go = GameObject.Find("GameManager");
            if (go == null)
                go = new GameObject("GameManager");

            var weather = go.GetComponent<TimeAndWeatherSystem>();
            if (weather == null)
                weather = go.AddComponent<TimeAndWeatherSystem>();

            weather.currentHour = 9f;
            weather.ambientTemperature = -15f;
            weather.windSpeed = 2.5f;
            weather.snowfallIntensity = 0f;
            return weather;
        }

        private static StoveController EnsureStove()
        {
            var go = GameObject.Find("SM_RangerStove_01");
            if (go == null)
                throw new Exception("SM_RangerStove_01 not found in scene");

            var stove = go.GetComponent<StoveController>();
            if (stove == null)
                stove = go.AddComponent<StoveController>();

            stove.emberLight = GameObject.Find("StoveEmberLight")?.GetComponent<Light>();
            stove.fireDoor = go.transform.Find("Stove_FireDoor");
            stove.ashpitDrawer = go.transform.Find("Stove_AshpitDrawer");
            stove.damperValve = go.transform.Find("Stove_DamperValve");
            // The door hinge sits at the left edge; local Z maps to world Y after axis bake.
            stove.doorOpenAngle = -75f;

            var audio = go.GetComponent<AudioSource>();
            if (audio == null)
                audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.minDistance = 0.5f;
            audio.maxDistance = 8f;
            stove.audioSource = audio;

            AddPart(go.transform.Find("Stove_FireDoor"), StovePartType.FireDoor, stove);
            AddPart(go.transform.Find("Stove_AshpitDrawer"), StovePartType.Ashpit, stove);
            AddPart(go.transform.Find("Stove_DamperValve"), StovePartType.Damper, stove);

            return stove;
        }

        private static void AddPart(Transform target, StovePartType type, StoveController stove)
        {
            if (target == null)
                return;

            var go = target.gameObject;
            var collider = go.GetComponent<BoxCollider>();
            if (collider == null)
                collider = go.AddComponent<BoxCollider>();

            var meshFilter = go.GetComponent<MeshFilter>();
            if (meshFilter != null && meshFilter.sharedMesh != null)
            {
                collider.center = meshFilter.sharedMesh.bounds.center;
                collider.size = meshFilter.sharedMesh.bounds.size;
            }

            var highlight = go.GetComponent<Highlightable>();
            if (highlight == null)
                highlight = go.AddComponent<Highlightable>();
            highlight.renderers = go.GetComponentsInChildren<Renderer>(true);

            var part = go.GetComponent<StovePart>();
            if (part == null)
                part = go.AddComponent<StovePart>();
            part.stove = stove;
            part.part = type;
            part.highlight = highlight;
        }

        private static GameObject EnsurePlayer(
            StoveController stove,
            TimeAndWeatherSystem weather,
            Volume volume)
        {
            var player = GameObject.Find("Player");
            if (player == null)
                player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0.05f, -2.2f);
            player.transform.rotation = Quaternion.identity;

            var controller = player.GetComponent<CharacterController>();
            if (controller == null)
                controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;

            var fpc = player.GetComponent<FirstPersonController>();
            if (fpc == null)
                fpc = player.AddComponent<FirstPersonController>();

            var camTransform = player.transform.Find("PlayerCamera");
            var camGo = camTransform != null ? camTransform.gameObject : new GameObject("PlayerCamera");
            if (camGo.transform.parent != player.transform)
                camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            camGo.transform.localRotation = Quaternion.identity;
            camGo.tag = "MainCamera";

            var camera = camGo.GetComponent<Camera>();
            if (camera == null)
                camera = camGo.AddComponent<Camera>();
            camera.fieldOfView = 70f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 80f;

            if (camGo.GetComponent<AudioListener>() == null)
                camGo.AddComponent<AudioListener>();

            var cameraData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (cameraData == null)
                cameraData = camGo.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;

            fpc.cameraPivot = camGo.transform;

            var interaction = player.GetComponent<InteractionSystem>();
            if (interaction == null)
                interaction = player.AddComponent<InteractionSystem>();
            interaction.playerCamera = camera;

            var thermo = player.GetComponent<ThermoregulationSystem>();
            if (thermo == null)
                thermo = player.AddComponent<ThermoregulationSystem>();
            thermo.weather = weather;
            thermo.movement = fpc;
            thermo.indoorStove = stove;
            thermo.postProcessVolume = volume;
            interaction.thermoregulation = thermo;

            if (player.GetComponent<PlayerIgnition>() == null)
                player.AddComponent<PlayerIgnition>();

            EnsureViewmodel(camGo.transform);

            foreach (var other in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
            {
                if (other.gameObject != camGo)
                    other.enabled = false;
            }

            return player;
        }

        private static void EnsureViewmodel(Transform cameraTransform)
        {
            var existing = cameraTransform.Find("CH_Player_Arms_FP_01");
            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                ModelRoot + "/CH_Player_Arms_FP_01.fbx");
            if (prefab == null)
                throw new Exception("CH_Player_Arms_FP_01.fbx not found");

            var arms = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            arms.name = "CH_Player_Arms_FP_01";
            arms.transform.SetParent(cameraTransform, false);
            arms.transform.localPosition = new Vector3(0f, -0.28f, 0.45f);
            arms.transform.localScale = Vector3.one * 0.55f;
            arms.transform.localRotation =
                Quaternion.Euler(0f, 180f, 0f) * prefab.transform.localRotation;

            foreach (var renderer in arms.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            SetLayerRecursively(arms, 8);
            EnsureViewmodelLight(cameraTransform);
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursively(child.gameObject, layer);
        }

        private static void EnsureViewmodelLight(Transform cameraTransform)
        {
            var lightTransform = cameraTransform.Find("ViewmodelLight");
            var lightGo = lightTransform != null
                ? lightTransform.gameObject
                : new GameObject("ViewmodelLight");
            if (lightTransform == null)
                lightGo.transform.SetParent(cameraTransform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, 0.2f);

            var light = lightGo.GetComponent<Light>();
            if (light == null)
                light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 1.2f;
            light.intensity = 0.8f;
            light.color = Color.white;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << 8;
        }

        private static void EnsureSmallProps()
        {
            EnsureMatchbox();
            EnsureInstructionPlate();
        }

        private static GameObject InstantiateModel(
            string file, string name, Vector3 position, Quaternion rotation)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelRoot + "/" + file);
            if (prefab == null)
                throw new Exception(file + " not found");

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = position;
            go.transform.rotation = rotation;
            return go;
        }

        private static void EnsureMatchbox()
        {
            var go = GameObject.Find("SM_Matches_01");
            if (go == null)
            {
                go = InstantiateModel(
                    "SM_Matches_01.fbx",
                    "SM_Matches_01",
                    new Vector3(0.20f, 0.86f, -0.15f),
                    Quaternion.identity);
            }

            var collider = go.GetComponent<BoxCollider>();
            if (collider == null)
                collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.04f, 0f);
            collider.size = new Vector3(0.12f, 0.08f, 0.12f);

            var highlight = go.GetComponent<Highlightable>();
            if (highlight == null)
                highlight = go.AddComponent<Highlightable>();
            highlight.renderers = go.GetComponentsInChildren<Renderer>(true);

            var pickup = go.GetComponent<MatchboxPickup>();
            if (pickup == null)
                pickup = go.AddComponent<MatchboxPickup>();
            pickup.matches = 5;
            pickup.highlight = highlight;
        }

        private static void EnsureInstructionPlate()
        {
            var go = GameObject.Find("SM_InstructionPlate_01");
            if (go == null)
            {
                go = InstantiateModel(
                    "SM_InstructionPlate_01.fbx",
                    "SM_InstructionPlate_01",
                    new Vector3(0f, 1.45f, 2.13f),
                    Quaternion.identity);
            }

            var collider = go.GetComponent<BoxCollider>();
            if (collider == null)
                collider = go.AddComponent<BoxCollider>();
            var meshFilter = go.GetComponent<MeshFilter>();
            if (meshFilter != null && meshFilter.sharedMesh != null)
            {
                collider.center = meshFilter.sharedMesh.bounds.center;
                collider.size = meshFilter.sharedMesh.bounds.size;
            }

            var highlight = go.GetComponent<Highlightable>();
            if (highlight == null)
                highlight = go.AddComponent<Highlightable>();
            highlight.renderers = go.GetComponentsInChildren<Renderer>(true);

            var readable = go.GetComponent<ReadableInteraction>();
            if (readable == null)
                readable = go.AddComponent<ReadableInteraction>();
            readable.title = "Порядок топки";
            readable.body =
                "1. Открой вьюшку.\n" +
                "2. Заложи 1–2 полена.\n" +
                "3. Подожги спичкой.\n" +
                "4. Приоткрой поддувало.\n" +
                "5. Перед сном прикрой поддувало; вьюшку закрывай только после прогорания.";
            readable.highlight = highlight;

            EnsureInstructionText(go);
            EnsurePlateLight(go);
        }

        private static void EnsurePlateLight(GameObject plate)
        {
            var existing = plate.transform.Find("PlateLight");
            var lightGo = existing != null
                ? existing.gameObject
                : new GameObject("PlateLight");
            if (existing == null)
                lightGo.transform.SetParent(plate.transform, false);

            lightGo.transform.localPosition = new Vector3(0f, 0.12f, -0.55f);

            var light = lightGo.GetComponent<Light>();
            if (light == null)
                light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 1.2f;
            light.intensity = 0.35f;
            light.color = new Color(1f, 0.88f, 0.70f, 1f);
            light.shadows = LightShadows.None;
        }

        private static void EnsureInstructionText(GameObject plate)
        {
            var existing = plate.transform.Find("InstructionText");
            var textGo = existing != null
                ? existing.gameObject
                : new GameObject("InstructionText");
            if (existing == null)
                textGo.transform.SetParent(plate.transform, false);

            textGo.transform.localPosition = new Vector3(0f, 0.11f, -0.0068f);
            textGo.transform.localRotation = Quaternion.identity;
            textGo.transform.localScale = Vector3.one;

            var text = textGo.GetComponent<TextMesh>();
            if (text == null)
                text = textGo.AddComponent<TextMesh>();

            Font font = null;
            try
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch (Exception)
            {
                // Older Unity versions use Arial.ttf below.
            }
            if (font == null)
            {
                try
                {
                    font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                catch (Exception)
                {
                    // Leave the TextMesh without a font rather than fail setup.
                }
            }

            text.font = font;
            text.fontSize = 64;
            text.characterSize = 0.0105f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(0.03f, 0.03f, 0.03f, 1f);
            text.lineSpacing = 1.1f;
            text.text =
                "ПОРЯДОК ТОПКИ\n\n" +
                "1. Открой вьюшку\n" +
                "2. Заложи 1–2 полена\n" +
                "3. Подожги спичкой\n" +
                "4. Приоткрой поддувало\n" +
                "5. На ночь прикрой поддувало";
        }

        private static void EnsureThermalZone(StoveController stove)
        {
            var go = GameObject.Find("CabinThermalZone");
            if (go == null)
                go = new GameObject("CabinThermalZone");

            go.transform.position = new Vector3(0f, 1.5f, 0.6f);
            var box = go.GetComponent<BoxCollider>();
            if (box == null)
                box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.zero;
            box.size = new Vector3(5.5f, 3f, 5.5f);

            var zone = go.GetComponent<ThermalZone>();
            if (zone == null)
                zone = go.AddComponent<ThermalZone>();
            zone.stove = stove;
        }
    }
}
