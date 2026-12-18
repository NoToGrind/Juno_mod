using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.UI;

namespace Overwatch_Juno.UI
{
    /// <summary>
    /// Перетаскиваемый контейнер (панель + прилегающие кнопки двигаются вместе).
    /// - Тянуть можно за любое место, кроме кнопок.
    /// - Не выходит за границы экрана.
    /// - Курсор блокирует использование предметов только над видимыми частями меню.
    /// </summary>
    public class DraggableUIPanel : UIElement
    {
        private Vector2 grabOffset;
        private bool dragging;

        // Попадание считаем только по дочерним элементам, а не по всему прямоугольнику контейнера
        // (иначе пустые углы между кнопками блокировали бы мышь).
        public override bool ContainsPoint(Vector2 point)
        {
            foreach (UIElement child in Elements)
            {
                if (child.ContainsPoint(point))
                    return true;
            }
            return false;
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);

            // Клик по кнопке — не начало перетаскивания
            if (evt.Target is SpaceButton)
                return;

            CalculatedStyle d = GetDimensions();
            grabOffset = new Vector2(evt.MousePosition.X - d.X, evt.MousePosition.Y - d.Y);
            dragging = true;
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            dragging = false;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            // Если кнопку отпустили вне элемента, событие LeftMouseUp не придёт
            if (dragging && !Main.mouseLeft)
                dragging = false;

            if (dragging || ContainsPoint(Main.MouseScreen))
            {
                Main.LocalPlayer.mouseInterface = true;
                PlayerInput.LockVanillaMouseScroll("Overwatch_Juno/UpgradeMenu");
            }

            if (Parent == null)
                return;

            CalculatedStyle d = GetDimensions();
            CalculatedStyle pd = Parent.GetDimensions();

            float x = d.X;
            float y = d.Y;
            if (dragging)
            {
                x = Main.mouseX - grabOffset.X;
                y = Main.mouseY - grabOffset.Y;
            }

            // Держим меню целиком внутри экрана (в том числе при смене разрешения)
            x = MathHelper.Clamp(x, pd.X, pd.X + Math.Max(0f, pd.Width - d.Width));
            y = MathHelper.Clamp(y, pd.Y, pd.Y + Math.Max(0f, pd.Height - d.Height));

            if (Math.Abs(x - d.X) > 0.5f || Math.Abs(y - d.Y) > 0.5f)
            {
                Left.Set(x - pd.X, 0f);
                Top.Set(y - pd.Y, 0f);
                Recalculate();
            }
        }
    }
}