using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Overwatch_Juno.Common.Players;
using Overwatch_Juno.Common.Powers;
using Overwatch_Juno.Common.Stats;
using Overwatch_Juno.Common.Utilities;

namespace Overwatch_Juno.Content.Projectiles.Minions
{
    /// <summary>
    /// Дрон Pulsar Torpedoes. Парит над игроком по эллипсу (два дрона на противоположных сторонах — не сталкиваются),
    /// раз в 4 секунды захватывает цель (прицел сжимается ~1 секунду) и выпускает самонаводящуюся торпеду.
    ///
    /// ai[0] — номер дрона (бит 0: 0/1) + флаг быстрой стрельбы (бит 1, сила Rapid Barrage), ai[1] — таймер выстрела,
    /// ai[2] — захваченная цель (индекс NPC + 1, 0 — нет).
    /// Решения (захват/выстрел) принимает клиент владельца, остальные клиенты получают ai[] по сети.
    /// </summary>
    public class PulsarTorpedoMinion : ModProjectile
    {
        public const int NormalInterval = 240;                  // 4 секунды между выстрелами
        public const int FastInterval = 120;                    // с силой Rapid Barrage — в 2 раза быстрее
        public const int LockTicks = 60;                        // время захвата цели
        private const float Range = 720f;

        private bool Fast => ((int)Projectile.ai[0] & 2) != 0;
        private int FireInterval => Fast ? FastInterval : NormalInterval;
        private int ReadyTime => FireInterval - LockTicks;      // с этого момента ищем цель

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = 4;
            Main.projPet[Type] = true;
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 26;
            Projectile.height = 22;
            Projectile.aiStyle = -1;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            Projectile.minion = true;
            Projectile.minionSlots = 0f;     // не занимает слоты миньонов (они всё равно отключены артефактом)
            Projectile.penetrate = -1;
            Projectile.timeLeft = 2;
            Projectile.DamageType = ModContent.GetInstance<JunoAbilityDamage>();
        }

        public override bool? CanCutTiles() => false;

        /// <summary>
        /// Базовый урон торпеды по прогрессу мира (без бонусов). От него же считается урон взрыва.
        /// Подкрутите числа под баланс.
        /// </summary>
        public static int GetStageBaseDamage()
        {
            int dmg = 40;
            if (NPC.downedBoss1) dmg = 50;                  // Глаз Ктулху / Мозг-Пожиратель
            if (NPC.downedBoss2) dmg = 65;
            if (NPC.downedBoss3) dmg = 85;                  // Скелетрон
            if (Main.hardMode) dmg = 130;
            if (NPC.downedMechBossAny) dmg = 180;
            if (NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3) dmg = 230;
            if (NPC.downedPlantBoss) dmg = 300;
            if (NPC.downedGolemBoss) dmg = 380;
            if (NPC.downedAncientCultist) dmg = 450;
            if (NPC.downedMoonlord) dmg = 650;
            return dmg;
        }

        /// <summary>Общий множитель урона торпед и взрыва: Ability Power и сила Rapid Barrage.</summary>
        private static float DamageMultiplier(Player owner)
        {
            float mult = owner.GetModPlayer<StatsPlayer>().AbilityDamageMultiplier;
            if (owner.GetModPlayer<PowerPlayer>().HasActive(PowerDatabase.RapidBarrage))
                mult *= 1f + PowerDatabase.RapidDamageBonus;
            return mult;
        }

        /// <summary>Урон одной торпеды: растёт с прогрессом мира и умножается на Ability Power владельца.</summary>
        public static int GetTorpedoDamage(Player owner)
        {
            return Math.Max(1, (int)(GetStageBaseDamage() * DamageMultiplier(owner)));
        }

        /// <summary>
        /// Урон взрыва (сила Volatile Payload): 30 на старте игры, дальше растёт с прогрессом мира
        /// так же, как урон торпеды, и умножается на Ability Power.
        /// </summary>
        public static int GetSplashDamage(Player owner)
        {
            float stage = GetStageBaseDamage() / 40f;
            return Math.Max(1, (int)(PowerDatabase.SplashBaseDamage * stage * DamageMultiplier(owner)));
        }

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            ArtifactPlayer ap = owner.GetModPlayer<ArtifactPlayer>();

            // Только владелец решает, когда дрон исчезает (снял артефакт / умер)
            if (Projectile.owner == Main.myPlayer && (!owner.active || owner.dead || !ap.PulsarTorpedoes))
            {
                Projectile.Kill();
                return;
            }
            Projectile.timeLeft = 2;

            // Сила Rapid Barrage: владелец кладёт флаг быстрой стрельбы в ai[0] (синхронизируется по сети)
            if (Projectile.owner == Main.myPlayer)
            {
                bool wantFast = owner.GetModPlayer<PowerPlayer>().HasActive(PowerDatabase.RapidBarrage);
                if (wantFast != Fast)
                {
                    Projectile.ai[0] = ((int)Projectile.ai[0] & 1) | (wantFast ? 2 : 0);
                    Projectile.netUpdate = true;
                }
            }

            Projectile.localAI[1]++;
            int slot = (int)Projectile.ai[0] & 1;

            // ===== Полёт: эллипс над головой, дроны на противоположных сторонах =====
            float angle = Projectile.localAI[1] * 0.03f + slot * MathHelper.Pi;
            Vector2 anchor = owner.Center + new Vector2(0f, -78f);
            Vector2 want = anchor + new Vector2((float)Math.Cos(angle) * 72f, (float)Math.Sin(angle) * 20f);
            Vector2 toWant = want - Projectile.Center;

            if (toWant.Length() > 900f)
            {
                Projectile.Center = want;
                Projectile.velocity = Vector2.Zero;
            }
            else
            {
                Vector2 v = toWant * 0.14f;
                if (v.Length() > 14f)
                    v = v.SafeNormalize(Vector2.Zero) * 14f;
                Projectile.velocity = v;
            }

            // Не залетать друг в друга
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile q = Main.projectile[i];
                if (!q.active || q.whoAmI == Projectile.whoAmI || q.type != Projectile.type || q.owner != Projectile.owner)
                    continue;
                Vector2 diff = Projectile.Center - q.Center;
                float dd = diff.Length();
                if (dd < 44f)
                    Projectile.velocity += diff.SafeNormalize(Vector2.UnitY) * (44f - dd) * 0.1f;
            }

            // ===== Захват цели и выстрел =====
            NPC target = GetLockedTarget();
            bool locked = target != null;

            // Таймер идёт на всех клиентах одинаково; владелец корректирует его и рассылает ai[]
            if (Projectile.ai[1] < ReadyTime)
                Projectile.ai[1]++;
            else if (locked && Projectile.ai[1] < FireInterval)
                Projectile.ai[1]++;

            if (Projectile.owner == Main.myPlayer && Projectile.ai[1] >= ReadyTime)
            {
                if (!locked)
                {
                    NPC found = FindTarget(owner);
                    if (found != null)
                    {
                        Projectile.ai[2] = found.whoAmI + 1;
                        Projectile.ai[1] = ReadyTime;
                        Projectile.netUpdate = true;
                        SoundEngine.PlaySound(SoundID.MaxMana, Projectile.Center);
                    }
                    else
                    {
                        Projectile.ai[2] = 0f;
                        Projectile.ai[1] = ReadyTime;
                    }
                }
                else if (Projectile.ai[1] >= FireInterval)
                {
                    Fire(owner, target);
                    Projectile.ai[1] = 0f;
                    Projectile.ai[2] = 0f;
                    Projectile.netUpdate = true;
                }
            }

            // ===== Направление, наклон, кадры =====
            if (locked)
            {
                Vector2 dir = target.Center - Projectile.Center;
                Projectile.spriteDirection = dir.X >= 0f ? 1 : -1;
                float a = (float)Math.Atan2(dir.Y, Math.Abs(dir.X)) * Projectile.spriteDirection;
                Projectile.rotation = MathHelper.Lerp(Projectile.rotation, MathHelper.Clamp(a, -0.6f, 0.6f), 0.2f);
            }
            else
            {
                if (Math.Abs(Projectile.velocity.X) > 0.6f)
                    Projectile.spriteDirection = Projectile.velocity.X >= 0f ? 1 : -1;
                Projectile.rotation = MathHelper.Lerp(Projectile.rotation, Projectile.velocity.X * 0.03f, 0.15f);
            }

            if (++Projectile.frameCounter >= 5)
            {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % 4;
            }

            Lighting.AddLight(Projectile.Center, 0.06f, 0.12f, 0.16f);
        }

        private NPC GetLockedTarget()
        {
            int idx = (int)Projectile.ai[2] - 1;
            if (idx < 0 || idx >= Main.maxNPCs)
                return null;
            NPC n = Main.npc[idx];
            if (!n.active || !n.CanBeChasedBy(Projectile))
                return null;
            if (Vector2.Distance(n.Center, Main.player[Projectile.owner].Center) > Range + 160f)
                return null;
            return n;
        }

        private NPC FindTarget(Player owner)
        {
            // Приоритет — цель, на которую игрок указал миньонам
            int forced = owner.MinionAttackTargetNPC;
            if (forced >= 0 && forced < Main.maxNPCs)
            {
                NPC f = Main.npc[forced];
                if (f.active && f.CanBeChasedBy(Projectile) && Vector2.Distance(f.Center, owner.Center) <= Range)
                    return f;
            }

            NPC best = null;
            float bestDist = Range;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (!n.active || !n.CanBeChasedBy(Projectile))
                    continue;
                float dist = Vector2.Distance(n.Center, owner.Center);
                if (dist >= bestDist)
                    continue;
                // Торпеды летят сквозь блоки, поэтому проверка прямой видимости не нужна
                bestDist = dist;
                best = n;
            }
            return best;
        }

        private void Fire(Player owner, NPC target)
        {
            Vector2 dir = (target.Center - Projectile.Center).SafeNormalize(new Vector2(Projectile.spriteDirection, 0f));
            float side = Main.rand.NextBool() ? 1f : -1f;
            Vector2 vel = dir.RotatedBy(side * 0.9f) * 5.5f;      // торпеда сначала вылетает в сторону, затем наводится

            int idx = Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center + dir * 10f, vel,
                ModContent.ProjectileType<PulsarTorpedoProjectile>(), GetTorpedoDamage(owner), 1.5f,
                Projectile.owner, target.whoAmI + 1f);

            if (idx >= 0 && idx < Main.maxProjectiles)
                Main.projectile[idx].CritChance = 5;

            SoundEngine.PlaySound(SoundID.Item61 with { Volume = 0.7f }, Projectile.Center);
        }

        // ===== Отрисовка =====

        public override bool PreDraw(ref Color lightColor)
        {
            SpriteBatch sb = Main.spriteBatch;
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            int fh = tex.Height / Main.projFrames[Type];
            Rectangle src = new Rectangle(0, fh * Projectile.frame, tex.Width, fh);
            SpriteEffects fx = Projectile.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Vector2 pos = Projectile.Center - Main.screenPosition;

            // Лёгкая подсветка, чтобы дрон не тонул в темноте
            Color c = Color.Lerp(lightColor, Color.White, 0.4f);
            sb.Draw(tex, pos, src, c, Projectile.rotation, src.Size() / 2f, 1f, fx, 0f);

            NPC target = GetLockedTarget();
            if (target != null)
            {
                float p = Utils.Clamp((Projectile.ai[1] - ReadyTime) / LockTicks, 0f, 1f);
                DrawLock(sb, target, p);
            }

            return false;
        }

        private void DrawLock(SpriteBatch sb, NPC target, float p)
        {
            float t = Main.GlobalTimeWrappedHourly;
            Color col = Color.Lerp(new Color(150, 235, 255), new Color(255, 150, 60), p);

            Vector2 nose = Projectile.Center + new Vector2(Projectile.spriteDirection * 15f, 4f) - Main.screenPosition;
            Vector2 tc = target.Center - Main.screenPosition;

            // Свечение на носу (растёт при захвате)
            FxDraw.Disc(sb, nose, 5, col * (0.10f + 0.12f * p));
            FxDraw.Disc(sb, nose, 3, col * (0.20f + 0.25f * p));

            // Пунктирный луч наведения
            float dist = Vector2.Distance(nose, tc);
            int n = Math.Max(1, (int)(dist / 10f));
            for (int i = 0; i < n; i += 2)
            {
                Vector2 a = Vector2.Lerp(nose, tc, i / (float)n);
                Vector2 b = Vector2.Lerp(nose, tc, (i + 0.6f) / n);
                FxDraw.Line(sb, a, b, col * (0.15f + 0.45f * p), 1.5f);
            }

            // Прицел: уголки сжимаются вокруг цели
            float finalR = Math.Max(16f, Math.Max(target.width, target.height) * 0.5f + 4f);
            float e = 1f - (1f - p) * (1f - p);
            float r = MathHelper.Lerp(finalR + 36f, finalR, e);
            float rot = t * 2.2f + p * 2f;

            for (int k = 0; k < 4; k++)
            {
                float a0 = rot + k * MathHelper.PiOver2 - 0.28f;
                FxDraw.Arc(sb, tc, r, a0, a0 + 0.56f, 4, 2f, col * 0.9f);
            }

            // Риски к центру
            for (int k = 0; k < 4; k++)
            {
                float a = k * MathHelper.PiOver2 + MathHelper.PiOver4;
                Vector2 dir = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                FxDraw.Line(sb, tc + dir * (r * 0.55f), tc + dir * (r * 0.8f), col * 0.7f, 1.5f);
            }

            // Прогресс захвата
            FxDraw.Arc(sb, tc, r * 0.5f, -MathHelper.PiOver2, -MathHelper.PiOver2 + MathHelper.TwoPi * p, 20, 2f, col * 0.8f);

            if (p > 0.9f)
                FxDraw.Disc(sb, tc, 3, new Color(255, 120, 60) * (0.5f + 0.4f * (float)Math.Sin(t * 30f)));
        }
    }
}