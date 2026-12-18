using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using System.Collections.Generic;

namespace Overwatch_Juno.UI
{
    public class UpgradeMenuSystem : ModSystem
    {
        // Интерфейс существует только на клиенте (на сервере Main.dedServ == true),
        // у каждого игрока он свой — состояние никуда не синхронизируется.
        internal static UserInterface _menuInterface;
        internal static UpgradeMenu _menuState;

        public static bool IsOpen => _menuInterface?.CurrentState != null;

        public override void Load()
        {
            if (!Main.dedServ)
            {
                _menuInterface = new UserInterface();
                _menuState = new UpgradeMenu();
                _menuState.Activate();
                // SetState не вызываем — меню изначально закрыто
            }
        }

        public override void Unload()
        {
            _menuInterface = null;
            _menuState = null;
        }

        // При выходе из мира меню не должно остаться "открытым"
        public override void OnWorldUnload()
        {
            CloseMenu();
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int inventoryIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Inventory"));
            if (inventoryIndex != -1)
            {
                layers.Insert(inventoryIndex, new LegacyGameInterfaceLayer(
                    "Overwatch_Juno: UpgradeMenu",
                    delegate
                    {
                        if (_menuInterface?.CurrentState != null)
                        {
                            // Закрываем меню, если игрок умер
                            if (Main.LocalPlayer.dead)
                            {
                                CloseMenu();
                                return true;
                            }

                            _menuInterface.Update(Main._drawInterfaceGameTime);
                            _menuInterface.Draw(Main.spriteBatch, Main._drawInterfaceGameTime);
                        }
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }

        public static void OpenMenu()
        {
            if (_menuState == null || IsOpen)
                return;
            _menuInterface?.SetState(_menuState);
        }

        public static void CloseMenu()
        {
            _menuInterface?.SetState(null);
        }
    }
}