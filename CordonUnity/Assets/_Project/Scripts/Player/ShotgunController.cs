using System.Collections;
using Cordon.Core;
using Cordon.WorldObjects;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cordon.Player
{
    /// <summary>
    /// The IZH-27 viewmodel: two chambers, break-action reload, a single
    /// spread hitscan and a carcass for every hare the pellets find.
    /// </summary>
    public class ShotgunController : MonoBehaviour
    {
        [Header("References")]
        public Camera playerCamera;
        public FirstPersonController movement;
        public PlayerHands hands;
        public InteractionSystem interaction;
        public Transform barrels;
        public Transform muzzle;

        [Header("Shot")]
        public float range = 35f;
        public float spreadDegrees = 1.2f;
        public float hareRadius = 0.20f;
        public float alarmRadius = 30f;

        [Header("Reload")]
        public float openAngle = 34f;
        public float openTime = 0.32f;
        public float shellTime = 0.22f;
        public float closeTime = 0.30f;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Quaternion barrelsRest;
        private float recoil;
        private float barrelOpen;
        private float flashTimer;
        private bool reloading;
        private bool visible;
        private Light flash;
        private ParticleSystem smoke;
        private Renderer[] renderers;
        private AudioSource audioSource;
        private static Material impactMaterial;

        public bool Reloading => reloading;

        private void Awake()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;

            if (barrels != null)
                barrelsRest = barrels.localRotation;

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 0.9f;
        }

        private void Start()
        {
            if (hands == null)
                hands = GetComponentInParent<PlayerHands>();
            if (movement == null)
                movement = GetComponentInParent<FirstPersonController>();
            if (interaction == null)
                interaction = GetComponentInParent<InteractionSystem>();
            if (playerCamera == null)
                playerCamera = GetComponentInParent<Camera>();

            BuildMuzzleEffects();
            renderers = GetComponentsInChildren<Renderer>(true);
            SetVisible(hands != null && hands.hasShotgun);
        }

        private void Update()
        {
            if (hands == null)
                return;

            bool shouldShow = hands.hasShotgun;
            if (shouldShow != visible)
                SetVisible(shouldShow);
            if (!shouldShow)
                return;

            TickEffects();

            if (Time.timeScale <= 0f)
                return;

            float dt = Time.deltaTime;
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 5.5f);

            if (reloading)
                return;

            var mouse = Mouse.current;
            var keyboard = Keyboard.current;

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked &&
                mouse.leftButton.wasPressedThisFrame)
            {
                Fire();
            }

            // R belongs to the focused object first (log into the stove, etc.).
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame &&
                (interaction == null || interaction.Current == null))
            {
                Reload();
            }
        }

        private void LateUpdate()
        {
            float bob = 0f;
            if (movement != null && movement.CurrentSpeed > 0.15f)
                bob = Mathf.Sin(Time.time * 8.5f) * 0.0045f *
                      Mathf.Clamp01(movement.CurrentSpeed / 4.2f);

            transform.localPosition = restPosition +
                new Vector3(bob, -Mathf.Abs(bob) * 0.7f, -recoil * 0.065f);
            transform.localRotation = restRotation *
                Quaternion.Euler(-recoil * 7f, 0f, 0f);

            if (barrels != null)
                barrels.localRotation = barrelsRest *
                    Quaternion.Euler(-openAngle * barrelOpen, 0f, 0f);
        }

        private void Fire()
        {
            if (playerCamera == null || hands == null)
                return;

            if (!hands.FireShell())
            {
                Play(SoundBank.Latch, 0.35f);
                Debug.Log("ИЖ-27: пусто — R перезарядить.");
                return;
            }

            recoil = 1f;
            flashTimer = 0.06f;
            if (flash != null)
                flash.intensity = 7f;
            if (smoke != null)
                smoke.Emit(7);
            Play(SoundBank.ShotgunBlast, 0.9f);

            Vector3 origin = playerCamera.transform.position;
            Vector3 direction = playerCamera.transform.forward;
            Vector2 spread = Random.insideUnitCircle * Mathf.Tan(spreadDegrees * Mathf.Deg2Rad);
            direction = (direction +
                         playerCamera.transform.right * spread.x +
                         playerCamera.transform.up * spread.y).normalized;

            float wallDistance = range;
            RaycastHit wallHit = default;
            bool hasWall = false;

            var hits = Physics.RaycastAll(
                origin, direction, range, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.collider == null)
                    continue;
                if (hit.transform.root == playerCamera.transform.root ||
                    hit.transform.IsChildOf(playerCamera.transform.root))
                    continue;
                // Beasts have their own soft hit test; do not let the capsule
                // stop the pellet before that test runs.
                if (hit.collider.GetComponentInParent<HareAI>() != null ||
                    hit.collider.GetComponentInParent<WolfAI>() != null)
                    continue;

                wallDistance = hit.distance;
                wallHit = hit;
                hasWall = true;
                break;
            }

            HareAI target = null;
            float targetDistance = wallDistance;
            var hares = FindObjectsByType<HareAI>(FindObjectsInactive.Exclude);

            foreach (var hare in hares)
            {
                Vector3 to = hare.transform.position + Vector3.up * 0.18f - origin;
                float along = Vector3.Dot(to, direction);
                if (along <= 0f || along >= targetDistance)
                    continue;

                float miss = (to - direction * along).magnitude;
                if (miss > hareRadius)
                    continue;

                target = hare;
                targetDistance = along;
            }

            WolfAI wolfTarget = null;
            var wolves = FindObjectsByType<WolfAI>(FindObjectsInactive.Exclude);
            foreach (var wolf in wolves)
            {
                if (wolf.IsDead)
                    continue;

                Vector3 to = wolf.ShotPoint - origin;
                float along = Vector3.Dot(to, direction);
                if (along <= 0f || along >= targetDistance)
                    continue;

                float miss = (to - direction * along).magnitude;
                if (miss > wolf.ShotRadius)
                    continue;

                wolfTarget = wolf;
                target = null;
                targetDistance = along;
            }

            if (wolfTarget != null)
            {
                wolfTarget.HitByShot(targetDistance);
            }
            else if (target != null)
            {
                target.HitByShot();
            }
            else if (hasWall)
            {
                SpawnImpact(wallHit.point, wallHit.normal);
            }

            // The rest of the warren bolts at the sound, hit or miss.
            foreach (var hare in hares)
            {
                if (hare == null || hare == target)
                    continue;
                if (Vector3.Distance(hare.transform.position, origin) <= alarmRadius)
                    hare.AlarmedByShot();
            }

            foreach (var wolf in wolves)
            {
                if (wolf == null || wolf == wolfTarget || wolf.IsDead)
                    continue;
                if (Vector3.Distance(wolf.transform.position, origin) <= alarmRadius)
                    wolf.AlarmedByShot();
            }
        }

        private void Reload()
        {
            if (reloading)
                return;

            if (hands.shotgunLoaded >= 2)
            {
                Debug.Log("ИЖ-27: заряжен.");
                return;
            }

            if (hands.shells <= 0)
            {
                Play(SoundBank.Latch, 0.35f);
                Debug.Log("ИЖ-27: патронов нет.");
                return;
            }

            StartCoroutine(ReloadRoutine());
        }

        private IEnumerator ReloadRoutine()
        {
            reloading = true;
            Play(SoundBank.ShotgunBreak, 0.55f);
            yield return AnimateBreak(1f, openTime);

            while (hands.shotgunLoaded < 2 && hands.LoadShell())
            {
                Play(SoundBank.Latch, 0.30f);
                yield return new WaitForSeconds(shellTime);
            }

            yield return new WaitForSeconds(0.08f);
            Play(SoundBank.ShotgunBreak, 0.45f);
            yield return AnimateBreak(0f, closeTime);

            barrelOpen = 0f;
            reloading = false;
        }

        private IEnumerator AnimateBreak(float target, float seconds)
        {
            float start = barrelOpen;
            float time = 0f;
            seconds = Mathf.Max(0.01f, seconds);
            while (time < seconds)
            {
                time += Time.deltaTime;
                barrelOpen = Mathf.Lerp(start, target, Mathf.Clamp01(time / seconds));
                yield return null;
            }

            barrelOpen = target;
        }

        private void TickEffects()
        {
            if (flashTimer <= 0f)
                return;

            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f && flash != null)
                flash.intensity = 0f;
        }

        private void SetVisible(bool show)
        {
            visible = show;
            if (renderers == null)
                return;

            foreach (var renderer in renderers)
            {
                if (renderer != null)
                    renderer.enabled = show;
            }

            if (flash != null)
            {
                flash.enabled = show;
                if (!show)
                    flash.intensity = 0f;
            }
        }

        private void Play(AudioClip clip, float volume)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip, volume);
        }

        private void BuildMuzzleEffects()
        {
            if (muzzle == null)
                return;

            var lightGo = new GameObject("MuzzleFlash");
            lightGo.transform.SetParent(muzzle, false);
            flash = lightGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.68f, 0.30f);
            flash.range = 7f;
            flash.intensity = 0f;
            flash.shadows = LightShadows.None;
            flash.enabled = false;

            var smokeGo = new GameObject("MuzzleSmoke");
            smokeGo.transform.SetParent(muzzle, false);
            // Emit along the camera's forward, not the mesh's local axes.
            var forward = playerCamera != null ? playerCamera.transform.forward : transform.forward;
            var up = playerCamera != null ? playerCamera.transform.up : Vector3.up;
            smokeGo.transform.rotation = Quaternion.LookRotation(forward, up);

            smoke = smokeGo.AddComponent<ParticleSystem>();
            var main = smoke.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 0.55f;
            main.startSpeed = 1.6f;
            main.startSize = 0.06f;
            main.startColor = new Color(0.85f, 0.85f, 0.82f, 0.55f);
            main.maxParticles = 30;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = smoke.emission;
            emission.enabled = false;

            var shape = smoke.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.015f;

            var renderer = smokeGo.GetComponent<ParticleSystemRenderer>();
            renderer.material = ImpactMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
        }

        private void SpawnImpact(Vector3 point, Vector3 normal)
        {
            var go = new GameObject("ShotImpact");
            go.transform.position = point;
            go.transform.rotation = Quaternion.LookRotation(normal);

            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 0.45f;
            main.startSpeed = 1.1f;
            main.startSize = 0.045f;
            main.startColor = new Color(0.92f, 0.95f, 1f, 0.75f);
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = system.emission;
            emission.enabled = false;

            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.03f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = ImpactMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            system.Emit(12);
            Destroy(go, 1.4f);
        }

        private static Material ImpactMaterial()
        {
            if (impactMaterial != null)
                return impactMaterial;

            impactMaterial = ParticleKit.UnlitMaterial(
                "M_ShotPuff", new Color(0.92f, 0.95f, 1f, 0.8f));
            return impactMaterial;
        }
    }
}
