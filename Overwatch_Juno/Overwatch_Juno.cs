using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Overwatch_Juno.Common.Players;

namespace Overwatch_Juno
{
    public enum JunoMessageType : byte
    {
        PerkFunds
    }

    public class Overwatch_Juno : Mod
    {
        // Меню открывается через UpgradeMenuSystem.OpenMenu() (см. Pachimari).
        // Старый OpenMenu() через IngameFancyUI удалён — он не использовался.

        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            JunoMessageType type = (JunoMessageType)reader.ReadByte();

            switch (type)
            {
                case JunoMessageType.PerkFunds:
                    int amount = reader.ReadInt32();
                    // Пакет приходит от сервера конкретному клиенту — начисляем себе
                    if (Main.netMode == NetmodeID.MultiplayerClient)
                        Main.LocalPlayer.GetModPlayer<PerkPlayer>().AddFunds(amount);
                    break;
            }
        }
    }
}