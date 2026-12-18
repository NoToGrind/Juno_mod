using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.UI;

namespace Overwatch_Juno.UI
{
    /// <summary>Мелкие помощники для рисования прямоугольников.</summary>
    internal static class SpaceDraw
    {
        private static readonly Rectangle Src = new Rectangle(0, 0, 1, 1);

        public static void Rect(SpriteBatch sb, Rectangle r, Color c)
        {
            sb.Draw(TextureAssets.MagicPixel.Value, r, Src, c);
        }

        public static void Outline(SpriteBatch sb, Rectangle r, int t, Color c)
        {
            Rect(sb, new Rectangle(r.X, r.Y, r.Width, t), c);
            Rect(sb, new Rectangle(r.X, r.Bottom - t, r.Width, t), c);
            Rect(sb, new Rectangle(r.X, r.Y + t, t, r.Height - 2 * t), c);
            Rect(sb, new Rectangle(r.Right - t, r.Y + t, t, r.Height - 2 * t), c);
        }

        /// <summary>Угловые "скобки" в стиле sci-fi интерфейса.</summary>
        public static void Brackets(SpriteBatch sb, Rectangle r, int len, int t, Color c)
        {
            // верх-лево
            Rect(sb, new Rectangle(r.X, r.Y, len, t), c);
            Rect(sb, new Rectangle(r.X, r.Y, t, len), c);
            // верх-право
            Rect(sb, new Rectangle(r.Right - len, r.Y, len, t), c);
            Rect(sb, new Rectangle(r.Right - t, r.Y, t, len), c);
            // низ-лево
            Rect(sb, new Rectangle(r.X, r.Bottom - t, len, t), c);
            Rect(sb, new Rectangle(r.X, r.Bottom - len, t, len), c);
            // низ-право
            Rect(sb, new Rectangle(r.Right - len, r.Bottom - t, len, t), c);
            Rect(sb, new Rectangle(r.Right - t, r.Bottom - len, t, len), c);
        }
    }

    /// <summary>Главная панель: тёмный космический градиент + мерцающие звёзды.</summary>
    public class SpacePanel : UIElement
    {
        private struct Star
        {
            public float X, Y, Phase, Speed;
            public int Size;
        }

        private readonly Star[] stars;

        public SpacePanel()
        {
            var rng = new Random(7);
            stars = new Star[70];
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = new Star
                {
                    X = (float)rng.NextDouble(),
                    Y = (float)rng.NextDouble(),
                    Phase = (float)(rng.NextDouble() * MathHelper.TwoPi),
                    Speed = 0.6f + (float)rng.NextDouble() * 1.4f,
                    Size = rng.NextDouble() < 0.15 ? 2 : 1
                };
            }
        }

        protected override void DrawSelf(SpriteBatch sb)
        {
            Rectangle r = GetDimensions().ToRectangle();

            // Вертикальный градиент
            Color top = new Color(14, 12, 44);
            Color bottom = new Color(34, 20, 78);
            const int strips = 32;
            for (int i = 0; i < strips; i++)
            {
                int y0 = r.Y + r.Height * i / strips;
                int y1 = r.Y + r.Height * (i + 1) / strips;
                Color c = Color.Lerp(top, bottom, i / (float)(strips - 1)) * 0.95f;
                SpaceDraw.Rect(sb, new Rectangle(r.X, y0, r.Width, y1 - y0), c);
            }

            // Звёзды
            float t = Main.GlobalTimeWrappedHourly;
            foreach (Star s in stars)
            {
                float b = 0.35f + 0.65f * (0.5f + 0.5f * (float)Math.Sin(t * s.Speed + s.Phase));
                int px = r.X + 6 + (int)(s.X * (r.Width - 12));
                int py = r.Y + 6 + (int)(s.Y * (r.Height - 12));
                SpaceDraw.Rect(sb, new Rectangle(px, py, s.Size, s.Size), new Color(200, 210, 255) * b);
            }

            // Рамка
            SpaceDraw.Outline(sb, r, 2, new Color(90, 72, 200));
            SpaceDraw.Outline(sb, new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6), 1, new Color(150, 130, 255) * 0.25f);
            SpaceDraw.Brackets(sb, r, 12, 2, new Color(180, 160, 255));
        }
    }

    /// <summary>Кнопка в космическом стиле: наведение, выбранное и отключённое состояние.</summary>
    public class SpaceButton : UIElement
    {
        public string Text;
        public float TextScale;
        public bool Selected;
        public bool Enabled = true;

        public SpaceButton(string text, float width, float height, float textScale = 0.9f)
        {
            Text = text;
            TextScale = textScale;
            Width.Set(width, 0f);
            Height.Set(height, 0f);
        }

        public override void MouseOver(UIMouseEvent evt)
        {
            base.MouseOver(evt);
            if (Enabled)
                SoundEngine.PlaySound(SoundID.MenuTick);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            if (!Enabled)
                return;
            SoundEngine.PlaySound(SoundID.MenuOpen);
            base.LeftClick(evt);
        }

        protected override void DrawSelf(SpriteBatch sb)
        {
            Rectangle r = GetDimensions().ToRectangle();

            Color fill, border, text;
            if (!Enabled)
            {
                fill = new Color(18, 16, 40);
                border = new Color(50, 46, 90);
                text = new Color(110, 110, 140);
            }
            else if (Selected)
            {
                fill = new Color(74, 58, 176);
                border = new Color(205, 185, 255);
                text = Color.White;
            }
            else if (IsMouseHovering)
            {
                fill = new Color(54, 46, 124);
                border = new Color(165, 145, 255);
                text = Color.White;
            }
            else
            {
                fill = new Color(24, 20, 64);
                border = new Color(90, 72, 200);
                text = new Color(215, 215, 255);
            }

            SpaceDraw.Rect(sb, r, fill * 0.97f);
            SpaceDraw.Outline(sb, r, 2, border);
            if (Enabled && (Selected || IsMouseHovering))
                SpaceDraw.Outline(sb, new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6), 1, border * 0.3f);

            Utils.DrawBorderString(sb, Text, new Vector2(r.Center.X, r.Center.Y + 2), text, TextScale, 0.5f, 0.5f);
        }
    }
}