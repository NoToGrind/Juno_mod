using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Overwatch_Juno.Common.Players;

namespace Overwatch_Juno.Content.Items.Artifacts
{
    /// <summary>
    /// Артефакт Pulsar Torpedoes. Текстуру положите рядом: PulsarTorpedoes.png (иконка предмета).
    /// </summary>
    public class PulsarTorpedoes : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.accessory = true;
            Item.maxStack = 1;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 2);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<ArtifactPlayer>().PulsarTorpedoes = true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "PulsarDesc1", "Summons 2 drones that orbit you and fire homing torpedoes."));
            tooltips.Add(new TooltipLine(Mod, "PulsarDesc2", "Each drone locks on to an enemy and fires every 4 seconds."));
            tooltips.Add(new TooltipLine(Mod, "PulsarDesc3", "Damage scales with Ability Power and world progression."));
            tooltips.Add(new TooltipLine(Mod, "PulsarDesc4", "Disables all minion slots (sentries still work)."));
        }

        // ВРЕМЕННЫЙ рецепт для тестов (удалите, когда определитесь, как артефакт будет добываться)
        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.IronBar, 5)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}