using System;
using UnityEngine;

namespace Cordon.Player
{
    public enum WoodKind
    {
        None = 0,
        Chunk = 1,      // сырой чурбак из валежника
        WetLog = 2,     // расколотое сырое полено
        DryLog = 3,     // высушенное полено
    }

    /// <summary>
    /// What the ranger carries: the axe is a permanent tool, wood is a single
    /// stack in the other hand. Prototype inventory, no weight.
    /// </summary>
    public class PlayerHands : MonoBehaviour
    {
        public bool hasAxe;
        public bool hasSaw;
        public bool hasKnife;
        public WoodKind held = WoodKind.None;
        public int count;

        [Tooltip("Handfuls of grain carried for the pot.")]
        [Range(0, 3)] public int grain;

        [Tooltip("Raw meat carried for the pot.")]
        [Range(0, 4)] public int meat;

        public event Action Changed;

        public bool Has(WoodKind kind, int amount = 1)
        {
            return kind != WoodKind.None && held == kind && count >= amount;
        }

        public void PickAxe()
        {
            if (hasAxe)
                return;

            hasAxe = true;
            Changed?.Invoke();
        }

        public void PickSaw()
        {
            if (hasSaw)
                return;

            hasSaw = true;
            Changed?.Invoke();
        }

        public void PickKnife()
        {
            if (hasKnife)
                return;

            hasKnife = true;
            Changed?.Invoke();
        }

        public void Add(WoodKind kind, int amount)
        {
            if (kind == WoodKind.None || amount <= 0)
                return;

            if (held != kind)
            {
                held = kind;
                count = 0;
            }

            count += amount;
            Changed?.Invoke();
        }

        /// <summary>Put the saved hands back and refresh the HUD.</summary>
        public void Restore(
            WoodKind kind, int amount, bool axe, bool saw,
            int grainCount, bool knife, int meatCount)
        {
            held = amount > 0 ? kind : WoodKind.None;
            count = held == WoodKind.None ? 0 : Mathf.Max(1, amount);
            hasAxe = axe;
            hasSaw = saw;
            hasKnife = knife;
            grain = Mathf.Clamp(grainCount, 0, 3);
            meat = Mathf.Clamp(meatCount, 0, 4);
            Changed?.Invoke();
        }

        public bool TakeGrain(int amount = 1)
        {
            if (grain < amount)
                return false;

            grain -= amount;
            Changed?.Invoke();
            return true;
        }

        public void AddGrain(int amount)
        {
            if (amount <= 0)
                return;

            grain = Mathf.Clamp(grain + amount, 0, 3);
            Changed?.Invoke();
        }

        public bool TakeMeat(int amount = 1)
        {
            if (meat < amount)
                return false;

            meat -= amount;
            Changed?.Invoke();
            return true;
        }

        public void AddMeat(int amount)
        {
            if (amount <= 0)
                return;

            meat = Mathf.Clamp(meat + amount, 0, 4);
            Changed?.Invoke();
        }

        public bool Take(WoodKind kind, int amount)
        {
            if (!Has(kind, amount))
                return false;

            count -= amount;
            if (count <= 0)
            {
                count = 0;
                held = WoodKind.None;
            }

            Changed?.Invoke();
            return true;
        }

        public static string KindLabel(WoodKind kind)
        {
            switch (kind)
            {
                case WoodKind.Chunk: return "чурбак";
                case WoodKind.WetLog: return "сырое полено";
                case WoodKind.DryLog: return "сухое полено";
                default: return "пусто";
            }
        }
    }
}
