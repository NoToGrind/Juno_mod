using System.Collections.Generic;
using System.Linq;

namespace Overwatch_Juno.Common.Ultimates
{
    public class UltimateDef
    {
        public string Id;
        public string Name;
        public float CooldownSeconds;
        public float DurationSeconds;

        public int DurationTicks => (int)(DurationSeconds * 60f);
    }

    public static class UltimateDatabase
    {
        // ===== Orbital Ray: числа усилений =====
        public const float RayWeaponPower = 20f;       // +20% Weapon Power
        public const float RayAbilityPower = 30f;      // +30% Ability Power
        public const float RayDamageReduction = 10f;   // +10% Damage Reduction
        public const float RayHealPerSecond = 30f;     // 30 ХП/с (за 8 секунд = 240)
        public const float AllyEffectiveness = 0.5f;   // союзники получают половину

        public static readonly UltimateDef OrbitalRay = new UltimateDef
        {
            Id = "OrbitalRay",
            Name = "Orbital Ray",
            CooldownSeconds = 120f,
            DurationSeconds = 8f
        };

        public static readonly List<UltimateDef> All = new List<UltimateDef> { OrbitalRay };

        public static UltimateDef Get(string id)
        {
            return All.FirstOrDefault(u => u.Id == id);
        }
    }
}