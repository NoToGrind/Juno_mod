using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Overwatch_Juno.Common.Perks;
using Overwatch_Juno.Common.Stats;

namespace Overwatch_Juno.Common.Players
{
    /// <summary>
    /// Perk-система + доп. здоровье (броня / щиты / оверхп).
    ///
    /// МОДЕЛЬ ЗДОРОВЬЯ: одна общая полоска (vanilla statLife / statLifeMax2),
    /// разбитая на сегменты снизу вверх:
    ///     [ обычное ХП | броня | щиты | оверхп ]
    /// Лечение заполняет полоску снизу вверх (обычное → броня → щиты),
    /// урон снимает сверху вниз (оверхп → щиты → броня → обычное).
    /// Текущие значения брони/щитов/оверхп вычисляются из statLife.
    /// </summary>
    public class PerkPlayer : ModPlayer
    {
        public const int StartSlots = 5;
        public const int MaxSlots = 9;

        public const int MinBaseHealth = 150;           // ниже этого значения основное ХП не конвертируется
        public const float ArmorDamageCut = 0.08f;      // -8% урона, пока есть броня
        public const int ShieldRegenPerSecond = 3;      // регенерация щитов
        public const int StillTicksForRegen = 11 * 60;  // 11 секунд без движения и урона

        // ----- Перки вкладки Weapon -----
        public const float WeaponPowerPerkBonus = 5f;           // +5% weapon power
        public const int HitRegenTicks = 3 * 60;                // 3 секунды
        public const int HitRegenLifeRegen = 2;                 // 1 ед. lifeRegen = 0.5 ХП/с, значит 2 = 1 ХП/с
        public const float KillSpeedBonus = 0.15f;              // +15% скорости передвижения
        public const int KillSpeedTicks = 4 * 60;               // 4 секунды
        public const float WeaponCritPerkBonus = 3f;            // +3% шанс крита оружия

        // ----- Перки вкладки Ability -----
        public const float AbilityPowerPerkBonus = 10f;         // +10% ability power
        public const int TorpedoHealAmount = 2;                 // лечение за попадание Pulsar Torpedoes

        // ===== Перки =====
        public int Funds;
        public List<string> Equipped = new List<string>();

        public int SlotCount => Main.hardMode ? MaxSlots : StartSlots;

        public int InvestedFunds
        {
            get
            {
                int sum = 0;
                foreach (string id in Equipped)
                {
                    PerkDef p = PerkDatabase.Get(id);
                    if (p != null) sum += p.Cost;
                }
                return sum;
            }
        }

        /// <summary>Всего "денег" игрока: свободные + вложенные в перки.</summary>
        public int TotalFunds => Funds + InvestedFunds;

        // ===== Доп. здоровье (сегменты полоски, пересчитываются каждый тик) =====
        public int BaseSegment;
        public int ArmorSegment;
        public int ShieldSegment;
        public int OverSegment;

        public int BaseCur => Math.Min(Player.statLife, BaseSegment);
        public int ArmorCur => Utils.Clamp(Player.statLife - BaseSegment, 0, ArmorSegment);
        public int ShieldCur => Utils.Clamp(Player.statLife - BaseSegment - ArmorSegment, 0, ShieldSegment);
        public int OverCur => Utils.Clamp(Player.statLife - BaseSegment - ArmorSegment - ShieldSegment, 0, OverSegment);

        /// <summary>Оверхп от аксессуаров: в UpdateAccessory делайте modPlayer.AccessoryOverheal += N;</summary>
        public int AccessoryOverheal;

        /// <summary>Временный оверхп (зелья, способности и т.д.).</summary>
        public int TempOverheal;
        public int TempOverhealTicks;

        private int lastOverMax = -1;
        private int idleTicks;

        // Таймеры эффектов перков Weapon (не сохраняются)
        private int hitRegenTicks;
        private int killSpeedTicks;

        // Мобы, по которым недавно нанесён удар (для определения убийства без привязки к хукам OnHit*)
        private class TrackedHit
        {
            public int Index;
            public int Type;
            public int Ticks;
        }

        private const int TrackTicks = 30;   // сколько тиков ждём смерти моба после удара
        private readonly List<TrackedHit> trackedHits = new List<TrackedHit>();

        // ===== Сохранение =====

        public override void SaveData(TagCompound tag)
        {
            tag["PerkFunds"] = Funds;
            tag["PerkEquipped"] = new List<string>(Equipped);
        }

        public override void LoadData(TagCompound tag)
        {
            Funds = tag.GetInt("PerkFunds");
            Equipped = new List<string>();
            foreach (string id in tag.GetList<string>("PerkEquipped"))
            {
                if (PerkDatabase.Get(id) != null && !Equipped.Contains(id))
                    Equipped.Add(id);
            }
        }

        // ===== Покупка / продажа перков =====

        public bool IsEquipped(PerkDef perk) => Equipped.Contains(perk.Id);

        /// <summary>Перк реально работает: надет, влезает в доступные слоты и не заблокирован по редкости.</summary>
        public bool HasActive(PerkDef perk)
        {
            int idx = Equipped.IndexOf(perk.Id);
            if (idx < 0 || idx >= SlotCount)
                return false;
            if (perk.Rarity == PerkRarity.Epic && !Main.hardMode)
                return false;
            return true;
        }

        /// <summary>Возвращает причину, по которой перк нельзя надеть, или null.</summary>
        public string GetEquipBlocker(PerkDef perk)
        {
            if (Equipped.Contains(perk.Id)) return "Already equipped.";
            if (perk.Rarity == PerkRarity.Epic && !Main.hardMode) return "Epic perks are locked until Hardmode.";
            if (Equipped.Count >= SlotCount) return "No free perk slots.";
            if (Funds < perk.Cost) return "Not enough funds.";
            return null;
        }

        /// <summary>Покупает и надевает перк. null — успех, иначе текст ошибки.</summary>
        public string TryEquip(PerkDef perk)
        {
            string blocker = GetEquipBlocker(perk);
            if (blocker != null)
                return blocker;

            Funds -= perk.Cost;
            Equipped.Add(perk.Id);
            return null;
        }

        /// <summary>Снимает перк, деньги возвращаются полностью.</summary>
        public void Unequip(PerkDef perk)
        {
            if (Equipped.Remove(perk.Id))
                Funds += perk.Cost;
        }

        /// <summary>Начисление денег (за убийства). В прехардмоде ограничено лимитом.</summary>
        public void AddFunds(int amount)
        {
            if (amount <= 0)
                return;

            if (!Main.hardMode)
            {
                int room = PerkDatabase.PrehardmodeFundsCap - TotalFunds;
                if (room <= 0)
                    return;
                amount = Math.Min(amount, room);
            }

            Funds += amount;
        }

        // ===== Оверхп =====

        public void GrantTempOverheal(int amount, int ticks)
        {
            TempOverheal = TempOverhealTicks > 0 ? Math.Max(TempOverheal, amount) : amount;
            TempOverhealTicks = Math.Max(TempOverhealTicks, ticks);
        }

        // ===== Хуки =====

        public override void ResetEffects()
        {
            AccessoryOverheal = 0;
        }

        public override void PostUpdateEquips()
        {
            // ----- Перки вкладки Weapon: характеристики -----
            StatsPlayer stats = Player.GetModPlayer<StatsPlayer>();

            if (HasActive(PerkDatabase.WeaponCalibration))
                stats.WeaponPower += WeaponPowerPerkBonus;

            if (HasActive(PerkDatabase.PrecisionTargeting))
                stats.WeaponCritChance += WeaponCritPerkBonus;

            // ----- Перки вкладки Ability -----
            if (HasActive(PerkDatabase.PowerSurge))
                stats.AbilityPower += AbilityPowerPerkBonus;

            // +15% к скорости передвижения (не стакается: просто включено/выключено)
            if (killSpeedTicks > 0 && HasActive(PerkDatabase.KillRush))
                Player.moveSpeed += KillSpeedBonus;

            // Перк 2: +10 макс. здоровья (до конвертации)
            if (HasActive(PerkDatabase.SecondWind))
                Player.statLifeMax2 += 10;

            // --- Конвертация основного ХП в броню, затем в щиты (основное ХП не меньше 150) ---
            int baseTotal = Player.statLifeMax2;
            int wantArmor = HasActive(PerkDatabase.ReinforcedPlating) ? 20 : 0;
            int wantShield = HasActive(PerkDatabase.BarrierCore) ? 10 : 0;

            int available = Math.Max(0, baseTotal - MinBaseHealth);
            ArmorSegment = Math.Min(wantArmor, available);
            available -= ArmorSegment;
            ShieldSegment = Math.Min(wantShield, available); // что не влезло — сгорает
            BaseSegment = baseTotal - ArmorSegment - ShieldSegment;

            // --- Оверхп ---
            if (TempOverhealTicks > 0)
            {
                TempOverhealTicks--;
                if (TempOverhealTicks == 0)
                    TempOverheal = 0;
            }

            int over = AccessoryOverheal + (TempOverhealTicks > 0 ? TempOverheal : 0);
            OverSegment = over;
            Player.statLifeMax2 += over;

            // Новый оверхп сразу "заполняется"
            if (lastOverMax >= 0 && over > lastOverMax)
            {
                Player.statLife = Math.Min(Player.statLife + (over - lastOverMax), Player.statLifeMax2);
                Player.netLife = true;
            }
            lastOverMax = over;
        }

        public override void PostUpdate()
        {
            bool still = !Player.dead
                && Math.Abs(Player.velocity.X) < 0.05f
                && Math.Abs(Player.velocity.Y) < 0.1f;

            idleTicks = still ? Math.Min(idleTicks + 1, 1000000) : 0;

            // Kill Rush: проверяем, умер ли кто-то из мобов, по которым мы недавно били
            for (int i = trackedHits.Count - 1; i >= 0; i--)
            {
                TrackedHit t = trackedHits[i];
                NPC n = Main.npc[t.Index];
                bool dead = !n.active || n.type != t.Type || n.life <= 0;

                if (dead)
                {
                    if (HasActive(PerkDatabase.KillRush))
                        killSpeedTicks = KillSpeedTicks;
                    trackedHits.RemoveAt(i);
                }
                else if (--t.Ticks <= 0)
                {
                    trackedHits.RemoveAt(i);
                }
            }

            // Таймеры эффектов перков Weapon
            if (hitRegenTicks > 0) hitRegenTicks--;
            if (killSpeedTicks > 0) killSpeedTicks--;
            if (Player.dead)
            {
                hitRegenTicks = 0;
                killSpeedTicks = 0;
                trackedHits.Clear();
            }
        }

        public override void OnHurt(Player.HurtInfo info)
        {
            idleTicks = 0;
        }

        // ===== Нанесение урона (перки Weapon) =====
        // Используются хуки Modify* (срабатывают в момент удара, до нанесения урона).
        // ПОКА оружия мода нет, перки срабатывают от любого урона игрока по мобам (так их можно проверить с ванильным оружием).
        // Когда появятся пушки мода — здесь добавьте проверку, что урон нанесён оружием мода (JunoWeaponDamage).

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            OnDealtDamage(target);
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            // Урон способностей (торпеды дронов и т.п.) не считается уроном оружия для перков Weapon
            if (proj.DamageType == ModContent.GetInstance<JunoAbilityDamage>())
                return;

            OnDealtDamage(target);
        }

        private void OnDealtDamage(NPC target)
        {
            // Combat Recovery: каждый удар сбрасывает таймер на 3 секунды (эффект не стакается)
            if (HasActive(PerkDatabase.CombatRecovery))
                hitRegenTicks = HitRegenTicks;

            // Kill Rush: убийство запускает бафф на 4 секунды (см. PostUpdate);
            // пока бафф активен, каждый удар снова обновляет таймер до 4 секунд.
            // (Чтобы обновлять таймер ТОЛЬКО убийствами — уберите строку с "killSpeedTicks > 0".)
            if (HasActive(PerkDatabase.KillRush))
            {
                if (killSpeedTicks > 0)
                    killSpeedTicks = KillSpeedTicks;

                bool qualifies = !target.friendly
                    && !target.townNPC
                    && !target.CountsAsACritter
                    && target.lifeMax > 5;

                if (qualifies)
                {
                    trackedHits.RemoveAll(t => t.Index == target.whoAmI);
                    trackedHits.Add(new TrackedHit { Index = target.whoAmI, Type = target.type, Ticks = TrackTicks });
                }
            }
        }

        // Броня: пока она есть (даже если перед ней есть щиты) — входящий урон после защиты режется на 8%.
        public override void ModifyHurt(ref Player.HurtModifiers modifiers)
        {
            if (ArmorCur > 0)
                modifiers.FinalDamage *= 1f - ArmorDamageCut;
        }

        public override void UpdateLifeRegen()
        {
            // DoT: vanilla-эффекты делают lifeRegen отрицательным
            bool dot = Player.lifeRegen < 0;
            if (dot)
                idleTicks = 0;

            // Перк 4: +5/с пока висит DoT (1 ед. lifeRegen = 0.5 ХП/с)
            if (dot && HasActive(PerkDatabase.AdaptiveRegeneration))
                Player.lifeRegen += 10;

            // Перк 2: +30/с после 11 секунд без движения и урона
            if (idleTicks >= StillTicksForRegen && HasActive(PerkDatabase.SecondWind))
                Player.lifeRegen += 60;

            // Combat Recovery: +1/с в течение 3 секунд после нанесения урона (не стакается)
            if (hitRegenTicks > 0 && HasActive(PerkDatabase.CombatRecovery))
                Player.lifeRegen += HitRegenLifeRegen;

            // Щиты: +3/с, но только пока щиты не пробиты полностью.
            // Если щитов 0 — регенерация щитов не идёт, пока обычное лечение
            // не заполнит полоску (обычное → броня) и не дойдёт до щитов.
            if (ShieldSegment > 0)
            {
                int sc = ShieldCur;
                if (sc > 0 && sc < ShieldSegment)
                    Player.lifeRegen += ShieldRegenPerSecond * 2;
            }
        }

        // Перк 3: +25% эффективность зелий лечения и маны
        public override void GetHealLife(Item item, bool quickHeal, ref int healValue)
        {
            if (HasActive(PerkDatabase.BarrierCore))
                healValue = (int)(healValue * 1.25f);
        }

        public override void GetHealMana(Item item, bool quickHeal, ref int healValue)
        {
            if (HasActive(PerkDatabase.BarrierCore))
                healValue = (int)(healValue * 1.25f);
        }
    }
}