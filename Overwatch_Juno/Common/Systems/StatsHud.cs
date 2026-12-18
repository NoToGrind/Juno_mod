using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using Overwatch_Juno.Common.Players;
using Overwatch_Juno.UI;

namespace Overwatch_Juno.Common.Systems
{
    /// <summary>
    /// Панель характеристик героя со шкалами. Видна ТОЛЬКО при открытом инвентаре.
    /// Стоит в нижней части экрана справа от полосы здоровья.
    /// Слой вставляется раньше меню перков, поэтому меню перекрывает панель, а не наоборот.
    /// </summary>
    public class StatsHud : ModSystem
    {
        private const int ColW = 200;       // ширина одной колонки
        private const int Pad = 14;         // внутренний отступ панели
        private const int RowH = 30;        // высота строки (подпись + шкала)
        private const int HeaderH = 24;     // высота заголовка
        private const int RowsPerCol = 4;
        private const int BarH = 5;

        private static readonly Color LabelColor = new Color(205, 195, 255);
        private static readonly Color ValueColor = Color.White;

        private class Row
        {
            public string Label;
            public Func<StatsPlayer, float> Get;
            public string Prefix;
            public string Suffix;
            public float Cap;       // значение, при котором шкала заполнена полностью
            public Color Color;

            public Row(string label, Func<StatsPlayer, float> get, string prefix, string suffix, float cap, Color color)
            {
                Label = label;
                Get = get;
                Prefix = prefix;
                Suffix = suffix;
                Cap = cap;
                Color = color;
            }
        }

        // Порядок: сначала левая колонка сверху вниз, затем правая
        private static readonly Row[] Rows =
        {
            new Row("Weapon Power",         s => s.WeaponPower,          "",  "%",  100f, new Color(255, 150, 70)),
            new Row("Ability Power",        s => s.AbilityPower,         "",  "%",  100f, new Color(190, 120, 255)),
            new Row("Ultimate Cooldown",    s => s.UltimateCooldown,     "-", "%",  100f, new Color(255, 215, 90)),
            new Row("Damage Reduction",     s => s.DamageReduction,      "",  "%",  100f, new Color(120, 190, 255)),

            new Row("Ability Attack Speed", s => s.AbilityAttackSpeed,   "",  "%",  100f, new Color(90, 220, 255)),
            new Row("Ability Heal/s",       s => s.AbilityHealPerSecond, "",  "/s", 100f, new Color(90, 235, 120)),
            new Row("Weapon Crit Damage",   s => s.WeaponCritDamage,     "",  "%",  100f, new Color(255, 110, 90)),
            new Row("Ability Crit Damage",  s => s.AbilityCritDamage,    "",  "%",  100f, new Color(235, 110, 220)),
        };

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int index = layers.FindIndex(l => l.Name.Equals("Vanilla: Resource Bars"));
            if (index == -1)
                index = layers.FindIndex(l => l.Name.Equals("Vanilla: Inventory"));
            if (index == -1)
                return;

            layers.Insert(index, new LegacyGameInterfaceLayer(
                "Overwatch_Juno: StatsPanel",
                delegate
                {
                    DrawPanel();
                    return true;
                },
                InterfaceScaleType.UI));
        }

        private static void DrawPanel()
        {
            if (Main.dedServ || Main.gameMenu || Main.hideUI || !Main.playerInventory)
                return;

            Player player = Main.LocalPlayer;
            if (player == null || !player.active || player.dead)
                return;

            StatsPlayer stats = player.GetModPlayer<StatsPlayer>();
            var sb = Main.spriteBatch;

            int w = ColW * 2 + Pad * 3;
            int h = HeaderH + RowH * RowsPerCol + Pad;

            // Справа от полосы здоровья, низ панели на одном уровне с низом полосы
            int x = HealthLayerHud.RightEdge + 24;
            // Поднята над шкалой ультимейта (она стоит по центру снизу)
            int y = Main.screenHeight - HealthLayerHud.MarginBottom - h - 70;
            if (x + w > Main.screenWidth - 10)
                x = Math.Max(10, Main.screenWidth - w - 10);

            var box = new Rectangle(x, y, w, h);

            SpaceDraw.Rect(sb, box, new Color(14, 12, 44) * 0.92f);
            SpaceDraw.Outline(sb, box, 2, new Color(90, 72, 200));
            SpaceDraw.Brackets(sb, box, 10, 2, new Color(180, 160, 255));

            Utils.DrawBorderString(sb, "STATS", new Vector2(x + Pad, y + 5), LabelColor, 0.8f);

            for (int i = 0; i < Rows.Length; i++)
            {
                Row row = Rows[i];
                int col = i / RowsPerCol;
                int idx = i % RowsPerCol;

                int cx = x + Pad + col * (ColW + Pad);
                int ry = y + HeaderH + idx * RowH;

                float value = row.Get(stats);

                Utils.DrawBorderString(sb, row.Label, new Vector2(cx, ry), LabelColor, 0.75f);
                Utils.DrawBorderString(sb, row.Prefix + value.ToString("0.#") + row.Suffix,
                    new Vector2(cx + ColW, ry), ValueColor, 0.75f, 1f, 0f);

                // Шкала
                var bar = new Rectangle(cx, ry + 19, ColW, BarH);
                SpaceDraw.Rect(sb, bar, new Color(30, 26, 70));

                float frac = row.Cap <= 0f ? 0f : MathHelper.Clamp(value / row.Cap, 0f, 1f);
                int fill = (int)(ColW * frac);
                if (value > 0f && fill < 1)
                    fill = 1;
                if (fill > 0)
                    SpaceDraw.Rect(sb, new Rectangle(bar.X, bar.Y, fill, BarH), row.Color);

                SpaceDraw.Outline(sb, bar, 1, new Color(90, 72, 200) * 0.6f);
            }
        }
    }
}