using Terraria.ModLoader;

namespace Overwatch_Juno.Common.Stats
{
    /// <summary>
    /// Класс урона для ВСЕХ пушек мода. Ставьте в SetDefaults оружия:
    ///     Item.DamageType = ModContent.GetInstance&lt;JunoWeaponDamage&gt;();
    /// Тогда на оружие автоматически действуют Weapon Power, шанс крита оружия и Weapon Crit Damage (см. StatsPlayer).
    /// </summary>
    public class JunoWeaponDamage : DamageClass
    {
        public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
        {
            // Универсальные ("all damage") бонусы действуют, бонусы ванильных классов — нет.
            if (damageClass == DamageClass.Generic)
                return StatInheritanceData.Full;
            return StatInheritanceData.None;
        }

        public override bool UseStandardCritCalcs => true;
    }

    /// <summary>
    /// Класс урона для ВСЕХ способностей мода (Item.DamageType / Projectile.DamageType).
    /// На него действуют Ability Power и Ability Crit Damage.
    /// </summary>
    public class JunoAbilityDamage : DamageClass
    {
        public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
        {
            if (damageClass == DamageClass.Generic)
                return StatInheritanceData.Full;
            return StatInheritanceData.None;
        }

        public override bool UseStandardCritCalcs => true;
    }
}