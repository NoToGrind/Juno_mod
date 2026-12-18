using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Overwatch_Juno.Common.Perks;
using Overwatch_Juno.Common.Players;
using Overwatch_Juno.Common.Powers;
using Overwatch_Juno.Common.Stats;

namespace Overwatch_Juno.Content.Projectiles.Minions
{
    /// <summary>
    /// Торпеда дрона: вылетает в сторону, затем разгоняется и самонаводится на захваченную цель.
    /// ai[0] — цель (индекс NPC + 1), ai[1] — возраст в тиках.
    /// localAI[0] = 1 — торпеда попала во врага, localAI[1] — индекс попавшего врага + 1 (для взрыва).
    /// </summary>
    public class PulsarTorpedoProjectile : ModProjectile
    {
        private const int LaunchTicks = 14;

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = 4;
            ProjectileID.Sets.TrailCacheLength[Type] = 16;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.aiStyle = -1;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<JunoAbilityDamage>();
            Projectile.penetrate = 1;
            Projectile.timeLeft = 300;
            Projectile.tileCollide = false;   // летит сквозь блоки
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Projectile.ai[1]++;
            float age = Projectile.ai[1];

            NPC target = GetTarget();
            if (target == null && age > 8f)
                target = Reacquire();

            if (age < LaunchTicks)
            {
                Projectile.velocity *= 0.96f;
            }
            else if (target != null)
            {
                Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitY);
                float speed = Math.Min(Projectile.velocity.Length() + 0.55f, 17f);
                Vector2 dir = Vector2.Lerp(Projectile.velocity.SafeNormalize(desired), desired, 0.14f).SafeNormalize(desired);
                Projectile.velocity = dir * speed;
            }
            else
            {
                float speed = Math.Min(Projectile.velocity.Length() + 0.3f, 14f);
                Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitY) * speed;
            }

            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            Projectile.frame = (int)(age / 3f) % 4;

            Lighting.AddLight(Projectile.Center, 0.10f, 0.28f, 0.34f);

            // Тонкий выхлоп (без свечения)
            if (!Main.dedServ && (int)age % 2 == 0)
            {
                Vector2 pos = Projectile.Center - Projectile.velocity.SafeNormalize(Vector2.UnitY) * 9f;
                Dust d = Dust.NewDustPerfect(pos, DustID.Electric, -Projectile.velocity * 0.1f, 120, default, 0.6f);
                d.noGravity = true;
                d.noLight = true;
            }
        }

        private NPC GetTarget()
        {
            int idx = (int)Projectile.ai[0] - 1;
            if (idx < 0 || idx >= Main.maxNPCs)
                return null;
            NPC n = Main.npc[idx];
            return n.active && n.CanBeChasedBy(Projectile) ? n : null;
        }

        private NPC Reacquire()
        {
            NPC best = null;
            float bestDist = 600f;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (!n.active || !n.CanBeChasedBy(Projectile))
                    continue;
                float d = Vector2.Distance(n.Center, Projectile.Center);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = n;
                }
            }
            if (best != null)
                Projectile.ai[0] = best.whoAmI + 1;
            return best;
        }

        // Срабатывает в момент попадания: лечение (перк Torpedo Siphon, сила Leeching Warheads)
        // и пометка для взрыва (сила Volatile Payload).
        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            if (Projectile.owner != Main.myPlayer)
                return;

            Projectile.localAI[0] = 1f;
            Projectile.localAI[1] = target.whoAmI + 1f;

            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead)
                return;

            int heal = 0;
            if (owner.GetModPlayer<PerkPlayer>().HasActive(PerkDatabase.TorpedoSiphon))
                heal += PerkPlayer.TorpedoHealAmount;

            // Leeching Warheads: 10 ХП за попадание, цифра растёт с Ability Power
            if (owner.GetModPlayer<PowerPlayer>().HasActive(PowerDatabase.LeechWarheads))
                heal += (int)Math.Round(PowerDatabase.LeechBaseHeal * owner.GetModPlayer<StatsPlayer>().AbilityDamageMultiplier);

            if (heal > 0)
                owner.Heal(heal);
        }

        public override void OnKill(int timeLeft)
        {
            // Volatile Payload: при попадании торпеда взрывается (область создаёт владелец, её видят все)
            if (Projectile.owner == Main.myPlayer && Projectile.localAI[0] == 1f)
            {
                Player owner = Main.player[Projectile.owner];
                if (owner.active && owner.GetModPlayer<PowerPlayer>().HasActive(PowerDatabase.VolatilePayload))
                {
                    int idx = Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
                        ModContent.ProjectileType<PulsarSplashProjectile>(), PulsarTorpedoMinion.GetSplashDamage(owner), 0f,
                        Projectile.owner, Projectile.localAI[1]);

                    if (idx >= 0 && idx < Main.maxProjectiles)
                        Main.projectile[idx].CritChance = 5;
                }
            }

            if (Main.dedServ)
                return;

            SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.5f }, Projectile.Center);

            for (int i = 0; i < 14; i++)
            {
                Vector2 v = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 14f) * Main.rand.NextFloat(2f, 4.5f);
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Electric, v, 100, default, 0.9f);
                d.noGravity = true;
                d.noLight = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            SpriteBatch sb = Main.spriteBatch;
            Texture2D px = TextureAssets.MagicPixel.Value;
            Rectangle one = new Rectangle(0, 0, 1, 1);

            // Энергетический след: сужающийся и затухающий
            int len = ProjectileID.Sets.TrailCacheLength[Type];
            for (int i = len - 1; i >= 0; i--)
            {
                if (Projectile.oldPos[i] == Vector2.Zero)
                    continue;

                float prog = 1f - i / (float)len;
                Vector2 c = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
                float size = 2f + 6f * prog;
                Color col = Color.Lerp(new Color(40, 150, 220), new Color(190, 250, 255), prog) * (0.5f * prog);
                sb.Draw(px, c, one, col, Projectile.oldRot[i], new Vector2(0.5f, 0.5f), new Vector2(size, size * 1.8f), SpriteEffects.None, 0f);
            }

            // Корпус
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            int fh = tex.Height / Main.projFrames[Type];
            Rectangle src = new Rectangle(0, fh * Projectile.frame, tex.Width, fh);
            Color tint = Color.Lerp(lightColor, Color.White, 0.5f);
            sb.Draw(tex, Projectile.Center - Main.screenPosition, src, tint, Projectile.rotation, src.Size() / 2f, 1f, SpriteEffects.None, 0f);

            return false;
        }
    }
}