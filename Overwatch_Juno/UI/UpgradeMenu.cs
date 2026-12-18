using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using Overwatch_Juno.Common.Perks;
using Overwatch_Juno.Common.Players;
using Overwatch_Juno.Common.Powers;
using Overwatch_Juno.Common.Systems;
using Overwatch_Juno.Common.Ultimates;

namespace Overwatch_Juno.UI
{
    public class UpgradeMenu : UIState
    {
        // ===== Размеры макета =====
        private const float PanelW = 600f;
        private const float PanelH = 340f;
        private const float TopBar = 34f;       // место над панелью под Powers / Ultimate
        private const float LeftCol = 44f;      // место слева от панели под X, ← и Home
        private const float RightTabW = 100f;   // ширина правых вкладок
        private const float Overlap = 4f;       // насколько кнопки "заходят" на рамку панели
        private const float TopBtnW = 150f;     // ширина Powers / Ultimate
        private const float TopBtnGap = 6f;

        // Строка кнопок редкости внутри панели (в верхней части меню)
        private const float RarityBtnW = 110f;
        private const float RarityBtnH = 30f;
        private const float RarityGap = 8f;
        private const float RarityTop = 12f;

        // Подсказки
        private const float TipScale = 0.9f;
        private const int TipMaxWidth = 300;
        private const int TipLineH = 22;

        private static readonly Color TitleColor = new Color(205, 195, 255);
        private static readonly Color BodyColor = new Color(190, 195, 235);
        private static readonly Color InfoColor = new Color(255, 230, 150);
        private static readonly Color GoodColor = new Color(120, 255, 160);
        private static readonly Color BadColor = new Color(255, 120, 120);
        private static readonly Color PowerColor = new Color(140, 220, 255);

        private enum Page
        {
            Main, Weapon, Ability, Survival, Ultimate,
            SurvivalCommon, SurvivalRare, SurvivalEpic,
            WeaponCommon, WeaponRare, WeaponEpic,
            AbilityCommon, AbilityRare, AbilityEpic,
            Powers, PowersSelect
        }

        private DraggableUIPanel root;
        private SpacePanel panel;
        private UIElement content;
        private UIElement rarityBar;

        private SpaceButton powersButton, ultimateButton;
        private SpaceButton weaponTab, abilityTab, survivalTab;
        private SpaceButton commonTab, rareTab, epicTab;
        private SpaceButton closeButton, backButton, homeButton;

        private readonly Stack<Page> history = new Stack<Page>();
        private Page current = Page.Main;
        private bool built;

        // Подсказки при наведении: кнопка -> функция, строящая строки подсказки
        private readonly List<(SpaceButton btn, Func<List<(string text, Color color)>> build)> tooltips
            = new List<(SpaceButton, Func<List<(string, Color)>>)>();

        // Отложенная перестройка страницы (нельзя менять элементы прямо в обработчике клика)
        private bool pendingRebuild;
        private string pendingStatus;
        private Color pendingStatusColor;

        // Динамические тексты текущей страницы (null, если на странице их нет)
        private UIText slotsText, fundsText, statusText;

        // Страница Ultimate
        private readonly List<(SpaceButton btn, UltimateDef def)> ultimateButtons = new List<(SpaceButton, UltimateDef)>();
        private UIText ultimateHintText;

        // Страницы Powers
        private readonly List<(UIText label, int index)> slotLabels = new List<(UIText, int)>();
        private UIText powersInfoText;

        public override void OnInitialize()
        {
            float totalW = LeftCol + PanelW - Overlap + RightTabW;
            float totalH = TopBar + PanelH;

            // Контейнер: панель + все прилегающие кнопки. Двигается целиком.
            root = new DraggableUIPanel();
            root.Width.Set(totalW, 0f);
            root.Height.Set(totalH, 0f);
            root.Left.Set(-totalW / 2f, 0.5f);
            root.Top.Set(-totalH / 2f, 0.5f);
            Append(root);

            // Основная панель
            panel = new SpacePanel();
            panel.Left.Set(LeftCol, 0f);
            panel.Top.Set(TopBar, 0f);
            panel.Width.Set(PanelW, 0f);
            panel.Height.Set(PanelH, 0f);
            root.Append(panel);

            // Область содержимого страниц (Top/Height меняются в Show)
            content = new UIElement();
            content.Left.Set(24f, 0f);
            content.Top.Set(24f, 0f);
            content.Width.Set(-48f, 1f);
            content.Height.Set(-48f, 1f);
            panel.Append(content);

            // Строка Common / Rare / Epic — внутри панели сверху, показывается в разделах Survival, Weapon и Ability
            float rarityW = RarityBtnW * 3 + RarityGap * 2;
            rarityBar = new UIElement();
            rarityBar.Width.Set(rarityW, 0f);
            rarityBar.Height.Set(RarityBtnH, 0f);
            rarityBar.Left.Set((PanelW - rarityW) / 2f, 0f);
            rarityBar.Top.Set(RarityTop, 0f);

            commonTab = CreateRarityButton("Common", 0, PerkRarity.Common);
            rareTab = CreateRarityButton("Rare", 1, PerkRarity.Rare);
            epicTab = CreateRarityButton("Epic", 2, PerkRarity.Epic);

            // Powers и Ultimate — сверху по центру, прилегают к верхнему краю панели
            float topLeft = LeftCol + (PanelW - (TopBtnW * 2 + TopBtnGap)) / 2f;

            powersButton = new SpaceButton("Powers", TopBtnW, TopBar + Overlap, 1f);
            powersButton.Left.Set(topLeft, 0f);
            powersButton.Top.Set(0f, 0f);
            powersButton.OnLeftClick += (evt, el) => Navigate(Page.Powers);
            root.Append(powersButton);

            ultimateButton = new SpaceButton("Ultimate", TopBtnW, TopBar + Overlap, 1f);
            ultimateButton.Left.Set(topLeft + TopBtnW + TopBtnGap, 0f);
            ultimateButton.Top.Set(0f, 0f);
            ultimateButton.OnLeftClick += (evt, el) => Navigate(Page.Ultimate);
            root.Append(ultimateButton);

            // Три вкладки справа, прилегают к правому краю панели
            float tabLeft = LeftCol + PanelW - Overlap;
            weaponTab = CreateTab("Weapon", tabLeft, TopBar + 24f, Page.Weapon);
            abilityTab = CreateTab("Ability", tabLeft, TopBar + 24f + 64f, Page.Ability);
            survivalTab = CreateTab("Survival", tabLeft, TopBar + 24f + 128f, Page.Survival);

            // Закрыть, "назад" и "на главный экран" — слева, прилегают к левому краю панели
            closeButton = new SpaceButton("X", LeftCol + Overlap, 44f, 1f);
            closeButton.Left.Set(0f, 0f);
            closeButton.Top.Set(TopBar + 24f, 0f);
            closeButton.OnLeftClick += (evt, el) => UpgradeMenuSystem.CloseMenu();
            root.Append(closeButton);

            backButton = new SpaceButton("←", LeftCol + Overlap, 44f, 1f);
            backButton.Left.Set(0f, 0f);
            backButton.Top.Set(TopBar + 24f + 54f, 0f);
            backButton.OnLeftClick += (evt, el) => GoBack();
            root.Append(backButton);

            homeButton = new SpaceButton("Home", LeftCol + Overlap, 34f, 0.7f);
            homeButton.Left.Set(0f, 0f);
            homeButton.Top.Set(TopBar + 24f + 108f, 0f);
            homeButton.OnLeftClick += (evt, el) => GoHome();
            root.Append(homeButton);

            built = true;
            ResetToMain();
        }

        // Каждый раз при открытии меню начинаем с главного экрана
        public override void OnActivate()
        {
            if (built)
                ResetToMain();
        }

        public override void Update(GameTime gameTime)
        {
            if (pendingRebuild)
            {
                pendingRebuild = false;
                Show(current);
                if (pendingStatus != null)
                {
                    SetStatus(pendingStatus, pendingStatusColor);
                    pendingStatus = null;
                }
            }

            base.Update(gameTime);
            RefreshInfo();
        }

        private SpaceButton CreateTab(string label, float left, float top, Page target)
        {
            var btn = new SpaceButton(label, RightTabW, 54f, 0.9f);
            btn.Left.Set(left, 0f);
            btn.Top.Set(top, 0f);
            btn.OnLeftClick += (evt, el) => Navigate(target);
            root.Append(btn);
            return btn;
        }

        // Кнопки редкости общие для Survival, Weapon и Ability: куда вести — зависит от текущего раздела
        private SpaceButton CreateRarityButton(string label, int index, PerkRarity rarity)
        {
            var btn = new SpaceButton(label, RarityBtnW, RarityBtnH, 0.85f);
            btn.Left.Set(index * (RarityBtnW + RarityGap), 0f);
            btn.Top.Set(0f, 0f);
            btn.OnLeftClick += (evt, el) => Navigate(RarityPage(rarity));
            rarityBar.Append(btn);
            return btn;
        }

        // ===== Навигация =====

        private static bool InSurvival(Page p)
        {
            return p == Page.Survival || p == Page.SurvivalCommon
                || p == Page.SurvivalRare || p == Page.SurvivalEpic;
        }

        private static bool InWeapon(Page p)
        {
            return p == Page.Weapon || p == Page.WeaponCommon
                || p == Page.WeaponRare || p == Page.WeaponEpic;
        }

        private static bool InAbility(Page p)
        {
            return p == Page.Ability || p == Page.AbilityCommon
                || p == Page.AbilityRare || p == Page.AbilityEpic;
        }

        private static bool InPowers(Page p)
        {
            return p == Page.Powers || p == Page.PowersSelect;
        }

        private Page RarityPage(PerkRarity rarity)
        {
            bool weapon = InWeapon(current);
            bool ability = InAbility(current);
            switch (rarity)
            {
                case PerkRarity.Rare: return weapon ? Page.WeaponRare : ability ? Page.AbilityRare : Page.SurvivalRare;
                case PerkRarity.Epic: return weapon ? Page.WeaponEpic : ability ? Page.AbilityEpic : Page.SurvivalEpic;
                default: return weapon ? Page.WeaponCommon : ability ? Page.AbilityCommon : Page.SurvivalCommon;
            }
        }

        private void ResetToMain()
        {
            history.Clear();
            Show(Page.Main);
        }

        private void GoHome()
        {
            if (current == Page.Main)
                return;
            history.Clear();
            Show(Page.Main);
        }

        private void Navigate(Page next)
        {
            if (next == current)
                return;
            history.Push(current);
            Show(next);
        }

        private void GoBack()
        {
            if (history.Count == 0)
                return;
            Show(history.Pop());
        }

        private void Show(Page page)
        {
            current = page;
            bool survival = InSurvival(page);
            bool weapon = InWeapon(page);
            bool ability = InAbility(page);
            bool perkSection = survival || weapon || ability;

            // Кнопки редкости видны во всём разделе Survival / Weapon / Ability и не пропадают при переходах между ними
            if (perkSection)
            {
                if (!panel.HasChild(rarityBar))
                    panel.Append(rarityBar);
            }
            else if (panel.HasChild(rarityBar))
            {
                panel.RemoveChild(rarityBar);
            }

            float contentTop = perkSection ? RarityTop + RarityBtnH + 10f : 24f;
            content.Top.Set(contentTop, 0f);
            content.Height.Set(-(contentTop + 24f), 1f);

            tooltips.Clear();
            slotsText = null;
            fundsText = null;
            statusText = null;
            ultimateButtons.Clear();
            ultimateHintText = null;
            slotLabels.Clear();
            powersInfoText = null;

            content.RemoveAllChildren();
            content.Append(BuildPage(page));
            content.Recalculate();

            homeButton.Selected = page == Page.Main;
            powersButton.Selected = InPowers(page);
            ultimateButton.Selected = page == Page.Ultimate;
            weaponTab.Selected = weapon;
            abilityTab.Selected = ability;
            survivalTab.Selected = survival;
            commonTab.Selected = page == Page.SurvivalCommon || page == Page.WeaponCommon || page == Page.AbilityCommon;
            rareTab.Selected = page == Page.SurvivalRare || page == Page.WeaponRare || page == Page.AbilityRare;
            epicTab.Selected = page == Page.SurvivalEpic || page == Page.WeaponEpic || page == Page.AbilityEpic;
            backButton.Enabled = history.Count > 0;

            RefreshInfo();
        }

        // ===== Содержимое страниц =====

        private UIElement BuildPage(Page page)
        {
            UIElement p;
            switch (page)
            {
                case Page.Weapon:
                    p = CreatePage("Weapon");
                    AddText(p, "Perks that improve your weapons.", 50f, 0.95f, BodyColor);
                    AddText(p, "Choose a rarity above: Common, Rare or Epic.", 78f, 0.95f, BodyColor);
                    AddInfoLines(p, 140f);
                    return p;

                case Page.WeaponCommon:
                    return BuildPerkPage(PerkRarity.Common, PerkCategory.Weapon, "Common Weapon Perks");

                case Page.WeaponRare:
                    return BuildPerkPage(PerkRarity.Rare, PerkCategory.Weapon, "Rare Weapon Perks");

                case Page.WeaponEpic:
                    return BuildPerkPage(PerkRarity.Epic, PerkCategory.Weapon, "Epic Weapon Perks");

                case Page.Ability:
                    p = CreatePage("Ability");
                    AddText(p, "Perks that improve your abilities.", 50f, 0.95f, BodyColor);
                    AddText(p, "Choose a rarity above: Common, Rare or Epic.", 78f, 0.95f, BodyColor);
                    AddInfoLines(p, 140f);
                    return p;

                case Page.AbilityCommon:
                    return BuildPerkPage(PerkRarity.Common, PerkCategory.Ability, "Common Ability Perks");

                case Page.AbilityRare:
                    return BuildPerkPage(PerkRarity.Rare, PerkCategory.Ability, "Rare Ability Perks");

                case Page.AbilityEpic:
                    return BuildPerkPage(PerkRarity.Epic, PerkCategory.Ability, "Epic Ability Perks");

                case Page.Ultimate:
                    return BuildUltimatePage();

                case Page.Powers:
                    return BuildPowersPage();

                case Page.PowersSelect:
                    return BuildPowersSelectPage();

                case Page.Survival:
                    p = CreatePage("Survival");
                    AddText(p, "Perks that improve your survivability.", 50f, 0.95f, BodyColor);
                    AddText(p, "Choose a rarity above: Common, Rare or Epic.", 78f, 0.95f, BodyColor);
                    AddInfoLines(p, 140f);
                    return p;

                case Page.SurvivalCommon:
                    return BuildPerkPage(PerkRarity.Common, PerkCategory.Survival, "Common Survival Perks");

                case Page.SurvivalRare:
                    return BuildPerkPage(PerkRarity.Rare, PerkCategory.Survival, "Rare Survival Perks");

                case Page.SurvivalEpic:
                    return BuildPerkPage(PerkRarity.Epic, PerkCategory.Survival, "Epic Survival Perks");

                default:
                    return BuildMainPage();
            }
        }

        // ===== Главный экран: надетые перки =====

        private UIElement BuildMainPage()
        {
            UIElement p = CreatePage("Главный экран");
            AddText(p, "Добро пожаловать в меню сил.", 34f, 0.9f, BodyColor);

            // Во время загрузки мода и в главном меню игры локального игрока ещё нет — ModPlayer трогать нельзя
            if (!Main.dedServ && !Main.gameMenu && Main.LocalPlayer != null && Main.LocalPlayer.active)
            {
                PerkPlayer pp = Main.LocalPlayer.GetModPlayer<PerkPlayer>();

                const float size = 52f;
                const float gap = 8f;
                int slots = pp.SlotCount;
                float rowW = slots * size + (slots - 1) * gap;

                var row = new UIElement();
                row.Width.Set(rowW, 0f);
                row.Height.Set(size, 0f);
                row.HAlign = 0.5f;
                row.Top.Set(66f, 0f);

                for (int i = 0; i < slots; i++)
                {
                    PerkDef perk = i < pp.Equipped.Count ? PerkDatabase.Get(pp.Equipped[i]) : null;
                    SpaceButton btn;

                    if (perk != null)
                    {
                        btn = new PerkButton(perk, size);
                        btn.OnLeftClick += (evt, el) => UnequipFromMain(perk);
                        AddTooltip(btn, () => PerkTooltip(perk));
                    }
                    else
                    {
                        // Пустой слот
                        btn = new SpaceButton("", size, size);
                        btn.Enabled = false;
                    }

                    btn.Left.Set(i * (size + gap), 0f);
                    btn.Top.Set(0f, 0f);
                    row.Append(btn);
                }

                p.Append(row);
                AddText(p, "Click an equipped perk to unequip it.", 126f, 0.85f, BodyColor);
            }

            AddInfoLines(p, 156f);
            statusText = AddText(p, " ", 222f, 0.9f, BodyColor);
            return p;
        }

        private void UnequipFromMain(PerkDef perk)
        {
            PerkPlayer pp = Main.LocalPlayer.GetModPlayer<PerkPlayer>();
            pp.Unequip(perk);

            // Страницу перестраиваем в следующем Update, а не прямо в обработчике клика
            pendingStatus = $"Unequipped {perk.Name} (+{perk.Cost} refunded).";
            pendingStatusColor = BodyColor;
            pendingRebuild = true;
        }

        // ===== Страница Ultimate =====

        private UIElement BuildUltimatePage()
        {
            UIElement page = CreatePage("Ultimate");
            AddText(page, "Choose your ultimate. Hover it for details.", 40f, 0.9f, BodyColor);

            // Одна кнопка на каждый ультимейт (пока он один — Orbital Ray)
            float top = 76f;
            foreach (UltimateDef def in UltimateDatabase.All)
            {
                var holder = new UIElement();
                holder.Width.Set(240f, 0f);
                holder.Height.Set(54f, 0f);
                holder.HAlign = 0.5f;
                holder.Top.Set(top, 0f);

                var btn = new SpaceButton(def.Name, 240f, 54f, 1f);
                UltimateDef captured = def;
                btn.OnLeftClick += (evt, el) => SelectUltimate(captured);
                AddTooltip(btn, () => UltimateTooltip(captured));
                holder.Append(btn);
                page.Append(holder);
                ultimateButtons.Add((btn, def));
                top += 62f;
            }

            ultimateHintText = AddText(page, " ", top + 14f, 0.85f, BodyColor);
            statusText = AddText(page, " ", top + 44f, 0.9f, BodyColor);
            return page;
        }

        private void SelectUltimate(UltimateDef def)
        {
            UltimatePlayer up = Main.LocalPlayer.GetModPlayer<UltimatePlayer>();
            bool ok = up.TrySelect(def, out string message);
            SetStatus(message, ok ? GoodColor : BadColor);
            RefreshInfo();
        }

        // ===== Страницы Powers =====

        // Главная страница Powers: кнопка выбора сил и 4 слота
        private UIElement BuildPowersPage()
        {
            UIElement page = CreatePage("Powers");

            var holder = new UIElement();
            holder.Width.Set(220f, 0f);
            holder.Height.Set(36f, 0f);
            holder.HAlign = 0.5f;
            holder.Top.Set(34f, 0f);
            var selectBtn = new SpaceButton("Select Powers", 220f, 36f, 0.95f);
            selectBtn.OnLeftClick += (evt, el) => Navigate(Page.PowersSelect);
            holder.Append(selectBtn);
            page.Append(holder);

            const float size = 84f;
            const float gap = 24f;
            float rowW = PowerPlayer.SlotCount * size + (PowerPlayer.SlotCount - 1) * gap;

            var row = new UIElement();
            row.Width.Set(rowW, 0f);
            row.Height.Set(size + 22f, 0f);
            row.HAlign = 0.5f;
            row.Top.Set(88f, 0f);

            for (int i = 0; i < PowerPlayer.SlotCount; i++)
            {
                int index = i;
                var slot = new PowerButton(null, size, true, index);
                slot.Left.Set(i * (size + gap), 0f);
                slot.Top.Set(0f, 0f);
                slot.OnLeftClick += (evt, el) => UnequipSlot(index);
                AddTooltip(slot, () => SlotTooltip(index));
                row.Append(slot);

                // Подпись под слотом: условие открытия или "Unlocked"
                var label = new UIText(" ", 0.75f);
                label.Left.Set(i * (size + gap), 0f);
                label.Top.Set(size + 6f, 0f);
                label.Width.Set(size, 0f);
                label.HAlign = 0f;
                row.Append(label);
                slotLabels.Add((label, index));
            }

            page.Append(row);

            AddText(page, "Click a power to remove it. Hover a slot for details.", 206f, 0.85f, BodyColor);
            powersInfoText = AddText(page, " ", 232f, 1f, InfoColor);
            statusText = AddText(page, " ", 260f, 0.9f, BodyColor);
            return page;
        }

        // Страница выбора сил: 12 кнопок, 3 строки по 4
        private UIElement BuildPowersSelectPage()
        {
            UIElement page = CreatePage("Select Powers");
            AddText(page, "Hover a power for details. Click to equip / unequip.", 28f, 0.85f, BodyColor);

            const float size = 52f;
            const float gap = 10f;
            const int cols = 4;
            const int rows = 3;
            float gridW = cols * size + (cols - 1) * gap;
            float gridH = rows * size + (rows - 1) * gap;

            var grid = new UIElement();
            grid.Width.Set(gridW, 0f);
            grid.Height.Set(gridH, 0f);
            grid.HAlign = 0.5f;
            grid.Top.Set(52f, 0f);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    // Силы лежат в 3-й строке слева направо, остальные ячейки пока пустые
                    PowerDef power = null;
                    if (r == 2 && c < PowerDatabase.All.Count)
                        power = PowerDatabase.All[c];

                    var btn = new PowerButton(power, size);
                    btn.Left.Set(c * (size + gap), 0f);
                    btn.Top.Set(r * (size + gap), 0f);

                    if (power != null)
                    {
                        PowerDef captured = power;
                        btn.OnLeftClick += (evt, el) => TogglePower(captured);
                        AddTooltip(btn, () => PowerTooltip(captured));
                    }

                    grid.Append(btn);
                }
            }

            page.Append(grid);
            powersInfoText = AddText(page, " ", 236f, 1f, InfoColor);
            statusText = AddText(page, " ", 262f, 0.9f, BodyColor);
            return page;
        }

        private void TogglePower(PowerDef power)
        {
            PowerPlayer pw = Main.LocalPlayer.GetModPlayer<PowerPlayer>();

            if (pw.IsEquipped(power))
            {
                pw.Unequip(power);
                SetStatus($"Unequipped {power.Name}.", BodyColor);
            }
            else
            {
                string error = pw.TryEquip(power);
                if (error != null)
                    SetStatus(error, BadColor);
                else
                    SetStatus($"Equipped {power.Name}.", GoodColor);
            }

            RefreshInfo();
        }

        private void UnequipSlot(int index)
        {
            PowerPlayer pw = Main.LocalPlayer.GetModPlayer<PowerPlayer>();

            if (!PowerPlayer.IsSlotUnlocked(index))
            {
                SetStatus("This slot is still locked.", BadColor);
                return;
            }

            PowerDef p = pw.GetSlotPower(index);
            if (p == null)
            {
                SetStatus("This slot is empty. Use Select Powers.", BodyColor);
                return;
            }

            pw.UnequipSlot(index);
            SetStatus($"Unequipped {p.Name}.", BodyColor);
            RefreshInfo();
        }

        // ===== Страница перков =====

        private UIElement BuildPerkPage(PerkRarity rarity, PerkCategory category, string title)
        {
            UIElement page = CreatePage(title);
            List<PerkDef> perks = PerkDatabase.ByRarity(rarity, category);

            if (rarity == PerkRarity.Epic && !Main.hardMode)
            {
                AddText(page, "Locked until Hardmode (defeat the Wall of Flesh).", 50f, 0.95f, BodyColor);
            }
            else if (perks.Count == 0)
            {
                AddText(page, "No perks of this rarity yet.", 50f, 0.95f, BodyColor);
            }
            else
            {
                const float size = 72f;
                const float gap = 24f;
                float rowW = perks.Count * size + (perks.Count - 1) * gap;

                var row = new UIElement();
                row.Width.Set(rowW, 0f);
                row.Height.Set(size, 0f);
                row.HAlign = 0.5f;
                row.Top.Set(42f, 0f);

                for (int i = 0; i < perks.Count; i++)
                {
                    PerkDef perk = perks[i];
                    var btn = new PerkButton(perk, size);
                    btn.Left.Set(i * (size + gap), 0f);
                    btn.Top.Set(0f, 0f);
                    btn.OnLeftClick += (evt, el) => TogglePerk(perk);
                    AddTooltip(btn, () => PerkTooltip(perk));
                    row.Append(btn);
                }

                page.Append(row);
                AddText(page, "Hover a perk for details. Click to equip / unequip.", 128f, 0.85f, BodyColor);
            }

            AddInfoLines(page, 158f);
            statusText = AddText(page, " ", 222f, 0.9f, BodyColor);
            return page;
        }

        private UIElement CreatePage(string title)
        {
            var page = new UIElement();
            page.Width.Set(0f, 1f);
            page.Height.Set(0f, 1f);
            AddText(page, title, 0f, 1.3f, TitleColor);
            return page;
        }

        private UIText AddText(UIElement parent, string text, float top, float scale, Color color)
        {
            var t = new UIText(text, scale);
            t.HAlign = 0.5f;
            t.Top.Set(top, 0f);
            t.TextColor = color;
            parent.Append(t);
            return t;
        }

        private void AddInfoLines(UIElement page, float top)
        {
            slotsText = AddText(page, " ", top, 1f, InfoColor);
            fundsText = AddText(page, " ", top + 28f, 1f, InfoColor);
        }

        // ===== Логика перков =====

        private void TogglePerk(PerkDef perk)
        {
            PerkPlayer pp = Main.LocalPlayer.GetModPlayer<PerkPlayer>();

            if (pp.IsEquipped(perk))
            {
                pp.Unequip(perk);
                SetStatus($"Unequipped {perk.Name} (+{perk.Cost} refunded).", BodyColor);
            }
            else
            {
                string error = pp.TryEquip(perk);
                if (error != null)
                    SetStatus(error, BadColor);
                else
                    SetStatus($"Equipped {perk.Name} (-{perk.Cost}).", GoodColor);
            }

            RefreshInfo();
        }

        private void SetStatus(string text, Color color)
        {
            if (statusText == null)
                return;
            statusText.SetText(text);
            statusText.TextColor = color;
        }

        private void RefreshInfo()
        {
            // Во время загрузки мода и в главном меню игры локального игрока ещё нет —
            // трогать ModPlayer нельзя (иначе IndexOutOfRangeException).
            if (Main.dedServ || Main.gameMenu)
                return;

            Player localPlayer = Main.LocalPlayer;
            if (localPlayer == null || !localPlayer.active)
                return;

            PerkPlayer pp = localPlayer.GetModPlayer<PerkPlayer>();

            slotsText?.SetText($"Perks: {pp.Equipped.Count} / {pp.SlotCount} slots");

            if (ultimateButtons.Count > 0)
            {
                UltimatePlayer up = localPlayer.GetModPlayer<UltimatePlayer>();
                foreach (var (btn, def) in ultimateButtons)
                    btn.Selected = up.SelectedUltimate == def.Id;

                ultimateHintText?.SetText(up.Selected != null
                    ? $"Press [{UltimateKeybindSystem.KeyName()}] to activate (rebind in Settings > Controls)."
                    : "No ultimate selected.");
            }

            if (powersInfoText != null || slotLabels.Count > 0)
            {
                PowerPlayer pw = localPlayer.GetModPlayer<PowerPlayer>();
                powersInfoText?.SetText($"Powers: {pw.EquippedCount} / {pw.UnlockedSlotCount} slots unlocked");

                foreach (var (label, index) in slotLabels)
                {
                    if (PowerPlayer.IsSlotUnlocked(index))
                    {
                        label.SetText("Unlocked");
                        label.TextColor = GoodColor;
                    }
                    else
                    {
                        label.SetText(PowerDatabase.SlotUnlockShort[index]);
                        label.TextColor = BadColor;
                    }
                }
            }

            if (fundsText != null)
            {
                if (Main.hardMode)
                    fundsText.SetText($"Funds: {pp.Funds}");
                else
                    fundsText.SetText($"Funds: {pp.Funds}   (earned {pp.TotalFunds} / {PerkDatabase.PrehardmodeFundsCap} limit)");
            }
        }

        // ===== Подсказки при наведении (рисуются поверх всего меню) =====

        private void AddTooltip(SpaceButton btn, Func<List<(string text, Color color)>> build)
        {
            tooltips.Add((btn, build));
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);

            foreach (var (btn, build) in tooltips)
            {
                if (btn.IsMouseHovering)
                {
                    DrawTooltip(spriteBatch, build());
                    break;
                }
            }
        }

        // ВАЖНО: Utils.WordwrapString возвращает массив строк, а "count" — это ИНДЕКС последней строки,
        // а не их количество. Поэтому идём по всему массиву до пустых элементов, иначе последняя строка пропадает.
        private static void AddWrapped(List<(string text, Color color)> lines, string text, Color color)
        {
            var font = FontAssets.MouseText.Value;
            string[] wrapped = Utils.WordwrapString(text, font, (int)(TipMaxWidth / TipScale), 10, out int _);
            foreach (string line in wrapped)
            {
                if (!string.IsNullOrEmpty(line))
                    lines.Add((line, color));
            }
        }

        private static Color RarityColor(PerkRarity rarity)
        {
            switch (rarity)
            {
                case PerkRarity.Rare: return new Color(100, 170, 255);
                case PerkRarity.Epic: return new Color(200, 110, 255);
                default: return new Color(235, 235, 235);
            }
        }

        private List<(string text, Color color)> PerkTooltip(PerkDef perk)
        {
            PerkPlayer pp = Main.LocalPlayer.GetModPlayer<PerkPlayer>();
            var lines = new List<(string text, Color color)>();

            lines.Add((perk.Name, RarityColor(perk.Rarity)));
            AddWrapped(lines, perk.Description, Color.White);
            lines.Add(($"Cost: {perk.Cost}", new Color(255, 215, 90)));

            if (pp.IsEquipped(perk))
            {
                AddWrapped(lines, $"Equipped - click to unequip (refund {perk.Cost}).", GoodColor);
            }
            else
            {
                string blocker = pp.GetEquipBlocker(perk);
                if (blocker != null)
                    AddWrapped(lines, blocker, BadColor);
                else
                    AddWrapped(lines, "Click to equip.", new Color(180, 255, 200));
            }

            return lines;
        }

        private List<(string text, Color color)> PowerTooltip(PowerDef power)
        {
            PowerPlayer pw = Main.LocalPlayer.GetModPlayer<PowerPlayer>();
            var lines = new List<(string text, Color color)>();

            lines.Add((power.Name, PowerColor));
            AddWrapped(lines, power.Description, Color.White);

            if (pw.IsEquipped(power))
            {
                AddWrapped(lines, "Equipped - click to unequip.", GoodColor);
            }
            else
            {
                string blocker = pw.GetEquipBlocker(power);
                if (blocker != null)
                    AddWrapped(lines, blocker, BadColor);
                else
                    AddWrapped(lines, "Click to equip.", new Color(180, 255, 200));
            }

            return lines;
        }

        private List<(string text, Color color)> SlotTooltip(int index)
        {
            PowerPlayer pw = Main.LocalPlayer.GetModPlayer<PowerPlayer>();
            var lines = new List<(string text, Color color)>();

            lines.Add(($"Power Slot {index + 1}", TitleColor));

            if (!PowerPlayer.IsSlotUnlocked(index))
            {
                AddWrapped(lines, "Locked.", BadColor);
                AddWrapped(lines, PowerDatabase.SlotUnlockText[index], BodyColor);
                return lines;
            }

            PowerDef p = pw.GetSlotPower(index);
            if (p == null)
            {
                AddWrapped(lines, "Empty. Choose a power in Select Powers.", BodyColor);
            }
            else
            {
                lines.Add((p.Name, PowerColor));
                AddWrapped(lines, p.Description, Color.White);
                AddWrapped(lines, "Click to unequip.", GoodColor);
            }

            return lines;
        }

        private List<(string text, Color color)> UltimateTooltip(UltimateDef def)
        {
            var lines = new List<(string text, Color color)>();
            UltimatePlayer up = Main.LocalPlayer.GetModPlayer<UltimatePlayer>();
            float eff = up.EffectiveCooldownSeconds(def);

            lines.Add((def.Name, new Color(255, 215, 90)));
            AddWrapped(lines, $"Cooldown: {eff:0.#}s   Duration: {def.DurationSeconds:0.#}s", InfoColor);
            AddWrapped(lines,
                $"A ray follows you, granting +{UltimateDatabase.RayWeaponPower:0}% Weapon Power, " +
                $"+{UltimateDatabase.RayAbilityPower:0}% Ability Power, " +
                $"+{UltimateDatabase.RayDamageReduction:0}% Damage Reduction and " +
                $"{UltimateDatabase.RayHealPerSecond:0} HP/s healing.",
                Color.White);
            AddWrapped(lines, "Allies inside the ray receive half of the effect.", BodyColor);

            if (up.SelectedUltimate == def.Id)
                AddWrapped(lines, "Selected - click to unselect.", GoodColor);
            else
                AddWrapped(lines, "Click to select.", new Color(180, 255, 200));

            return lines;
        }

        private void DrawTooltip(SpriteBatch sb, List<(string text, Color color)> lines)
        {
            var font = FontAssets.MouseText.Value;

            float widest = 0f;
            foreach (var l in lines)
                widest = Math.Max(widest, font.MeasureString(l.text).X * TipScale);

            int w = (int)widest + 20;
            int h = lines.Count * TipLineH + 12;
            int x = Main.mouseX + 18;
            int y = Main.mouseY + 18;
            if (x + w > Main.screenWidth) x = Main.screenWidth - w;
            if (y + h > Main.screenHeight) y = Main.screenHeight - h;

            var box = new Rectangle(x, y, w, h);
            SpaceDraw.Rect(sb, box, new Color(10, 8, 30) * 0.96f);
            SpaceDraw.Outline(sb, box, 2, new Color(120, 100, 230));

            for (int i = 0; i < lines.Count; i++)
                Utils.DrawBorderString(sb, lines[i].text, new Vector2(x + 10, y + 6 + i * TipLineH), lines[i].color, TipScale);
        }
    }
}