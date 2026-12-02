using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cordon.Core
{
    /// <summary>
    /// Procedural audio bank. Every clip is generated once, cached, and shared,
    /// so the prototype needs no audio assets. Replacing a clip with a real
    /// recording later only touches this file.
    /// </summary>
    public static class SoundBank
    {
        public const float MasterVolume = 0.8f;

        private const int Rate = 22050;
        private static readonly Dictionary<string, AudioClip> Cache =
            new Dictionary<string, AudioClip>();

        // ---------------------------------------------------------------- wind

        public static AudioClip Wind => Get("wind", BuildWind);

        // --------------------------------------------------------------- fire

        public static AudioClip FireCrackle => Get("fire", BuildCrackle);

        // ---------------------------------------------------------- footsteps

        public static AudioClip StepSnow(int variant) =>
            Get("step_snow_" + variant,
                () => BuildStep(3100 + variant, 0.16f, 0.16f, 0f, 0.60f));

        public static AudioClip StepPacked(int variant) =>
            Get("step_packed_" + variant,
                () => BuildStep(4100 + variant, 0.13f, 0.42f, 0f, 0.70f));

        public static AudioClip StepWood(int variant) =>
            Get("step_wood_" + variant,
                () => BuildStep(5100 + variant, 0.17f, 0.30f, 95f, 0.75f));

        // ------------------------------------------------------------- impact

        public static AudioClip Chop => Get("chop", () => BuildThud(155f, 0.24f, 0.95f));

        public static AudioClip WoodKnock =>
            Get("knock", () => BuildThud(120f, 0.18f, 0.75f));

        // -------------------------------------------------------------- water

        public static AudioClip WaterScoop => Get("scoop", BuildScoop);

        public static AudioClip WaterPour => Get("pour", BuildPour);

        public static AudioClip WaterDrink => Get("drink", BuildDrink);

        // -------------------------------------------------------------- metal

        public static AudioClip MetalClang => Get("clang", BuildClang);

        public static AudioClip LampPop => Get("lamp_pop", BuildPop);

        public static AudioClip Latch => Get("latch", BuildLatch);

        // ------------------------------------------------------------- survival

        public static AudioClip StomachGrowl => Get("growl", BuildGrowl);

        public static AudioClip DryCough => Get("cough", BuildCough);

        public static AudioClip CanOpen => Get("can_open", BuildCanOpen);

        public static AudioClip Eat => Get("eat", BuildEat);

        public static AudioClip Cooking => Get("cooking", BuildCooking);

        public static AudioClip GrainRustle => Get("rustle", BuildRustle);

        public static AudioClip Grind => Get("grind", BuildGrind);

        public static AudioClip Slice => Get("slice", BuildSlice);

        public static AudioClip SnareSnap => Get("snare", BuildSnareSnap);

        public static AudioClip ShotgunBlast => Get("shotgun", BuildShotgunBlast);

        public static AudioClip ShotgunBreak => Get("shotgun_break", BuildShotgunBreak);

        public static AudioClip WolfHowl => Get("wolf_howl", BuildWolfHowl);

        public static AudioClip WolfGrowl => Get("wolf_growl", BuildWolfGrowl);

        public static AudioClip WolfSnarl => Get("wolf_snarl", BuildWolfSnarl);

        public static AudioClip WolfYelp => Get("wolf_yelp", BuildWolfYelp);

        public static AudioClip WolfBite => Get("wolf_bite", BuildWolfBite);

        public static AudioClip GeneratorStart => Get("generator_start", BuildGeneratorStart);

        public static AudioClip GeneratorHum => Get("generator_hum", BuildGeneratorHum);

        public static AudioClip GeneratorStop => Get("generator_stop", BuildGeneratorStop);

        public static AudioClip TransmitterCarrier => Get("transmitter_carrier", BuildTransmitterCarrier);

        public static AudioClip TransmitterMorse => Get("transmitter_morse", BuildTransmitterMorse);

        public static AudioClip Helicopter => Get("helicopter", BuildHelicopter);

        // ------------------------------------------------------------- helpers

        private static AudioClip Get(string key, Func<AudioClip> factory)
        {
            if (Cache.TryGetValue(key, out var clip) && clip != null)
                return clip;

            clip = factory();
            Cache[key] = clip;
            return clip;
        }

        private static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Blend the tail into the head so the clip loops without a click.</summary>
        private static float[] Loopify(float[] data, int fade)
        {
            int length = data.Length - fade;
            var result = new float[length];
            for (int i = 0; i < fade; i++)
            {
                float blend = (float)i / fade;
                result[i] = data[i] * blend + data[length + i] * (1f - blend);
            }
            for (int i = fade; i < length; i++)
                result[i] = data[i];
            return result;
        }

        private static AudioClip BuildWind()
        {
            const float seconds = 5f;
            const int fade = Rate / 2;
            int count = Mathf.CeilToInt(seconds * Rate) + fade;
            var data = new float[count];
            var rng = new System.Random(1801);

            float brown = 0f;
            float hiss = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown += (white - brown) * 0.02f;
                hiss += (white - hiss) * 0.30f;

                // Slow gusts and a thin whistle over the low rumble.
                float gust = 0.62f + 0.24f * Mathf.Sin(2f * Mathf.PI * 0.17f * t) +
                             0.14f * Mathf.Sin(2f * Mathf.PI * 0.41f * t + 1.7f);
                float whistle = 0.05f * Mathf.Sin(2f * Mathf.PI * (380f + 40f * gust) * t);
                data[i] = (brown * 3.2f + hiss * 0.22f + whistle) * Mathf.Clamp01(gust) * 0.55f;
            }

            return Make("Wind", Loopify(data, fade));
        }

        private static AudioClip BuildCrackle()
        {
            const float seconds = 3f;
            const int fade = Rate / 4;
            int count = Mathf.CeilToInt(seconds * Rate) + fade;
            var data = new float[count];
            var rng = new System.Random(2303);

            // Low bed of the burning logs.
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.05f;
                data[i] = lp * 0.9f;
            }

            // Sparse pops and small spits.
            int pops = 90;
            for (int p = 0; p < pops; p++)
            {
                int start = rng.Next(Rate / 10, count - Rate / 10);
                float amp = 0.15f + (float)rng.NextDouble() * 0.55f;
                int length = Rate / 40;
                for (int j = 0; j < length; j++)
                {
                    float env = Mathf.Exp(-6f * j / length);
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    data[start + j] += noise * amp * env;
                }
            }

            return Make("FireCrackle", Loopify(data, fade));
        }

        private static AudioClip BuildStep(
            int seed, float seconds, float brightness, float thudHz, float gain)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(seed);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float attack = Mathf.Clamp01(norm / 0.08f);
                float env = attack * Mathf.Exp(-norm * 4.5f);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * brightness;
                float value = lp * 0.85f;

                if (thudHz > 0f)
                {
                    value += Mathf.Sin(2f * Mathf.PI * thudHz * t) *
                             0.55f * Mathf.Exp(-norm * 6f);
                }

                data[i] = value * env * gain;
            }

            return Make("Step", data);
        }

        private static AudioClip BuildThud(float hz, float seconds, float gain)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(6601);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float body = Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-norm * 5f);
                float crack = (float)(rng.NextDouble() * 2.0 - 1.0) *
                              Mathf.Exp(-norm * 18f);
                data[i] = (body * 0.75f + crack * 0.45f) * gain;
            }

            return Make("Thud", data);
        }

        private static AudioClip BuildScoop()
        {
            const float seconds = 0.35f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(7701);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float env = Mathf.Clamp01(norm / 0.15f) * Mathf.Exp(-norm * 3.2f);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.14f;
                data[i] = lp * 1.4f * env * 0.8f;
            }

            return Make("WaterScoop", data);
        }

        private static AudioClip BuildPour()
        {
            const float seconds = 0.8f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(8801);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(norm));
                float bubble = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 13f * t);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.28f;
                data[i] = lp * bubble * env * 0.7f;
            }

            return Make("WaterPour", data);
        }

        private static AudioClip BuildDrink()
        {
            const float seconds = 0.55f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(9901);

            // Two gulps.
            for (int gulp = 0; gulp < 2; gulp++)
            {
                int start = Rate / 12 + gulp * Rate / 5;
                float hz = gulp == 0 ? 165f : 130f;
                int length = Rate / 9;
                for (int j = 0; j < length && start + j < count; j++)
                {
                    float t = (float)j / Rate;
                    float env = Mathf.Sin(Mathf.PI * j / length);
                    float tone = Mathf.Sin(2f * Mathf.PI * hz * t) * 0.55f;
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.10f;
                    data[start + j] += (tone + noise) * env * 0.6f;
                }
            }

            return Make("WaterDrink", data);
        }

        private static AudioClip BuildClang()
        {
            const float seconds = 0.7f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(1101);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float tone = Mathf.Sin(2f * Mathf.PI * 780f * t) * Mathf.Exp(-norm * 5f) +
                             Mathf.Sin(2f * Mathf.PI * 1240f * t) * Mathf.Exp(-norm * 7f) * 0.6f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) *
                              Mathf.Exp(-norm * 22f) * 0.35f;
                data[i] = (tone * 0.45f + noise) * 0.8f;
            }

            return Make("MetalClang", data);
        }

        private static AudioClip BuildPop()
        {
            const float seconds = 0.14f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float tone = Mathf.Sin(2f * Mathf.PI * 1150f * t) +
                             Mathf.Sin(2f * Mathf.PI * 1720f * t) * 0.4f;
                data[i] = tone * Mathf.Exp(-norm * 9f) * 0.5f;
            }

            return Make("LampPop", data);
        }

        private static AudioClip BuildLatch()
        {
            const float seconds = 0.12f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(1201);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float click = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-norm * 30f);
                float tone = Mathf.Sin(2f * Mathf.PI * 620f * t) * Mathf.Exp(-norm * 12f);
                data[i] = (click * 0.6f + tone * 0.4f) * 0.7f;
            }

            return Make("Latch", data);
        }

        private static AudioClip BuildGrowl()
        {
            const float seconds = 0.9f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(1301);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(norm));
                float wobble = 1f + 0.18f * Mathf.Sin(2f * Mathf.PI * 6.5f * t);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.06f;
                float body = Mathf.Sin(2f * Mathf.PI * (58f + 9f * wobble) * t);
                data[i] = (body * 0.5f + lp * 1.6f) * env * 0.55f;
            }

            return Make("StomachGrowl", data);
        }

        private static AudioClip BuildCough()
        {
            const float seconds = 0.45f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(1401);

            // Two dry hacks with a short gap.
            for (int hit = 0; hit < 2; hit++)
            {
                int start = hit * Rate / 6;
                int length = Rate / 10;
                float lp = 0f;
                for (int j = 0; j < length && start + j < count; j++)
                {
                    float norm = (float)j / length;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(norm)) * (1f - 0.4f * norm);
                    float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp += (white - lp) * 0.35f;
                    data[start + j] += lp * env * (hit == 0 ? 0.7f : 0.5f);
                }
            }

            return Make("DryCough", data);
        }

        private static AudioClip BuildCanOpen()
        {
            const float seconds = 0.35f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(1501);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float bend = Mathf.Sin(2f * Mathf.PI * (520f - 260f * norm) * t) *
                             Mathf.Exp(-norm * 6f);
                float click = (float)(rng.NextDouble() * 2.0 - 1.0) *
                              Mathf.Exp(-norm * 26f);
                data[i] = (bend * 0.45f + click * 0.4f) * 0.7f;
            }

            return Make("CanOpen", data);
        }

        private static AudioClip BuildEat()
        {
            const float seconds = 0.55f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(1601);

            // Three crunches.
            for (int bite = 0; bite < 3; bite++)
            {
                int start = bite * Rate / 7 + (int)(rng.NextDouble() * 400);
                int length = Rate / 16;
                float lp = 0f;
                for (int j = 0; j < length && start + j < count; j++)
                {
                    float norm = (float)j / length;
                    float env = Mathf.Exp(-norm * 3f);
                    float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp += (white - lp) * 0.22f;
                    data[start + j] += lp * env * 0.8f;
                }
            }

            return Make("Eat", data);
        }

        private static AudioClip BuildCooking()
        {
            const float seconds = 3f;
            const int fade = Rate / 4;
            int count = Mathf.CeilToInt(seconds * Rate) + fade;
            var data = new float[count];
            var rng = new System.Random(1701);

            // Quiet simmering bed.
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.04f;
                data[i] = lp * 0.55f;
            }

            // Bubbles breaking on the surface.
            for (int b = 0; b < 44; b++)
            {
                int start = rng.Next(0, count - Rate / 8);
                float hz = 80f + (float)rng.NextDouble() * 130f;
                float amp = 0.08f + (float)rng.NextDouble() * 0.22f;
                int length = Rate / 28;
                for (int j = 0; j < length; j++)
                {
                    float norm = (float)j / length;
                    data[start + j] += Mathf.Sin(2f * Mathf.PI * hz * j / Rate) *
                                       amp * Mathf.Exp(-norm * 4f);
                }
            }

            return Make("Cooking", Loopify(data, fade));
        }

        private static AudioClip BuildRustle()
        {
            const float seconds = 0.55f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(1801);

            float hp = 0f;
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(norm));
                float wobble = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 9f * t);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.55f;
                hp = lp - hp * 0.2f;
                data[i] = hp * wobble * env * 0.55f;
            }

            return Make("GrainRustle", data);
        }

        private static AudioClip BuildGrind()
        {
            const float seconds = 1.2f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(1901);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(norm));

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.45f;
                float wobble = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Mathf.PI * 11f * t));
                float ring = Mathf.Sin(2f * Mathf.PI * 1850f * t) *
                             Mathf.Exp(-norm * 2f) * 0.06f;

                data[i] = (lp * wobble * 0.60f + ring) * env;
            }

            return Make("Grind", data);
        }

        private static AudioClip BuildSlice()
        {
            const float seconds = 0.35f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(2001);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                // A quick cut: bright noise burst with a wet low thump.
                float env = Mathf.Clamp01(norm / 0.05f) * Mathf.Exp(-norm * 7f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.35f;
                float thump = Mathf.Sin(2f * Mathf.PI * 90f * t) * Mathf.Exp(-norm * 8f);
                data[i] = (lp * 0.8f + thump * 0.4f) * env;
            }

            return Make("Slice", data);
        }

        private static AudioClip BuildSnareSnap()
        {
            const float seconds = 0.18f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(2101);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.6f;
                float crack = lp * Mathf.Exp(-norm * 24f);
                float tick = Mathf.Sin(2f * Mathf.PI * 900f * t) * Mathf.Exp(-norm * 16f) * 0.35f;
                data[i] = (crack + tick) * 0.8f;
            }

            return Make("SnareSnap", data);
        }

        private static AudioClip BuildShotgunBlast()
        {
            const float seconds = 0.9f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(2201);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.11f;
                float crack = white - lp;

                // Deep powder boom, a sharp muzzle crack and a short tail.
                float boom = Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-norm * 6.5f);
                float body = Mathf.Sin(2f * Mathf.PI * 135f * t) * Mathf.Exp(-norm * 11f);
                float snap = crack * Mathf.Exp(-norm * 34f);
                float tail = lp * Mathf.Exp(-norm * 3.2f) * 0.55f;

                data[i] = (boom * 0.85f + body * 0.30f + snap * 0.75f + tail * 0.5f) * 0.95f;
            }

            return Make("ShotgunBlast", data);
        }

        private static AudioClip BuildShotgunBreak()
        {
            const float seconds = 0.55f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(2301);

            // Two metal clacks: the action opens, then the barrel block shuts.
            for (int hit = 0; hit < 2; hit++)
            {
                int start = hit == 0 ? 0 : (int)(seconds * Rate * 0.62f);
                int length = Rate / 8;
                for (int j = 0; j < length && start + j < count; j++)
                {
                    float norm = (float)j / length;
                    float t = (float)j / Rate;
                    float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                    float click = white * Mathf.Exp(-norm * 22f);
                    float ring = (Mathf.Sin(2f * Mathf.PI * 720f * t) +
                                  Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.55f) *
                                 Mathf.Exp(-norm * 9f);
                    data[start + j] += (click * 0.55f + ring * 0.35f) * (hit == 0 ? 0.8f : 0.65f);
                }
            }

            return Make("ShotgunBreak", data);
        }

        private static AudioClip BuildWolfHowl()
        {
            const float seconds = 2.8f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(2401);

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;

                // A long rising call that falls away at the end.
                float pitch = 240f + 170f * Mathf.Sin(Mathf.Clamp01(norm * 1.15f) * Mathf.PI);
                phase += 2f * Mathf.PI * pitch / Rate;
                float vibrato = 1f + 0.035f * Mathf.Sin(2f * Mathf.PI * 5.2f * t);
                float voice = Mathf.Sin(phase * vibrato) +
                              0.35f * Mathf.Sin(phase * 2f) +
                              0.18f * Mathf.Sin(phase * 3f);
                float breath = ((float)rng.NextDouble() * 2f - 1f) * 0.10f;
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(norm)) *
                                 Mathf.Clamp01(norm / 0.12f);
                data[i] = (voice * 0.55f + breath) * envelope * 0.55f;
            }

            return Make("WolfHowl", data);
        }

        private static AudioClip BuildWolfGrowl()
        {
            const float seconds = 1.15f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(2501);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(norm));
                float wobble = 1f + 0.22f * Mathf.Sin(2f * Mathf.PI * 7.5f * t);

                float white = (float)(rng.NextDouble() * 2f - 1f);
                lp += (white - lp) * 0.09f;
                float body = Mathf.Sin(2f * Mathf.PI * (68f + 12f * wobble) * t);
                data[i] = (body * 0.45f + lp * 1.8f) * envelope * 0.55f;
            }

            return Make("WolfGrowl", data);
        }

        private static AudioClip BuildWolfSnarl()
        {
            const float seconds = 0.55f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(2601);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float envelope = Mathf.Clamp01(norm / 0.06f) * Mathf.Exp(-norm * 4.5f);
                float white = (float)(rng.NextDouble() * 2f - 1f);
                lp += (white - lp) * 0.45f;
                float rasp = Mathf.Sin(2f * Mathf.PI * (150f - 40f * norm) * t) * 0.35f;
                data[i] = (lp * 0.9f + rasp) * envelope * 0.65f;
            }

            return Make("WolfSnarl", data);
        }

        private static AudioClip BuildWolfYelp()
        {
            const float seconds = 0.42f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(2701);

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float pitch = 900f - 420f * Mathf.Clamp01(norm);
                phase += 2f * Mathf.PI * pitch / Rate;
                float envelope = Mathf.Clamp01(norm / 0.03f) * Mathf.Exp(-norm * 5.5f);
                float voice = Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 1.5f);
                float breath = ((float)rng.NextDouble() * 2f - 1f) * 0.12f;
                data[i] = (voice * 0.55f + breath) * envelope * 0.7f;
            }

            return Make("WolfYelp", data);
        }

        private static AudioClip BuildWolfBite()
        {
            const float seconds = 0.22f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(2801);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float white = (float)(rng.NextDouble() * 2f - 1f);
                lp += (white - lp) * 0.5f;
                float crunch = lp * Mathf.Exp(-norm * 16f);
                float thump = Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-norm * 11f) * 0.5f;
                float snap = white * Mathf.Exp(-norm * 40f) * 0.35f;
                data[i] = (crunch * 0.8f + thump + snap) * 0.8f;
            }

            return Make("WolfBite", data);
        }

        private static AudioClip BuildGeneratorStart()
        {
            const float seconds = 1.1f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(2901);

            // Three starter cranks and the catch when the diesel fires.
            for (int crank = 0; crank < 3; crank++)
            {
                int start = (int)(crank * seconds * Rate * 0.24f);
                int length = Rate / 7;
                for (int j = 0; j < length && start + j < count; j++)
                {
                    float norm = (float)j / length;
                    float t = (float)j / Rate;
                    float white = (float)(rng.NextDouble() * 2f - 1f);
                    float thud = Mathf.Sin(2f * Mathf.PI * (75f + crank * 8f) * t) *
                                 Mathf.Exp(-norm * 7f);
                    float rasp = white * Mathf.Exp(-norm * 18f) * 0.5f;
                    data[start + j] += (thud * 0.6f + rasp) * 0.7f;
                }
            }

            int fire = (int)(seconds * Rate * 0.78f);
            for (int j = 0; fire + j < count; j++)
            {
                float norm = (float)j / (count - fire);
                float t = (float)j / Rate;
                float rpm = Mathf.Lerp(12f, 55f, Mathf.Clamp01(norm * 1.5f));
                float ping = Mathf.Sin(2f * Mathf.PI * rpm * t) * Mathf.Exp(-norm * 1.5f);
                float white = (float)(rng.NextDouble() * 2f - 1f) * Mathf.Exp(-norm * 5f) * 0.15f;
                data[fire + j] += ping * 0.35f + white;
            }

            return Make("GeneratorStart", data);
        }

        private static AudioClip BuildGeneratorHum()
        {
            const float seconds = 2f;
            const int fade = Rate / 3;
            int count = Mathf.CeilToInt(seconds * Rate) + fade;
            var data = new float[count];
            var rng = new System.Random(3001);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float thump = Mathf.Sin(2f * Mathf.PI * 54f * t) * 0.40f +
                              Mathf.Sin(2f * Mathf.PI * 108f * t) * 0.20f +
                              Mathf.Sin(2f * Mathf.PI * 162f * t) * 0.10f;
                float rattle = ((float)rng.NextDouble() * 2f - 1f) * 0.035f;
                float slow = 1f + 0.06f * Mathf.Sin(2f * Mathf.PI * 0.7f * t);
                data[i] = (thump + rattle) * slow * 0.9f;
            }

            return Make("GeneratorHum", Loopify(data, fade));
        }

        private static AudioClip BuildGeneratorStop()
        {
            const float seconds = 0.9f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(3101);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float hz = Mathf.Lerp(58f, 18f, norm);
                float body = Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-norm * 2.8f);
                float clank = (float)(rng.NextDouble() * 2f - 1f) *
                              Mathf.Exp(-norm * 12f) * 0.25f;
                data[i] = (body * 0.55f + clank) * 0.8f;
            }

            return Make("GeneratorStop", data);
        }

        private static AudioClip BuildTransmitterCarrier()
        {
            const float seconds = 1.6f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(3201);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = t / seconds;
                float envelope = Mathf.Clamp01(norm / 0.04f) *
                                 Mathf.Clamp01((1f - norm) / 0.08f);
                float white = (float)(rng.NextDouble() * 2f - 1f);
                lp += (white - lp) * 0.12f;
                float carrier = Mathf.Sin(2f * Mathf.PI * 820f * t) * 0.18f;
                float hum = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.08f;
                data[i] = (lp * 0.55f + carrier + hum) * envelope * 0.7f;
            }

            return Make("TransmitterCarrier", data);
        }

        private static AudioClip BuildTransmitterMorse()
        {
            const float seconds = 1.4f;
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(3301);

            // A short three-dash call over the carrier.
            int[] starts = { 0, Rate / 3, 2 * Rate / 3 };
            for (int s = 0; s < starts.Length; s++)
            {
                int start = starts[s];
                int length = Rate / 7;
                for (int j = 0; j < length && start + j < count; j++)
                {
                    float t = (float)j / Rate;
                    float envelope = Mathf.Sin(Mathf.PI * j / length);
                    float tone = Mathf.Sin(2f * Mathf.PI * 760f * t) * 0.45f;
                    float breath = ((float)rng.NextDouble() * 2f - 1f) * 0.03f;
                    data[start + j] += (tone + breath) * envelope;
                }
            }

            return Make("TransmitterMorse", data);
        }

        private static AudioClip BuildHelicopter()
        {
            const float seconds = 4f;
            const int fade = Rate / 2;
            int count = Mathf.CeilToInt(seconds * Rate) + fade;
            var data = new float[count];
            var rng = new System.Random(3401);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float norm = Mathf.Clamp01(t / seconds);
                float envelope = Mathf.Sin(Mathf.PI * norm) * 0.7f + 0.3f;

                // Rotor thump plus turbine hiss, slowly approaching.
                float rotor = Mathf.Sin(2f * Mathf.PI * 18f * t) * 0.7f +
                              Mathf.Sin(2f * Mathf.PI * 36f * t) * 0.25f;
                float slap = Mathf.Sin(2f * Mathf.PI * 72f * t) *
                             (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 1.7f * t)) * 0.18f;
                float white = (float)(rng.NextDouble() * 2f - 1f);
                lp += (white - lp) * 0.20f;
                float turbine = lp * 0.25f;
                float approach = Mathf.Lerp(0.45f, 1f, norm);

                data[i] = (rotor * 0.55f + slap + turbine) * envelope * approach * 0.55f;
            }

            return Make("Helicopter", Loopify(data, fade));
        }
    }
}
