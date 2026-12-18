using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Overwatch_Juno.Common.Players;
using Overwatch_Juno.Common.Powers;

namespace Overwatch_Juno.UI
{
    /// <summary>
    /// Квадратная кнопка силы (без текста). Используется в двух режимах:
    ///  - слот на странице Powers (isSlot = true): показывает силу из слота, пустой или заблокированный слот;
    ///  - кнопка выбора на странице Select Powers: сила задана, надетая подсвечивается зелёным.
    /// Если power == null и это не слот — пустая неактивная ячейка.
    /// Подсказка рисуется в UpgradeMenu.Draw (поверх остальных элементов).
    /// </summary>
    public class PowerButton : SpaceButton
    {
        public readonly PowerDef Power;
        public readonly bool IsSlot;
        public readonly int SlotIndex;

        public PowerButton(PowerDef power, float size, bool isSlot = false, int slotIndex = 0) : base("", size, size)
        {
            Power = power;
            IsSlot = isSlot;
            SlotIndex = slotIndex;
        }

        protected override void DrawSelf(SpriteBatch sb)
        {
            Rectangle r = GetDimensions().ToRectangle();
            PowerPlayer pl = Main.LocalPlayer.GetModPlayer<PowerPlayer>();

            PowerDef p = IsSlot ? pl.GetSlotPower(SlotIndex) : Power;
            bool locked = IsSlot && !PowerPlayer.IsSlotUnlocked(SlotIndex);
            bool equipped = p != null && !locked && (IsSlot || pl.IsEquipped(p));
            bool hover = IsMouseHovering;

            Enabled = !locked && p != null;

            Color green = new Color(70, 235, 110);

            Color fill;
            if (locked || (p == null && !IsSlot)) fill = new Color(18, 16, 40);
            else if (equipped) fill = new Color(16, 52, 36);
            else if (hover && p != null) fill = new Color(54, 46, 124);
            else fill = new Color(24, 20, 64);

            Color border;
            if (equipped) border = hover ? new Color(150, 255, 180) : green;
            else if (locked || (p == null && !IsSlot)) border = new Color(50, 46, 90);
            else if (hover && p != null) border = new Color(165, 145, 255);
            else border = new Color(90, 72, 200);

            SpaceDraw.Rect(sb, r, fill * 0.97f);

            if (equipped)
                SpaceDraw.Outline(sb, new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), 2, green * 0.35f);

            SpaceDraw.Outline(sb, r, equipped ? 3 : 2, border);

            if (p != null)
            {
                // Иконка 8x8
                int cell = Math.Max(1, r.Width / 11);
                int iconSize = 8 * cell;
                int ox = r.X + (r.Width - iconSize) / 2;
                int oy = r.Y + (r.Height - iconSize) / 2;

                float dim = locked ? 0.25f : 1f;
                Color iconColor = p.IconColor * dim;

                for (int y = 0; y < 8; y++)
                {
                    string row = p.Icon[y];
                    for (int x = 0; x < 8; x++)
                    {
                        if (row[x] == '#')
                            SpaceDraw.Rect(sb, new Rectangle(ox + x * cell, oy + y * cell, cell, cell), iconColor);
                    }
                }
            }
            else if (locked)
            {
                // Замок
                Color lockColor = new Color(110, 110, 140);
                int cx = r.Center.X;
                int cy = r.Center.Y;
                SpaceDraw.Rect(sb, new Rectangle(cx - 8, cy - 2, 16, 12), lockColor);
                SpaceDraw.Outline(sb, new Rectangle(cx - 5, cy - 10, 10, 10), 2, lockColor);
                SpaceDraw.Rect(sb, new Rectangle(cx - 1, cy + 2, 2, 4), fill);
            }
            else if (IsSlot)
            {
                // Пустой открытый слот: плюс
                Color plus = new Color(120, 105, 220) * 0.8f;
                int cx = r.Center.X;
                int cy = r.Center.Y;
                SpaceDraw.Rect(sb, new Rectangle(cx - 8, cy - 1, 16, 2), plus);
                SpaceDraw.Rect(sb, new Rectangle(cx - 1, cy - 8, 2, 16), plus);
            }
        }
    }
}