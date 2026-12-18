using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;
using Overwatch_Juno.Common.Players;

namespace Overwatch_Juno.Common.Systems
{
    /// <summary>
    /// Полоска здоровья в стиле Overwatch в левом нижнем углу экрана:
    /// скошенная полоса с делениями каждые 25 ХП, слева — число текущего ХП.
    /// Сегменты (слева направо): обычное ХП (белое) | броня (оранжевая) | щиты (синие) | оверхп (зелёный).
    /// Незаполненная часть каждого сегмента показывается тёмной версией его цвета.
    ///
    /// Слой вставляется ПЕРЕД "Vanilla: Resource Bars", то есть раньше меню (оно рисуется на месте инвентаря),
    /// поэтому меню всегда перекрывает эту полоску, а не наоборот.
    /// </summary>
    public class HealthLayerHud : ModSystem
    {
        // ===== Макет (подкручивайте под вкус) =====
        internal const int MarginLeft = 40;     // отступ от левого края экрана
        internal const int MarginBottom = 44;   // отступ от нижнего края экрана
        internal const int NumberW = 96;        // место под число ХП слева от полосы
        internal const int BarW = 320;          // ширина полосы
        internal const int BarH = 20;           // высота полосы
        internal const int Slant = 12;          // насколько верх полосы сдвинут вправо (скос)

        internal const int BarX = MarginLeft + NumberW;
        /// <summary>Правая граница HUD здоровья (нужна панели характеристик, чтобы не наезжать).</summary>
        internal const int RightEdge = BarX + BarW + Slant;

        // ===== Цвета =====
        private static readonly Color BaseColor = new Color(240, 240, 240);
        private static readonly Color LowColor = new Color(235, 65, 65);
        private static readonly Color ArmorColor = new Color(255, 170, 40);
        private static readonly Color ShieldColor = new Color(80, 170, 255);
        private static readonly Color OverColor = new Color(90, 235, 120);

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int index = layers.FindIndex(l => l.Name.Equals("Vanilla: Resource Bars"));
            if (index == -1)
                index = layers.FindIndex(l => l.Name.Equals("Vanilla: Inventory"));
            if (index == -1)
                return;

            layers.Insert(index, new LegacyGameInterfaceLayer(
                "Overwatch_Juno: HealthLayers",
                delegate
                {
                    DrawBar();
                    return true;
                },
                InterfaceScaleType.UI));
        }

        private static void DrawBar()
        {
            if (Main.dedServ || Main.gameMenu || Main.hideUI)
                return;

            Player player = Main.LocalPlayer;
            if (player == null || !player.active || player.dead)
                return;

            PerkPlayer pp = player.GetModPlayer<PerkPlayer>();

            int armorMax = pp.ArmorSegment;
            int shieldMax = pp.ShieldSegment;
            int overMax = pp.OverSegment;
            int baseMax = pp.BaseSegment;
            if (baseMax + armorMax + shieldMax + overMax <= 0)
                baseMax = player.statLifeMax2;   // самый первый тик, пока сегменты не посчитаны

            int total = baseMax + armorMax + shieldMax + overMax;
            if (total <= 0)
                return;

            SpriteBatch sb = Main.spriteBatch;
            Texture2D px = TextureAssets.MagicPixel.Value;
            var font = FontAssets.MouseText.Value;

            int barY = Main.screenHeight - MarginBottom - BarH;

            // ----- Скошенная рамка и фон -----
            Slanted(sb, px, BarX, barY, -2, BarW + 2, Color.Black * 0.9f, 2);
            Slanted(sb, px, BarX, barY, 0, BarW, new Color(26, 28, 38), 0);

            // ----- Сегменты -----
            bool low = player.statLife / (float)total <= 0.25f;
            int[] max = { baseMax, armorMax, shieldMax, overMax };
            int[] cur = { pp.BaseCur, pp.ArmorCur, pp.ShieldCur, pp.OverCur };
            Color[] col = { low ? LowColor : BaseColor, ArmorColor, ShieldColor, OverColor };

            int cum = 0;
            for (int i = 0; i < 4; i++)
            {
                if (max[i] <= 0)
                    continue;

                int x0 = (int)Math.Round(BarW * cum / (float)total);
                cum += max[i];
                int x1 = (int)Math.Round(BarW * cum / (float)total);

                // Тёмная версия цвета — максимум сегмента
                Slanted(sb, px, BarX, barY, x0, x1, col[i] * 0.28f, 0);

                // Яркая — текущее значение
                int fill = (int)Math.Round((x1 - x0) * cur[i] / (float)max[i]);
                if (cur[i] > 0 && fill <= 0)
                    fill = 1;
                Slanted(sb, px, BarX, barY, x0, x0 + fill, col[i], 0);

                // Тёмный разделитель между сегментами
                if (i > 0 && x0 > 0)
                    Slanted(sb, px, BarX, barY, x0 - 1, x0 + 1, Color.Black * 0.8f, 0);
            }

            // ----- Деления (каждые 25 ХП, реже, если полоса очень длинная) -----
            int tickEvery = 25;
            while (total / tickEvery > 30)
                tickEvery *= 2;

            for (int v = tickEvery; v < total; v += tickEvery)
            {
                int tx = (int)Math.Round(BarW * v / (float)total);
                Slanted(sb, px, BarX, barY, tx, tx + 1, Color.Black * 0.5f, 0);
            }

            // ----- Число текущего ХП слева от полосы -----
            Color numColor = low ? LowColor : Color.White;
            Utils.DrawBorderString(sb, player.statLife.ToString(),
                new Vector2(BarX - 12, barY + BarH / 2f + 2), numColor, 1.9f, 1f, 0.5f);

            // ----- Подписи над полосой: Armor / Shield / Overheal (только если есть) -----
            float cx = BarX + Slant;
            int ty = barY - 22;
            cx = DrawTag(sb, font, "Armor", pp.ArmorCur, armorMax, ArmorColor, cx, ty);
            cx = DrawTag(sb, font, "Shield", pp.ShieldCur, shieldMax, ShieldColor, cx, ty);
            DrawTag(sb, font, "Overheal", pp.OverCur, overMax, OverColor, cx, ty);
        }

        private static float DrawTag(SpriteBatch sb, DynamicSpriteFont font, string name, int cur, int max, Color color, float x, int y)
        {
            if (max <= 0)
                return x;

            const float scale = 0.7f;
            string text = $"{name} {cur}/{max}";
            Utils.DrawBorderString(sb, text, new Vector2(x, y), color, scale);
            return x + font.MeasureString(text).X * scale + 14f;
        }

        /// <summary>
        /// Рисует скошенный (параллелограмм) участок полосы от x0 до x1 (относительно начала полосы).
        /// Каждая строка пикселей сдвигается вправо тем сильнее, чем она выше — получается скос "/".
        /// pad — на сколько строк выйти за верх и низ (для рамки).
        /// </summary>
        private static void Slanted(SpriteBatch sb, Texture2D px, int originX, int y, int x0, int x1, Color c, int pad)
        {
            if (x1 <= x0)
                return;

            var src = new Rectangle(0, 0, 1, 1);
            for (int r = -pad; r < BarH + pad; r++)
            {
                int off = (int)(Slant * (BarH - 1 - r) / (float)(BarH - 1));
                sb.Draw(px, new Rectangle(originX + x0 + off, y + r, x1 - x0, 1), src, c);
            }
        }
    }
}