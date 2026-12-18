using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Overwatch_Juno.Common.Powers;

namespace Overwatch_Juno.Common.Players
{
    /// <summary>
    /// Выбранные силы (Powers). 4 слота, открываются поэтапно:
    ///   1 — убит Король слизней, 2 — хардмод, 3 — убиты все три механических босса, 4 — убит Культист.
    /// Силы бесплатные и действуют постоянно, пока стоят в открытом слоте.
    /// Состояние хранится только у владельца (эффекты применяются на клиенте владельца).
    /// </summary>
    public class PowerPlayer : ModPlayer
    {
        public const int SlotCount = 4;

        /// <summary>Id силы в каждом слоте ("" — пусто).</summary>
        public string[] Slots = { "", "", "", "" };

        // ===== Слоты =====

        public static bool IsSlotUnlocked(int index)
        {
            switch (index)
            {
                case 0: return NPC.downedSlimeKing;
                case 1: return Main.hardMode;
                case 2: return NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3;
                case 3: return NPC.downedAncientCultist;
                default: return false;
            }
        }

        public int UnlockedSlotCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < SlotCount; i++)
                    if (IsSlotUnlocked(i)) n++;
                return n;
            }
        }

        public int EquippedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < SlotCount; i++)
                    if (!string.IsNullOrEmpty(Slots[i])) n++;
                return n;
            }
        }

        public PowerDef GetSlotPower(int index)
        {
            if (index < 0 || index >= SlotCount || string.IsNullOrEmpty(Slots[index]))
                return null;
            return PowerDatabase.Get(Slots[index]);
        }

        // ===== Выбор =====

        public bool IsEquipped(PowerDef power) => Array.IndexOf(Slots, power.Id) >= 0;

        /// <summary>Сила реально работает: стоит в слоте, который уже открыт.</summary>
        public bool HasActive(PowerDef power)
        {
            int idx = Array.IndexOf(Slots, power.Id);
            return idx >= 0 && IsSlotUnlocked(idx);
        }

        private int FindFreeSlot()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (IsSlotUnlocked(i) && string.IsNullOrEmpty(Slots[i]))
                    return i;
            }
            return -1;
        }

        /// <summary>Причина, по которой силу нельзя выбрать, или null.</summary>
        public string GetEquipBlocker(PowerDef power)
        {
            if (IsEquipped(power)) return "Already equipped.";
            if (UnlockedSlotCount == 0) return "No power slots unlocked yet.";
            if (FindFreeSlot() < 0) return "No free power slots.";
            return null;
        }

        /// <summary>Ставит силу в первый свободный открытый слот. null — успех, иначе текст ошибки.</summary>
        public string TryEquip(PowerDef power)
        {
            string blocker = GetEquipBlocker(power);
            if (blocker != null)
                return blocker;

            Slots[FindFreeSlot()] = power.Id;
            return null;
        }

        public void Unequip(PowerDef power)
        {
            int idx = Array.IndexOf(Slots, power.Id);
            if (idx >= 0)
                Slots[idx] = "";
        }

        public void UnequipSlot(int index)
        {
            if (index >= 0 && index < SlotCount)
                Slots[index] = "";
        }

        // ===== Сохранение =====

        public override void SaveData(TagCompound tag)
        {
            tag["PowerSlots"] = new List<string>(Slots);
        }

        public override void LoadData(TagCompound tag)
        {
            Slots = new[] { "", "", "", "" };
            IList<string> saved = tag.GetList<string>("PowerSlots");
            for (int i = 0; i < SlotCount && i < saved.Count; i++)
            {
                if (PowerDatabase.Get(saved[i]) != null && Array.IndexOf(Slots, saved[i]) < 0)
                    Slots[i] = saved[i];
            }
        }
    }
}