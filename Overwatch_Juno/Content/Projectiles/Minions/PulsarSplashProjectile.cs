using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Overwatch_Juno.Common.Stats;
using Overwatch_Juno.Common.Utilities;

namespace Overwatch_Juno.Content.Projectiles.Minions
{
    /// <summary>
    /// Взрыв торпеды (сила Volatile Payload). Невидимый снаряд-область: бьёт всех врагов в радиусе один раз.
    /// ai[0] — цель прямого попадания (индекс NPC + 1): она уже получила урон от самой торпеды, взрыв её не бьёт.
    /// Снаряд создаёт и синхронизирует владелец, поэтому взрыв виден всем.
    /// </summary>
    public class PulsarSplashProjectile : ModProjectile
    {
        public const float Radius = 84f;
        private const int Life = 18;
        private const int DamageTicks = 3;      // область наносит урон только первые тики

        // Текстура не нужна (всё рисуется кодом) — подставляем любую ванильную
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;

        public override void SetDefaults()
        {
            Projectile.width = (int)(Radius * 2f);
            Projectile.height = (int)(Radius * 2f);
            Projectile.aiStyle = -1;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<JunoAbilityDamage>();
            Projectile.penetrate = -1;
            Projectile.timeLeft = Life;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;     // каждый враг получает урон взрыва один раз
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool? CanDamage()
        {
            return Projectile.timeLeft > Life - DamageTicks ? (bool?)null : false;
        }

        public override bool? CanHitNPC(NPC target)
        {
            if ((int)Projectile.ai[0] - 1 == target.whoAmI)
                return false;
            return null;
        }

        // Круглая область вместо квадрата хитбокса
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 c = Projectile.Center;
            float nx = MathHelper.Clamp(c.X, targetHitbox.Left, targetHitbox.Right);
            float ny = MathHelper.Clamp(c.Y, targetHitbox.Top, targetHitbox.Bottom);
            return Vector2.DistanceSquared(c, new Vector2(nx, ny)) <= Radius * Radius;
        }

        public override void AI()
        {
            if (Projectile.timeLeft == Life && !Main.dedServ)
            {
                for (int i = 0; i < 22; i++)
                {
                    Vector2 v = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 22f) * Main.rand.NextFloat(3f, 7f);
                    Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Electric, v, 100, default, 1.0f);
                    d.noGravity = true;
                    d.noLight = true;
                }
            }

            Lighting.AddLight(Projectile.Center, 0.18f, 0.45f, 0.55f * Projectile.timeLeft / Life);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            var sb = Main.spriteBatch;
            float k = 1f - Projectile.timeLeft / (float)Life;          // 0 -> 1
            float e = 1f - (1f - k) * (1f - k);
            Vector2 c = Projectile.Center - Main.screenPosition;

            Color cyan = new Color(110, 232, 250);
            Color white = new Color(235, 252, 255);

            // Расширяющееся кольцо и вспышка в центре
            FxDraw.Ring(sb, c, Radius * e, Radius * e, 40, 3f, cyan * (0.65f * (1f - k)));
            FxDraw.Ring(sb, c, Radius * e * 0.7f, Radius * e * 0.7f, 32, 2f, white * (0.5f * (1f - k)));
            FxDraw.Disc(sb, c, (int)(18f * (1f - k)) + 2, white * (0.35f * (1f - k)));

            // Лучи
            for (int i = 0; i < 8; i++)
            {
                float a = MathHelper.PiOver4 * i + 0.4f;
                Vector2 dir = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                FxDraw.Line(sb, c + dir * (Radius * e * 0.35f), c + dir * (Radius * e * 0.85f), cyan * (0.5f * (1f - k)), 2f);
            }

            return false;
        }
    }
}