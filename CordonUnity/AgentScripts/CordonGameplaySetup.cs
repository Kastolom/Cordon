using System;
using System.Linq;
using Cordon.Core;
using Cordon.Player;
using Cordon.World;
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
            var weather = EnsureGameManager();
            EnsureSunCycle();
            var stove = EnsureStove();
            var player = EnsurePlayer(stove, weather, volume);
            EnsureThermalZone(stove);
            EnsureRoom();
            EnsureDoor();
            EnsureYard();
            EnsureFence();
            EnsureForest();
            EnsureSnares();
            EnsureHares();
            EnsureWolf();
            EnsureShed();
            EnsureMeteo();
            EnsureSmallProps();
            EnsureWoodCycleProps();
            EnsureInteriorProps(stove);
            EnsureFood();
            EnsureHunting();
            EnsureExpedition();
            EnsureJournalAndMap();
            var radio = EnsureRadio();
            if (radio != null)
                EnsureRadioBatteries(radio);
            EnsureDugout(radio);
            EnsureLoggingCamp();
            EnsureLabaz();
            EnsureFireTower();
            var lamp = EnsureLamp();
            EnsureCanister(lamp);
            EnsureWoodGameplay(stove, lamp);
            EnsureStoveFirebox(stove);
            EnsureAshpitCoals(stove);
            EnsureWaterProps(stove);
            EnsureSaveAndSleep();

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
            weather.dayLengthSeconds = 600f;
            weather.timeRunning = true;
            weather.dayPeakTemperature = -12f;
            weather.nightLowTemperature = -22f;
            weather.peakHour = 15f;
            weather.weather = WeatherState.Clear;
            weather.ambientTemperature = weather.TemperatureAt(weather.currentHour);
            weather.windSpeed = 1.5f;
            weather.snowfallIntensity = 0f;

            // Stray primitive from an early snow-drift build.
            DestroyIfExists("Sphere(Clone)");
            return weather;
        }

        private static void EnsureSunCycle()
        {
            var sunGo = GameObject.Find("Sun");
            if (sunGo == null)
                return;

            var light = sunGo.GetComponent<Light>();
            if (light == null)
                light = sunGo.AddComponent<Light>();

            var cycle = sunGo.GetComponent<SunCycle>();
            if (cycle == null)
                cycle = sunGo.AddComponent<SunCycle>();
            cycle.sun = light;
            RenderSettings.sun = light;

            // Moonlight: a dim blue directional light that only exists at night.
            var moonGo = GameObject.Find("Moon");
            if (moonGo == null)
                moonGo = new GameObject("Moon");
            var moon = moonGo.GetComponent<Light>();
            if (moon == null)
                moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.62f, 0.72f, 0.95f);
            moon.intensity = 0f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.6f;
            cycle.moon = moon;

            // Visible moon disc above the open side of the cabin.
            var discGo = GameObject.Find("MoonDisc");
            if (discGo == null)
            {
                discGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                discGo.name = "MoonDisc";
            }
            var discCollider = discGo.GetComponent<Collider>();
            if (discCollider != null)
                UnityEngine.Object.DestroyImmediate(discCollider);
            discGo.transform.position = new Vector3(7f, 25f, -64f);
            discGo.transform.localScale = Vector3.one * 3.4f;
            var discRenderer = discGo.GetComponent<Renderer>();
            if (discRenderer != null)
            {
                var moonMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/_Project/Art/Materials/Mat_Moon.mat");
                if (moonMaterial != null)
                    discRenderer.sharedMaterial = moonMaterial;
                discRenderer.shadowCastingMode = ShadowCastingMode.Off;
                discRenderer.receiveShadows = false;
            }
            cycle.moonDisc = discGo.transform;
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

            ResetPartTransform(stove.fireDoor, "Stove_FireDoor");
            ResetPartTransform(stove.ashpitDrawer, "Stove_AshpitDrawer");
            ResetPartTransform(stove.damperValve, "Stove_DamperValve");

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

        private static void ResetPartTransform(Transform part, string partName)
        {
            if (part == null)
                return;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Models/SM_RangerStove_01.fbx");
            if (prefab == null)
                return;

            var source = prefab.transform.Find(partName);
            if (source == null)
                return;

            part.localPosition = source.localPosition;
            part.localRotation = source.localRotation;
            part.localScale = source.localScale;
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
            player.transform.position = new Vector3(0f, 0.05f, 0.60f);
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var controller = player.GetComponent<CharacterController>();
            if (controller == null)
                controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 52f;
            controller.stepOffset = 0.45f;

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
            thermo.coolingPerDegree = 0.06f;
            thermo.windCooling = 0.06f;
            thermo.spiralTemperature = 35f;
            thermo.spiralGain = 0.6f;
            interaction.thermoregulation = thermo;

            var survival = player.GetComponent<SurvivalSystem>();
            if (survival == null)
                survival = player.AddComponent<SurvivalSystem>();
            survival.respawnPosition = new Vector3(1.0f, 0.05f, -0.6f);
            thermo.survival = survival;

            if (player.GetComponent<ToolWear>() == null)
                player.AddComponent<ToolWear>();

            if (player.GetComponent<PlayerIgnition>() == null)
                player.AddComponent<PlayerIgnition>();

            if (player.GetComponent<MeteoParts>() == null)
                player.AddComponent<MeteoParts>();

            var snowfall = player.GetComponent<Snowfall>();
            if (snowfall == null)
                snowfall = player.AddComponent<Snowfall>();
            snowfall.weather = weather;

            var windSound = player.GetComponent<AmbientWind>();
            if (windSound == null)
                windSound = player.AddComponent<AmbientWind>();
            windSound.weather = weather;

            var footsteps = player.GetComponent<Footsteps>();
            if (footsteps == null)
                footsteps = player.AddComponent<Footsteps>();
            footsteps.movement = fpc;

            var tracks = player.GetComponent<SnowTracks>();
            if (tracks == null)
                tracks = player.AddComponent<SnowTracks>();
            tracks.footsteps = footsteps;

            var breath = player.GetComponent<BreathVapor>();
            if (breath == null)
                breath = player.AddComponent<BreathVapor>();
            breath.weather = weather;

            var crosshair = player.GetComponent<Crosshair>();
            if (crosshair == null)
                crosshair = player.AddComponent<Crosshair>();
            crosshair.interaction = interaction;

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

            // URP ignores light culling for point lights, so a camera lamp lit
            // the room through the hands. A faint self-illumination instead:
            // readable in the dark, no light on the world.
            var glow = arms.GetComponent<ViewmodelGlow>();
            if (glow == null)
                glow = arms.AddComponent<ViewmodelGlow>();
            glow.amount = 0.16f;

            SetLayerRecursively(arms, 8);
            DestroyIfExists("ViewmodelLight");
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursively(child.gameObject, layer);
        }

        private static void EnsureSmallProps()
        {
            DestroyIfExists("SM_Matches_01");
            DestroyIfExists("SM_InstructionPlate_01");
            DestroyIfExists("InstructionText");
            DestroyIfExists("PlateLight");
            EnsureMatchbox();
            EnsureInstructionPlate();
        }

        private static void EnsureWoodCycleProps()
        {
            // The drying rack is out of the prototype: wet logs dry in the
            // firewood rack. The FBX stays in the project for clothes later.
            DestroyIfExists("SM_DryingRack_01");
            DestroyIfExists("SM_HandSaw_01");
            DestroyIfExists("SM_Deadfall_01");
            DestroyAll("SM_WoodAxe_01");

            // Bow saw leans against the deadfall in the yard.
            var saw = InstantiateModel(
                "SM_HandSaw_01.fbx",
                "SM_HandSaw_01",
                new Vector3(1.78f, 0f, -5.72f),
                Quaternion.Euler(78f, 35f, 0f));
            PlaceOnFloor(saw);
            AddBoundsCollider(saw);

            var sawHighlight = saw.AddComponent<Highlightable>();
            sawHighlight.renderers = saw.GetComponentsInChildren<Renderer>(true);
            var sawPickup = saw.AddComponent<HandSawPickup>();
            sawPickup.highlight = sawHighlight;

            // Deadfall lies in the yard as the firewood source.
            var deadfall = InstantiateModel(
                "SM_Deadfall_01.fbx",
                "SM_Deadfall_01",
                new Vector3(0.90f, 0f, -6.30f),
                Quaternion.Euler(0f, 90f, 0f));
            AddBoundsCollider(deadfall);

            var deadfallStation = deadfall.AddComponent<DeadfallStation>();
            var deadfallHighlight = deadfall.AddComponent<Highlightable>();
            deadfallHighlight.renderers = deadfall.GetComponentsInChildren<Renderer>(true);
            deadfallStation.highlight = deadfallHighlight;

            var sectionList = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in deadfall.transform)
                if (child.name.StartsWith("Deadfall_Section"))
                    sectionList.Add(child);
            sectionList.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            deadfallStation.sections = sectionList.ToArray();
            deadfallStation.chunksLeft = sectionList.Count;

            // Hidden template: the station clones it for every sawn chunk.
            DestroyIfExists("WoodChunkTemplate");
            var template = InstantiateModel(
                "SM_WoodChunk_01.fbx", "WoodChunkTemplate",
                new Vector3(0f, -5f, 0f), Quaternion.identity);
            AddBoundsCollider(template);
            var templateHighlight = template.AddComponent<Highlightable>();
            templateHighlight.renderers = template.GetComponentsInChildren<Renderer>(true);
            var templatePickup = template.AddComponent<WoodChunkPickup>();
            templatePickup.highlight = templateHighlight;
            template.SetActive(false);
            deadfallStation.chunkTemplate = template;

            // Axe resting on the chopping stump: handle on the floor, head on top.
            // The head centre sits half a head above the stump so the blade rests
            // on the surface instead of sinking into it.
            var horizontal = new Vector3(0.30f, 0f, 0.954f).normalized;
            var stumpTop = new Vector3(-0.72f, 0.30f, 1.88f);
            var basePos = stumpTop - Vector3.up * 0.30f - horizontal * 0.687f;
            var toHead = (stumpTop - basePos).normalized;
            var axe = InstantiateModel(
                "SM_WoodAxe_01.fbx",
                "SM_WoodAxe_01",
                basePos,
                Quaternion.LookRotation(toHead, Vector3.up));
            AddBoundsCollider(axe);
        }

        private static void EnsureWoodGameplay(StoveController stove, KeroseneLamp lamp)
        {
            var player = GameObject.Find("Player");
            if (player == null)
                return;

            var hands = player.GetComponent<PlayerHands>();
            if (hands == null)
                hands = player.AddComponent<PlayerHands>();

            // Axe pickup on the chopping tool.
            var axe = GameObject.Find("SM_WoodAxe_01");
            if (axe != null)
            {
                var pickup = axe.GetComponent<AxePickup>();
                if (pickup == null)
                    pickup = axe.AddComponent<AxePickup>();
                var highlight = axe.GetComponent<Highlightable>();
                if (highlight == null)
                    highlight = axe.AddComponent<Highlightable>();
                highlight.renderers = axe.GetComponentsInChildren<Renderer>(true);
                pickup.highlight = highlight;
            }

            // Starting stack of bucks by the stump: two for the first fire,
            // the rest are sawn off the deadfall in the yard.
            DestroyAll("WoodChunk");
            var spots = new[]
            {
                (pos: new Vector3(-0.62f, 0f, 1.36f), yaw: 0f),
                (pos: new Vector3(-0.43f, 0f, 1.36f), yaw: 2f),
            };
            foreach (var spot in spots)
            {
                var chunk = InstantiateModel(
                    "SM_WoodChunk_01.fbx", "WoodChunk", spot.pos,
                    Quaternion.Euler(0f, spot.yaw, 0f));
                AddBoundsCollider(chunk);

                var highlight = chunk.AddComponent<Highlightable>();
                highlight.renderers = chunk.GetComponentsInChildren<Renderer>(true);
                var pickup = chunk.AddComponent<WoodChunkPickup>();
                pickup.highlight = highlight;
            }

            // The rack stores dry logs. Its stump is a separate chopping station,
            // so the rack collider is trimmed to leave the stump free.
            FirewoodRack store = null;
            var firewood = GameObject.Find("SM_FirewoodRack_01");
            if (firewood != null)
            {
                var rackBounds = GetBounds(firewood);
                rackBounds.max = new Vector3(-0.88f, rackBounds.max.y, rackBounds.max.z);
                AddBoundsCollider(firewood, rackBounds);

                DestroyIfExists("ChoppingStump");
                var stump = new GameObject("ChoppingStump");
                stump.transform.position = new Vector3(-0.72f, 0.125f, 1.88f);
                var stumpBox = stump.AddComponent<BoxCollider>();
                stumpBox.size = new Vector3(0.30f, 0.25f, 0.30f);
                stump.AddComponent<ChoppingBlock>();

                var storeComponent = firewood.GetComponent<FirewoodRack>();
                if (storeComponent == null)
                    storeComponent = firewood.AddComponent<FirewoodRack>();
                store = storeComponent;
                var stock = new System.Collections.Generic.List<Transform>();
                foreach (Transform child in firewood.transform)
                    if (child.name.StartsWith("SM_FirewoodRack_Log"))
                        stock.Add(child);
                stock.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                store.Setup(stock);

                var highlight = firewood.GetComponent<Highlightable>();
                if (highlight == null)
                    highlight = firewood.AddComponent<Highlightable>();
                highlight.renderers = firewood.GetComponentsInChildren<Renderer>(true);
                store.highlight = highlight;
            }

            // Fuel is loaded through the fire door; nothing sits on the cook plate.
            DestroyIfExists("StoveFuelPoint");

            var hud = player.GetComponent<WoodHud>();
            if (hud == null)
                hud = player.AddComponent<WoodHud>();
            hud.hands = hands;
            hud.rack = store;
            hud.stove = stove;
            hud.lamp = lamp;
            hud.radio = GameObject.Find("SM_RadioKarat_01")?.GetComponent<FieldRadio>();
            hud.clock = GameObject.Find("GameManager")?.GetComponent<TimeAndWeatherSystem>();
            hud.interaction = player.GetComponent<InteractionSystem>();
            hud.survival = player.GetComponent<SurvivalSystem>();
            hud.thermo = player.GetComponent<ThermoregulationSystem>();
            hud.meteo = player.GetComponent<MeteoParts>();
            hud.toolWear = player.GetComponent<ToolWear>();
        }

        private static void EnsureWaterProps(StoveController stove)
        {
            DestroyIfExists("SM_Bucket_01");
            DestroyIfExists("SM_Pot_01");
            DestroyIfExists("Snowdrift");
            DestroyIfExists("StovePlateAnchor");

            // Bucket on the floor, right of the stove.
            var bucketGo = InstantiateModel(
                "SM_Bucket_01.fbx",
                "SM_Bucket_01",
                new Vector3(0.66f, 0f, 0.30f),
                Quaternion.identity);
            PlaceOnFloor(bucketGo);
            AddBoundsCollider(bucketGo);

            // Where the bucket stands on the plate: left burner.
            var plateGo = new GameObject("StovePlateAnchor");
            plateGo.transform.position = new Vector3(-0.148f, 0.958f, -0.095f);
            var plateBox = plateGo.AddComponent<BoxCollider>();
            plateBox.center = new Vector3(0f, 0.09f, 0f);
            plateBox.size = new Vector3(0.34f, 0.18f, 0.34f);

            var bucket = bucketGo.AddComponent<Bucket>();
            bucket.stove = stove;
            bucket.plateAnchor = plateGo.transform;
            bucket.snowMesh = bucketGo.transform.Find("Bucket_Snow");
            bucket.waterMesh = bucketGo.transform.Find("Bucket_Water");

            var plate = plateGo.AddComponent<StovePlate>();
            plate.stove = stove;
            plate.bucket = bucket;

            // Cast-iron pot on the right burner, next to the bucket.
            var potGo = InstantiateModel(
                "SM_Pot_01.fbx", "SM_Pot_01",
                new Vector3(0.152f, 0.958f, -0.095f),
                Quaternion.identity);
            AddBoundsCollider(potGo);
            var potHighlight = potGo.AddComponent<Highlightable>();
            potHighlight.renderers = potGo.GetComponentsInChildren<Renderer>(true);
            var pot = potGo.AddComponent<Pot>();
            pot.stove = stove;
            pot.bucket = bucket;
            pot.highlight = potHighlight;
            pot.lidOpenAngle = 65f;
            pot.lid = potGo.transform.Find("Pot_Lid");

            // Snow drift by the door, until the exterior exists.
            var drift = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            drift.name = "Snowdrift";
            drift.transform.position = new Vector3(2.00f, 0.0f, -5.60f);
            drift.transform.rotation = Quaternion.Euler(0f, 24f, 0f);
            drift.transform.localScale = new Vector3(1.20f, 0.34f, 0.90f);

            // Placeholder drift: lumpy sphere so it does not read as a ball.
            var filter = drift.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                var mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
                var verts = mesh.vertices;
                for (int i = 0; i < verts.Length; i++)
                {
                    var v = verts[i];
                    float n = Mathf.PerlinNoise(v.x * 3.1f + 7f, v.z * 3.1f + 2f);
                    verts[i] = new Vector3(
                        v.x * (0.92f + n * 0.22f),
                        v.y * (0.80f + n * 0.45f),
                        v.z * (0.92f + n * 0.22f));
                }
                mesh.vertices = verts;
                mesh.RecalculateNormals();
                filter.sharedMesh = mesh;
            }
            var driftRenderer = drift.GetComponent<Renderer>();
            if (driftRenderer != null)
                driftRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/_Project/Art/Materials/Mat_Snow.mat");
            var snowdrift = drift.AddComponent<Snowdrift>();
            snowdrift.bucket = bucket;

            var hud = GameObject.Find("Player")?.GetComponent<WoodHud>();
            if (hud != null)
                hud.bucket = bucket;
        }

        private static void EnsureStoveFirebox(StoveController stove)
        {
            // The brick body has no colliders, so without these the firebox
            // throat would be reachable from above, behind or from the sides.
            CreateBlocker("StoveBody_Lower", new Vector3(0f, 0.200f, 0f), new Vector3(0.638f, 0.400f, 0.850f));
            CreateBlocker("StoveBody_Upper", new Vector3(0f, 0.857f, 0f), new Vector3(0.638f, 0.085f, 0.850f));
            CreateBlocker("StoveBody_Left", new Vector3(-0.262f, 0.607f, 0f), new Vector3(0.114f, 0.415f, 0.850f));
            CreateBlocker("StoveBody_Right", new Vector3(0.262f, 0.607f, 0f), new Vector3(0.114f, 0.415f, 0.850f));
            CreateBlocker("StoveBody_Back", new Vector3(0f, 0.607f, 0.312f), new Vector3(0.638f, 0.415f, 0.225f));

            // Firebox throat: only reachable through the open fire door.
            DestroyIfExists("StoveFirebox");
            var fireboxGo = new GameObject("StoveFirebox");
            fireboxGo.transform.position = new Vector3(0f, 0.570f, -0.330f);
            var fireboxBox = fireboxGo.AddComponent<BoxCollider>();
            fireboxBox.size = new Vector3(0.320f, 0.320f, 0.140f);
            var firebox = fireboxGo.AddComponent<FireboxInteraction>();
            firebox.stove = stove;

            // One log prop per fuel slot, visible through the open door.
            DestroyAll("StoveLogs");
            var holder = new GameObject("StoveLogs");
            var spots = new[]
            {
                new Vector3(-0.09f, 0.400f, 0.02f),
                new Vector3(0.09f, 0.400f, -0.02f),
                new Vector3(-0.06f, 0.520f, 0.06f),
                new Vector3(0.06f, 0.520f, -0.06f),
            };
            var logs = new GameObject[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                var log = InstantiateModel(
                    "SM_BirchLog_01.fbx", "StoveLog_" + i, spots[i], Quaternion.identity);
                log.transform.SetParent(holder.transform, true);
                log.SetActive(false);
                logs[i] = log;
            }

            var display = holder.AddComponent<StoveLogDisplay>();
            display.stove = stove;
            display.logs = logs;
        }

        private static void EnsureAshpitCoals(StoveController stove)
        {
            var stoveGo = GameObject.Find("SM_RangerStove_01");
            if (stoveGo == null)
                return;

            var drawer = stoveGo.transform.Find("Stove_AshpitDrawer");
            if (drawer == null)
                return;

            var coalMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_Coal.mat");
            if (coalMaterial == null)
            {
                Debug.LogWarning("Mat_Coal не найден: запустите CordonSetup.");
                return;
            }

            DestroyAll("AshpitCoals");
            var holder = new GameObject("AshpitCoals");
            holder.transform.SetParent(drawer, true);

            var field = holder.AddComponent<AshpitCoalField>();
            field.stove = stove;
            field.coalMaterial = coalMaterial;
        }

        private static void CreateBlocker(string name, Vector3 position, Vector3 size)
        {
            DestroyIfExists(name);
            var go = new GameObject(name);
            go.transform.position = position;
            go.AddComponent<BoxCollider>().size = size;
        }

        private static void DestroyAll(string name)
        {
            foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(
                         FindObjectsInactive.Include))
            {
                if (go == null || go.name != name)
                    continue;
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static FieldRadio EnsureRadio()
        {
            var radioGo = GameObject.Find("SM_RadioKarat_01");
            if (radioGo == null)
                return null;

            var radio = radioGo.GetComponent<FieldRadio>();
            if (radio == null)
                radio = radioGo.AddComponent<FieldRadio>();

            radio.transmission =
                "…Карат-2Н, приём… Метеопост на гребне молчит. " +
                "Частота усадьбы — четыре и восемь. Ремень и свеча — " +
                "в закладке у квартального столба. Солярка и предохранители — дальше.";

            DestroyIfExists("RadioTuneZone");
            DestroyIfExists("RadioVolumeZone");

            var bounds = GetBounds(radioGo);
            var knob1 = radioGo.transform.Find("Radio_Knob_01");
            var knob2 = radioGo.transform.Find("Radio_Knob_02");

            // Panel normal: the average knob offset cancels their sideways spread.
            Vector3 front = Vector3.forward;
            if (knob1 != null && knob2 != null)
            {
                front = (knob1.position + knob2.position) * 0.5f - bounds.center;
                front.y = 0f;
                if (front.sqrMagnitude < 0.0001f)
                    front = Vector3.forward;
                front.Normalize();
            }

            CreateKnobZone("RadioTuneZone", radio, knob1, front, true);
            CreateKnobZone("RadioVolumeZone", radio, knob2, front, false);
            return radio;
        }

        private static void CreateKnobZone(
            string name, FieldRadio radio, Transform knob, Vector3 front, bool tuning)
        {
            if (knob == null)
                return;

            var zone = new GameObject(name);
            zone.transform.position = knob.position + front * 0.045f;
            var box = zone.AddComponent<BoxCollider>();
            box.size = Vector3.one * 0.055f;

            var drag = zone.AddComponent<RadioKnob>();
            drag.radio = radio;
            drag.knob = knob;
            drag.isTuning = tuning;
        }

        private static void EnsureRadioBatteries(FieldRadio radio)
        {
            DestroyAll("SM_RadioBattery_01");
            var spots = new[]
            {
                new Vector3(-1.20f, 1.090f, -2.49f),
                new Vector3(-1.62f, 0.76f, -1.02f),
            };

            foreach (var spot in spots)
            {
                var battery = InstantiateModel(
                    "SM_RadioBattery_01.fbx", "SM_RadioBattery_01", spot,
                    Quaternion.identity);
                AddBoundsCollider(battery);

                var highlight = battery.AddComponent<Highlightable>();
                highlight.renderers = battery.GetComponentsInChildren<Renderer>(true);

                var pickup = battery.AddComponent<RadioBatteryPickup>();
                pickup.radio = radio;
                pickup.highlight = highlight;
            }
        }

        private static KeroseneLamp EnsureLamp()
        {
            var lampGo = GameObject.Find("SM_KeroseneLamp_01");
            if (lampGo == null)
                return null;

            DestroyIfExists("LampFlame");
            DestroyIfExists("LampLight");

            Vector3 burner = lampGo.transform.position + Vector3.up * 0.20f;

            var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "LampFlame";
            var flameCollider = flame.GetComponent<Collider>();
            if (flameCollider != null)
                UnityEngine.Object.DestroyImmediate(flameCollider);
            flame.transform.position = burner;
            flame.transform.localScale = Vector3.one * 0.018f;
            var flameRenderer = flame.GetComponent<Renderer>();
            if (flameRenderer != null)
            {
                var flameMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/_Project/Art/Materials/Mat_Flame.mat");
                if (flameMaterial != null)
                    flameRenderer.sharedMaterial = flameMaterial;
                flameRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            flame.SetActive(false);

            // The lamp globe becomes real glass so the flame shows through it.
            var lampRenderer = lampGo.GetComponentInChildren<Renderer>();
            if (lampRenderer != null)
            {
                var clearGlass = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/_Project/Art/Materials/Mat_LampGlass.mat");
                if (clearGlass != null)
                {
                    var parts = lampRenderer.sharedMaterials;
                    for (int i = 0; i < parts.Length; i++)
                        if (parts[i] != null && parts[i].name.Contains("Glass"))
                            parts[i] = clearGlass;
                    lampRenderer.sharedMaterials = parts;
                }
            }

            var lightGo = new GameObject("LampLight");
            lightGo.transform.position = burner + Vector3.up * 0.02f;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.76f, 0.48f);
            light.range = 4.5f;
            light.intensity = 1.1f;
            light.shadows = LightShadows.None;
            light.enabled = false;

            var lamp = lampGo.GetComponent<KeroseneLamp>();
            if (lamp == null)
                lamp = lampGo.AddComponent<KeroseneLamp>();
            lamp.flameLight = light;
            lamp.flame = flame.transform;
            lamp.body = lampGo.GetComponentInChildren<Renderer>();
            lamp.baseIntensity = 1.1f;
            lamp.fuel = 1f;
            lamp.lit = false;
            return lamp;
        }

        private static void EnsureCanister(KeroseneLamp lamp)
        {
            DestroyIfExists("SM_FuelCanister_01");

            var canister = InstantiateModel(
                "SM_FuelCanister_01.fbx",
                "SM_FuelCanister_01",
                new Vector3(1.62f, 0f, 1.90f),
                Quaternion.Euler(0f, -25f, 0f));
            PlaceOnFloor(canister);
            AddBoundsCollider(canister);

            var highlight = canister.AddComponent<Highlightable>();
            highlight.renderers = canister.GetComponentsInChildren<Renderer>(true);

            var can = canister.AddComponent<FuelCanister>();
            can.lamp = lamp;
            can.highlight = highlight;
        }

        private static void EnsureRoom()
        {
            var back = GameObject.Find("BackWall");
            if (back != null)
            {
                back.transform.position = new Vector3(0f, 1.5f, 2.2f);
                back.transform.localScale = new Vector3(4.4f, 3f, 0.12f);
            }

            var left = GameObject.Find("SideWall");
            if (left != null)
            {
                left.transform.position = new Vector3(-2.2f, 1.5f, 0f);
                left.transform.localScale = new Vector3(0.12f, 3f, 4.4f);
            }

            var right = GameObject.Find("RightWall");
            if (right == null)
            {
                right = GameObject.CreatePrimitive(PrimitiveType.Cube);
                right.name = "RightWall";
            }
            right.transform.position = new Vector3(2.2f, 1.5f, 0f);
            right.transform.localScale = new Vector3(0.12f, 3f, 4.4f);

            var wallMaterial = back != null
                ? back.GetComponent<Renderer>().sharedMaterial
                : left != null
                    ? left.GetComponent<Renderer>().sharedMaterial
                    : null;

            // The cabin is a log izba: give walls a warm wood tone.
            var woodMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_WeatheredWood.mat");
            if (woodMat != null)
                wallMaterial = woodMat;

            if (back != null && wallMaterial != null)
                back.GetComponent<Renderer>().sharedMaterial = wallMaterial;
            if (left != null && wallMaterial != null)
                left.GetComponent<Renderer>().sharedMaterial = wallMaterial;
            if (right != null && wallMaterial != null)
                right.GetComponent<Renderer>().sharedMaterial = wallMaterial;

            BuildFrontWall(wallMaterial);
            BuildRoof(wallMaterial);

            // The scene fill light used to leak through the new roof; let the
            // shadows do their job instead of lighting the interior from above.
            var fill = GameObject.Find("CoolFill");
            if (fill != null)
            {
                var fillLight = fill.GetComponent<Light>();
                if (fillLight != null)
                    fillLight.shadows = LightShadows.Soft;
            }
        }

        /// <summary>Front wall with a doorway (x 0.42..1.42) and a window.</summary>
        private static void BuildFrontWall(Material material)
        {
            // Clear the old segments so repeated runs stay idempotent.
            foreach (var name in new[]
                     {
                         "FrontWall_Left", "FrontWall_Sill", "FrontWall_Head",
                         "FrontWall_Middle", "FrontWall_DoorHead", "FrontWall_Right",
                         "FrontWindow_Glass", "FrontWindow_Top", "FrontWindow_Bottom",
                         "FrontWindow_Left", "FrontWindow_Right",
                         "FrontDoor_JambL", "FrontDoor_JambR", "FrontDoor_Lintel",
                     })
                DestroyIfExists(name);

            const float z = -2.2f;
            const float depth = 0.12f;

            BuildBox("FrontWall_Left", new Vector3(-1.875f, 1.5f, z),
                new Vector3(0.65f, 3f, depth), material);
            BuildBox("FrontWall_Sill", new Vector3(-1.0f, 0.525f, z),
                new Vector3(1.10f, 1.05f, depth), material);
            BuildBox("FrontWall_Head", new Vector3(-1.0f, 2.575f, z),
                new Vector3(1.10f, 0.85f, depth), material);
            BuildBox("FrontWall_Middle", new Vector3(-0.015f, 1.5f, z),
                new Vector3(0.87f, 3f, depth), material);
            BuildBox("FrontWall_DoorHead", new Vector3(0.92f, 2.55f, z),
                new Vector3(1.00f, 0.90f, depth), material);
            BuildBox("FrontWall_Right", new Vector3(1.81f, 1.5f, z),
                new Vector3(0.78f, 3f, depth), material);

            // Window: frame, glass and a light sill.
            var glass = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_ClearGlass.mat");
            var wood = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_WeatheredWood.mat");
            BuildBox("FrontWindow_Glass", new Vector3(-1.0f, 1.60f, z),
                new Vector3(1.06f, 1.06f, 0.03f), glass, false);
            BuildBox("FrontWindow_Top", new Vector3(-1.0f, 2.145f, z),
                new Vector3(1.14f, 0.07f, 0.16f), wood);
            BuildBox("FrontWindow_Bottom", new Vector3(-1.0f, 1.055f, z),
                new Vector3(1.14f, 0.07f, 0.16f), wood);
            BuildBox("FrontWindow_Left", new Vector3(-1.57f, 1.60f, z),
                new Vector3(0.07f, 1.16f, 0.16f), wood);
            BuildBox("FrontWindow_Right", new Vector3(-0.43f, 1.60f, z),
                new Vector3(0.07f, 1.16f, 0.16f), wood);

            // Door frame.
            BuildBox("FrontDoor_JambL", new Vector3(0.39f, 1.05f, z),
                new Vector3(0.06f, 2.10f, 0.16f), wood);
            BuildBox("FrontDoor_JambR", new Vector3(1.45f, 1.05f, z),
                new Vector3(0.06f, 2.10f, 0.16f), wood);
            BuildBox("FrontDoor_Lintel", new Vector3(0.92f, 2.13f, z),
                new Vector3(1.12f, 0.08f, 0.16f), wood);
        }

        private static void BuildRoof(Material material)
        {
            DestroyIfExists("CabinRoof");
            DestroyIfExists("CabinRoofSnow");
            var wood = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_WeatheredWood.mat");
            BuildBox("CabinRoof", new Vector3(0f, 3.08f, 0f),
                new Vector3(5.0f, 0.16f, 5.0f), wood != null ? wood : material);

            // Snow on the cabin roof, matching the shed and the forest.
            var snow = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_Snow.mat");
            BuildBox("CabinRoofSnow", new Vector3(0f, 3.17f, 0f),
                new Vector3(5.08f, 0.05f, 5.08f), snow, collider: false);
        }

        private static GameObject BuildBox(
            string name, Vector3 center, Vector3 size, Material material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = center;
            go.transform.localScale = size;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && material != null)
                renderer.sharedMaterial = material;
            if (!collider)
            {
                var box = go.GetComponent<Collider>();
                if (box != null)
                    UnityEngine.Object.DestroyImmediate(box);
            }
            return go;
        }

        private static void EnsureDoor()
        {
            DestroyIfExists("SM_CabinDoor_01");

            var door = InstantiateModel(
                "SM_CabinDoor_01.fbx",
                "SM_CabinDoor_01",
                new Vector3(0.425f, 0f, -2.19f),
                Quaternion.identity);
            AddBoundsCollider(door);

            var cabinDoor = door.AddComponent<CabinDoor>();
            cabinDoor.openAngle = -95f;
            cabinDoor.swingSeconds = 0.8f;

            // Threshold and architrave make the leaf sit in the casing.
            var wood = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_WeatheredWood.mat");
            DestroyIfExists("FrontDoor_Threshold");
            BuildBox("FrontDoor_Threshold", new Vector3(0.92f, 0.02f, -2.20f),
                new Vector3(1.14f, 0.04f, 0.20f), wood);
            foreach (var name in new[]
                     {
                         "FrontDoor_ArchitraveL", "FrontDoor_ArchitraveR",
                         "FrontDoor_ArchitraveTop",
                     })
                DestroyIfExists(name);
            BuildBox("FrontDoor_ArchitraveL", new Vector3(0.355f, 1.09f, -2.125f),
                new Vector3(0.09f, 2.18f, 0.03f), wood);
            BuildBox("FrontDoor_ArchitraveR", new Vector3(1.485f, 1.09f, -2.125f),
                new Vector3(0.09f, 2.18f, 0.03f), wood);
            BuildBox("FrontDoor_ArchitraveTop", new Vector3(0.92f, 2.14f, -2.125f),
                new Vector3(1.22f, 0.10f, 0.03f), wood);
        }

        private static void EnsureYard()
        {
            foreach (var name in new[]
                     {
                         "YardSnow", "YardPath", "YardPorch", "YardThermometer",
                         "YardLimit_N", "YardLimit_S", "YardLimit_E", "YardLimit_W",
                     })
                DestroyIfExists(name);

            var snowMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_Snow.mat");
            var pathMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_PackedSnow.mat");
            var wood = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_WeatheredWood.mat");

            var snow = GameObject.CreatePrimitive(PrimitiveType.Plane);
            snow.name = "YardSnow";
            snow.transform.position = new Vector3(0f, -0.01f, 0f);
            snow.transform.localScale = new Vector3(16f, 1f, 16f);
            if (snowMat != null)
                snow.GetComponent<Renderer>().sharedMaterial = snowMat;

            var path = GameObject.CreatePrimitive(PrimitiveType.Cube);
            path.name = "YardPath";
            path.transform.position = new Vector3(0.46f, 0.004f, -4.95f);
            path.transform.localScale = new Vector3(1.3f, 0.012f, 4.7f);
            path.transform.rotation = Quaternion.Euler(0f, 11.5f, 0f);
            if (pathMat != null)
                path.GetComponent<Renderer>().sharedMaterial = pathMat;
            var pathCollider = path.GetComponent<Collider>();
            if (pathCollider != null)
                UnityEngine.Object.DestroyImmediate(pathCollider);

            BuildBox("YardPorch", new Vector3(0.92f, 0.03f, -2.64f),
                new Vector3(1.7f, 0.12f, 0.95f), wood);

            var thermometer = InstantiateModel(
                "SM_WallThermometer_01.fbx",
                "YardThermometer",
                new Vector3(1.75f, 1.55f, -2.30f),
                Quaternion.identity);
            AddBoundsCollider(thermometer);

            CreateLimit("YardLimit_N", new Vector3(0f, 1.5f, 38.9f), new Vector3(78f, 3f, 0.2f));
            CreateLimit("YardLimit_S", new Vector3(0f, 1.5f, -38.9f), new Vector3(78f, 3f, 0.2f));
            CreateLimit("YardLimit_E", new Vector3(38.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 78f));
            CreateLimit("YardLimit_W", new Vector3(-38.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 78f));
        }

        private static void CreateLimit(string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
        }

        private static void EnsureFence()
        {
            DestroyAll("SM_FenceSegment_01");
            DestroyIfExists("SM_Gate_01");

            // Front line at z = -7.2 with the gate in the middle; the yard now
            // runs east to the shed.
            PlaceFence(new Vector3(-1.85f, 0f, -7.2f), 0f);
            PlaceFence(new Vector3(1.85f, 0f, -7.2f), 0f);
            PlaceFence(new Vector3(4.35f, 0f, -7.2f), 0f);
            PlaceFence(new Vector3(5.85f, 0f, -7.2f), 0f);

            // West side at x = -3.1, east side behind the shed at x = 6.9.
            for (int i = 0; i < 2; i++)
            {
                float z = -3.45f - i * 2.5f;
                PlaceFence(new Vector3(-3.1f, 0f, z), 90f);
                PlaceFence(new Vector3(6.9f, 0f, z), 90f);
            }

            var gate = InstantiateModel(
                "SM_Gate_01.fbx",
                "SM_Gate_01",
                new Vector3(-0.6f, 0f, -7.2f),
                Quaternion.identity);
            AddBoundsCollider(gate);

            var yardGate = gate.AddComponent<CabinDoor>();
            yardGate.openAngle = 100f;
            yardGate.swingSeconds = 0.7f;
            yardGate.label = "Калитка";
        }

        private static void EnsureHares()
        {
            DestroyAll("HareSpawner");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                ModelRoot + "/SM_Hare_01.fbx");
            if (prefab == null)
                return;

            var go = new GameObject("HareSpawner");
            var spawner = go.AddComponent<HareSpawner>();
            spawner.harePrefab = prefab;
            foreach (var carcass in UnityEngine.Object.FindObjectsByType<HareCarcass>(
                         FindObjectsInactive.Include))
            {
                if (carcass.gameObject.name == "HareCarcassTemplate")
                {
                    spawner.carcassTemplate = carcass.gameObject;
                    break;
                }
            }
            spawner.maxHares = 2;
            spawner.respawnMin = 60f;
            spawner.respawnMax = 120f;

            var spots = new[]
            {
                new Vector3(-6.50f, 0.02f, -16.00f),
                new Vector3(2.00f, 0.02f, -20.50f),
            };

            var points = new Transform[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                var point = new GameObject("HareSpawn_" + (i + 1));
                point.transform.SetParent(go.transform, false);
                point.transform.position = spots[i];
                points[i] = point.transform;
            }

            spawner.spawnPoints = points;
        }

        private static void EnsureWolf()
        {
            DestroyIfExists("WolfSpawner");
            DestroyIfExists("WolfDen");
            DestroyIfExists("WolfDen_Deadfall");
            DestroyIfExists("WolfDen_Snag");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                ModelRoot + "/SM_Wolf_01.fbx");
            if (prefab == null)
                return;

            var den = new GameObject("WolfDen");
            den.transform.position = new Vector3(13.4f, 0f, -18.0f);

            // A fallen trunk and a snag mark the lair at the eastern tree line.
            var deadfall = InstantiateModel(
                "SM_Deadfall_01.fbx", "WolfDen_Deadfall",
                new Vector3(13.0f, 0f, -16.8f),
                Quaternion.Euler(0f, 20f, 0f));
            AddBoundsCollider(deadfall);

            var snag = InstantiateModel(
                "SM_DeadTree_01.fbx", "WolfDen_Snag",
                new Vector3(15.4f, 0f, -19.8f),
                Quaternion.Euler(0f, 110f, 0f));
            AddBoundsCollider(snag);

            var spawnerGo = new GameObject("WolfSpawner");
            var spawner = spawnerGo.AddComponent<WolfSpawner>();
            spawner.wolfPrefab = prefab;
            spawner.den = den.transform;
            spawner.spawnHour = 19f;
            spawner.despawnHour = 6f;
            spawner.firstSpawnDelay = 18f;

            var spots = new[]
            {
                new Vector3(8.5f, 0f, -11.5f),
                new Vector3(15.0f, 0f, -13.0f),
                new Vector3(16.0f, 0f, -18.0f),
                new Vector3(10.0f, 0f, -17.0f),
            };

            var points = new Transform[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                var point = new GameObject("WolfPatrol_" + (i + 1));
                point.transform.SetParent(spawnerGo.transform, false);
                point.transform.position = spots[i];
                points[i] = point.transform;
            }

            spawner.patrolPoints = points;
        }

        private static void EnsureSnares()
        {
            DestroyAll("SM_SnareLoop_01");
            DestroyAll("SnareMarker");
            // The template is inactive, so GameObject.Find cannot see it; clean
            // every clone to stop old templates piling up between rebuilds.
            foreach (var old in UnityEngine.Object.FindObjectsByType<HareCarcass>(
                         FindObjectsInactive.Include))
            {
                if (old.gameObject.name.StartsWith("HareCarcassTemplate"))
                    UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            var wood = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_RoughWood.mat");

            // Hidden template: a successful snare clones it onto the trail.
            var template = InstantiateModel(
                "SM_HareCarcass_01.fbx", "HareCarcassTemplate",
                new Vector3(0f, -5f, 0f), Quaternion.identity);
            AddBoundsCollider(template);
            var templateHighlight = template.AddComponent<Highlightable>();
            templateHighlight.renderers = template.GetComponentsInChildren<Renderer>(true);
            var templateCarcass = template.AddComponent<HareCarcass>();
            templateCarcass.highlight = templateHighlight;
            template.SetActive(false);

            var spots = new[]
            {
                new Vector3(-5.60f, 0f, -10.60f),
                new Vector3(3.60f, 0f, -17.60f),
                new Vector3(-3.20f, 0f, -15.40f),
            };

            for (int i = 0; i < spots.Length; i++)
            {
                var spot = spots[i];
                var snareGo = InstantiateModel(
                    "SM_SnareLoop_01.fbx", "SM_SnareLoop_01",
                    spot, Quaternion.Euler(0f, 20f + i * 55f, 0f));
                AddBoundsCollider(snareGo);

                var highlight = snareGo.AddComponent<Highlightable>();
                highlight.renderers = snareGo.GetComponentsInChildren<Renderer>(true);

                var catchPoint = new GameObject("SnareCatchPoint_" + (i + 1));
                catchPoint.transform.position = spot + new Vector3(0f, 0.06f, 0f);

                var snare = snareGo.AddComponent<SnareTrap>();
                snare.highlight = highlight;
                snare.carcassTemplate = template;
                snare.catchPoint = catchPoint.transform;

                // Two crossed twigs mark the trail at a distance.
                for (int t = 0; t < 2; t++)
                {
                    var twig = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    twig.name = "SnareMarker";
                    twig.transform.position = spot + new Vector3(
                        t == 0 ? -0.18f : 0.18f, 0.23f, -0.15f);
                    twig.transform.localScale = new Vector3(0.020f, 0.46f, 0.020f);
                    twig.transform.rotation = Quaternion.Euler(
                        t == 0 ? 12f : -10f, 0f, t == 0 ? 16f : -18f);
                    var twigRenderer = twig.GetComponent<Renderer>();
                    if (wood != null)
                        twigRenderer.sharedMaterial = wood;
                    var twigCollider = twig.GetComponent<Collider>();
                    if (twigCollider != null)
                        UnityEngine.Object.DestroyImmediate(twigCollider);
                }
            }
        }

        private static void EnsureShed()
        {
            DestroyIfExists("SM_Shed_01");
            DestroyAll("SM_Workbench_01");
            DestroyAll("SM_Vise_01");
            DestroyAll("SM_GrindingWheel_01");
            DestroyIfExists("ShedPath");

            var packedSnow = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_PackedSnow.mat");

            var shed = InstantiateModel(
                "SM_Shed_01.fbx", "SM_Shed_01",
                new Vector3(4.85f, 0f, -4.20f),
                Quaternion.Euler(0f, 90f, 0f));

            // The shed is hollow: a mesh collider keeps the doorway open instead
            // of sealing the whole building with one box.
            var meshFilter = shed.GetComponentInChildren<MeshFilter>();
            if (meshFilter != null)
            {
                var meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = meshFilter.sharedMesh;
            }

            var bench = InstantiateModel(
                "SM_Workbench_01.fbx", "SM_Workbench_01",
                new Vector3(6.02f, 0.04f, -4.20f),
                Quaternion.Euler(0f, 90f, 0f));
            AddBoundsCollider(bench);

            var vise = InstantiateModel(
                "SM_Vise_01.fbx", "SM_Vise_01",
                new Vector3(5.95f, 0.94f, -4.90f),
                Quaternion.Euler(0f, 90f, 0f));
            AddBoundsCollider(vise);

            var wheel = InstantiateModel(
                "SM_GrindingWheel_01.fbx", "SM_GrindingWheel_01",
                new Vector3(5.95f, 0.94f, -3.65f),
                Quaternion.Euler(0f, 90f, 0f));
            AddBoundsCollider(wheel);
            var wheelHighlight = wheel.AddComponent<Highlightable>();
            wheelHighlight.renderers = wheel.GetComponentsInChildren<Renderer>(true);
            var grinder = wheel.AddComponent<GrindingWheel>();
            grinder.highlight = wheelHighlight;

            // Packed path from the porch to the shed doorway.
            BuildPackedPath("ShedPath",
                new Vector3(1.15f, 0.004f, -2.85f),
                new Vector3(2.95f, 0.004f, -4.15f),
                0.90f, packedSnow);
        }

        private static void EnsureMeteo()
        {
            DestroyIfExists("MeteoGeneratorShed");
            DestroyIfExists("MeteoPath");
            DestroyIfExists("MeteoFuelCanister");
            DestroyAll("SM_DieselGenerator_01");

            var packedSnow = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_PackedSnow.mat");

            // Clear a small site beyond the tree line.
            var site = new Vector3(3.0f, 0f, -30.0f);
            foreach (var tree in UnityEngine.Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Exclude))
            {
                if (tree == null)
                    continue;

                if (!tree.name.StartsWith("SM_Spruce") &&
                    !tree.name.StartsWith("SM_DeadTree"))
                    continue;

                Vector3 delta = tree.position - site;
                delta.y = 0f;
                if (delta.magnitude <= 6f)
                    UnityEngine.Object.DestroyImmediate(tree.gameObject);
            }

            if (packedSnow != null)
            {
                BuildPackedPath(
                    "MeteoPath",
                    new Vector3(2.60f, 0.004f, -15.6f),
                    new Vector3(3.00f, 0.004f, -28.0f),
                    1.2f, packedSnow);
            }

            var shed = InstantiateModel(
                "SM_Shed_01.fbx", "MeteoGeneratorShed",
                new Vector3(3.20f, 0f, -30.0f),
                Quaternion.Euler(0f, 180f, 0f));

            // The shed is hollow: a mesh collider keeps the doorway open.
            var shedMesh = shed.GetComponentInChildren<MeshFilter>();
            if (shedMesh != null)
            {
                var collider = shedMesh.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = shedMesh.sharedMesh;
            }

            var genGo = InstantiateModel(
                "SM_DieselGenerator_01.fbx", "SM_DieselGenerator_01",
                new Vector3(3.20f, 0.04f, -30.65f),
                Quaternion.Euler(0f, 180f, 0f));
            AddBoundsCollider(genGo);

            var genHighlight = genGo.AddComponent<Highlightable>();
            genHighlight.renderers = genGo.GetComponentsInChildren<Renderer>(true);

            var generator = genGo.AddComponent<GeneratorController>();
            generator.flywheel = genGo.transform.Find("Generator_Flywheel");
            generator.highlight = genHighlight;

            var fuel = InstantiateModel(
                "SM_FuelCanister_01.fbx", "MeteoFuelCanister",
                new Vector3(2.18f, 0.04f, -30.10f),
                Quaternion.Euler(0f, 20f, 0f));
            AddBoundsCollider(fuel);

            var fuelHighlight = fuel.AddComponent<Highlightable>();
            fuelHighlight.renderers = fuel.GetComponentsInChildren<Renderer>(true);
            var pickup = fuel.AddComponent<MeteoPartPickup>();
            pickup.part = MeteoPart.Fuel;
            pickup.label = "канистра с соляркой";
            pickup.highlight = fuelHighlight;

            // Radio desk: a workbench against the east wall.
            DestroyIfExists("MeteoRadioBench");
            DestroyAll("SM_Transmitter_01");
            DestroyAll("SM_FuseBlock_01");
            DestroyIfExists("TransmitterTuneZone");

            var bench = InstantiateModel(
                "SM_Workbench_01.fbx", "MeteoRadioBench",
                new Vector3(4.15f, 0.04f, -30.10f),
                Quaternion.Euler(0f, 90f, 0f));
            bench.transform.localScale = Vector3.one * 0.75f;
            AddBoundsCollider(bench);

            var transmitterGo = InstantiateModel(
                "SM_Transmitter_01.fbx", "SM_Transmitter_01",
                new Vector3(4.15f, 0.965f, -30.20f),
                Quaternion.Euler(0f, 90f, 0f));
            AddBoundsCollider(transmitterGo);

            var txHighlight = transmitterGo.AddComponent<Highlightable>();
            txHighlight.renderers = transmitterGo.GetComponentsInChildren<Renderer>(true);
            var transmitter = transmitterGo.AddComponent<TransmitterController>();
            transmitter.highlight = txHighlight;
            transmitter.switchLever = transmitterGo.transform.Find("Transmitter_Switch");

            var fuses = InstantiateModel(
                "SM_FuseBlock_01.fbx", "SM_FuseBlock_01",
                new Vector3(4.15f, 0.965f, -29.70f),
                Quaternion.Euler(0f, 90f, 0f));
            AddBoundsCollider(fuses);

            var fuseHighlight = fuses.AddComponent<Highlightable>();
            fuseHighlight.renderers = fuses.GetComponentsInChildren<Renderer>(true);
            var fusePickup = fuses.AddComponent<MeteoPartPickup>();
            fusePickup.part = MeteoPart.Fuses;
            fusePickup.label = "блок предохранителей";
            fusePickup.highlight = fuseHighlight;

            var knob = transmitterGo.transform.Find("Transmitter_Knob_01");
            if (knob != null)
            {
                var zone = new GameObject("TransmitterTuneZone");
                var bounds = GetBounds(transmitterGo);
                Vector3 front = knob.position - bounds.center;
                front.y = 0f;
                if (front.sqrMagnitude < 0.0001f)
                    front = transmitterGo.transform.forward;
                front.Normalize();

                zone.transform.position = knob.position + front * 0.045f;
                var zoneBox = zone.AddComponent<BoxCollider>();
                zoneBox.size = Vector3.one * 0.055f;

                var tuning = zone.AddComponent<TransmitterTuning>();
                tuning.transmitter = transmitter;
                tuning.knob = knob;
            }

            // Antenna mast outside the shed, with a feed cable to the transmitter.
            DestroyAll("SM_AntennaMast_01");
            DestroyAll("AntennaFeed");
            DestroyIfExists("AntennaBase");

            var mast = InstantiateModel(
                "SM_AntennaMast_01.fbx", "SM_AntennaMast_01",
                new Vector3(7.20f, 0f, -33.00f),
                Quaternion.identity);

            var mastHighlight = mast.AddComponent<Highlightable>();
            mastHighlight.renderers = mast.GetComponentsInChildren<Renderer>(true);

            var baseCollider = new GameObject("AntennaBase");
            baseCollider.transform.SetParent(mast.transform, true);
            baseCollider.transform.position = mast.transform.position + Vector3.up * 0.40f;
            var baseBox = baseCollider.AddComponent<BoxCollider>();
            baseBox.size = new Vector3(0.80f, 0.80f, 0.80f);

            var feedGo = new GameObject("AntennaFeed");
            var line = feedGo.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.startWidth = 0.022f;
            line.endWidth = 0.022f;
            line.startColor = new Color(0.05f, 0.05f, 0.05f);
            line.endColor = new Color(0.05f, 0.05f, 0.05f);
            line.SetPosition(0, new Vector3(7.18f, 0.35f, -32.98f));
            line.SetPosition(1, new Vector3(4.20f, 1.00f, -30.20f));
            var rubber = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_Rubber.mat");
            if (rubber != null)
                line.sharedMaterial = rubber;
            feedGo.SetActive(false);

            var antenna = mast.AddComponent<AntennaMast>();
            antenna.transmitter = transmitter;
            antenna.feed = feedGo;
            antenna.highlight = mastHighlight;

            // Final signal fire and its small wood pile.
            DestroyAll("MeteoSignalFire");
            DestroyAll("MeteoFireWood");

            var signalFire = InstantiateModel(
                "SM_Bonfire_01.fbx", "MeteoSignalFire",
                new Vector3(5.40f, 0f, -31.80f),
                Quaternion.Euler(0f, 25f, 0f));
            AddBoundsCollider(signalFire);

            var fireHighlight = signalFire.AddComponent<Highlightable>();
            fireHighlight.renderers = signalFire.GetComponentsInChildren<Renderer>(true);
            var fire = signalFire.AddComponent<SignalFire>();
            fire.highlight = fireHighlight;
            fire.rescueSeconds = 45f;

            var woodSpots = new[]
            {
                new Vector3(5.00f, 0f, -31.35f),
                new Vector3(5.78f, 0f, -31.45f),
                new Vector3(5.55f, 0f, -32.20f),
            };
            for (int i = 0; i < woodSpots.Length; i++)
            {
                InstantiateModel(
                    "SM_WoodChunk_01.fbx", "MeteoFireWood",
                    woodSpots[i], Quaternion.Euler(0f, 20f + i * 35f, 0f));
            }

            if (GameObject.Find("EndingScreen") == null)
                new GameObject("EndingScreen").AddComponent<EndingScreen>();

            // Meteo station: the main hut west of the generator shed.
            DestroyAll("MeteoWeatherStation");
            DestroyAll("SM_BurzhuykaStove_01");
            DestroyAll("MeteoStationBunk");
            DestroyAll("MeteoStationTable");
            DestroyAll("MeteoStationLamp");
            DestroyAll("StationLight");
            DestroyIfExists("StationThermal");
            DestroyIfExists("StationPath");

            var stationCenter = new Vector3(-1.50f, 0f, -33.50f);
            foreach (var tree in UnityEngine.Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Exclude))
            {
                if (tree == null)
                    continue;

                if (!tree.name.StartsWith("SM_Spruce") &&
                    !tree.name.StartsWith("SM_DeadTree"))
                    continue;

                Vector3 delta = tree.position - stationCenter;
                delta.y = 0f;
                if (delta.magnitude <= 5.5f)
                    UnityEngine.Object.DestroyImmediate(tree.gameObject);
            }

            if (packedSnow != null)
            {
                BuildPackedPath(
                    "StationPath",
                    new Vector3(3.20f, 0.004f, -28.10f),
                    new Vector3(-1.50f, 0.004f, -30.00f),
                    1.0f, packedSnow);
            }

            var station = InstantiateModel(
                "SM_WeatherStation_01.fbx", "MeteoWeatherStation",
                stationCenter, Quaternion.Euler(0f, 180f, 0f));

            var stationMesh = station.GetComponentInChildren<MeshFilter>();
            if (stationMesh != null)
            {
                var shell = stationMesh.gameObject.AddComponent<MeshCollider>();
                shell.sharedMesh = stationMesh.sharedMesh;
            }

            var stationDoor = station.transform.Find("WeatherStation_Door");
            if (stationDoor != null)
            {
                AddBoundsCollider(stationDoor.gameObject);
                var door = stationDoor.gameObject.AddComponent<CabinDoor>();
                door.openAngle = -95f;
                door.label = "Дверь метеостанции";
            }

            var stationBunk = InstantiateModel(
                "SM_Bunk_01.fbx", "MeteoStationBunk",
                new Vector3(-3.00f, 0.04f, -35.10f),
                Quaternion.identity);
            AddBoundsCollider(stationBunk);
            var bunkHighlight = stationBunk.AddComponent<Highlightable>();
            bunkHighlight.renderers = stationBunk.GetComponentsInChildren<Renderer>(true);

            var burzhuykaGo = InstantiateModel(
                "SM_BurzhuykaStove_01.fbx", "SM_BurzhuykaStove_01",
                new Vector3(-0.25f, 0.04f, -35.00f),
                Quaternion.identity);
            AddBoundsCollider(burzhuykaGo);
            var burzhuykaHighlight = burzhuykaGo.AddComponent<Highlightable>();
            burzhuykaHighlight.renderers = burzhuykaGo.GetComponentsInChildren<Renderer>(true);
            var burzhuyka = burzhuykaGo.AddComponent<BurzhuykaStove>();
            burzhuyka.highlight = burzhuykaHighlight;

            var stationBunkComponent = stationBunk.AddComponent<Bunk>();
            stationBunkComponent.stove = null;
            stationBunkComponent.burzhuyka = burzhuyka;
            stationBunkComponent.highlight = bunkHighlight;

            var stationTable = InstantiateModel(
                "SM_WoodenTable_01.fbx", "MeteoStationTable",
                new Vector3(0.20f, 0.04f, -33.70f),
                Quaternion.Euler(0f, 90f, 0f));
            AddBoundsCollider(stationTable);

            var stationLamp = InstantiateModel(
                "SM_KeroseneLamp_01.fbx", "MeteoStationLamp",
                new Vector3(0.20f, 0.80f, -33.70f),
                Quaternion.identity);
            AddBoundsCollider(stationLamp);

            DestroyIfExists("StationLampLight");
            var lampLightGo = new GameObject("StationLampLight");
            lampLightGo.transform.position = new Vector3(0.20f, 1.05f, -33.70f);
            var lampLight = lampLightGo.AddComponent<Light>();
            lampLight.type = LightType.Point;
            lampLight.color = new Color(1f, 0.78f, 0.52f);
            lampLight.range = 4.0f;
            lampLight.intensity = 0.35f;
            lampLight.shadows = LightShadows.None;

            var thermalGo = new GameObject("StationThermal");
            thermalGo.transform.position = new Vector3(-1.50f, 1.40f, -33.50f);
            var thermalBox = thermalGo.AddComponent<BoxCollider>();
            thermalBox.isTrigger = true;
            thermalBox.size = new Vector3(4.20f, 2.60f, 5.20f);
            var thermal = thermalGo.AddComponent<ThermalZone>();
            thermal.burzhuyka = burzhuyka;

            var stationLightGo = new GameObject("StationLight");
            stationLightGo.transform.position = new Vector3(-0.10f, 2.30f, -33.50f);
            var stationLight = stationLightGo.AddComponent<Light>();
            stationLight.type = LightType.Point;
            stationLight.color = new Color(1f, 0.78f, 0.55f);
            stationLight.range = 7f;
            stationLight.intensity = 0.55f;
            stationLight.shadows = LightShadows.None;

            var hud = GameObject.Find("Player")?.GetComponent<WoodHud>();
            if (hud != null)
            {
                hud.generator = generator;
                hud.transmitter = transmitter;
            }
        }

        private static void EnsureForest()
        {            DestroyIfExists("ForestPath_A");
            DestroyIfExists("ForestPath_B");

            DestroyAll("SM_SpruceTall_01");
            DestroyAll("SM_SpruceSmall_01");
            DestroyAll("SM_DeadTree_01");
            DestroyIfExists("SM_QuarterPost_01");
            DestroyIfExists("SM_TrailSign_01");
            DestroyIfExists("SM_Bonfire_01");

            var packedSnow = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_PackedSnow.mat");
            var clearing = new Vector3(0.4f, 0f, -12.5f);
            var rng = new System.Random(2026);

            // Packed path from the gate to the clearing and on to the quarter post.
            BuildPackedPath("ForestPath_A", new Vector3(0.55f, 0.004f, -7.15f),
                new Vector3(0.40f, 0.004f, -11.8f), 1.4f, packedSnow);
            BuildPackedPath("ForestPath_B", new Vector3(0.40f, 0.004f, -11.8f),
                new Vector3(2.60f, 0.004f, -15.6f), 1.2f, packedSnow);

            // Forest belt: keep a clearing in front of the gate and the yard free.
            for (int placed = 0, guard = 0; placed < 24 && guard < 600; guard++)
            {
                var point = RandomPoint(rng, 15f, 30f);
                if (point.magnitude < 13f || Vector3.Distance(point, clearing) < 7.5f)
                    continue;

                float scale = 0.85f + (float)rng.NextDouble() * 0.30f;
                PlaceTree("SM_SpruceTall_01.fbx", "SM_SpruceTall_01", point, rng, scale, true);
                placed++;
            }

            // A dense line of spruces behind the clearing, so the gate looks into
            // a forest and not into an empty field. The path keeps a gap.
            for (int i = 0; i < 14; i++)
            {
                float x = -18f + i * 2.7f + (float)(rng.NextDouble() * 1.6 - 0.8);
                if (Mathf.Abs(x - 2.6f) < 2.4f)
                    continue;

                float z = -19f - 4f * Mathf.Abs(x) / 18f +
                          (float)(rng.NextDouble() * 2.4 - 1.2);
                float scale = 0.95f + (float)rng.NextDouble() * 0.20f;
                PlaceTree("SM_SpruceTall_01.fbx", "SM_SpruceTall_01",
                    new Vector3(x, 0f, z), rng, scale, true);
            }

            // Undergrowth closer to the clearing.
            for (int placed = 0, guard = 0; placed < 10 && guard < 400; guard++)
            {
                var point = RandomPoint(rng, 9f, 16f);
                if (point.magnitude < 9.5f || Vector3.Distance(point, clearing) < 6.5f)
                    continue;

                float scale = 0.80f + (float)rng.NextDouble() * 0.40f;
                PlaceTree("SM_SpruceSmall_01.fbx", "SM_SpruceSmall_01", point, rng, scale, true);
                placed++;
            }

            // Horizon wall: tall spruces without shadows, they only close the view.
            for (int i = 0; i < 18; i++)
            {
                float angle = i * 20f + (float)rng.NextDouble() * 8f;
                float radius = 30f + (float)rng.NextDouble() * 8f;
                var point = new Vector3(
                    Mathf.Sin(angle * Mathf.Deg2Rad) * radius, 0f,
                    Mathf.Cos(angle * Mathf.Deg2Rad) * radius);
                float scale = 0.95f + (float)rng.NextDouble() * 0.25f;
                PlaceTree("SM_SpruceTall_01.fbx", "SM_SpruceTall_01", point, rng, scale, false);
            }

            // Two snags just outside the clearing.
            PlaceTree("SM_DeadTree_01.fbx", "SM_DeadTree_01",
                new Vector3(-6.2f, 0f, -7.8f), rng, 1.0f, true);
            PlaceTree("SM_DeadTree_01.fbx", "SM_DeadTree_01",
                new Vector3(6.0f, 0f, -8.2f), rng, 0.9f, true);

            var post = InstantiateModel(
                "SM_QuarterPost_01.fbx", "SM_QuarterPost_01",
                new Vector3(2.60f, 0f, -15.6f),
                Quaternion.Euler(0f, 12f, 0f));
            AddBoundsCollider(post);

            var sign = InstantiateModel(
                "SM_TrailSign_01.fbx", "SM_TrailSign_01",
                new Vector3(1.55f, 0f, -16.4f),
                Quaternion.Euler(0f, 196f, 0f));
            AddColumnCollider(sign, 0.09f, 2.10f);

            var fire = InstantiateModel(
                "SM_Bonfire_01.fbx", "SM_Bonfire_01",
                new Vector3(-2.8f, 0f, -11.6f),
                Quaternion.Euler(0f, 30f, 0f));
            var fireCollider = fire.AddComponent<BoxCollider>();
            fireCollider.center = new Vector3(0f, 0.15f, 0f);
            fireCollider.size = new Vector3(0.90f, 0.30f, 0.90f);

            // Winter atmosphere: the forest fades into a cold haze.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.016f;
            RenderSettings.fogColor = new Color(0.24f, 0.29f, 0.36f);

            var camera = Camera.main;
            if (camera != null)
                camera.farClipPlane = 150f;
        }

        private static Vector3 RandomPoint(System.Random rng, float minRadius, float maxRadius)
        {
            float angle = (float)rng.NextDouble() * 360f;
            float radius = minRadius + (float)rng.NextDouble() * (maxRadius - minRadius);
            return new Vector3(
                Mathf.Sin(angle * Mathf.Deg2Rad) * radius, 0f,
                Mathf.Cos(angle * Mathf.Deg2Rad) * radius);
        }

        private static void PlaceTree(
            string file, string name, Vector3 position, System.Random rng,
            float scale, bool shadows)
        {
            float yaw = (float)rng.NextDouble() * 360f;
            var tree = InstantiateModel(
                file, name, position, Quaternion.Euler(0f, yaw, 0f));
            tree.transform.localScale = Vector3.one * scale;

            // Trunk collider, not the whole crown: the player walks under branches.
            float trunkRadius = name.Contains("Small") ? 0.14f : 0.30f;
            float trunkHeight = name.Contains("Small") ? 2.0f : 3.4f;
            AddColumnCollider(tree, trunkRadius, trunkHeight);

            if (shadows)
                return;

            foreach (var renderer in tree.GetComponentsInChildren<Renderer>(true))
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Upright capsule in world space, unaffected by the FBX root rotation.</summary>
        private static void AddColumnCollider(GameObject go, float radius, float height)
        {
            var column = new GameObject("TrunkCollider");
            column.transform.SetParent(go.transform, true);
            column.transform.rotation = Quaternion.identity;
            column.transform.position = go.transform.position + Vector3.up * (height * 0.5f);

            var capsule = column.AddComponent<CapsuleCollider>();
            capsule.radius = radius;
            capsule.height = height;
        }

        private static void BuildPackedPath(
            string name, Vector3 from, Vector3 to, float width, Material material)
        {
            var delta = to - from;
            var path = GameObject.CreatePrimitive(PrimitiveType.Cube);
            path.name = name;
            path.transform.position = (from + to) * 0.5f;
            path.transform.localScale = new Vector3(width, 0.012f, delta.magnitude);
            path.transform.rotation = Quaternion.Euler(
                0f, Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg, 0f);
            if (material != null)
                path.GetComponent<Renderer>().sharedMaterial = material;

            var collider = path.GetComponent<Collider>();
            if (collider != null)
                UnityEngine.Object.DestroyImmediate(collider);
        }

        private static void PlaceFence(Vector3 position, float yaw)
        {
            var fence = InstantiateModel(
                "SM_FenceSegment_01.fbx", "SM_FenceSegment_01", position,
                Quaternion.Euler(0f, yaw, 0f));
            AddBoundsCollider(fence);
        }

        private static void EnsureInteriorProps(StoveController stove)
        {
            DestroyIfExists("SM_WoodenTable_01");
            DestroyIfExists("SM_FirewoodRack_01");
            DestroyIfExists("SM_KeroseneLamp_01");
            DestroyIfExists("SM_GunSafe_01");
            DestroyIfExists("SM_RadioKarat_01");
            DestroyIfExists("SM_Bunk_01");

            var table = InstantiateModel(
                "SM_WoodenTable_01.fbx",
                "SM_WoodenTable_01",
                new Vector3(-1.20f, 0f, -0.90f),
                Quaternion.identity);
            AddBoundsCollider(table);

            var rack = InstantiateModel(
                "SM_FirewoodRack_01.fbx",
                "SM_FirewoodRack_01",
                new Vector3(-1.30f, 0f, 1.86f),
                Quaternion.identity);
            // Collider is added in EnsureWoodGameplay: it is trimmed to leave
            // the chopping stump as a separate station.

            var safe = InstantiateModel(
                "SM_GunSafe_01.fbx",
                "SM_GunSafe_01",
                new Vector3(1.95f, 0f, 0.90f),
                Quaternion.Euler(0f, 90f, 0f));
            AddBoundsCollider(safe);

            var lamp = InstantiateModel(
                "SM_KeroseneLamp_01.fbx",
                "SM_KeroseneLamp_01",
                new Vector3(-1.35f, 0.76f, -1.00f),
                Quaternion.identity);
            AddBoundsCollider(lamp);

            var radio = InstantiateModel(
                "SM_RadioKarat_01.fbx",
                "SM_RadioKarat_01",
                new Vector3(-0.95f, 0.76f, -0.75f),
                Quaternion.identity);
            AddBoundsCollider(radio);

            // Bunk against the right wall, head towards the back wall.
            var bunk = InstantiateModel(
                "SM_Bunk_01.fbx",
                "SM_Bunk_01",
                new Vector3(1.69f, 0f, -0.60f),
                Quaternion.Euler(0f, -90f, 0f));
            AddBoundsCollider(bunk);
            var bunkHighlight = bunk.AddComponent<Highlightable>();
            bunkHighlight.renderers = bunk.GetComponentsInChildren<Renderer>(true);
            var bunkStation = bunk.AddComponent<Bunk>();
            bunkStation.stove = stove;
            bunkStation.highlight = bunkHighlight;
        }

        private static void AddBoundsCollider(GameObject go)
        {
            AddBoundsCollider(go, GetBounds(go));
        }

        private static void AddBoundsCollider(GameObject go, Bounds bounds)
        {
            if (bounds.size == Vector3.zero)
                return;

            var colliderGo = new GameObject("Bounds");
            colliderGo.transform.SetParent(go.transform, true);
            colliderGo.transform.position = bounds.center;
            colliderGo.transform.rotation = Quaternion.identity;

            var box = colliderGo.AddComponent<BoxCollider>();
            box.size = bounds.size;
        }

        /// <summary>
        /// A hinged door gets the exact leaf mesh as its collider. The world-space
        /// AABB used for props turns a diagonal door into a fat block that jams
        /// the doorway when the leaf swings open.
        /// </summary>
        private static void AddDoorCollider(GameObject doorGo)
        {
            var filter = doorGo.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
            {
                AddBoundsCollider(doorGo);
                return;
            }

            var mesh = doorGo.GetComponent<MeshCollider>();
            if (mesh == null)
                mesh = doorGo.AddComponent<MeshCollider>();
            mesh.sharedMesh = filter.sharedMesh;
        }

        private static Bounds GetBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.zero);

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static void PlaceOnFloor(GameObject go)
        {
            var bounds = GetBounds(go);
            go.transform.position += new Vector3(0f, -bounds.min.y, 0f);
        }

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null)
                UnityEngine.Object.DestroyImmediate(go);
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
            // Preserve the FBX root's axis-conversion rotation and add the requested world rotation.
            go.transform.rotation = rotation * go.transform.rotation;
            return go;
        }

        private static void EnsureMatchbox()
        {
            var go = InstantiateModel(
                "SM_Matches_01.fbx",
                "SM_Matches_01",
                new Vector3(0.20f, 0.944f, -0.15f),
                Quaternion.identity);

            var collider = go.GetComponent<BoxCollider>();
            if (collider == null)
                collider = go.AddComponent<BoxCollider>();
            // Root local axes after axis bake: X=width, Y=depth, Z=height.
            collider.center = new Vector3(0f, 0f, 0.0085f);
            collider.size = new Vector3(0.052f, 0.037f, 0.017f);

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
            var go = InstantiateModel(
                "SM_InstructionPlate_01.fbx",
                "SM_InstructionPlate_01",
                new Vector3(-0.55f, 1.45f, 2.13f),
                Quaternion.identity);
            FacePaperToRoom(go);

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
        }

        private static void FacePaperToRoom(GameObject plate)
        {
            var meshFilter = plate.GetComponent<MeshFilter>();
            var meshRenderer = plate.GetComponent<MeshRenderer>();
            if (meshFilter == null || meshRenderer == null || meshFilter.sharedMesh == null)
                return;

            var mesh = meshFilter.sharedMesh;
            var materials = meshRenderer.sharedMaterials;
            int paperIndex = -1;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null && materials[i].name == "Mat_Paper")
                {
                    paperIndex = i;
                    break;
                }
            }

            if (paperIndex < 0)
                return;

            var triangles = mesh.GetTriangles(paperIndex);
            if (triangles.Length == 0)
                return;

            Vector3 sum = Vector3.zero;
            foreach (var index in triangles)
                sum += plate.transform.TransformPoint(mesh.vertices[index]);
            var paperCenter = sum / triangles.Length;

            // The cabin interior is toward negative Z: the paper face must be
            // on the room side of the tin body.
            if (paperCenter.z > meshRenderer.bounds.center.z)
                plate.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * plate.transform.rotation;
        }

        private static void EnsurePlateLight(GameObject plate)
        {
            var existing = GameObject.Find("PlateLight");
            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing);

            var bounds = plate.GetComponent<Renderer>().bounds;
            var lightGo = new GameObject("PlateLight");
            lightGo.transform.position = new Vector3(
                bounds.center.x,
                bounds.center.y + 0.12f,
                bounds.min.z - 0.45f);

            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 1.2f;
            light.intensity = 0.35f;
            light.color = new Color(1f, 0.88f, 0.70f, 1f);
            light.shadows = LightShadows.None;
        }

        private static void EnsureInstructionText(GameObject plate)
        {
            var existing = GameObject.Find("InstructionText");
            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing);

            var bounds = plate.GetComponent<Renderer>().bounds;
            var textGo = new GameObject("InstructionText");
            textGo.transform.position = new Vector3(
                bounds.center.x,
                bounds.center.y,
                bounds.min.z - 0.002f);
            textGo.transform.rotation = Quaternion.identity;
            textGo.transform.localScale = Vector3.one * 0.27f;

            var text = textGo.AddComponent<TextMesh>();
            text.fontSize = 64;
            text.characterSize = 0.0105f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(0.03f, 0.03f, 0.03f, 1f);
            text.lineSpacing = 1.1f;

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
            text.text =
                "ПОРЯДОК ТОПКИ\n\n" +
                "1. Открой вьюшку\n" +
                "2. Заложи 1–2 полена\n" +
                "3. Подожги спичкой\n" +
                "4. Приоткрой поддувало\n" +
                "5. На ночь прикрой поддувало";
        }

        private static void EnsureSaveAndSleep()
        {
            var go = GameObject.Find("SaveSystem");
            if (go == null)
                go = new GameObject("SaveSystem");

            if (go.GetComponent<SaveSystem>() == null)
                go.AddComponent<SaveSystem>();
            if (go.GetComponent<SleepFade>() == null)
                go.AddComponent<SleepFade>();
        }

        private static void EnsureFood()
        {
            DestroyAll("SM_CanOfStew_01");
            DestroyIfExists("SM_GrainBag_01");

            // Two cans on the table, one on the gun safe, one on the station table.
            var cans = new[]
            {
                new Vector3(-1.70f, 0.760f, -1.20f),
                new Vector3(1.95f, 1.350f, 0.75f),
                new Vector3(1.98f, 1.350f, 1.00f),
                new Vector3(0.02f, 0.800f, -33.95f),
            };

            var rng = new System.Random(17);
            foreach (var position in cans)
            {
                var can = InstantiateModel(
                    "SM_CanOfStew_01.fbx", "SM_CanOfStew_01", position,
                    Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                AddBoundsCollider(can);

                var highlight = can.AddComponent<Highlightable>();
                highlight.renderers = can.GetComponentsInChildren<Renderer>(true);
                var food = can.AddComponent<FoodItem>();
                food.highlight = highlight;
                food.label = "Банка тушёнки";
            }

            // Sack of grain by the back wall: the base for hot meals later.
            var bag = InstantiateModel(
                "SM_GrainBag_01.fbx", "SM_GrainBag_01",
                new Vector3(0.30f, 0f, 1.95f), Quaternion.Euler(0f, 24f, 0f));
            AddBoundsCollider(bag);
            var bagHighlight = bag.AddComponent<Highlightable>();
            bagHighlight.renderers = bag.GetComponentsInChildren<Renderer>(true);
            var grainBag = bag.AddComponent<GrainBag>();
            grainBag.highlight = bagHighlight;
            grainBag.portions = 4;

            // Hunting knife on the left end of the table.
            DestroyIfExists("SM_FieldKnife_01");
            var knife = InstantiateModel(
                "SM_FieldKnife_01.fbx", "SM_FieldKnife_01",
                new Vector3(-1.78f, 0.760f, -0.95f),
                Quaternion.Euler(0f, 20f, 0f));
            AddBoundsCollider(knife);
            var knifeHighlight = knife.AddComponent<Highlightable>();
            knifeHighlight.renderers = knife.GetComponentsInChildren<Renderer>(true);
            var knifePickup = knife.AddComponent<KnifePickup>();
            knifePickup.highlight = knifeHighlight;
        }

        private static void EnsureExpedition()
        {
            DestroyIfExists("SM_Note_01");
            DestroyIfExists("MeteoCache_Roll");
            DestroyAll("SM_DriveBelt_01");
            DestroyAll("SM_GlowPlug_01");

            var player = GameObject.Find("Player");
            if (player == null)
                return;

            var parts = player.GetComponent<MeteoParts>();
            if (parts == null)
                parts = player.AddComponent<MeteoParts>();

            // Stepanovich's note on the table: the first objective without a quest marker.
            var note = InstantiateModel(
                "SM_Note_01.fbx", "SM_Note_01",
                new Vector3(-0.58f, 0.761f, -0.66f),
                Quaternion.Euler(0f, 12f, 0f));
            var noteBounds = GetBounds(note);
            noteBounds.Expand(new Vector3(0.035f, 0.035f, 0.035f));
            AddBoundsCollider(note, noteBounds);
            // A flat note sits inside the table's own box collider. Lift its
            // interaction box a few centimetres so the crosshair can find it.
            var noteBox = note.transform.Find("Bounds")?.GetComponent<BoxCollider>();
            if (noteBox != null)
            {
                noteBox.size = new Vector3(0.18f, 0.08f, 0.24f);
                noteBox.transform.position = new Vector3(
                    note.transform.position.x, 0.80f, note.transform.position.z);
            }

            var noteHighlight = note.AddComponent<Highlightable>();
            noteHighlight.renderers = note.GetComponentsInChildren<Renderer>(true);
            var readable = note.AddComponent<ReadableInteraction>();
            readable.title = "Записка Степановича";
            readable.body =
                "Алексей, я ушёл к метеопосту, но на гребень не полез — метель.\n\n" +
                "Ремень привода и свечу накаливания оставил в закладке у квартального " +
                "столба, под указателем. Солярку и предохранители ищи сам.\n\n" +
                "Рация сядет к утру. Если не вернусь — добирайся сам.\n\n" +
                "И не ходи ночью: у бурелома волк.";
            readable.highlight = noteHighlight;
            readable.showOverlay = true;

            // The cache itself: a tool roll, the drive belt and the glow plug.
            var roll = InstantiateModel(
                "SM_ToolRoll_01.fbx", "MeteoCache_Roll",
                new Vector3(1.90f, 0f, -16.05f),
                Quaternion.Euler(0f, 25f, 0f));
            AddBoundsCollider(roll);

            var belt = InstantiateModel(
                "SM_DriveBelt_01.fbx", "SM_DriveBelt_01",
                new Vector3(2.15f, 0.025f, -16.28f),
                Quaternion.Euler(0f, 15f, 0f));
            AddPartPickup(belt, parts, MeteoPart.DriveBelt, "ремень привода");

            var plug = InstantiateModel(
                "SM_GlowPlug_01.fbx", "SM_GlowPlug_01",
                new Vector3(1.72f, 0.090f, -15.98f),
                Quaternion.Euler(0f, 10f, 0f));
            AddPartPickup(plug, parts, MeteoPart.GlowPlug, "свеча накаливания");
        }

        private static void EnsureJournalAndMap()
        {
            DestroyIfExists("SM_Journal_01");
            DestroyIfExists("SM_MapClipboard_01");

            var player = GameObject.Find("Player");
            if (player != null && player.GetComponent<MapHud>() == null)
                player.AddComponent<MapHud>();

            // The journal lies beside the note on the cabin table.
            var journal = InstantiateModel(
                "SM_Journal_01.fbx", "SM_Journal_01",
                new Vector3(-0.63f, 0.761f, -1.05f),
                Quaternion.Euler(0f, -18f, 0f));
            AddReadableCollider(journal, new Vector3(0.24f, 0.10f, 0.29f));

            var journalHighlight = journal.AddComponent<Highlightable>();
            journalHighlight.renderers = journal.GetComponentsInChildren<Renderer>(true);
            var journalReadable = journal.AddComponent<ReadableInteraction>();
            journalReadable.title = "Журнал лесных обходов";
            journalReadable.body =
                "Квартал 7, ноябрь.\n\n" +
                "Снег за ночь — по колено. До квартального столба дошёл, дальше не пробился.\n\n" +
                "Метеопост на юге, за просекой: аппаратная, мачта, дизель. Солярка — в канистре " +
                "у сарая, предохранители — в аппаратной. Без ремня и свечи дизель не крутить.\n\n" +
                "За буреломом, на востоке — вышка. Дорогу я расчистил; один не ходи: волк.\n\n" +
                "У ручья в квартале 16 — землянка. Печь там цела, крупа в жестяной банке. " +
                "Дверь подперта изнутри, не ломай.\n\n" +
                "В квартале 14 — лабаз на сваях. Крупа и патроны внутри; лестница снимается. " +
                "Дверцу не ломай.\n\n" +
                "На делянке за метеопостом — брошенный трактор. У штабеля я оставил солярку, " +
                "патроны и записку. Ночью туда не суйся: волк рядом.\n\n" +
                "И главное: за гребнем волк. Ночью не ходи, костёр без ружья не разжигай.";
            journalReadable.highlight = journalHighlight;
            journalReadable.showOverlay = true;

            // The survey map on the clipboard: hold E to unfold it.
            var map = InstantiateModel(
                "SM_MapClipboard_01.fbx", "SM_MapClipboard_01",
                new Vector3(-1.62f, 0.761f, -0.68f),
                Quaternion.Euler(0f, 8f, 0f));
            AddReadableCollider(map, new Vector3(0.36f, 0.10f, 0.30f));

            var mapHighlight = map.AddComponent<Highlightable>();
            mapHighlight.renderers = map.GetComponentsInChildren<Renderer>(true);
            var board = map.AddComponent<MapBoard>();
            board.highlight = mapHighlight;

            var needle = map.transform.Find("Clipboard_Compass/Clipboard_CompassNeedle");
            if (needle != null && needle.GetComponent<CompassNeedle>() == null)
                needle.gameObject.AddComponent<CompassNeedle>();
        }

        /// <summary>
        /// Collider for a prop lying on the table: the table's own box would
        /// swallow it, so the interaction box is lifted above the tabletop.
        /// </summary>
        private static void AddReadableCollider(GameObject go, Vector3 size, float height = 0.80f)
        {
            var bounds = GetBounds(go);
            bounds.Expand(new Vector3(0.03f, 0.03f, 0.03f));
            AddBoundsCollider(go, bounds);

            var box = go.transform.Find("Bounds")?.GetComponent<BoxCollider>();
            if (box == null)
                return;

            box.size = size;
            box.transform.position = new Vector3(
                go.transform.position.x, height, go.transform.position.z);
        }

        private static void EnsureDugout(FieldRadio radio)
        {
            DestroyIfExists("SM_Dugout_01");
            DestroyIfExists("DugoutPath");
            DestroyIfExists("DugoutCreek");
            DestroyIfExists("DugoutCreekBankA");
            DestroyIfExists("DugoutCreekBankB");

            var site = new Vector3(-5.5f, 0f, -16.5f);
            foreach (var tree in UnityEngine.Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Exclude))
            {
                if (tree == null)
                    continue;
                if (!tree.name.StartsWith("SM_Spruce") &&
                    !tree.name.StartsWith("SM_DeadTree"))
                    continue;

                Vector3 delta = tree.position - site;
                delta.y = 0f;
                if (delta.magnitude <= 6.5f)
                    UnityEngine.Object.DestroyImmediate(tree.gameObject);
            }

            var dugout = InstantiateModel(
                "SM_Dugout_01.fbx", "SM_Dugout_01", site,
                Quaternion.Euler(0f, -90f, 0f));

            var shellFilter = dugout.GetComponent<MeshFilter>();
            if (shellFilter != null && shellFilter.sharedMesh != null)
            {
                var shell = shellFilter.gameObject.AddComponent<MeshCollider>();
                shell.sharedMesh = shellFilter.sharedMesh;
            }

            var doorGo = dugout.transform.Find("Dugout_Door");
            if (doorGo != null)
            {
                AddDoorCollider(doorGo.gameObject);
                var door = doorGo.gameObject.AddComponent<CabinDoor>();
                door.openAngle = -95f;
                door.label = "Дверь землянки";
            }

            // Bunk along the west wall, stove under the chimney, table by the door.
            var bunkGo = InstantiateModel(
                "SM_Bunk_01.fbx", "DugoutBunk",
                new Vector3(-7.30f, 0.04f, -16.50f),
                Quaternion.Euler(0f, 90f, 0f));
            bunkGo.transform.SetParent(dugout.transform, true);
            AddBoundsCollider(bunkGo);

            var bunkHighlight = bunkGo.AddComponent<Highlightable>();
            bunkHighlight.renderers = bunkGo.GetComponentsInChildren<Renderer>(true);

            var burzhuykaGo = InstantiateModel(
                "SM_BurzhuykaStove_01.fbx", "DugoutStove",
                new Vector3(-6.95f, 0.04f, -17.80f),
                Quaternion.Euler(0f, -90f, 0f));
            burzhuykaGo.transform.SetParent(dugout.transform, true);
            AddBoundsCollider(burzhuykaGo);

            var burzhuykaHighlight = burzhuykaGo.AddComponent<Highlightable>();
            burzhuykaHighlight.renderers = burzhuykaGo.GetComponentsInChildren<Renderer>(true);
            var burzhuyka = burzhuykaGo.AddComponent<BurzhuykaStove>();
            burzhuyka.highlight = burzhuykaHighlight;
            burzhuyka.heatMessage = "В землянке теплеет.";

            var bunk = bunkGo.AddComponent<Bunk>();
            bunk.stove = null;
            bunk.burzhuyka = burzhuyka;
            bunk.highlight = bunkHighlight;

            var tableGo = InstantiateModel(
                "SM_WoodenTable_01.fbx", "DugoutTable",
                new Vector3(-4.35f, 0.04f, -15.30f),
                Quaternion.identity);
            tableGo.transform.SetParent(dugout.transform, true);
            AddBoundsCollider(tableGo);

            var lampGo = InstantiateModel(
                "SM_KeroseneLamp_01.fbx", "DugoutLamp",
                new Vector3(-4.55f, 0.84f, -15.45f),
                Quaternion.identity);
            lampGo.transform.SetParent(dugout.transform, true);
            AddBoundsCollider(lampGo);

            var lampLightGo = new GameObject("DugoutLampLight");
            lampLightGo.transform.SetParent(dugout.transform, true);
            lampLightGo.transform.position = new Vector3(-4.55f, 1.06f, -15.45f);
            var lampLight = lampLightGo.AddComponent<Light>();
            lampLight.type = LightType.Point;
            lampLight.color = new Color(1f, 0.78f, 0.52f);
            lampLight.range = 4.0f;
            lampLight.intensity = 0.45f;
            lampLight.shadows = LightShadows.None;

            var roomLightGo = new GameObject("DugoutRoomLight");
            roomLightGo.transform.SetParent(dugout.transform, true);
            roomLightGo.transform.position = new Vector3(-5.20f, 1.82f, -16.50f);
            var roomLight = roomLightGo.AddComponent<Light>();
            roomLight.type = LightType.Point;
            roomLight.color = new Color(1f, 0.80f, 0.58f);
            roomLight.range = 5.0f;
            roomLight.intensity = 0.55f;
            roomLight.shadows = LightShadows.None;

            var bunkLightGo = new GameObject("DugoutBunkLight");
            bunkLightGo.transform.SetParent(dugout.transform, true);
            bunkLightGo.transform.position = new Vector3(-6.60f, 1.65f, -16.50f);
            var bunkLight = bunkLightGo.AddComponent<Light>();
            bunkLight.type = LightType.Point;
            bunkLight.color = new Color(1f, 0.80f, 0.58f);
            bunkLight.range = 3.2f;
            bunkLight.intensity = 0.25f;
            bunkLight.shadows = LightShadows.None;

            var note = InstantiateModel(
                "SM_Note_01.fbx", "DugoutNote",
                new Vector3(-4.15f, 0.81f, -15.55f),
                Quaternion.Euler(0f, 8f, 0f));
            note.transform.SetParent(dugout.transform, true);
            AddReadableCollider(note, new Vector3(0.22f, 0.10f, 0.28f));

            var noteHighlight = note.AddComponent<Highlightable>();
            noteHighlight.renderers = note.GetComponentsInChildren<Renderer>(true);
            var readable = note.AddComponent<ReadableInteraction>();
            readable.title = "Записка в землянке";
            readable.body =
                "Землянка жива. Печь тянет, дрова сухие.\n\n" +
                "Я ушёл к вышке — вернусь к утру. Если меня не будет, крупу и батарею " +
                "забирай.\n\n" +
                "Дверь подпирай изнутри: ночью тут ходит волк.";
            readable.highlight = noteHighlight;
            readable.showOverlay = true;

            var canGo = InstantiateModel(
                "SM_CanOfStew_01.fbx", "DugoutCan",
                new Vector3(-4.60f, 0.82f, -15.05f),
                Quaternion.Euler(0f, 20f, 0f));
            canGo.transform.SetParent(dugout.transform, true);
            AddBoundsCollider(canGo);

            var canHighlight = canGo.AddComponent<Highlightable>();
            canHighlight.renderers = canGo.GetComponentsInChildren<Renderer>(true);
            var food = canGo.AddComponent<FoodItem>();
            food.highlight = canHighlight;
            food.label = "Банка тушёнки";

            var batteryGo = InstantiateModel(
                "SM_RadioBattery_01.fbx", "DugoutBattery",
                new Vector3(-4.10f, 0.82f, -15.05f),
                Quaternion.identity);
            batteryGo.transform.SetParent(dugout.transform, true);
            AddBoundsCollider(batteryGo);

            var batteryHighlight = batteryGo.AddComponent<Highlightable>();
            batteryHighlight.renderers = batteryGo.GetComponentsInChildren<Renderer>(true);
            var battery = batteryGo.AddComponent<RadioBatteryPickup>();
            battery.radio = radio;
            battery.highlight = batteryHighlight;

            var grainGo = InstantiateModel(
                "SM_GrainBag_01.fbx", "DugoutGrain",
                new Vector3(-4.95f, 0.04f, -17.95f),
                Quaternion.Euler(0f, 24f, 0f));
            grainGo.transform.SetParent(dugout.transform, true);
            AddBoundsCollider(grainGo);

            var grainHighlight = grainGo.AddComponent<Highlightable>();
            grainHighlight.renderers = grainGo.GetComponentsInChildren<Renderer>(true);
            var grain = grainGo.AddComponent<GrainBag>();
            grain.portions = 5;
            grain.highlight = grainHighlight;

            // Stovepipe from the stove to the ceiling; the asset carries it above the roof.
            var pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe.name = "DugoutStovepipe";
            pipe.transform.SetParent(dugout.transform, true);
            pipe.transform.position = new Vector3(-6.95f, 1.40f, -17.80f);
            pipe.transform.localScale = new Vector3(0.14f, 0.74f, 0.14f);
            var pipeMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_CastIron.mat");
            if (pipeMaterial != null)
                pipe.GetComponent<Renderer>().sharedMaterial = pipeMaterial;
            UnityEngine.Object.DestroyImmediate(pipe.GetComponent<Collider>());

            var thermalGo = new GameObject("DugoutThermal");
            thermalGo.transform.SetParent(dugout.transform, true);
            thermalGo.transform.position = new Vector3(-5.30f, 1.00f, -16.50f);
            var thermalBox = thermalGo.AddComponent<BoxCollider>();
            thermalBox.isTrigger = true;
            thermalBox.size = new Vector3(4.6f, 2.2f, 3.6f);
            var thermal = thermalGo.AddComponent<ThermalZone>();
            thermal.burzhuyka = burzhuyka;

            var packedSnow = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_PackedSnow.mat");
            BuildPackedPath(
                "DugoutPath",
                new Vector3(1.90f, 0.004f, -16.10f),
                new Vector3(-2.90f, 0.004f, -16.95f),
                1.0f, packedSnow);

            // Frozen creek just south of the hut, with snow banks.
            var ice = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_Ice.mat");
            var creek = GameObject.CreatePrimitive(PrimitiveType.Cube);
            creek.name = "DugoutCreek";
            creek.transform.position = new Vector3(-5.80f, 0.006f, -19.90f);
            creek.transform.localScale = new Vector3(6.6f, 0.012f, 0.9f);
            creek.transform.rotation = Quaternion.Euler(0f, 4f, 0f);
            if (ice != null)
                creek.GetComponent<Renderer>().sharedMaterial = ice;
            UnityEngine.Object.DestroyImmediate(creek.GetComponent<Collider>());

            for (int i = 0; i < 2; i++)
            {
                var bank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bank.name = i == 0 ? "DugoutCreekBankA" : "DugoutCreekBankB";
                bank.transform.position = new Vector3(
                    -5.80f, 0.06f, i == 0 ? -19.45f : -20.35f);
                bank.transform.localScale = new Vector3(6.8f, 0.14f, 0.30f);
                var snow = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/_Project/Art/Materials/Mat_Snow.mat");
                if (snow != null)
                    bank.GetComponent<Renderer>().sharedMaterial = snow;
                UnityEngine.Object.DestroyImmediate(bank.GetComponent<Collider>());
            }
        }

        private static void EnsureLoggingCamp()
        {
            DestroyIfExists("LoggingTractor");
            DestroyIfExists("LoggingLogStackA");
            DestroyIfExists("LoggingLogStackB");
            DestroyIfExists("LoggingBarrel");
            DestroyIfExists("LoggingNote");
            DestroyIfExists("LoggingAmmo");
            DestroyIfExists("LoggingCan");
            DestroyIfExists("LoggingToolRoll");
            DestroyIfExists("LoggingPath");
            for (int i = 0; i < 4; i++)
                DestroyIfExists("LoggingChunk" + i);

            var site = new Vector3(16f, 0f, -26f);
            foreach (var tree in UnityEngine.Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Exclude))
            {
                if (tree == null)
                    continue;
                if (!tree.name.StartsWith("SM_Spruce") &&
                    !tree.name.StartsWith("SM_DeadTree"))
                    continue;

                Vector3 delta = tree.position - site;
                delta.y = 0f;
                if (delta.magnitude <= 10.0f)
                    UnityEngine.Object.DestroyImmediate(tree.gameObject);
            }

            var tractor = InstantiateModel(
                "SM_TractorTDT55_01.fbx", "LoggingTractor",
                new Vector3(16.0f, 0f, -26.0f),
                Quaternion.Euler(0f, 28f, 0f));
            foreach (var filter in tractor.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
            }

            var stackA = InstantiateModel(
                "SM_LogStack_01.fbx", "LoggingLogStackA",
                new Vector3(19.8f, 0f, -25.0f),
                Quaternion.Euler(0f, 5f, 0f));
            AddBoundsCollider(stackA);

            var stackB = InstantiateModel(
                "SM_LogStack_01.fbx", "LoggingLogStackB",
                new Vector3(19.5f, 0f, -28.2f),
                Quaternion.Euler(0f, -12f, 0f));
            AddBoundsCollider(stackB);

            var barrel = InstantiateModel(
                "SM_FuelBarrel_01.fbx", "LoggingBarrel",
                new Vector3(12.9f, 0f, -24.2f),
                Quaternion.Euler(0f, 15f, 0f));
            AddBoundsCollider(barrel);

            var note = InstantiateModel(
                "SM_Note_01.fbx", "LoggingNote",
                new Vector3(12.9f, 0.92f, -24.2f),
                Quaternion.Euler(0f, 20f, 0f));
            AddReadableCollider(note, new Vector3(0.24f, 0.10f, 0.28f), 1.02f);

            var noteHighlight = note.AddComponent<Highlightable>();
            noteHighlight.renderers = note.GetComponentsInChildren<Renderer>(true);
            var readable = note.AddComponent<ReadableInteraction>();
            readable.title = "Записка на делянке";
            readable.body =
                "Трактор стоит, но без ремня не завести. Солярку не трогай — она на генератор.\n\n" +
                "Патроны в ящике, тушёнка рядом. Ночью тут волк; уходи засветло.";
            readable.highlight = noteHighlight;
            readable.showOverlay = true;

            var ammo = InstantiateModel(
                "SM_AmmoBox_01.fbx", "LoggingAmmo",
                new Vector3(13.6f, 0.04f, -22.8f),
                Quaternion.Euler(0f, -20f, 0f));
            AddBoundsCollider(ammo);

            var ammoHighlight = ammo.AddComponent<Highlightable>();
            ammoHighlight.renderers = ammo.GetComponentsInChildren<Renderer>(true);
            var ammoBox = ammo.AddComponent<AmmoBox>();
            ammoBox.shells = 4;
            ammoBox.highlight = ammoHighlight;

            var can = InstantiateModel(
                "SM_CanOfStew_01.fbx", "LoggingCan",
                new Vector3(12.7f, 0.04f, -25.2f),
                Quaternion.Euler(0f, 35f, 0f));
            AddBoundsCollider(can);

            var canHighlight = can.AddComponent<Highlightable>();
            canHighlight.renderers = can.GetComponentsInChildren<Renderer>(true);
            var food = can.AddComponent<FoodItem>();
            food.highlight = canHighlight;
            food.label = "Банка тушёнки";

            var roll = InstantiateModel(
                "SM_ToolRoll_01.fbx", "LoggingToolRoll",
                new Vector3(20.9f, 0.04f, -26.6f),
                Quaternion.Euler(0f, 55f, 0f));
            AddBoundsCollider(roll);

            var chunks = new[]
            {
                new Vector3(13.2f, 0.04f, -26.5f),
                new Vector3(13.2f, 0.04f, -28.8f),
                new Vector3(18.9f, 0.04f, -22.5f),
                new Vector3(12.5f, 0.04f, -27.0f),
            };
            for (int i = 0; i < chunks.Length; i++)
            {
                var chunk = InstantiateModel(
                    "SM_WoodChunk_01.fbx", "LoggingChunk" + i,
                    chunks[i], Quaternion.Euler(0f, 20f + i * 40f, 0f));
                AddBoundsCollider(chunk);
            }

            var packedSnow = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_PackedSnow.mat");
            BuildPackedPath(
                "LoggingPath",
                new Vector3(7.6f, 0.004f, -31.2f),
                new Vector3(14.8f, 0.004f, -26.9f),
                1.25f, packedSnow);
        }

        private static void EnsureLabaz()
        {
            DestroyIfExists("SM_Labaz_01");
            DestroyIfExists("LabazPath");
            DestroyIfExists("LabazLadderUp");
            DestroyIfExists("LabazLadderDown");
            DestroyIfExists("LabazLadderTop");
            DestroyIfExists("LabazLadderBottom");
            DestroyIfExists("LabazNote");
            DestroyIfExists("LabazGrain");
            DestroyIfExists("LabazAmmo");
            DestroyIfExists("LabazCan");

            var site = new Vector3(10f, 0f, -12f);
            foreach (var tree in UnityEngine.Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Exclude))
            {
                if (tree == null)
                    continue;
                if (!tree.name.StartsWith("SM_Spruce") &&
                    !tree.name.StartsWith("SM_DeadTree"))
                    continue;

                Vector3 delta = tree.position - site;
                delta.y = 0f;
                if (delta.magnitude <= 5.5f)
                    UnityEngine.Object.DestroyImmediate(tree.gameObject);
            }

            var labaz = InstantiateModel(
                "SM_Labaz_01.fbx", "SM_Labaz_01", site,
                Quaternion.Euler(0f, 45f, 0f));

            var shellFilter = labaz.GetComponent<MeshFilter>();
            if (shellFilter != null && shellFilter.sharedMesh != null)
            {
                var shell = shellFilter.gameObject.AddComponent<MeshCollider>();
                shell.sharedMesh = shellFilter.sharedMesh;
            }

            var doorGo = labaz.transform.Find("Labaz_Door");
            if (doorGo != null)
            {
                AddDoorCollider(doorGo.gameObject);
                var door = doorGo.gameObject.AddComponent<CabinDoor>();
                door.openAngle = -95f;
                door.label = "Дверь лабаза";
            }

            Highlightable ladderHighlight = null;
            var ladderGo = labaz.transform.Find("Labaz_Ladder");
            if (ladderGo != null)
            {
                ladderHighlight = ladderGo.gameObject.AddComponent<Highlightable>();
                ladderHighlight.renderers = ladderGo.GetComponentsInChildren<Renderer>(true);
            }

            var top = new GameObject("LabazLadderTop");
            top.transform.position = new Vector3(9.55f, 1.70f, -12.45f);

            var bottom = new GameObject("LabazLadderBottom");
            bottom.transform.position = new Vector3(9.0f, 0.05f, -13.0f);

            var up = new GameObject("LabazLadderUp");
            up.transform.position = new Vector3(9.05f, 0.95f, -12.95f);
            var upBox = up.AddComponent<BoxCollider>();
            upBox.size = new Vector3(0.70f, 1.80f, 0.50f);
            var upLadder = up.AddComponent<Ladder>();
            upLadder.destination = top.transform;
            upLadder.yaw = 45f;
            upLadder.label = "Подняться";
            upLadder.highlight = ladderHighlight;

            var down = new GameObject("LabazLadderDown");
            down.transform.position = new Vector3(9.20f, 1.90f, -12.80f);
            var downBox = down.AddComponent<BoxCollider>();
            downBox.size = new Vector3(0.60f, 0.40f, 0.50f);
            var downLadder = down.AddComponent<Ladder>();
            downLadder.destination = bottom.transform;
            downLadder.yaw = 45f;
            downLadder.label = "Спуститься";
            downLadder.highlight = ladderHighlight;

            var grain = InstantiateModel(
                "SM_GrainBag_01.fbx", "LabazGrain",
                new Vector3(10.53f, 1.70f, -10.34f),
                Quaternion.Euler(0f, 20f, 0f));
            AddBoundsCollider(grain);
            var grainHighlight = grain.AddComponent<Highlightable>();
            grainHighlight.renderers = grain.GetComponentsInChildren<Renderer>(true);
            var grainBag = grain.AddComponent<GrainBag>();
            grainBag.portions = 4;
            grainBag.highlight = grainHighlight;

            var ammo = InstantiateModel(
                "SM_AmmoBox_01.fbx", "LabazAmmo",
                new Vector3(11.63f, 1.70f, -11.51f),
                Quaternion.Euler(0f, -15f, 0f));
            AddBoundsCollider(ammo);
            var ammoHighlight = ammo.AddComponent<Highlightable>();
            ammoHighlight.renderers = ammo.GetComponentsInChildren<Renderer>(true);
            var ammoBox = ammo.AddComponent<AmmoBox>();
            ammoBox.shells = 3;
            ammoBox.highlight = ammoHighlight;

            var can = InstantiateModel(
                "SM_CanOfStew_01.fbx", "LabazCan",
                new Vector3(11.38f, 1.70f, -10.98f),
                Quaternion.Euler(0f, 30f, 0f));
            AddBoundsCollider(can);
            var canHighlight = can.AddComponent<Highlightable>();
            canHighlight.renderers = can.GetComponentsInChildren<Renderer>(true);
            var food = can.AddComponent<FoodItem>();
            food.highlight = canHighlight;
            food.label = "Банка тушёнки";

            var note = InstantiateModel(
                "SM_Note_01.fbx", "LabazNote",
                new Vector3(11.17f, 1.70f, -10.55f),
                Quaternion.Euler(0f, 55f, 0f));
            AddReadableCollider(note, new Vector3(0.22f, 0.10f, 0.28f), 1.82f);

            var noteHighlight = note.AddComponent<Highlightable>();
            noteHighlight.renderers = note.GetComponentsInChildren<Renderer>(true);
            var readable = note.AddComponent<ReadableInteraction>();
            readable.title = "Записка на лабазе";
            readable.body =
                "Лабаз цел. Крупа и патроны внутри, лестницу не уноси — зимой пригодится.\n\n" +
                "Волк ходит у делянки. Дверцу не ломай: подпираю изнутри.";
            readable.highlight = noteHighlight;
            readable.showOverlay = true;

            var packedSnow = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_PackedSnow.mat");
            BuildPackedPath(
                "LabazPath",
                new Vector3(2.0f, 0.004f, -15.9f),
                new Vector3(8.8f, 0.004f, -13.3f),
                1.0f, packedSnow);
        }

        private static void EnsureFireTower()
        {
            DestroyIfExists("SM_FireTower_01");
            DestroyIfExists("FireTowerPath");
            DestroyIfExists("TowerLODProxy");
            DestroyIfExists("TowerTable");
            DestroyIfExists("TowerBinoculars");
            DestroyIfExists("TowerFlare");
            DestroyIfExists("TowerNote");
            DestroyIfExists("TowerStove");
            DestroyIfExists("TowerStovepipe");
            DestroyIfExists("TowerThermal");
            DestroyIfExists("TowerLight");
            for (int i = 0; i < 5; i++)
            {
                DestroyIfExists("TowerRamp" + i);
                DestroyIfExists("TowerLanding" + i);
                for (int s = 0; s < 24; s++)
                    DestroyIfExists("TowerStep" + i + "_" + s);
            }

            var site = new Vector3(14f, 0f, -2f);
            foreach (var tree in UnityEngine.Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Exclude))
            {
                if (tree == null)
                    continue;
                if (!tree.name.StartsWith("SM_Spruce") &&
                    !tree.name.StartsWith("SM_DeadTree"))
                    continue;

                Vector3 delta = tree.position - site;
                delta.y = 0f;
                if (delta.magnitude <= 8.0f)
                    UnityEngine.Object.DestroyImmediate(tree.gameObject);
            }

            var tower = InstantiateModel(
                "SM_FireTower_01.fbx", "SM_FireTower_01", site,
                Quaternion.Euler(0f, 45f, 0f));

            var shellFilter = tower.GetComponent<MeshFilter>();
            if (shellFilter != null && shellFilter.sharedMesh != null)
            {
                var shell = shellFilter.gameObject.AddComponent<MeshCollider>();
                shell.sharedMesh = shellFilter.sharedMesh;
            }

            var doorGo = tower.transform.Find("Tower_CabinDoor");
            if (doorGo != null)
            {
                AddDoorCollider(doorGo.gameObject);
                var door = doorGo.gameObject.AddComponent<CabinDoor>();
                door.openAngle = -95f;
                door.label = "Дверь вышки";
            }

            // Smooth invisible ramps sit on the step-top envelope. The visible
            // stairs stay decorative: a MeshCollider on the self-overlapping
            // step boxes snags the capsule at every tread.
            var flights = new[]
            {
                (new Vector3(-2.0f, -2.8f, 0.0f), new Vector3(2.0f, -2.8f, 3.8f)),
                (new Vector3(2.8f, -2.0f, 3.8f), new Vector3(2.8f, 2.0f, 7.6f)),
                (new Vector3(2.0f, 2.8f, 7.6f), new Vector3(-2.0f, 2.8f, 11.4f)),
                (new Vector3(-2.8f, 2.0f, 11.4f), new Vector3(-2.8f, -2.0f, 15.2f)),
                (new Vector3(-2.0f, -2.8f, 15.2f), new Vector3(2.0f, -2.8f, 19.0f)),
            };
            for (int i = 0; i < flights.Length; i++)
            {
                AddTowerSteps(tower.transform, "TowerStep" + i + "_",
                    flights[i].Item1, flights[i].Item2);
                if (i < flights.Length - 1)
                {
                    AddTowerLanding(tower.transform, "TowerLanding" + i,
                        flights[i].Item1, flights[i].Item2);
                }
                else
                {
                    // The top landing bridges the last flight to the deck edge.
                    Vector3 end = flights[i].Item2;
                    AddTowerLandingAt(tower.transform, "TowerLanding" + i,
                        new Vector3(end.x + 0.8f, end.y + 0.5f, end.z));
                }
            }

            var table = InstantiateModel(
                "SM_WoodenTable_01.fbx", "TowerTable",
                new Vector3(14.20f, 19.06f, -1.45f),
                Quaternion.Euler(0f, 90f, 0f));
            AddBoundsCollider(table);

            var binoculars = InstantiateModel(
                "SM_Binoculars_01.fbx", "TowerBinoculars",
                new Vector3(14.45f, 19.84f, -1.25f),
                Quaternion.Euler(0f, 25f, 0f));
            AddBoundsCollider(binoculars);

            var flare = InstantiateModel(
                "SM_Flare_01.fbx", "TowerFlare",
                new Vector3(14.05f, 19.84f, -1.65f),
                Quaternion.Euler(0f, -20f, 0f));
            AddBoundsCollider(flare);

            var note = InstantiateModel(
                "SM_Note_01.fbx", "TowerNote",
                new Vector3(13.95f, 19.83f, -1.20f),
                Quaternion.Euler(0f, 40f, 0f));
            AddReadableCollider(note, new Vector3(0.22f, 0.10f, 0.28f), 19.92f);

            var noteHighlight = note.AddComponent<Highlightable>();
            noteHighlight.renderers = note.GetComponentsInChildren<Renderer>(true);
            var readable = note.AddComponent<ReadableInteraction>();
            readable.title = "Журнал наблюдателя";
            readable.body =
                "С вышки видно всё: кордон, метеопост, делянку. Рация сдохла.\n\n" +
                "Если кто придёт — сигналь от костра у аппаратной. Ракета в углу, " +
                "но без ветра её не пустить.";
            readable.highlight = noteHighlight;
            readable.showOverlay = true;

            var stoveGo = InstantiateModel(
                "SM_BurzhuykaStove_01.fbx", "TowerStove",
                new Vector3(14.99f, 19.05f, -2.57f),
                Quaternion.Euler(0f, -45f, 0f));
            AddBoundsCollider(stoveGo);

            var stoveHighlight = stoveGo.AddComponent<Highlightable>();
            stoveHighlight.renderers = stoveGo.GetComponentsInChildren<Renderer>(true);
            var stove = stoveGo.AddComponent<BurzhuykaStove>();
            stove.highlight = stoveHighlight;
            stove.heatMessage = "На вышке теплеет.";

            var pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe.name = "TowerStovepipe";
            pipe.transform.position = new Vector3(14.99f, 20.25f, -2.57f);
            pipe.transform.localScale = new Vector3(0.14f, 1.10f, 0.14f);
            var pipeMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_CastIron.mat");
            if (pipeMaterial != null)
                pipe.GetComponent<Renderer>().sharedMaterial = pipeMaterial;
            UnityEngine.Object.DestroyImmediate(pipe.GetComponent<Collider>());

            var thermalGo = new GameObject("TowerThermal");
            thermalGo.transform.position = new Vector3(14.0f, 20.20f, -2.0f);
            var thermalBox = thermalGo.AddComponent<BoxCollider>();
            thermalBox.isTrigger = true;
            thermalBox.size = new Vector3(2.70f, 2.20f, 2.70f);
            var thermal = thermalGo.AddComponent<ThermalZone>();
            thermal.burzhuyka = stove;

            var lightGo = new GameObject("TowerLight");
            lightGo.transform.position = new Vector3(14.0f, 20.65f, -2.0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.80f, 0.58f);
            light.range = 3.5f;
            light.intensity = 0.40f;
            light.shadows = LightShadows.None;

            // First LOD: the full tower up close, a cheap silhouette from afar.
            var fullRenderers = tower.GetComponentsInChildren<Renderer>(true);
            var proxy = BuildTowerProxy(site);
            var proxyRenderers = proxy.GetComponentsInChildren<Renderer>(true);
            var lodGroup = tower.AddComponent<LODGroup>();
            lodGroup.SetLODs(new[]
            {
                new LOD(0.45f, fullRenderers),
                new LOD(0.10f, proxyRenderers),
                new LOD(0.02f, new Renderer[0]),
            });
            lodGroup.RecalculateBounds();

            var packedSnow = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_PackedSnow.mat");
            BuildPackedPath(
                "FireTowerPath",
                new Vector3(0.9f, 0.004f, -6.3f),
                new Vector3(10.8f, 0.004f, -2.0f),
                1.2f, packedSnow);
        }

        private static Vector3 TowerPoint(Transform tower, Vector3 local)
        {
            return tower.position + new Vector3(
                (local.x + local.y) * 0.70710678f,
                local.z,
                (-local.x + local.y) * 0.70710678f);
        }

        private static void AddTowerSteps(
            Transform tower, string prefix, Vector3 from, Vector3 to)
        {
            // One box per visible step. The 0.16 m rise is well inside the
            // controller's 0.3 m step offset; separate boxes avoid the
            // self-intersecting stair mesh and the slope contact snag.
            const int steps = 24;
            Vector3 flat = new Vector3(to.x - from.x, 0f, to.z - from.z);
            Quaternion rotation = flat.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(flat.normalized, Vector3.up)
                : Quaternion.identity;

            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps;
                Vector3 center = Vector3.Lerp(from, to, t);
                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = prefix + i;
                step.transform.position = TowerPoint(tower, center);
                step.transform.rotation = rotation;
                step.transform.localScale = new Vector3(0.95f, 0.16f, 0.26f);

                var renderer = step.GetComponent<Renderer>();
                if (renderer != null)
                    renderer.enabled = false;
            }
        }

        private static void AddTowerLanding(
            Transform tower, string name, Vector3 from, Vector3 to)
        {
            // A horizontal landing must not hang back over the sloping flight,
            // or its near edge becomes a half-metre wall. Start it at the flight
            // end and extend it forward into the corner.
            Vector3 direction = to - from;
            direction.z = 0f;
            if (direction.sqrMagnitude > 0.0001f)
                direction.Normalize();

            Vector3 center = to + direction * 0.80f;
            center.z += 0.04f;
            var point = TowerPoint(tower, center);
            var landing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            landing.name = name;
            landing.transform.position = point;
            landing.transform.localScale = new Vector3(1.60f, 0.08f, 1.60f);

            var renderer = landing.GetComponent<Renderer>();
            if (renderer != null)
                renderer.enabled = false;
        }

        private static void AddTowerLandingAt(
            Transform tower, string name, Vector3 local)
        {
            local.z += 0.04f;
            var point = TowerPoint(tower, local);
            var landing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            landing.name = name;
            landing.transform.position = point;
            landing.transform.localScale = new Vector3(1.60f, 0.08f, 1.60f);

            var renderer = landing.GetComponent<Renderer>();
            if (renderer != null)
                renderer.enabled = false;
        }

        private static GameObject BuildTowerProxy(Vector3 site)
        {
            var proxy = new GameObject("TowerLODProxy");
            proxy.transform.position = site;
            proxy.transform.rotation = Quaternion.Euler(0f, 45f, 0f);

            var material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Mat_RustedStructuralSteel.mat");

            var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cabin.name = "TowerProxyCabin";
            cabin.transform.SetParent(proxy.transform, false);
            cabin.transform.localPosition = new Vector3(0f, 20.20f, 0f);
            cabin.transform.localScale = new Vector3(3.10f, 2.50f, 3.10f);
            if (material != null)
                cabin.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(cabin.GetComponent<Collider>());

            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f;
                float sy = (i & 2) == 0 ? -1f : 1f;
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = "TowerProxyLeg" + i;
                leg.transform.SetParent(proxy.transform, false);
                leg.transform.localPosition = new Vector3(sx * 1.9f, 9.5f, sy * 1.9f);
                leg.transform.localScale = new Vector3(0.22f, 19.0f, 0.22f);
                if (material != null)
                    leg.GetComponent<Renderer>().sharedMaterial = material;
                UnityEngine.Object.DestroyImmediate(leg.GetComponent<Collider>());
            }

            return proxy;
        }

        private static void AddPartPickup(
            GameObject go, MeteoParts parts, MeteoPart part, string label)
        {
            var bounds = GetBounds(go);
            bounds.Expand(new Vector3(0.05f, 0.05f, 0.05f));
            AddBoundsCollider(go, bounds);

            var highlight = go.AddComponent<Highlightable>();
            highlight.renderers = go.GetComponentsInChildren<Renderer>(true);

            var pickup = go.AddComponent<MeteoPartPickup>();
            pickup.part = part;
            pickup.label = label;
            pickup.highlight = highlight;
        }

        private static void EnsureHunting()
        {
            var player = GameObject.Find("Player");
            var cameraGo = player != null ? player.transform.Find("PlayerCamera") : null;
            if (player == null || cameraGo == null)
                return;

            var hands = player.GetComponent<PlayerHands>();
            var camera = cameraGo.GetComponent<Camera>();
            var interaction = player.GetComponent<InteractionSystem>();
            var movement = player.GetComponent<FirstPersonController>();

            // The safe by the east wall holds the shotgun.
            var safe = GameObject.Find("SM_GunSafe_01");
            if (safe != null)
            {
                var highlight = safe.GetComponent<Highlightable>();
                if (highlight == null)
                    highlight = safe.AddComponent<Highlightable>();
                highlight.renderers = safe.GetComponentsInChildren<Renderer>(true);

                var cabinet = safe.GetComponent<GunSafe>();
                if (cabinet == null)
                    cabinet = safe.AddComponent<GunSafe>();
                cabinet.highlight = highlight;
            }

            // A box of spare shells on top of the safe.
            DestroyIfExists("SM_AmmoBox_01");
            var box = InstantiateModel(
                "SM_AmmoBox_01.fbx",
                "SM_AmmoBox_01",
                new Vector3(1.95f, 1.350f, 1.00f),
                Quaternion.Euler(0f, 90f, 0f));
            AddBoundsCollider(box);

            var boxHighlight = box.AddComponent<Highlightable>();
            boxHighlight.renderers = box.GetComponentsInChildren<Renderer>(true);
            var ammo = box.AddComponent<AmmoBox>();
            ammo.highlight = boxHighlight;
            ammo.shells = 6;

            // First-person shotgun, hidden until the safe is opened.
            var existing = cameraGo.Find("SM_ShotgunIZH27_01");
            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                ModelRoot + "/SM_ShotgunIZH27_01.fbx");
            if (prefab == null)
                return;

            var gun = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            gun.name = "SM_ShotgunIZH27_01";
            gun.transform.SetParent(cameraGo, false);
            gun.transform.localPosition = new Vector3(0.12f, -0.26f, 0.52f);
            gun.transform.localRotation =
                Quaternion.Euler(0f, 176f, 0f) * prefab.transform.localRotation;
            gun.transform.localScale = Vector3.one * 0.9f;

            foreach (var renderer in gun.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            var glow = gun.GetComponent<ViewmodelGlow>();
            if (glow == null)
                glow = gun.AddComponent<ViewmodelGlow>();
            glow.amount = 0.12f;
            SetLayerRecursively(gun, 8);

            var barrels = gun.transform.Find("Shotgun_Barrels");
            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(gun.transform, false);
            muzzle.transform.localPosition =
                MuzzleLocal(gun.transform, barrels, cameraGo.transform);
            muzzle.transform.localRotation = Quaternion.identity;

            var shotgun = gun.GetComponent<ShotgunController>();
            if (shotgun == null)
                shotgun = gun.AddComponent<ShotgunController>();
            shotgun.playerCamera = camera;
            shotgun.movement = movement;
            shotgun.hands = hands;
            shotgun.interaction = interaction;
            shotgun.barrels = barrels;
            shotgun.muzzle = muzzle.transform;
        }

        private static Vector3 MuzzleLocal(Transform gun, Transform barrels, Transform camera)
        {
            if (gun == null || barrels == null || camera == null)
                return new Vector3(0f, -0.815f, -0.161f);

            var filter = barrels.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                return new Vector3(0f, -0.815f, -0.161f);

            Vector3 far = gun.position;
            float best = float.NegativeInfinity;
            foreach (var vertex in filter.sharedMesh.vertices)
            {
                Vector3 world = barrels.TransformPoint(vertex);
                float along = Vector3.Dot(world - gun.position, camera.forward);
                if (along > best)
                {
                    best = along;
                    far = world;
                }
            }

            var local = gun.InverseTransformPoint(far);
            // Side-by-side barrels: the flash belongs between them, not on
            // the rim of whichever tube ends a few millimetres farther.
            local.x = 0f;
            return local;
        }

        private static void EnsureThermalZone(StoveController stove)
        {
            var go = GameObject.Find("CabinThermalZone");
            if (go == null)
                go = new GameObject("CabinThermalZone");

            go.transform.position = new Vector3(0f, 1.5f, 0f);
            var box = go.GetComponent<BoxCollider>();
            if (box == null)
                box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.zero;
            box.size = new Vector3(4.3f, 3f, 4.3f);

            var zone = go.GetComponent<ThermalZone>();
            if (zone == null)
                zone = go.AddComponent<ThermalZone>();
            zone.stove = stove;
        }
    }
}
