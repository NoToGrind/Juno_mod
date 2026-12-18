using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Overwatch_Juno.Common.Utilities;

namespace Overwatch_Juno.Content.Projectiles.Ultimates
{
    /// <summary>
    /// Orbital Ray: луч света с неба, который движется вместе с владельцем.
    /// Это обычный снаряд — игра синхронизирует его, поэтому его видят все игроки.
    /// Усиления/лечение применяются в UltimatePlayer (каждый клиент проверяет себя сам).
    /// Вся графика процедурная (без текстур): полупрозрачный цилиндр, бегущие потоки,
    /// поднимающиеся кольца, спираль, частицы и вращающиеся кольца на земле.
    /// </summary>
    public class OrbitalRayProjectile : ModProjectile
    {
        public const int Duration = 8 * 60;
        public const float Radius = 130f;           // радиус области действия, пикселей (~8 клеток)

        private const float BeamHeight = 820f;
        private const int DescendTicks = 26;        // луч "падает" с неба столько тиков
        private const int FadeOutTicks = 24;

        // Текстура не нужна (всё рисуется кодом) — подставляем любую ванильную, чтобы мод не требовал .png
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.aiStyle = -1;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Duration;
            Projectile.netImportant = true;
        }

        public override bool ShouldUpdatePosition() => false;

        /// <summary>Находится ли игрок внутри области луча.</summary>
        public static bool Contains(Projectile ray, Player p)
        {
            float dx = Math.Abs(p.Center.X - ray.Center.X);
            float dy = p.Center.Y - ray.Center.Y;
            return dx <= Radius && dy >= -450f && dy <= 140f;
        }

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead)
            {
                Projectile.Kill();
                return;
            }

            Projectile.Center = owner.Center;

            int age = Duration - Projectile.timeLeft;
            float fade = Utils.Clamp(Projectile.timeLeft / (float)FadeOutTicks, 0f, 1f);

            if (age == 1 && !Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.8f }, owner.Center);

            // Очень слабый тёплый свет (чтобы не слепило)
            Lighting.AddLight(owner.Bottom + new Vector2(0f, -30f), 0.30f * fade, 0.24f * fade, 0.10f * fade);

            // Искры у основания
            if (!Main.dedServ && age > DescendTicks / 2 && Main.GameUpdateCount % 3 == 0)
            {
                Vector2 feet = owner.Bottom + new Vector2(0f, -2f);
                float a = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 pos = feet + new Vector2((float)Math.Cos(a) * Radius * Main.rand.NextFloat(0.6f, 1f),
                                                 (float)Math.Sin(a) * Radius * 0.26f);
                Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, new Vector2(0f, -Main.rand.NextFloat(1f, 2.5f)),
                    120, default, Main.rand.NextFloat(0.7f, 1.1f));
                d.noGravity = true;
                d.noLight = true;
            }
        }

        public override void OnKill(int timeLeft)
        {
            if (Main.dedServ)
                return;

            Player owner = Main.player[Projectile.owner];
            Vector2 feet = owner.Bottom + new Vector2(0f, -2f);
            for (int i = 0; i < 18; i++)
            {
                float a = MathHelper.TwoPi * i / 18f;
                Vector2 pos = feet + new Vector2((float)Math.Cos(a) * Radius * 0.9f, (float)Math.Sin(a) * Radius * 0.24f);
                Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, new Vector2(0f, -Main.rand.NextFloat(0.8f, 2f)),
                    120, default, 0.9f);
                d.noGravity = true;
                d.noLight = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active)
                return false;

            SpriteBatch sb = Main.spriteBatch;

            int age = Duration - Projectile.timeLeft;
            float fade = Utils.Clamp(Projectile.timeLeft / (float)FadeOutTicks, 0f, 1f);
            float d = Utils.Clamp(age / (float)DescendTicks, 0f, 1f);
            float ease = 1f - (1f - d) * (1f - d) * (1f - d);
            float t = Main.GlobalTimeWrappedHourly;

            Vector2 feet = owner.Bottom + new Vector2(0f, -2f) - Main.screenPosition;
            float top = feet.Y - BeamHeight;
            float head = top + BeamHeight * ease;       // видимая часть: [top, head]

            Color gold = new Color(255, 205, 100);
            Color pale = new Color(255, 238, 180);
            Color white = new Color(255, 250, 232);
            Color teal = new Color(150, 235, 255);

            // ===== Тело луча: полупрозрачный цилиндр (края светлее, центр плотнее) =====
            const int seg = 14;
            const int stripW = 6;
            int strips = (int)(Radius * 2f / stripW);
            int baseX = (int)Math.Round(feet.X - Radius);
            float segH = BeamHeight / seg;

            for (int k = 0; k < seg; k++)
            {
                int y0 = (int)Math.Round(top + k * segH);
                int y1 = (int)Math.Round(top + (k + 1) * segH);
                if (y0 >= head)
                    break;
                if (y1 > head)
                    y1 = (int)head;
                if (y1 <= y0)
                    continue;

                float v = (0.3f + 0.7f * (k + 0.5f) / seg) * fade;   // у земли плотнее, к небу прозрачнее

                for (int j = 0; j < strips; j++)
                {
                    float u = ((j + 0.5f) * stripW - Radius) / Radius;
                    float a = 0.075f + 0.055f * (1f - u * u);
                    FxDraw.Rect(sb, baseX + j * stripW, y0, stripW, y1 - y0, gold * (a * v));

                    float rim = MathHelper.SmoothStep(0f, 1f, Utils.Clamp((Math.Abs(u) - 0.84f) / 0.16f, 0f, 1f));
                    if (rim > 0f)
                        FxDraw.Rect(sb, baseX + j * stripW, y0, stripW, y1 - y0, pale * (0.17f * rim * v));

                    if (Math.Abs(u) < 0.2f)
                        FxDraw.Rect(sb, baseX + j * stripW, y0, stripW, y1 - y0, white * (0.05f * v));
                }
            }

            // ===== Бегущие вниз световые потоки =====
            for (int i = 0; i < 8; i++)
            {
                float u = (FxDraw.H(i * 7 + 1) * 2f - 1f) * 0.85f;
                float spd = 0.45f + 0.5f * FxDraw.H(i * 7 + 2);
                float len = 50f + 70f * FxDraw.H(i * 7 + 3);
                float phase = (t * spd + FxDraw.H(i * 7 + 4)) % 1f;
                float y = top + phase * (BeamHeight + len) - len;

                for (int s = 0; s < 6; s++)
                {
                    float sy0 = Math.Max(y + len * s / 6f, top);
                    float sy1 = Math.Min(y + len * (s + 1) / 6f, Math.Min(head, feet.Y));
                    if (sy1 <= sy0)
                        continue;
                    float al = 0.30f * (s + 1) / 6f * fade;
                    FxDraw.Rect(sb, (int)(feet.X + u * Radius) - 1, (int)sy0, 2, (int)(sy1 - sy0), pale * al);
                }
            }

            // ===== Кольца, поднимающиеся по цилиндру =====
            for (int r = 0; r < 5; r++)
            {
                float ph = (t * 0.35f + r / 5f) % 1f;
                float y = feet.Y - ph * BeamHeight * 0.8f;
                if (y < top || y > head)
                    continue;
                float al = (float)Math.Sin(ph * Math.PI) * 0.30f * fade;
                FxDraw.Ring(sb, new Vector2(feet.X, y), Radius * 0.97f, Radius * 0.22f, 44, 2f, gold * al);
            }

            // ===== Две спирали =====
            for (int hI = 0; hI < 2; hI++)
            {
                for (int s = 0; s < 56; s++)
                {
                    float f = s / 56f;
                    float y = feet.Y - f * BeamHeight * 0.75f;
                    if (y < top || y > head)
                        continue;

                    float ang = f * 14f + t * 2.6f + hI * MathHelper.Pi;
                    float x = feet.X + (float)Math.Cos(ang) * Radius * 0.78f;
                    float depth = 0.5f + 0.5f * (float)Math.Sin(ang);        // передняя часть ярче
                    float al = (0.10f + 0.22f * depth) * (1f - f * 0.6f) * fade;
                    int sz = (int)(2f + depth * 1.5f);
                    FxDraw.Rect(sb, (int)x, (int)y, sz, sz, (hI == 0 ? pale : teal) * al);
                }
            }

            // ===== Частицы (мотыльки света) =====
            for (int i = 0; i < 36; i++)
            {
                float u = FxDraw.H(i * 3 + 11) * 2f - 1f;
                float spd = 0.15f + 0.25f * FxDraw.H(i * 3 + 12);
                float ph = (t * spd + FxDraw.H(i * 3 + 13)) % 1f;
                float y = feet.Y - ph * BeamHeight * 0.9f;
                if (y < top || y > head)
                    continue;

                float x = feet.X + u * Radius * 0.92f + (float)Math.Sin(t * 2f + i) * 4f;
                float al = (float)Math.Sin(ph * Math.PI) * 0.7f * fade;
                int sz = i % 5 == 0 ? 3 : 2;
                FxDraw.Rect(sb, (int)x, (int)y, sz, sz, (i % 4 == 0 ? teal : white) * al);
            }

            // ===== Основание на земле: диск, кольца, волны =====
            float ry = Radius * 0.26f;
            int iry = (int)ry;
            float baseA = ease * fade;

            for (int dy = -iry; dy <= iry; dy++)
            {
                float k = dy / ry;
                float hw = Radius * (float)Math.Sqrt(Math.Max(0f, 1f - k * k));
                FxDraw.Rect(sb, (int)(feet.X - hw), (int)feet.Y + dy, (int)(hw * 2f), 1, gold * (0.10f * baseA));
            }

            FxDraw.Ring(sb, feet, Radius, ry, 64, 3f, pale * (0.40f * baseA));
            FxDraw.Ring(sb, feet, Radius * 0.74f, ry * 0.74f, 48, 2f, gold * (0.45f * baseA), t * 0.7f, true);
            FxDraw.Ring(sb, feet, Radius * 0.48f, ry * 0.48f, 36, 2f, teal * (0.40f * baseA), -t * 1.1f, true);

            float w = (t * 0.8f) % 1f;
            FxDraw.Ring(sb, feet, Radius * w, ry * w, 40, 2f, pale * (0.35f * (1f - w) * baseA));

            // ===== Вспышка-ударная волна в момент "приземления" =====
            int since = age - DescendTicks;
            if (since >= 0 && since <= 30)
            {
                float k = since / 30f;
                float s2 = 0.3f + 1.3f * k;
                FxDraw.Ring(sb, feet, Radius * s2, ry * s2, 56, 3f, white * (0.55f * (1f - k) * fade));
            }

            return false;
        }
    }
}