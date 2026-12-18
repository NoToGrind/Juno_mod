using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace Overwatch_Juno.Common.Utilities
{
    /// <summary>Мелкие помощники для процедурной отрисовки эффектов (линии, эллипсы, диски) через MagicPixel.</summary>
    public static class FxDraw
    {
        private static readonly Rectangle Src = new Rectangle(0, 0, 1, 1);

        /// <summary>Псевдослучайное число 0..1 по целому ключу (детерминированное, для частиц).</summary>
        public static float H(int n)
        {
            double s = Math.Sin(n * 12.9898) * 43758.5453;
            return (float)(s - Math.Floor(s));
        }

        public static void Rect(SpriteBatch sb, int x, int y, int w, int h, Color c)
        {
            if (w <= 0 || h <= 0 || c.A == 0)
                return;
            sb.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x, y, w, h), Src, c);
        }

        public static void Line(SpriteBatch sb, Vector2 a, Vector2 b, Color c, float thickness)
        {
            Vector2 e = b - a;
            float len = e.Length();
            if (len < 0.5f || c.A == 0)
                return;
            sb.Draw(TextureAssets.MagicPixel.Value, a, Src, c, e.ToRotation(), new Vector2(0f, 0.5f),
                new Vector2(len, thickness), SpriteEffects.None, 0f);
        }

        /// <summary>Эллипс из отрезков. phase — поворот начала (для вращающихся пунктирных колец).</summary>
        public static void Ring(SpriteBatch sb, Vector2 center, float rx, float ry, int segs, float thickness,
            Color c, float phase = 0f, bool dashed = false)
        {
            Vector2 prev = center + new Vector2((float)Math.Cos(phase) * rx, (float)Math.Sin(phase) * ry);
            for (int i = 1; i <= segs; i++)
            {
                float a = phase + MathHelper.TwoPi * i / segs;
                Vector2 p = center + new Vector2((float)Math.Cos(a) * rx, (float)Math.Sin(a) * ry);
                if (!dashed || i % 2 == 0)
                    Line(sb, prev, p, c, thickness);
                prev = p;
            }
        }

        /// <summary>Часть окружности (для индикаторов прогресса). fromAngle/toAngle в радианах.</summary>
        public static void Arc(SpriteBatch sb, Vector2 center, float r, float fromAngle, float toAngle, int segs,
            float thickness, Color c)
        {
            Vector2 prev = center + new Vector2((float)Math.Cos(fromAngle), (float)Math.Sin(fromAngle)) * r;
            for (int i = 1; i <= segs; i++)
            {
                float a = MathHelper.Lerp(fromAngle, toAngle, i / (float)segs);
                Vector2 p = center + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                Line(sb, prev, p, c, thickness);
                prev = p;
            }
        }

        /// <summary>Закрашенный диск построчно.</summary>
        public static void Disc(SpriteBatch sb, Vector2 center, int radius, Color c)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                int hw = (int)Math.Sqrt(Math.Max(0, radius * radius - dy * dy));
                Rect(sb, (int)center.X - hw, (int)center.Y + dy, hw * 2, 1, c);
            }
        }
    }
}