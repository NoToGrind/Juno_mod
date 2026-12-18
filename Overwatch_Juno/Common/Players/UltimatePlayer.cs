using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Overwatch_Juno.Common.Perks;
using Overwatch_Juno.Common.Systems;
using Overwatch_Juno.Common.Ultimates;
using Overwatch_Juno.Content.Projectiles.Ultimates;

namespace Overwatch_Juno.Common.Players
{
    /// <summary>
    /// Ультимейт игрока: выбор, заряд (перезарядка), активация и применение усилений от Orbital Ray.
    ///
    /// МУЛЬТИПЛЕЕР: состояние ультимейта хранится только у владельца. Сам луч — это обычный снаряд
    /// (синхронизируется игрой и виден всем). Каждый клиент САМ проверяет, стоит ли его игрок внутри
    /// какого-либо луча, и применяет усиления/лечение к себе. Поэтому отдельные пакеты не нужны.
    /// </summary>
    public class UltimatePlayer : ModPlayer
    {
        public const float MaxCooldownReduction = 75f;      // потолок Ultimate Cooldown, %
        public const int AmpTicksOnUse = 10 * 60;           // перк "после ульты +AP": 10 секунд
        public const float AmpAbilityPower = 20f;           // ... на +20% Ability Power
        public const float DeathCooldownCut = 0.35f;        // перк "при смерти": -35% от общего времени

        /// <summary>Id выбранного ультимейта ("" — не выбран).</summary>
        public string SelectedUltimate = "";

        /// <summary>Заряд ультимейта 0..1 (1 — готов). Хранится долей, чтобы смена Ultimate Cooldown не ломала таймер.</summary>
        public float Charge;

        /// <summary>Сколько тиков ещё действует ультимейт (только у владельца).</summary>
        public int ActiveTicks;

        /// <summary>Таймер перка "усиление AP после использования ульты".</summary>
        public int AmpTicks;

        /// <summary>Сила усиления от лучей на этом клиенте: 0..1 (1 = эффект, как у владельца ульты).</summary>
        public float RayStrength;

        private bool wasDead;

        public UltimateDef Selected => UltimateDatabase.Get(SelectedUltimate);
        public bool IsActive => ActiveTicks > 0;
        public bool IsReady => Selected != null && !IsActive && Charge >= 1f;

        // ===== Сохранение =====

        public override void SaveData(TagCompound tag)
        {
            tag["UltSelected"] = SelectedUltimate ?? "";
            tag["UltCharge"] = Charge;
        }

        public override void LoadData(TagCompound tag)
        {
            SelectedUltimate = tag.GetString("UltSelected");
            if (UltimateDatabase.Get(SelectedUltimate) == null)
                SelectedUltimate = "";
            Charge = MathHelper.Clamp(tag.GetFloat("UltCharge"), 0f, 1f);
        }

        // ===== Перезарядка =====

        /// <summary>Итоговое время перезарядки в секундах с учётом характеристики Ultimate Cooldown.</summary>
        public float EffectiveCooldownSeconds(UltimateDef def)
        {
            float cut = Math.Min(Player.GetModPlayer<StatsPlayer>().UltimateCooldown, MaxCooldownReduction);
            return def.CooldownSeconds * (1f - cut / 100f);
        }

        /// <summary>Секунд до готовности (для HUD).</summary>
        public float SecondsUntilReady()
        {
            UltimateDef def = Selected;
            if (def == null)
                return 0f;
            return (1f - Charge) * EffectiveCooldownSeconds(def);
        }

        // ===== Выбор / активация =====

        public bool TrySelect(UltimateDef def, out string message)
        {
            if (IsActive)
            {
                message = "Can't change the ultimate while it is active.";
                return false;
            }

            if (SelectedUltimate == def.Id)
            {
                SelectedUltimate = "";
                message = $"Unselected {def.Name}.";
                return true;
            }

            SelectedUltimate = def.Id;
            message = $"Selected {def.Name}.";
            return true;
        }

        public override void ProcessTriggers(TriggersSet triggersSet)
        {
            if (UltimateKeybindSystem.ActivateKey != null && UltimateKeybindSystem.ActivateKey.JustPressed)
                TryActivate();
        }

        public bool TryActivate()
        {
            if (Player.whoAmI != Main.myPlayer || Player.dead || !IsReady)
                return false;

            UltimateDef def = Selected;
            ActiveTicks = def.DurationTicks;
            Charge = 0f;

            if (Player.GetModPlayer<PerkPlayer>().HasActive(PerkDatabase.UltimateAfterglow))
                AmpTicks = AmpTicksOnUse;

            // Луч — обычный снаряд владельца: игра сама синхронизирует его со всеми игроками
            Projectile.NewProjectile(Player.GetSource_Misc("OrbitalRay"), Player.Center, Vector2.Zero,
                ModContent.ProjectileType<OrbitalRayProjectile>(), 0, 0f, Player.whoAmI);
            return true;
        }

        // ===== Хуки =====

        public override void PostUpdateEquips()
        {
            RayStrength = 0f;
            if (Player.whoAmI == Main.myPlayer && !Player.dead)
                RayStrength = ComputeRayStrength();

            StatsPlayer stats = Player.GetModPlayer<StatsPlayer>();

            if (RayStrength > 0f)
            {
                stats.WeaponPower += UltimateDatabase.RayWeaponPower * RayStrength;
                stats.AbilityPower += UltimateDatabase.RayAbilityPower * RayStrength;
                stats.DamageReduction += UltimateDatabase.RayDamageReduction * RayStrength;
            }

            if (AmpTicks > 0 && Player.GetModPlayer<PerkPlayer>().HasActive(PerkDatabase.UltimateAfterglow))
                stats.AbilityPower += AmpAbilityPower;
        }

        public override void UpdateLifeRegen()
        {
            // 1 ед. lifeRegen = 0.5 ХП/с, поэтому ХП/с * 2
            if (RayStrength > 0f)
                Player.lifeRegen += (int)Math.Round(UltimateDatabase.RayHealPerSecond * 2f * RayStrength);
        }

        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer)
                return;

            if (Player.dead && !wasDead)
                HandleDeath();
            wasDead = Player.dead;

            if (AmpTicks > 0)
                AmpTicks--;

            UltimateDef def = Selected;
            if (def == null)
            {
                ActiveTicks = 0;
                return;
            }

            // Во время действия ульта не перезаряжается — перезарядка начинается сразу после окончания
            if (ActiveTicks > 0)
            {
                ActiveTicks--;
                return;
            }

            if (Charge < 1f)
                Charge = Math.Min(1f, Charge + 1f / (EffectiveCooldownSeconds(def) * 60f));
        }

        private void HandleDeath()
        {
            bool onCooldown = Selected != null && !IsActive && Charge < 1f;
            if (onCooldown && Player.GetModPlayer<PerkPlayer>().HasActive(PerkDatabase.RapidResurgence))
                Charge = Math.Min(1f, Charge + DeathCooldownCut);

            ActiveTicks = 0;
            AmpTicks = 0;
        }

        // ===== Лучи =====

        private float ComputeRayStrength()
        {
            int type = ModContent.ProjectileType<OrbitalRayProjectile>();
            float sum = 0f;

            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (!p.active || p.type != type)
                    continue;

                Player owner = Main.player[p.owner];
                if (!owner.active || owner.dead)
                    continue;

                if (!OrbitalRayProjectile.Contains(p, Player))
                    continue;

                if (p.owner == Player.whoAmI)
                    sum += 1f;
                else if (IsAlly(owner))
                    sum += UltimateDatabase.AllyEffectiveness;
            }

            // Лимит: суммарно не больше усиления от одной ульты для её владельца
            return Math.Min(1f, sum);
        }

        private bool IsAlly(Player other)
        {
            if (other.team != 0 && other.team == Player.team)
                return true;
            return !(other.hostile && Player.hostile);
        }
    }
}