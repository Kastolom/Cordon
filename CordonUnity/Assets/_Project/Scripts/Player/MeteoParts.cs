using System;
using UnityEngine;

namespace Cordon.Player
{
    public enum MeteoPart
    {
        DriveBelt,
        GlowPlug,
        Fuel,
        Fuses,
    }

    /// <summary>
    /// The four parts needed to start the meteorological post. Found parts stay
    /// with the ranger and are written into the save slot.
    /// </summary>
    public class MeteoParts : MonoBehaviour
    {
        public bool driveBelt;
        public bool glowPlug;
        public bool fuel;
        public bool fuses;

        public event Action Changed;

        public bool HasAll => driveBelt && glowPlug && fuel && fuses;

        public int CountFound =>
            (driveBelt ? 1 : 0) + (glowPlug ? 1 : 0) +
            (fuel ? 1 : 0) + (fuses ? 1 : 0);

        public bool Has(MeteoPart part)
        {
            switch (part)
            {
                case MeteoPart.DriveBelt: return driveBelt;
                case MeteoPart.GlowPlug: return glowPlug;
                case MeteoPart.Fuel: return fuel;
                case MeteoPart.Fuses: return fuses;
                default: return false;
            }
        }

        public void Add(MeteoPart part)
        {
            if (Has(part))
                return;

            switch (part)
            {
                case MeteoPart.DriveBelt: driveBelt = true; break;
                case MeteoPart.GlowPlug: glowPlug = true; break;
                case MeteoPart.Fuel: fuel = true; break;
                case MeteoPart.Fuses: fuses = true; break;
            }

            Changed?.Invoke();
        }

        public void Restore(bool belt, bool plug, bool fuelFound, bool fusesFound)
        {
            driveBelt = belt;
            glowPlug = plug;
            fuel = fuelFound;
            fuses = fusesFound;
            Changed?.Invoke();
        }

        /// <summary>Short list of the parts already in the pack, for the debug HUD.</summary>
        public string DescribeCollected()
        {
            var text = "";
            if (driveBelt)
                text = "ремень";
            if (glowPlug)
                text = text.Length > 0 ? text + ", свеча" : "свеча";
            if (fuel)
                text = text.Length > 0 ? text + ", солярка" : "солярка";
            if (fuses)
                text = text.Length > 0 ? text + ", предохранители" : "предохранители";
            return text;
        }

        public string DescribeMissing()
        {
            var text = "";
            if (!driveBelt)
                text = "ремень";
            if (!glowPlug)
                text = text.Length > 0 ? text + ", свеча" : "свеча";
            if (!fuel)
                text = text.Length > 0 ? text + ", солярка" : "солярка";
            if (!fuses)
                text = text.Length > 0 ? text + ", предохранители" : "предохранители";
            return text;
        }
    }
}
