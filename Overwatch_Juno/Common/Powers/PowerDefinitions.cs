using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace Overwatch_Juno.Common.Powers
{
    public class PowerDef
    {
        public string Id;
        public string Name;
        public string Description;

        /// <summary>Иконка 8x8: '#' — закрашенная клетка, '.' — пусто.</summary>
        public string[] Icon;
        public Color IconColor;
    }

    /// <summary>
    /// Powers: постоянные усиления (бесплатные). Одновременно можно использовать до 4,
    /// слоты открываются по ходу игры (см. PowerPlayer.IsSlotUnlocked).
    /// </summary>
    public static class PowerDatabase
    {
        // ===== Числа =====
        public const float SplashBaseDamage = 30f;          // сплеш до любых бафов (на старте игры)
        public const float RapidDamageBonus = 0.25f;        // +25% урона у Rapid Barrage
        public const float LeechBaseHeal = 10f;             // лечение за попадание до скейлинга от Ability Power

        // ===== Подписи слотов =====
        public static readonly string[] SlotUnlockShort =
        {
            "King Slime", "Hardmode", "All Mechs", "Cultist"
        };

        public static readonly string[] SlotUnlockText =
        {
            "Unlocks after defeating the King Slime.",
            "Unlocks when the world enters Hardmode.",
            "Unlocks after defeating all three mechanical bosses.",
            "Unlocks after defeating the Lunatic Cultist."
        };

        // ===== Силы (3-я строка меню выбора, слева направо) =====

        public static readonly PowerDef VolatilePayload = new PowerDef
        {
            Id = "PulsarExplosive",
            Name = "Volatile Payload",
            Description = "Upon impact, a Pulsar Torpedo explodes, dealing splash damage.",
            IconColor = new Color(255, 140, 60),
            Icon = new[]
            {
                "..#..#..",
                ".######.",
                "########",
                "##.##.##",
                "########",
                ".######.",
                "#.####.#",
                "..#..#.."
            }
        };

        public static readonly PowerDef RapidBarrage = new PowerDef
        {
            Id = "PulsarRapid",
            Name = "Rapid Barrage",
            Description = "Pulsar Torpedoes fire twice as fast and deal 25% more damage.",
            IconColor = new Color(90, 220, 255),
            Icon = new[]
            {
                "#..#....",
                "##.##...",
                "######..",
                "#######.",
                "#######.",
                "######..",
                "##.##...",
                "#..#...."
            }
        };

        public static readonly PowerDef LeechWarheads = new PowerDef
        {
            Id = "PulsarLeech",
            Name = "Leeching Warheads",
            Description = "Pulsar Torpedoes deal damage that heals you.",
            IconColor = new Color(255, 100, 130),
            Icon = new[]
            {
                ".##..##.",
                "########",
                "########",
                "########",
                ".######.",
                "..####..",
                "...##...",
                "........"
            }
        };

        public static readonly List<PowerDef> All = new List<PowerDef>
        {
            VolatilePayload,
            RapidBarrage,
            LeechWarheads
        };

        public static PowerDef Get(string id)
        {
            return All.FirstOrDefault(p => p.Id == id);
        }
    }
}