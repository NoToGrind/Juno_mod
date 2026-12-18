using Terraria;
using Terraria.ModLoader;
using Overwatch_Juno.Content.Projectiles.Minions;

namespace Overwatch_Juno.Common.Players
{
    /// <summary>Флаги и логика артефактов. Сейчас: Pulsar Torpedoes (2 миньона-дрона).</summary>
    public class ArtifactPlayer : ModPlayer
    {
        public const int TorpedoDrones = 2;

        /// <summary>Надет ли Pulsar Torpedoes (ставится в UpdateAccessory предмета).</summary>
        public bool PulsarTorpedoes;

        public override void ResetEffects()
        {
            PulsarTorpedoes = false;
        }

        public override void PostUpdateEquips()
        {
            // Пока надет артефакт — слоты под обычных миньонов отключены (часовые не затрагиваются)
            if (PulsarTorpedoes)
                Player.maxMinions = 0;
        }

        public override void PostUpdate()
        {
            if (!PulsarTorpedoes || Player.dead || Player.whoAmI != Main.myPlayer)
                return;

            int type = ModContent.ProjectileType<PulsarTorpedoMinion>();
            bool[] has = new bool[TorpedoDrones];

            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.type == type)
                {
                    int slot = (int)p.ai[0] & 1;   // бит 0 — номер дрона, бит 1 — флаг быстрой стрельбы
                    if (slot >= 0 && slot < TorpedoDrones)
                        has[slot] = true;
                }
            }

            for (int s = 0; s < TorpedoDrones; s++)
            {
                if (has[s])
                    continue;

                // ai0 = номер дрона, ai1 = стартовое значение таймера (второй дрон стреляет со сдвигом 2 с)
                Projectile.NewProjectile(Player.GetSource_Misc("PulsarTorpedoes"),
                    Player.Center + new Microsoft.Xna.Framework.Vector2(0f, -60f),
                    Microsoft.Xna.Framework.Vector2.Zero, type, 0, 0f, Player.whoAmI, s, s * 120f);
            }
        }
    }
}