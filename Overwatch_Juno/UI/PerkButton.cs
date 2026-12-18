using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Overwatch_Juno.Common.Perks;
using Overwatch_Juno.Common.Players;

namespace Overwatch_Juno.UI
{
    /// <summary>
    /// Квадратная кнопка перка без текста. Надетый перк подсвечивается зелёным контуром.
    /// Всплывающая подсказка рисуется в UpgradeMenu.Draw (поверх остальных элементов).
    /// Наследуется от SpaceButton, чтобы клик по ней не начинал перетаскивание меню.
    /// </summary>
    public class PerkButton : SpaceButton
    {
        public readonly PerkDef Perk;

        public PerkButton(PerkDef perk, float size) : base("", size, size)
        {
            Perk = perk;
        }

        protected override void DrawSelf(SpriteBatch sb)
        {
            Rectangle r = GetDimensions().ToRectangle();
            PerkPlayer pp = Main.LocalPlayer.GetModPlayer<PerkPlayer>();

            bool equipped = pp.IsEquipped(Perk);
            bool locked = Perk.Rarity == PerkRarity.Epic && !Main.hardMode;
            bool hover = IsMouseHovering;

            Color green = new Color(70, 235, 110);

            Color fill;
            if (locked) fill = new Color(18, 16, 40);
            else if (equipped) fill = new Color(16, 52, 36);
            else if (hover) fill = new Color(54, 46, 124);
            else fill = new Color(24, 20, 64);

            Color border;
            if (equipped) border = hover ? new Color(150, 255, 180) : green;
            else if (locked) border = new Color(50, 46, 90);
            else if (hover) border = new Color(165, 145, 255);
            else border = new Color(90, 72, 200);

            SpaceDraw.Rect(sb, r, fill * 0.97f);

            if (equipped)
                SpaceDraw.Outline(sb, new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), 2, green * 0.35f);

            SpaceDraw.Outline(sb, r, equipped ? 3 : 2, border);

            // Иконка 8x8
            int cell = Math.Max(1, r.Width / 14);
            int iconSize = 8 * cell;
            int ox = r.X + (r.Width - iconSize) / 2;
            int oy = r.Y + (r.Height - iconSize) / 2;

            float dim = locked ? 0.25f : (equipped || pp.Funds >= Perk.Cost) ? 1f : 0.5f;
            Color iconColor = Perk.IconColor * dim;

            for (int y = 0; y < 8; y++)
            {
                string row = Perk.Icon[y];
                for (int x = 0; x < 8; x++)
                {
                    if (row[x] == '#')
                        SpaceDraw.Rect(sb, new Rectangle(ox + x * cell, oy + y * cell, cell, cell), iconColor);
                }
            }
        }
    }
}