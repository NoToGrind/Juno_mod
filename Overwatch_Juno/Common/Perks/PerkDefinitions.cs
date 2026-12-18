using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace Overwatch_Juno.Common.Perks
{
    public enum PerkRarity { Common, Rare, Epic }

    /// <summary>Вкладка меню, в которой лежит перк.</summary>
    public enum PerkCategory { Survival, Weapon, Ability }

    public class PerkDef
    {
        public string Id;
        public string Name;
        public string Description;
        public PerkRarity Rarity;
        public PerkCategory Category = PerkCategory.Survival;
        public int Cost;

        /// <summary>Иконка 8x8: '#' — закрашенная клетка, '.' — пусто.</summary>
        public string[] Icon;
        public Color IconColor;
    }

    public static class PerkDatabase
    {
        // ============================================================
        //  SURVIVAL / COMMON
        // ============================================================

        public static readonly PerkDef ReinforcedPlating = new PerkDef
        {
            Id = "CommonPlating",
            Name = "Reinforced Plating",
            Category = PerkCategory.Survival,
            Rarity = PerkRarity.Common,
            Cost = 1500,
            Description = "+20 armor.",
            IconColor = new Color(235, 205, 80),
            Icon = new[]
            {
                "########",
                "########",
                "########",
                "########",
                ".######.",
                ".######.",
                "..####..",
                "...##..."
            }
        };

        public static readonly PerkDef SecondWind = new PerkDef
        {
            Id = "CommonSecondWind",
            Name = "Second Wind",
            Category = PerkCategory.Survival,
            Rarity = PerkRarity.Common,
            Cost = 1000,
            Description = "+10 max health, when you stand still for 11 seconds, your health begins to regenerate rapidly.",
            IconColor = new Color(235, 75, 90),
            Icon = new[]
            {
                "..####..",
                "..####..",
                "########",
                "########",
                "########",
                "########",
                "..####..",
                "..####.."
            }
        };

        public static readonly PerkDef BarrierCore = new PerkDef
        {
            Id = "CommonBarrierCore",
            Name = "Barrier Core",
            Category = PerkCategory.Survival,
            Rarity = PerkRarity.Common,
            Cost = 1500,
            Description = "+10 shields, healing and mana potion effectiveness increased by 25%.",
            IconColor = new Color(95, 165, 255),
            Icon = new[]
            {
                "..####..",
                "...##...",
                "..####..",
                ".######.",
                "########",
                "########",
                ".######.",
                "..####.."
            }
        };

        public static readonly PerkDef AdaptiveRegeneration = new PerkDef
        {
            Id = "CommonAdaptiveRegen",
            Name = "Adaptive Regeneration",
            Category = PerkCategory.Survival,
            Rarity = PerkRarity.Common,
            Cost = 1500,
            Description = "If you are affected by DoT damage, regeneration increases by 5/s for the duration of the DoT effect.",
            IconColor = new Color(95, 235, 135),
            Icon = new[]
            {
                "...##...",
                "..####..",
                ".######.",
                "########",
                "...##...",
                "...##...",
                "...##...",
                "...##..."
            }
        };

        // ============================================================
        //  WEAPON / COMMON
        // ============================================================

        public static readonly PerkDef WeaponCalibration = new PerkDef
        {
            Id = "WeaponCommonPower",
            Name = "Weapon Calibration",
            Category = PerkCategory.Weapon,
            Rarity = PerkRarity.Common,
            Cost = 1000,
            Description = "Increase weapon power by 5%.",
            IconColor = new Color(255, 150, 70),
            Icon = new[]
            {
                "......##",
                ".....###",
                "#...###.",
                ".#.###..",
                "..###...",
                "..##....",
                ".#..#...",
                "#....#.."
            }
        };

        public static readonly PerkDef CombatRecovery = new PerkDef
        {
            Id = "WeaponCommonRegen",
            Name = "Combat Recovery",
            Category = PerkCategory.Weapon,
            Rarity = PerkRarity.Common,
            Cost = 1000,
            Description = "Increases regeneration by 1/s for 3s after dealing damage with a weapon.",
            IconColor = new Color(255, 130, 170),
            Icon = new[]
            {
                "...##...",
                "...##...",
                "...##...",
                "########",
                "########",
                "...##...",
                "...##...",
                "...##..."
            }
        };

        public static readonly PerkDef KillRush = new PerkDef
        {
            Id = "WeaponCommonKillSpeed",
            Name = "Kill Rush",
            Category = PerkCategory.Weapon,
            Rarity = PerkRarity.Common,
            Cost = 1500,
            Description = "Killing a mob grants +15% movement speed for 4 seconds.",
            IconColor = new Color(90, 220, 255),
            Icon = new[]
            {
                "#..#....",
                ".#..#...",
                "..#..#..",
                "...#..#.",
                "...#..#.",
                "..#..#..",
                ".#..#...",
                "#..#...."
            }
        };

        public static readonly PerkDef PrecisionTargeting = new PerkDef
        {
            Id = "WeaponCommonCrit",
            Name = "Precision Targeting",
            Category = PerkCategory.Weapon,
            Rarity = PerkRarity.Common,
            Cost = 1500,
            Description = "Increases weapon critical hit chance by 3%.",
            IconColor = new Color(255, 205, 70),
            Icon = new[]
            {
                "...##...",
                "...##...",
                "..####..",
                "########",
                "########",
                "..####..",
                "...##...",
                "...##..."
            }
        };

        // ============================================================
        //  ABILITY / COMMON
        // ============================================================

        public static readonly PerkDef PowerSurge = new PerkDef
        {
            Id = "AbilityCommonPower",
            Name = "Power Surge",
            Category = PerkCategory.Ability,
            Rarity = PerkRarity.Common,
            Cost = 1000,
            Description = "Increases ability power by 10%.",
            IconColor = new Color(190, 120, 255),
            Icon = new[]
            {
                "....###.",
                "...###..",
                "..###...",
                ".######.",
                "...###..",
                "..###...",
                ".###....",
                ".##....."
            }
        };

        public static readonly PerkDef UltimateAfterglow = new PerkDef
        {
            Id = "AbilityCommonAfterglow",
            Name = "Ultimate Afterglow",
            Category = PerkCategory.Ability,
            Rarity = PerkRarity.Common,
            Cost = 1500,
            Description = "After using an ultimate, ability power is increased by 20% for 10 seconds.",
            IconColor = new Color(255, 215, 90),
            Icon = new[]
            {
                "#..##..#",
                ".#.##.#.",
                "..####..",
                "########",
                "########",
                "..####..",
                ".#.##.#.",
                "#..##..#"
            }
        };

        public static readonly PerkDef RapidResurgence = new PerkDef
        {
            Id = "AbilityCommonResurgence",
            Name = "Rapid Resurgence",
            Category = PerkCategory.Ability,
            Rarity = PerkRarity.Common,
            Cost = 1500,
            Description = "Upon death, reduces the ultimate's cooldown by 35%.",
            IconColor = new Color(90, 235, 200),
            Icon = new[]
            {
                "...##...",
                "..####..",
                ".######.",
                "########",
                "...##...",
                "...##...",
                "########",
                "########"
            }
        };

        public static readonly PerkDef TorpedoSiphon = new PerkDef
        {
            Id = "AbilityCommonSiphon",
            Name = "Torpedo Siphon",
            Category = PerkCategory.Ability,
            Rarity = PerkRarity.Common,
            Cost = 1000,
            Description = "Heal for 2 health points after each hit by Pulsar Torpedoes.",
            IconColor = new Color(255, 140, 110),
            Icon = new[]
            {
                "...##...",
                "..####..",
                "..####..",
                "..####..",
                "..####..",
                ".######.",
                "##.##.##",
                "#..##..#"
            }
        };

        // ===== RARE / EPIC =====
        // Сюда добавляются новые перки. Стоимость Rare-перков (любой вкладки) автоматически
        // влияет на лимит денег в прехардмоде (см. PrehardmodeFundsCap).

        public static readonly List<PerkDef> All = new List<PerkDef>
        {
            // Survival
            ReinforcedPlating,
            SecondWind,
            BarrierCore,
            AdaptiveRegeneration,
            // Weapon
            WeaponCalibration,
            CombatRecovery,
            KillRush,
            PrecisionTargeting,
            // Ability
            PowerSurge,
            UltimateAfterglow,
            RapidResurgence,
            TorpedoSiphon
        };

        public static PerkDef Get(string id)
        {
            return All.FirstOrDefault(p => p.Id == id);
        }

        public static List<PerkDef> ByRarity(PerkRarity rarity)
        {
            return All.Where(p => p.Rarity == rarity).ToList();
        }

        public static List<PerkDef> ByRarity(PerkRarity rarity, PerkCategory category)
        {
            return All.Where(p => p.Rarity == rarity && p.Category == category).ToList();
        }

        /// <summary>Лимит денег до хардмода. В хардмоде лимита нет.</summary>
        public const int PrehardmodeFundsCap = 21000;
    }
}