using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Overwatch_Juno.UI;

namespace Overwatch_Juno.Content.Items.MenuAccessory
{
    public class Pachimari : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 64;
            Item.height = 64;

            Item.accessory = false;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(silver: 50);

            // Анимация при использовании в руке (ПКМ)
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.UseSound = SoundID.Item4;
            Item.autoReuse = false;
            Item.noMelee = true;
            Item.consumable = false;
            Item.maxStack = 1;
            Item.scale = 0.5f;
        }

        // ===== ПКМ в руке =====
        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            // ЛКМ ничего не делает — только ПКМ (altFunctionUse == 2)
            if (player.altFunctionUse != 2)
                return false;

            // Пока меню открыто — повторно не срабатывает (проверяем только у своего игрока)
            if (player.whoAmI == Main.myPlayer && UpgradeMenuSystem.IsOpen)
                return false;

            return true;
        }

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer && player.altFunctionUse == 2)
                UpgradeMenuSystem.OpenMenu();
            return true;
        }

        // ===== ПКМ по предмету в инвентаре =====
        public override bool CanRightClick() => !UpgradeMenuSystem.IsOpen;

        public override void RightClick(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
                UpgradeMenuSystem.OpenMenu();
        }

        // Чтобы предмет не исчезал при ПКМ в инвентаре
        public override bool ConsumeItem(Player player) => false;
    }
}