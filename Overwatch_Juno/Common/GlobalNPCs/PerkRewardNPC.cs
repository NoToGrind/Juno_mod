using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Overwatch_Juno.Common.Players;

namespace Overwatch_Juno.Common.GlobalNPCs
{
    /// <summary>
    /// Награда за убийства. OnKill выполняется на сервере (или в одиночной игре),
    /// поэтому в мультиплеере деньги отправляются пакетом клиенту каждого участника боя.
    /// </summary>
    public class PerkRewardNPC : GlobalNPC
    {
        // Награда = макс. здоровье моба / это число (минимум 1). Подкрутите под баланс.
        public const int LifePerFund = 5;

        public override void OnKill(NPC npc)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            if (npc.friendly || npc.townNPC || npc.CountsAsACritter || npc.SpawnedFromStatue || npc.lifeMax <= 5)
                return;

            // У червей/составных боссов награда только за "главный" сегмент
            if (npc.realLife >= 0 && npc.realLife != npc.whoAmI)
                return;

            int reward = Math.Max(1, npc.lifeMax / LifePerFund);

            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (!npc.playerInteraction[i])
                    continue;

                Player p = Main.player[i];
                if (!p.active)
                    continue;

                if (Main.netMode == NetmodeID.SinglePlayer)
                {
                    p.GetModPlayer<PerkPlayer>().AddFunds(reward);
                }
                else
                {
                    ModPacket packet = Mod.GetPacket();
                    packet.Write((byte)JunoMessageType.PerkFunds);
                    packet.Write(reward);
                    packet.Send(i);
                }
            }
        }
    }
}