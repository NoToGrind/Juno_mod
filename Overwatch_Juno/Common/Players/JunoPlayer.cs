using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Overwatch_Juno.Common.Players
{
    public class JunoPlayer : ModPlayer
    {
        public bool SpeedBoost;
        public bool DefenseBoost;
        public bool HealthBoost;

        public override void SaveData(TagCompound tag)
        {
            tag["SpeedBoost"] = SpeedBoost;
            tag["DefenseBoost"] = DefenseBoost;
            tag["HealthBoost"] = HealthBoost;
        }

        public override void LoadData(TagCompound tag)
        {
            SpeedBoost = tag.GetBool("SpeedBoost");
            DefenseBoost = tag.GetBool("DefenseBoost");
            HealthBoost = tag.GetBool("HealthBoost");
        }

        public override void ResetEffects()
        {
            if (SpeedBoost) Player.moveSpeed += 0.5f;
            if (DefenseBoost) Player.statDefense += 10;
            if (HealthBoost) Player.statLifeMax2 += 50;
        }
    }
}