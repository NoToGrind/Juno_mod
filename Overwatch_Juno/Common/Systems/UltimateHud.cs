using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using Overwatch_Juno.Common.Players;
using Overwatch_Juno.Common.Ultimates;
using Overwatch_Juno.Common.Utilities;
using Overwatch_Juno.UI;

namespace Overwatch_Juno.Common.Systems
{
    /// <summary>
    /// Круговая шкала готовности ультимейта по центру внизу экрана (на уровне полосы здоровья), видна всегда.
    /// Заряд: синяя шкала + проценты. Готов: золотая пульсирующая + название клавиши.
    /// Активен: золотая шкала убывает + оставшиеся секунды.
    /// </summary>
    public class UltimateHud : ModSystem
    {
        private const int R = 27;            // радиус подложки
        private const float RingR = 21f;     // радиус шкалы

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int index = layers.FindIndex(l => l.Name.Equals("Vanilla: Resource Bars"));
            if (index == -1)
                index = layers.FindIndex(l => l.Name.Equals("Vanilla: Inventory"));
            if (index == -1)
                return;

            layers.Insert(index, new LegacyGameInterfaceLayer(
                "Overwatch_Juno: UltimateGauge",
                delegate
                {
                    DrawGauge();
                    return true;
                },
                InterfaceScaleType.UI));
        }

        private static void DrawGauge()
        {
            if (Main.dedServ || Main.gameMenu || Main.hideUI)
                return;

            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return;

            var sb = Main.spriteBatch;
            UltimatePlayer up = player.GetModPlayer<UltimatePlayer>();
            UltimateDef def = up.Selected;

            // По центру снизу экрана, низ шкалы на одном уровне с низом полосы здоровья
            Vector2 c = new Vector2(Main.screenWidth / 2f, Main.screenHeight - HealthLayerHud.MarginBottom - R);
            int x = (int)c.X - R;
            int y = (int)c.Y - R;

            float t = Main.GlobalTimeWrappedHourly;
            float pulse = 0.5f + 0.5f * (float)Math.Sin(t * 5f);

            float fill;
            Color ringColor;
            string centerText;
            string nameText;
            string statusText;
            Color statusColor;

            if (def == null)
            {
                fill = 0f;
                ringColor = new Color(90, 80, 160);
                centerText = "--";
                nameText = "No ultimate";
                statusText = "Select one in the Powers menu";
                statusColor = new Color(170, 170, 210);
            }
            else if (up.IsActive)
            {
                fill = up.ActiveTicks / (float)def.DurationTicks;
                ringColor = new Color(255, 200, 70);
                centerText = (up.ActiveTicks / 60f).ToString("0.0");
                nameText = def.Name;
                statusText = "ACTIVE";
                statusColor = new Color(255, 215, 110);
            }
            else if (up.IsReady)
            {
                fill = 1f;
                ringColor = Color.Lerp(new Color(255, 190, 60), new Color(255, 235, 150), pulse);
                centerText = UltimateKeybindSystem.KeyName();
                nameText = def.Name;
                statusText = $"READY - press [{UltimateKeybindSystem.KeyName()}]";
                statusColor = new Color(255, 225, 130);
            }
            else
            {
                fill = up.Charge;
                ringColor = new Color(100, 170, 255);
                centerText = (int)(up.Charge * 100f) + "%";
                nameText = def.Name;
                statusText = $"Ready in {(int)Math.Ceiling(up.SecondsUntilReady())}s";
                statusColor = new Color(190, 205, 255);
            }

            // Общая прозрачность: в покое полупрозрачная, когда готова/активна — чуть плотнее
            float al = (up.IsReady || up.IsActive) ? 0.8f : 0.55f;

            // Подложка и рамка
            FxDraw.Disc(sb, c, R, new Color(14, 12, 44) * (0.55f * al));
            FxDraw.Ring(sb, c, R, R, 48, 2f, new Color(90, 72, 200) * al);

            // Шкала по кругу: пустая часть тёмная, заполненная — цветом состояния
            const int steps = 120;
            for (int i = 0; i < steps; i++)
            {
                float f = i / (float)steps;
                float a = -MathHelper.PiOver2 + MathHelper.TwoPi * f;
                Vector2 p = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * RingR;
                Color col = (f < fill ? ringColor : new Color(38, 34, 84)) * al;
                FxDraw.Rect(sb, (int)p.X - 2, (int)p.Y - 2, 5, 5, col);
            }

            // Мягкое свечение готовой ульты (слабое, чтобы не слепило)
            if (def != null && up.IsReady)
                FxDraw.Ring(sb, c, R - 1, R - 1, 48, 2f, ringColor * ((0.25f + 0.25f * pulse) * al));

            Utils.DrawBorderString(sb, centerText, c + new Vector2(0f, 2f), Color.White * al, 0.9f, 0.5f, 0.5f);

            Utils.DrawBorderString(sb, nameText, new Vector2(x + R * 2 + 10, y + 6), new Color(205, 195, 255) * al, 0.85f);
            Utils.DrawBorderString(sb, statusText, new Vector2(x + R * 2 + 10, y + 28), statusColor * al, 0.75f);
        }
    }
}