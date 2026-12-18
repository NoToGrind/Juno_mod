using System;
using Terraria;
using Terraria.ModLoader;
using Overwatch_Juno.Common.Stats;

namespace Overwatch_Juno.Common.Players
{
    /// <summary>
    /// Основные характеристики героя. Все значения обнуляются каждый тик (ResetEffects),
    /// а затем перки / предметы / баффы ДОБАВЛЯЮТ к ним (например: stats.WeaponPower += 5f;).
    /// Изначально все характеристики = 0.
    ///
    /// Единицы: всё в процентах (5 = 5%), кроме AbilityHealPerSecond (ХП в секунду).
    /// </summary>
    public class StatsPlayer : ModPlayer
    {
        /// <summary>Weapon Power, %: + к урону всего оружия мода (JunoWeaponDamage).</summary>
        public float WeaponPower;

        /// <summary>Ability Power, %: + к урону всех способностей мода (JunoAbilityDamage).</summary>
        public float AbilityPower;

        /// <summary>Ultimate Cooldown, %: ускорение перезарядки ультимейта (пока только хранится).</summary>
        public float UltimateCooldown;

        /// <summary>Damage Reduction, %: снижение входящего урона (ограничено 90%).</summary>
        public float DamageReduction;

        /// <summary>Ability Attack Speed, %: скорость атаки способностей (пока только хранится).</summary>
        public float AbilityAttackSpeed;

        /// <summary>Ability Heal/s: лечение способностей в секунду (пока только хранится).</summary>
        public float AbilityHealPerSecond;

        /// <summary>Weapon Crit Damage, %: + к множителю критического урона оружия.</summary>
        public float WeaponCritDamage;

        /// <summary>Ability Crit Damage, %: + к множителю критического урона способностей.</summary>
        public float AbilityCritDamage;

        /// <summary>Шанс крита оружия, % (в панели характеристик не показывается).</summary>
        public float WeaponCritChance;

        public const float MaxDamageReduction = 90f;

        public override void ResetEffects()
        {
            WeaponPower = 0f;
            AbilityPower = 0f;
            UltimateCooldown = 0f;
            DamageReduction = 0f;
            AbilityAttackSpeed = 0f;
            AbilityHealPerSecond = 0f;
            WeaponCritDamage = 0f;
            AbilityCritDamage = 0f;
            WeaponCritChance = 0f;
        }

        // ===== Удобные множители для будущих пушек/способностей =====

        public float WeaponDamageMultiplier => 1f + WeaponPower / 100f;
        public float AbilityDamageMultiplier => 1f + AbilityPower / 100f;

        private static bool IsWeapon(DamageClass dc) => dc == ModContent.GetInstance<JunoWeaponDamage>();
        private static bool IsAbility(DamageClass dc) => dc == ModContent.GetInstance<JunoAbilityDamage>();

        // ===== Применение характеристик =====

        public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
        {
            if (IsWeapon(item.DamageType))
                damage += WeaponPower / 100f;
            else if (IsAbility(item.DamageType))
                damage += AbilityPower / 100f;
        }

        public override void ModifyWeaponCrit(Item item, ref float crit)
        {
            if (IsWeapon(item.DamageType))
                crit += WeaponCritChance;
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (IsWeapon(item.DamageType))
                modifiers.CritDamage += WeaponCritDamage / 100f;
            else if (IsAbility(item.DamageType))
                modifiers.CritDamage += AbilityCritDamage / 100f;
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (IsWeapon(proj.DamageType))
                modifiers.CritDamage += WeaponCritDamage / 100f;
            else if (IsAbility(proj.DamageType))
                modifiers.CritDamage += AbilityCritDamage / 100f;
        }

        public override void ModifyHurt(ref Player.HurtModifiers modifiers)
        {
            if (DamageReduction > 0f)
                modifiers.FinalDamage *= 1f - Math.Min(DamageReduction, MaxDamageReduction) / 100f;
        }
    }
}