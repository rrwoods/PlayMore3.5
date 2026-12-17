using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Subsystems;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using static PlayMore35.Global.FormUtils;
using static PlayMore35.Effects.Constants;
using PlayMore35.Effects;
using PlayMore35.Rules;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35 {
    public partial class MainForm : Form, ISubsystemUIHost {
        private bool loaded = false;

        private int locationWidthBuffer;

        private List<Label> bonusLabels = new List<Label>();
        private List<ComboBox> bonusLanguages = new List<ComboBox>();

        private List<ComboBox> feats = new List<ComboBox>();

        private int? expandedProgressionLevelIndex;
        private Panel? inlineProgressionPanel;
        private Panel? inlinePickerHost;
        private Control? activeProgressionReceptor;
        private ISubsystemElementPicker? activeProgressionPicker;

        private List<ComboBox> increments = new List<ComboBox>();
        private List<ComboBox> levels = new List<ComboBox>();
        private List<Button> levelDetails = new List<Button>();
        private List<TextBox> hpRolls = new List<TextBox>();
        private List<Label> skillNames = new List<Label>();
        private Dictionary<string, List<TextBox>> skillRanks = new Dictionary<string, List<TextBox>>();
        private List<Label> skillPoints = new List<Label>();
        private Dictionary<string, Label> totalSkillRanks = new Dictionary<string, Label>();
        private int levelBuffer;
        private int skillBufferLeft, skillLabelOffset;

        private readonly SubsystemUIRegistry uiRegistry;
        private readonly Dictionary<string, TabPage> activeSubsystemTabs = new Dictionary<string, TabPage>(StringComparer.OrdinalIgnoreCase);

        private List<DynamicPanel> dynamicPanels = new List<DynamicPanel>();

        private List<Label> slotBoxes;

        private Control dragging = null;
        private Size draggingFrom;
        public Dictionary<Control, ToolTip> toolTips = new Dictionary<Control, ToolTip>();

        private Dictionary<string, GroupBox> locationGroups = new Dictionary<string, GroupBox>();
        private Dictionary<string, ListBox> locationLists = new Dictionary<string, ListBox>();
        private Dictionary<string, CheckBox> locationWeights = new Dictionary<string, CheckBox>();
        private Dictionary<string, Button> addItemButtons = new Dictionary<string, Button>();
        private Control draggingItemFrom = null;
        private int numberDragging = 0;

        private AddItemDialog addItemDialog = new AddItemDialog();
        
        private ICharacterSession session;
        private CharacterSheetPresenter presenter;
        public ICharacterSession Session => session;

        public void RequestRecalculate() {
            session?.Recalculate();
        }

        public void RequestEffectsRefresh() {
            RefreshEffects();
        }

        public void RequestTimelineRefresh() {
            timelinePanel?.RefreshTimeline();
            RefreshLedgerGameTimes();
            RefreshActiveSubsystemTabs();
        }

        private void RefreshActiveSubsystemTabs() {
            foreach (var tab in activeSubsystemTabs.Values) {
                if (tab is ISubsystemTab refreshableTab) {
                    refreshableTab.RefreshTab();
                }
            }
        }

        private void RefreshLedgerGameTimes() {
            DisplayXp(scrollToBottom: false);
            DisplayGold(scrollToBottom: false);
        }

        private readonly string? initialCharacterPath;
        private string? lastCharacterDirectory;

        public MainForm(ICharacterSession? session = null, SubsystemUIRegistry? uiRegistry = null, string? initialCharacterPath = null) {
            this.session = session;
            if (this.session != null) {
                this.presenter = new CharacterSheetPresenter(this.session);
            }
            this.uiRegistry = uiRegistry ?? SubsystemUIRegistry.CreateDefault();
            this.initialCharacterPath = initialCharacterPath;
            InitializeComponent();
            Font = AppFonts.Default;
            menuStrip1.Font = AppFonts.Default;
            Font boldScala = AppFonts.Scala(AppFonts.DefaultSize, FontStyle.Bold);
            txtFinalStr.Font = boldScala;
            txtFinalDex.Font = boldScala;
            txtFinalCon.Font = boldScala;
            txtFinalInt.Font = boldScala;
            txtFinalWis.Font = boldScala;
            txtFinalCha.Font = boldScala;

            ledgerXp.AlignInputControls(dtpSessionDate, txtSessionDesc, txtSessionXp, btnAddSession);
            UpdateXpLedgerBounds();
            pagCharacter.Resize += (s, e) => UpdateXpLedgerBounds();
            ledgerXp.ViewModel.EntriesChanged += (s, e) => {
                lblTotalXp.Text = ledgerXp.ViewModel.FormattedTotal;
                if (this.session != null) {
                    UpdateNextLevelButtonText();
                }
            };
            ledgerGold.AlignInputControls(dtpTransactionDate, txtTransactionDesc, txtTransactionGp, btnAddTransaction);
            ledgerGold.ViewModel.EntriesChanged += (s, e) => {
                lblTotalGold.Text = ledgerGold.ViewModel.FormattedTotal;
            };
            if (this.session != null) {
                ledgerXp.ViewModel.BindSession(this.session, LedgerKind.Xp);
                ledgerGold.ViewModel.BindSession(this.session, LedgerKind.Gold);
            }
            txtLocationName.Left = ledgerGold.Left - txtLocationName.Width - 12;
            btnAddLocation.Left = txtLocationName.Left;

            explorationPanel.Category = EXPLORATION;
            explorationPanel.SkillDeclarations.Add(new SkillDeclaration(SURVIVAL));
            explorationPanel.SkillDeclarations.Add(new SkillDeclaration(SEARCH));

            socialPanel.Category = SOCIAL;
            socialPanel.SkillDeclarations.Add(new SkillDeclaration(DIPLOMACY));
            socialPanel.SkillDeclarations.Add(new SkillDeclaration(BLUFF));

            sensesPanel.Category = SENSES;
            sensesPanel.SkillDeclarations.Add(new SkillDeclaration(LISTEN, disableCondition: "deafened", disableReason: "Deafened"));
            sensesPanel.SkillDeclarations.Add(new SkillDeclaration(SPOT, disableCondition: "blinded", disableReason: "Blinded"));

            if (this.session != null) {
                UpdateSubsystemTabs();
            }
        }

        private void Text_Enter(object sender, EventArgs e) {
            BeginInvoke((Action)delegate {
                ((TextBox)sender).SelectAll();
            });
        }

        private void Name_Leave(object sender, EventArgs e) {
            presenter.SetName(txtName.Text);
        }

        private void Alignment_Leave(object sender, EventArgs e) {
            presenter.SetAlignment(txtAlignment.Text);
        }

        private void Gender_Leave(object sender, EventArgs e) {
            presenter.SetGender(txtGender.Text);
        }

        private void Race_SelectedValueChanged(object sender, EventArgs e) {
            presenter.SetRace(cboRace.Text);
            DisplayRacialAbilityModifiers();
            DisplayTotalAbilityScores();
            HandleLanguages();
            DisplayFeats();
        }

        private void Assigned_Leave(object sender, EventArgs e) {
            AssignAbilityScore((TextBox)sender);
            HandleLanguages();
        }

        private void AssignAbilityScore(TextBox txt) {
            string scoreName = (string)txt.Tag;
            if (!presenter.SetAssignedAbilityScore(scoreName, txt.Text)) {
                txt.Text = "";
            }
            DisplayTotalAbilityScores();
            HandleLanguages();
            DisplayTotalHp();
            for (int i = 0; i < session.Character.classLevels.Count; i++) {
                DisplaySkillPoints(i);
            }
        }

        private void DisplayRacialAbilityModifiers() {
            txtRacialStr.Text = presenter.GetAbilityScore(STR).RacialModifierText;
            txtRacialDex.Text = presenter.GetAbilityScore(DEX).RacialModifierText;
            txtRacialCon.Text = presenter.GetAbilityScore(CON).RacialModifierText;
            txtRacialInt.Text = presenter.GetAbilityScore(INT).RacialModifierText;
            txtRacialWis.Text = presenter.GetAbilityScore(WIS).RacialModifierText;
            txtRacialCha.Text = presenter.GetAbilityScore(CHA).RacialModifierText;
        }

        private void DisplayTotalAbilityScores() {
            txtFinalStr.Text = presenter.GetAbilityScore(STR).TotalScoreText;
            txtFinalDex.Text = presenter.GetAbilityScore(DEX).TotalScoreText;
            txtFinalCon.Text = presenter.GetAbilityScore(CON).TotalScoreText;
            txtFinalInt.Text = presenter.GetAbilityScore(INT).TotalScoreText;
            txtFinalWis.Text = presenter.GetAbilityScore(WIS).TotalScoreText;
            txtFinalCha.Text = presenter.GetAbilityScore(CHA).TotalScoreText;
        }

        private EventHandler SelectBonusLanguage(int i) {
            return (object sender, EventArgs e) => {
                presenter.SetBonusLanguage(i, ((ComboBox)sender).Text);
            };
        }

        private EventHandler Feat_Enter(ProgressionSlotKey slot) {
            return (object sender, EventArgs e) => {
                ComboBox featBox = (ComboBox)sender;
                var slotProj = presenter.GetFeatSlot(slot);
                if (featBox.Font.Style != FontStyle.Regular || string.Equals(featBox.Text, slotProj.PlaceholderText, StringComparison.OrdinalIgnoreCase)) {
                    if (IsHandleCreated && !IsDisposed) {
                        BeginInvoke((Action)(() => {
                            if (!featBox.IsDisposed && featBox.Parent != null) {
                                featBox.SelectAll();
                            }
                        }));
                    } else {
                        featBox.SelectAll();
                    }
                }
            };
        }

        private void RegularizeFeatFont(ComboBox featBox) {
            if (featBox.Font.Style != FontStyle.Regular) {
                if (IsHandleCreated && !IsDisposed) {
                    BeginInvoke((Action)(() => {
                        if (!featBox.IsDisposed && featBox.Parent != null && featBox.Font.Style != FontStyle.Regular) {
                            featBox.Font = new Font(featBox.Font, FontStyle.Regular);
                        }
                    }));
                } else {
                    featBox.Font = new Font(featBox.Font, FontStyle.Regular);
                }
            }
        }

        private EventHandler Feat_Leave(ProgressionSlotKey slot) {
            return (object sender, EventArgs e) => {
                ComboBox featBox = (ComboBox)sender;
                if (!presenter.SetFeat(slot, featBox.Text)) {
                    var slotProj = presenter.GetFeatSlot(slot);
                    featBox.SelectedIndex = -1;
                    featBox.Text = slotProj.DisplayText;
                    featBox.Font = new Font(featBox.Font, FontStyle.Italic);
                } else {
                    RegularizeFeatFont(featBox);
                }
            };
        }

        private EventHandler SelectFeat(ProgressionSlotKey slot) {
            return (object sender, EventArgs e) => {
                ComboBox featBox = (ComboBox)sender;
                if (presenter.SetFeat(slot, featBox.Text)) {
                    RegularizeFeatFont(featBox);
                    if (expandedProgressionLevelIndex == slot.Level - 1) {
                        RenderInlineProgression(expandedProgressionLevelIndex.Value);
                    }
                }
            };
        }

        private void AddSkillColumn(string skill, int left) {
            Label skillName = new Label {
                AutoSize = false,
                Size = lblSkill1.Size,
                Left = left,
                Top = lblSkill1.Top,
                TextAlign = lblSkill1.TextAlign,
                Text = ShortName(skill),
                Tag = skill,
            };
            TOOLTIP.SetToolTip(skillName, skill);

            skillNames.Add(skillName);
            pagCharacter.Controls.Add(skillName);

            skillRanks[skill] = new List<TextBox>();

            Label totalRanks = new Label {
                AutoSize = false,
                Size = lblTotalRanks.Size,
                Left = left,
                Top = lblTotalRanks.Top,
                TextAlign = lblTotalRanks.TextAlign,
                Text = "0"
            };
            totalSkillRanks[skill] = totalRanks;
            pagCharacter.Controls.Add(totalRanks);

            cboAddSkill.Left = left + skillLabelOffset;
            cboAddSkill.Items.Remove(skill);

            TextBox lastBox = null;
            for (
                int i = 0, levelTop = txtRanksCrossClass.Top;
                i < session.Character.classLevels.Count;
                i++, levelTop += levelBuffer
            ) {
                var cell = presenter.GetSkillCell(skill, i);
                TextBox ranksBox = new TextBox {
                    Top = levelTop,
                    Left = left,
                    Size = txtRanksCrossClass.Size,
                    TextAlign = txtRanksCrossClass.TextAlign,
                    BackColor = cell.IsClassSkill
                        ? txtRanksClass.BackColor
                        : txtRanksCrossClass.BackColor,
                    Text = cell.DisplayText
                };
                lastBox = ranksBox;

                ranksBox.Enter += Text_Enter;
                ranksBox.Leave += SetRanks(skill, i);
                skillRanks[skill].Add(ranksBox);
                pagCharacter.Controls.Add(ranksBox);

                skillPoints[i].Left = left + skillLabelOffset;
            }
            CheckRanks(skill);

            lastBox.Focus();
            // this just ... doesn't work.  WinForms refuses to set the text to something that isn't in the list.
            // this is despite the fact that you *can* do this in the properties menu just fine.
            // cboAddSkill.Text = "Add Skill";
        }

        private void AddSkill_SelectedValueChanged(object sender, EventArgs e) {
            string skill = ((ComboBox)sender).Text;
            if (!presenter.AddSkill(skill)) {
                return;
            }

            AddSkillColumn(
                skill,
                skillNames.Any() ? skillNames.Last().Left + skillLabelOffset : cboAddSkill.Left
            );
        }

        private void AddLevel_Click(object sender, EventArgs e) {
            presenter.AddLevel();
            DisplayLevels();
            DisplayFeats();
            DisplayXp();
        }

        private EventHandler SelectAbilityIncrement(int levelIndex) {
            return (object sender, EventArgs e) => {
                presenter.SetAbilityIncrement(levelIndex, ((ComboBox)sender).Text);
                DisplayTotalHp();
                for (int i = levelIndex; i < presenter.LevelCount; i++) {
                    DisplaySkillPoints(i);
                }
            };
        }

        private EventHandler SelectClassLevel(int levelIndex) {
            return (object sender, EventArgs e) => {
                presenter.SetClassLevel(levelIndex, ((ComboBox)sender).Text);

                DisplaySkillPoints(levelIndex);
                CheckSkillColors(levelIndex);
                DisplayFeats();
                if (expandedProgressionLevelIndex == levelIndex) {
                    RenderInlineProgression(levelIndex);
                }
                TextBox hp = hpRolls[levelIndex];
                if (!int.TryParse(hp.Text, out int _)) {
                    ApplyRolledHpDisplay(hp, presenter.GetLevelRow(levelIndex));
                }

                UpdateSubsystemTabs();
            };
        }

        private static void ApplyRolledHpDisplay(TextBox box, LevelRowProjection row) {
            box.Text = row.RolledHpText;
            box.Font = row.IsRolledHpPlaceholder
                ? AppFonts.Scala(AppFonts.DefaultSize, FontStyle.Italic)
                : AppFonts.Default;
        }

        private EventHandler SetHp(int levelIndex) {
            return (object sender, EventArgs e) => {
                TextBox box = (TextBox)sender;
                presenter.SetRolledHp(levelIndex, box.Text);
                ApplyRolledHpDisplay(box, presenter.GetLevelRow(levelIndex));
                DisplayTotalHp();
            };
        }

        private void CheckRanks(string skill, int levelIndex = 0) {
            for (int i = levelIndex; i < session.Character.classLevels.Count; i++) {
                TextBox ranksBox = skillRanks[skill][i];
                var cell = presenter.GetSkillCell(skill, i);
                if (cell.HasTooManyRanks) {
                    // Adding spaces around the text makes the strikethrough more apparent, and doesn't
                    // mess with the int.Parse at all!
                    ranksBox.Text = cell.DisplayText;
                    ranksBox.ForeColor = Color.Red;
                    ranksBox.Font = AppFonts.Scala(AppFonts.DefaultSize, FontStyle.Bold | FontStyle.Strikeout);
                } else {
                    ranksBox.ForeColor = SystemColors.WindowText;
                    ranksBox.Font = AppFonts.Default;
                }
            }
        }

        private EventHandler SetRanks(string skill, int levelIndex) {
            return (object sender, EventArgs e) => {
                TextBox ranksBox = ((TextBox)sender);
                if (presenter.SetSkillRanks(skill, levelIndex, ranksBox.Text)) {
                    CheckRanks(skill, levelIndex);
                } else {
                    ranksBox.Text = "";
                }
                DisplaySkillPoints(levelIndex);
                DisplaySkillRanks(skill);
            };
        }

        private void HandleLanguages() {
            txtAutomaticLanguages.Text = presenter.AutomaticLanguagesText;

            IReadOnlyList<string> bonusLanguageValues = presenter.BonusLanguages;
            int numBonusLanguages = bonusLanguageValues.Count;
            int curBonusLanguages = bonusLanguages.Count;
            int langBuffer = cboBonusLanguage.Top - txtAutomaticLanguages.Top;
            int langTop = cboBonusLanguage.Top + langBuffer * curBonusLanguages;
            IReadOnlyList<string> availableBonusLanguages = presenter.AvailableBonusLanguages;
            for (int i = 0; i < curBonusLanguages; i++) {
                bonusLanguages[i].Items.Clear();
                foreach (string language in availableBonusLanguages) {
                    bonusLanguages[i].Items.Add(language);
                }
                bonusLanguages[i].Text = bonusLanguageValues[i];
            }
            for (int i = curBonusLanguages; i < numBonusLanguages; i++) {
                Label bonusLabel = new Label {
                    Size = lblBonusLang.Size,
                    Top = langTop,
                    Left = lblBonusLang.Left,
                    Text = lblBonusLang.Text,
                    TextAlign = lblBonusLang.TextAlign
                };
                pagCharacter.Controls.Add(bonusLabel);
                bonusLabels.Add(bonusLabel);

                ComboBox box = new ComboBox {
                    Size = cboBonusLanguage.Size,
                    Top = langTop,
                    Left = cboBonusLanguage.Left
                };
                foreach (string language in availableBonusLanguages) {
                    box.Items.Add(language);
                }
                box.Text = bonusLanguageValues[i];

                box.SelectedValueChanged += SelectBonusLanguage(i);

                pagCharacter.Controls.Add(box);
                bonusLanguages.Add(box);

                langTop += langBuffer;
            }
            for (int i = curBonusLanguages - 1; i >= numBonusLanguages; i--) {
                pagCharacter.Controls.Remove(bonusLanguages[i]);
                bonusLanguages.RemoveAt(i);
                pagCharacter.Controls.Remove(bonusLabels[i]);
                bonusLabels.RemoveAt(i);
            }
        }

        private void DisplayFeats() {
            // For some reason, the race-selected method gets called before the character
            // is actually set up.
            if (!levels.Any()) {
                return;
            }
            ClearDynamicControls(pagCharacter, feats);
            int featRight = 0;
            IReadOnlyList<string> featOptions = presenter.AvailableFeats;
            foreach (var levelGroup in presenter.GetFeatSlots().GroupBy(s => s.LevelIndex)) {
                int featTop = levels[levelGroup.Key].Top;
                int featLeft = cboFeat.Left;
                foreach (FeatSlotProjection slotProj in levelGroup) {
                    ComboBox featBox = new ComboBox {
                        AutoCompleteMode = AutoCompleteMode.Append,
                        AutoCompleteSource = AutoCompleteSource.ListItems,
                        Top = featTop,
                        Left = featLeft,
                        Size = cboFeat.Size,
                        Font = AppFonts.Default, // why do i need to do this?
                        Tag = slotProj.Slot
                    };
                    featBox.Text = slotProj.DisplayText;
                    featBox.Font = new Font(
                        featBox.Font,
                        slotProj.IsPlaceholder ? FontStyle.Italic : FontStyle.Regular
                    );

                    foreach (string feat in featOptions) {
                        featBox.Items.Add(feat);
                    }
                    featBox.SelectedValueChanged += SelectFeat(slotProj.Slot);
                    featBox.Enter += Feat_Enter(slotProj.Slot);
                    featBox.Leave += Feat_Leave(slotProj.Slot);
                    feats.Add(featBox);
                    featLeft += featBox.Width + (cboFeat.Left - btnLevelDetails.Right);
                    pagCharacter.Controls.Add(featBox);

                    featRight = Math.Max(featRight, featBox.Right);
                }
            }
            AdjustHpAndSkills(featRight + (txtRolledHp.Left - cboFeat.Right));
        }

        private void DisplayTotalHp() {
            lblTotalHp.Text = presenter.TotalHpText;
        }
        
        private void AdjustHpAndSkills(int left) {
            lblRolledHp.Left = left;
            lblTotalHp.Left = left;
            foreach (TextBox roll in hpRolls) {
                roll.Left = left;
            }

            left += skillBufferLeft;
            lblSkills.Left = left;
            foreach (Label skillName in skillNames) {
                skillName.Left = left;
                string skill = (string)skillName.Tag;
                totalSkillRanks[skill].Left = left;
                for (int i = 0; i < levels.Count; i++) {
                    skillRanks[skill][i].Left = left;
                }
                left += skillLabelOffset;
            }
            cboAddSkill.Left = left;
            for (int i = 0; i < levels.Count; i++) {
                skillPoints[i].Left = left;
            }
        }

        private void DisplaySkillPoints(int levelIndex) {
            if (!skillPoints.Any()) {
                return;
            }

            skillPoints[levelIndex].Text = presenter.GetSkillPointsRemainingText(levelIndex);
        }

        private void CheckSkillColors(int levelIndex) {
            foreach (var skillRanks in skillRanks) {
                skillRanks.Value[levelIndex].BackColor = presenter.GetSkillCell(skillRanks.Key, levelIndex).IsClassSkill
                    ? txtRanksClass.BackColor
                    : txtRanksCrossClass.BackColor;
            };
        }

        private void DisplaySkillRanks(string skill) {
            totalSkillRanks[skill].Text = "" + presenter.GetTotalSkillRanks(skill);
        }

        private EventHandler ToggleInlineProgression(int levelIndex) {
            return (object sender, EventArgs e) => {
                if (expandedProgressionLevelIndex == levelIndex) {
                    CollapseInlineProgression();
                } else {
                    RenderInlineProgression(levelIndex);
                }
            };
        }

        private void CollapseInlineProgression() {
            DisposeActiveProgressionPicker();
            expandedProgressionLevelIndex = null;
            if (inlineProgressionPanel != null) {
                pagCharacter.Controls.Remove(inlineProgressionPanel);
                inlineProgressionPanel.Dispose();
                inlineProgressionPanel = null;
                inlinePickerHost = null;
            }
        }

        private void DisposeActiveProgressionPicker() {
            if (activeProgressionReceptor is ElementReceptorControl single) {
                single.IsActiveSelecting = false;
            } else if (activeProgressionReceptor is MultiElementReceptorControl multi) {
                multi.IsActiveSelecting = false;
            }
            activeProgressionReceptor = null;
            if (activeProgressionPicker != null) {
                try {
                    activeProgressionPicker.Dispose();
                } catch {
                }
                activeProgressionPicker = null;
            }
            if (inlinePickerHost != null) {
                inlinePickerHost.Controls.Clear();
                inlinePickerHost.Visible = false;
                inlinePickerHost.Height = 0;
            }
        }

        private void RenderInlineProgression(int levelIndex) {
            DisposeActiveProgressionPicker();
            expandedProgressionLevelIndex = levelIndex;

            if (inlineProgressionPanel == null) {
                inlineProgressionPanel = new Panel {
                    BorderStyle = BorderStyle.FixedSingle,
                    Padding = new Padding(8),
                    BackColor = SystemColors.ControlLightLight
                };
                pagCharacter.Controls.Add(inlineProgressionPanel);
            }

            inlineProgressionPanel.SuspendLayout();
            inlineProgressionPanel.Controls.Clear();

            int panelLeft = cboClass.Left;
            int panelTop = (btnAddLevel.Visible ? btnAddLevel.Bottom : levels.Last().Bottom) + 12;
            int panelWidth = Math.Max(600, pagCharacter.ClientSize.Width - panelLeft - 24);
            inlineProgressionPanel.Location = new Point(panelLeft, panelTop);
            inlineProgressionPanel.Width = panelWidth;

            int y = 8;
            var headerLabel = new Label {
                Location = new Point(8, y),
                AutoSize = true,
                Font = AppFonts.Scala(AppFonts.DefaultSize, FontStyle.Bold),
                Text = $"Level {levelIndex + 1} Progression"
            };
            inlineProgressionPanel.Controls.Add(headerLabel);
            y = headerLabel.Bottom + 8;

            var choiceReceptors = new List<(ElementReceptorControl Receptor, FeatChoiceProjection Choice)>();
            var stripBindings = new List<(MultiElementReceptorControl Strip, MultiSlotPickerCoordinator Coordinator)>();

            void RefreshAllWarnings() {
                foreach (var (receptor, choice) in choiceReceptors) {
                    var latest = presenter.GetFeatChoices(choice.Slot)
                        .FirstOrDefault(c => string.Equals(c.ChoiceId, choice.ChoiceId, StringComparison.OrdinalIgnoreCase));
                    if (latest != null && latest.Warnings.Count > 0) {
                        receptor.SetWarnings(latest.Warnings);
                    } else {
                        receptor.ClearWarning();
                    }
                }
                foreach (var (strip, coordinator) in stripBindings) {
                    var latestGroup = presenter.GetProgressionSlots(levelIndex)
                        .FirstOrDefault(g => string.Equals(g.SubsystemId, coordinator.Group.SubsystemId, StringComparison.OrdinalIgnoreCase) &&
                                             string.Equals(g.SlotGroup, coordinator.Group.SlotGroup, StringComparison.OrdinalIgnoreCase));
                    if (latestGroup != null) {
                        coordinator.RefreshGroup(latestGroup);
                        SyncStripFromCoordinator(strip, coordinator);
                    }
                }
            }

            foreach (var featSlot in presenter.GetFeatSlots().Where(s => s.LevelIndex == levelIndex)) {
                var choices = presenter.GetFeatChoices(featSlot.Slot);
                if (choices.Count == 0) continue;

                var featHeader = new Label {
                    Location = new Point(8, y),
                    AutoSize = true,
                    Text = $"{featSlot.PlaceholderText}: {featSlot.SelectedFeat}"
                };
                inlineProgressionPanel.Controls.Add(featHeader);
                y = featHeader.Bottom + 4;

                foreach (var choice in choices) {
                    if (!choice.RequiresUserSelection) continue;

                    var lbl = new Label {
                        Location = new Point(16, y),
                        AutoSize = true,
                        Text = choice.Label
                    };
                    inlineProgressionPanel.Controls.Add(lbl);
                    y = lbl.Bottom + 2;

                    if (choice.Kind == FeatChoiceKind.LegacyDropdown || choice.Kind == FeatChoiceKind.CharacterClass) {
                        var cbo = new ComboBox {
                            Location = new Point(16, y),
                            Size = cboFeat.Size,
                            Font = AppFonts.Default
                        };
                        foreach (var opt in choice.Options) {
                            cbo.Items.Add(opt);
                        }
                        if (!string.IsNullOrEmpty(choice.SelectedValue)) {
                            cbo.Text = choice.SelectedValue;
                        }
                        cbo.SelectedValueChanged += (s, e) => {
                            presenter.SetFeatChoice(choice.Slot, choice.ChoiceId, cbo.Text);
                            RefreshAllWarnings();
                        };
                        inlineProgressionPanel.Controls.Add(cbo);
                        y = cbo.Bottom + 6;
                    } else if (choice.Kind == FeatChoiceKind.LegacyFreeText) {
                        var txt = new TextBox {
                            Location = new Point(16, y),
                            Size = cboFeat.Size,
                            Text = choice.SelectedValue
                        };
                        txt.Leave += (s, e) => presenter.SetFeatChoice(choice.Slot, choice.ChoiceId, txt.Text);
                        inlineProgressionPanel.Controls.Add(txt);
                        y = txt.Bottom + 6;
                    } else if (choice.Kind == FeatChoiceKind.SubsystemElement && choice.Descriptor != null) {
                        var receptor = new ElementReceptorControl {
                            Location = new Point(16, y),
                            Width = cboFeat.Width,
                            SelectedElement = choice.SelectedElement
                        };
                        if (choice.Warnings.Count > 0) {
                            receptor.SetWarnings(choice.Warnings);
                        }
                        receptor.Activated += (s, e) => {
                            OpenInlinePicker(
                                receptor,
                                choice.ElementType,
                                choice.Filter,
                                featSlot.LevelNumber,
                                elem => presenter.ValidateFeatChoiceCandidate(choice.Slot, choice.Descriptor, elem.Name),
                                picker => {
                                    picker.ElementDelivered += elem => {
                                        receptor.SelectedElement = elem;
                                        presenter.SetFeatChoice(choice.Slot, choice.ChoiceId, elem?.Name ?? "");
                                        RefreshAllWarnings();
                                    };
                                });
                        };
                        receptor.ElementCleared += (s, e) => {
                            presenter.SetFeatChoice(choice.Slot, choice.ChoiceId, "");
                            RefreshAllWarnings();
                        };
                        inlineProgressionPanel.Controls.Add(receptor);
                        choiceReceptors.Add((receptor, choice));
                        y = receptor.Bottom + 6;
                    }
                }
            }

            foreach (var group in presenter.GetProgressionSlots(levelIndex)) {
                var coordinator = presenter.CreateMultiSlotCoordinator(levelIndex, group);
                int stripLeft = 8;
                ElementReceptorControl? swapOutReceptor = null;

                if (group.CanSwap) {
                    var swapHeader = new Label {
                        Location = new Point(8, y),
                        AutoSize = true,
                        Text = "Swap out"
                    };
                    inlineProgressionPanel.Controls.Add(swapHeader);

                    swapOutReceptor = new ElementReceptorControl {
                        Location = new Point(8, swapHeader.Bottom + 4),
                        Width = 180
                    };
                    if (group.HasSwappedOut) {
                        swapOutReceptor.SelectedElement = group.SwappedOutSubsystemElement;
                    }
                    inlineProgressionPanel.Controls.Add(swapOutReceptor);
                    stripLeft = swapOutReceptor.Right + 12;
                }

                var groupHeader = new Label {
                    Location = new Point(stripLeft, y),
                    AutoSize = true,
                    Text = group.Label
                };
                inlineProgressionPanel.Controls.Add(groupHeader);
                y = groupHeader.Bottom + 4;

                var strip = new MultiElementReceptorControl {
                    Location = new Point(stripLeft, y),
                    Width = Math.Max(200, panelWidth - stripLeft - 16),
                    SlotCount = group.EffectiveSlotCount
                };
                SyncStripFromCoordinator(strip, coordinator);
                stripBindings.Add((strip, coordinator));

                if (swapOutReceptor != null) {
                    var capturedSwap = swapOutReceptor;
                    void ClearSwap() {
                        coordinator.ClearSwapOut();
                        SyncStripFromCoordinator(strip, coordinator);
                        strip.ActiveSlotIndex = coordinator.ActiveSlotIndex;
                        RefreshAllWarnings();
                    }
                    capturedSwap.Activated += (s, e) => {
                        var candidates = presenter.GetSwapOutCandidates(levelIndex, group);
                        OpenInlinePicker(
                            capturedSwap,
                            group.ElementType,
                            group.Filter,
                            group.LevelNumber,
                            _ => Array.Empty<ValidationWarning>(),
                            picker => {
                                picker.ElementDelivered += oldElem => {
                                    capturedSwap.SelectedElement = oldElem;
                                    if (oldElem != null && !string.IsNullOrEmpty(oldElem.Name)) {
                                        coordinator.SetPendingSwapOut(oldElem.Name);
                                        SyncStripFromCoordinator(strip, coordinator);
                                        strip.ActiveSlotIndex = coordinator.ActiveSlotIndex;
                                        RefreshAllWarnings();
                                    } else {
                                        ClearSwap();
                                    }
                                };
                            },
                            candidates);
                    };
                    capturedSwap.ElementCleared += (s, e) => ClearSwap();
                }

                strip.SlotActivated += (s, slotIdx) => {
                    coordinator.ActiveSlotIndex = slotIdx;
                    OpenInlinePicker(
                        strip,
                        group.ElementType,
                        group.Filter,
                        group.LevelNumber,
                        elem => presenter.ValidateProgressionSlotCandidate(levelIndex, coordinator.Group, strip.ActiveSlotIndex, elem.Name),
                        picker => coordinator.BindPicker(picker, () => {
                            SyncStripFromCoordinator(strip, coordinator);
                            strip.ActiveSlotIndex = coordinator.ActiveSlotIndex;
                            RefreshAllWarnings();
                        }),
                        initialSelections: coordinator.RemainingElements,
                        batchWarningProvider: elems => {
                            var byName = presenter.ValidateProgressionSlotCandidates(
                                levelIndex,
                                coordinator.Group,
                                strip.ActiveSlotIndex,
                                elems.Select(el => el.Name));
                            var byElem = new Dictionary<SubsystemElement, IReadOnlyList<ValidationWarning>>(elems.Count);
                            foreach (var el in elems) {
                                byElem[el] = byName.TryGetValue(el.Name, out var w) ? w : Array.Empty<ValidationWarning>();
                            }
                            return byElem;
                        });
                };
                strip.SlotCleared += (s, slotIdx) => {
                    coordinator.ClearSlot(slotIdx);
                    if (swapOutReceptor != null && slotIdx >= group.BaseSlotCount) {
                        swapOutReceptor.SelectedElement = coordinator.Group.SwappedOutSubsystemElement;
                    }
                    if (activeProgressionReceptor == strip) {
                        strip.ActiveSlotIndex = coordinator.ActiveSlotIndex;
                        coordinator.SyncToPicker(activeProgressionPicker);
                    }
                    SyncStripFromCoordinator(strip, coordinator);
                    RefreshAllWarnings();
                };

                inlineProgressionPanel.Controls.Add(strip);
                y = (swapOutReceptor != null ? Math.Max(strip.Bottom, swapOutReceptor.Bottom) : strip.Bottom) + 8;
            }

            inlinePickerHost = new Panel {
                Location = new Point(8, y),
                Width = panelWidth - 16,
                Height = 0,
                Visible = false
            };
            inlineProgressionPanel.Controls.Add(inlinePickerHost);
            inlineProgressionPanel.Height = y + 8;
            inlineProgressionPanel.BringToFront();
            inlineProgressionPanel.ResumeLayout(true);
        }

        private static void SyncStripFromCoordinator(MultiElementReceptorControl strip, MultiSlotPickerCoordinator coordinator) {
            if (strip.SlotCount != coordinator.SlotCount) {
                strip.SlotCount = coordinator.SlotCount;
            }
            for (int i = 0; i < coordinator.SlotCount; i++) {
                strip.SetSelectedElement(i, coordinator.Slots[i].Element);
                if (coordinator.Slots[i].Warnings.Count > 0) {
                    strip.SetSlotWarnings(i, coordinator.Slots[i].Warnings);
                } else {
                    strip.ClearSlotWarning(i);
                }
            }
        }

        private void OpenInlinePicker(
            Control receptorControl,
            string elementType,
            string? filter,
            int acquisitionLevel,
            Func<SubsystemElement, IReadOnlyList<ValidationWarning>> warningProvider,
            Action<ISubsystemElementPicker> wirePickerDelivery,
            IReadOnlyList<SubsystemElement>? candidateElements = null,
            IReadOnlyList<SubsystemElement>? initialSelections = null,
            Func<IReadOnlyList<SubsystemElement>, IReadOnlyDictionary<SubsystemElement, IReadOnlyList<ValidationWarning>>>? batchWarningProvider = null
        ) {
            if (activeProgressionReceptor == receptorControl && activeProgressionPicker != null) {
                return;
            }
            DisposeActiveProgressionPicker();

            activeProgressionReceptor = receptorControl;
            if (receptorControl is ElementReceptorControl single) {
                single.IsActiveSelecting = true;
            } else if (receptorControl is MultiElementReceptorControl multi) {
                multi.IsActiveSelecting = true;
            }

            var provider = uiRegistry.GetByElementType(elementType);
            var context = new ElementPickerContext {
                ElementType = elementType,
                Filter = filter,
                AcquisitionLevel = acquisitionLevel,
                CandidateElements = candidateElements,
                InitialSelections = initialSelections,
                WarningProvider = warningProvider,
                BatchWarningProvider = batchWarningProvider
            };

            activeProgressionPicker = provider.CreateElementPicker(session, context);
            wirePickerDelivery(activeProgressionPicker);

            if (inlinePickerHost != null && inlineProgressionPanel != null) {
                inlinePickerHost.SuspendLayout();
                inlinePickerHost.Controls.Clear();
                activeProgressionPicker.Control.Dock = DockStyle.Fill;
                inlinePickerHost.Controls.Add(activeProgressionPicker.Control);
                inlinePickerHost.Size = activeProgressionPicker.PreferredPickerSize;
                inlinePickerHost.Visible = true;
                inlinePickerHost.ResumeLayout(true);
                inlineProgressionPanel.Height = inlinePickerHost.Bottom + 8;
            }
        }

        private void DisplayLevels() {
            ClearDynamicControls(pagCharacter, skillNames);
            foreach (List<TextBox> boxes in skillRanks.Values) {
                foreach (TextBox box in boxes) {
                    pagCharacter.Controls.Remove(box);
                }
            }
            skillRanks.Clear();
            foreach (Label totalRanks in totalSkillRanks.Values) {
                pagCharacter.Controls.Remove(totalRanks);
            }
            totalSkillRanks.Clear();

            ClearDynamicControls(pagCharacter, increments);
            ClearDynamicControls(pagCharacter, levels);
            ClearDynamicControls(pagCharacter, levelDetails);
            ClearDynamicControls(pagCharacter, hpRolls);
            ClearDynamicControls(pagCharacter, skillPoints);

            int levelTop = cboClass.Top;
            IReadOnlyList<string> classOptions = presenter.AvailableClasses;
            foreach (LevelRowProjection row in presenter.GetLevelRows()) {
                int i = row.LevelIndex;
                ComboBox level = new ComboBox {
                    Top = levelTop,
                    Left = cboClass.Left,
                    Size = cboClass.Size
                };
                foreach (string className in classOptions) {
                    level.Items.Add(className);
                }
                level.Text = row.ClassName;
                level.SelectedValueChanged += SelectClassLevel(i);
                levels.Add(level);
                pagCharacter.Controls.Add(level);

                Button details = new Button {
                    Top = levelTop,
                    Left = btnLevelDetails.Left,
                    Size = btnLevelDetails.Size,
                    Text = btnLevelDetails.Text
                };
                details.Click += ToggleInlineProgression(i);
                levelDetails.Add(details);
                pagCharacter.Controls.Add(details);

                TextBox rolledHp = new TextBox {
                    Top = levelTop,
                    Left = txtRolledHp.Left,
                    Size = txtRolledHp.Size,
                    TextAlign = txtRolledHp.TextAlign,
                };
                ApplyRolledHpDisplay(rolledHp, row);

                rolledHp.Enter += Text_Enter;
                rolledHp.Leave += SetHp(i);
                hpRolls.Add(rolledHp);
                pagCharacter.Controls.Add(rolledHp);

                Label points = new Label {
                    Top = levelTop,
                    Left = cboAddSkill.Left + (skillNames.Count() * skillLabelOffset),
                    Size = lblPoints.Size,
                    TextAlign = lblPoints.TextAlign,
                };
                skillPoints.Add(points);
                pagCharacter.Controls.Add(points);
                DisplaySkillPoints(i);

                if (row.IsAbilityIncrementEligible) {
                    ComboBox increment = new ComboBox {
                        Left = cboAbilityIncrement.Left,
                        Top = levelTop,
                        Size = cboAbilityIncrement.Size
                    };
                    foreach (string s in ABILITIES) {
                        increment.Items.Add(s);
                    }
                    if (!string.IsNullOrEmpty(row.AbilityIncrement)) {
                        increment.Text = row.AbilityIncrement;
                    }
                    increment.SelectedValueChanged += SelectAbilityIncrement(i);
                    increments.Add(increment);
                    pagCharacter.Controls.Add(increment);
                }

                levelTop += levelBuffer;
            }
            btnAddLevel.Top = levelTop;
            UpdateXpLedgerBounds();

            int skillLeft = cboAddSkill.Left;
            cboAddSkill.Left = skillLeft;
            int skillIndex = 0;
            foreach (var skill in session.Character.skillRanks) {
                AddSkillColumn(skill.Key, skillLeft);

                skillIndex++;
                skillLeft += skillLabelOffset;
            }

            DisplayTotalHp();
            foreach (Label skill in skillNames) {
                DisplaySkillRanks((string)skill.Tag);
            }
        }

        private void UpdateXpLedgerBounds() {
            ledgerXp.UpdateVerticalBounds(btnAddLevel.Top, txtSessionDesc.Top - 6);
        }

        private void UpdateNextLevelButtonText() {
            btnAddLevel.Text = presenter.XpToNextLevelText;
        }

        private void DisplayXp(bool scrollToBottom = true) {
            UpdateNextLevelButtonText();
            ledgerXp.ViewModel.BindSession(session, LedgerKind.Xp);
            if (scrollToBottom) {
                ledgerXp.ScrollToBottom();
            }
        }

        private void AddSession_Click(object sender, EventArgs e) {
            HandleLedgerAdd(ledgerXp, dtpSessionDate, txtSessionDesc, txtSessionXp);
        }

        private void SessionXp_KeyDown(object sender, KeyEventArgs e) {
            if (e.KeyCode == Keys.Enter) {
                e.SuppressKeyPress = true;
                e.Handled = true;
                btnAddSession.PerformClick();
            }
        }

        private void DisplayCharacter() {
            txtName.Text = presenter.Name;
            txtAlignment.Text = presenter.Alignment;
            txtGender.Text = presenter.Gender;

            txtAssignedStr.Text = presenter.GetAbilityScore(STR).AssignedScoreText;
            txtAssignedDex.Text = presenter.GetAbilityScore(DEX).AssignedScoreText;
            txtAssignedCon.Text = presenter.GetAbilityScore(CON).AssignedScoreText;
            txtAssignedInt.Text = presenter.GetAbilityScore(INT).AssignedScoreText;
            txtAssignedWis.Text = presenter.GetAbilityScore(WIS).AssignedScoreText;
            txtAssignedCha.Text = presenter.GetAbilityScore(CHA).AssignedScoreText;

            DisplayRacialAbilityModifiers();
            DisplayTotalAbilityScores();

            HandleLanguages();

            DisplayLevels();
            cboAddSkill.Items.Clear();
            foreach (string skill in presenter.AvailableSkillsToAdd) {
                cboAddSkill.Items.Add(skill);
            }
            DisplayFeats();
            DisplayXp();

            cboRace.Text = presenter.Race;
        }

        private void CharacterTab_Enter(object sender, EventArgs e) {
            if (!loaded) {
                return;
            }

            DisplayCharacter();
        }

        public void RefreshEffects() {
            session.ForceHiddenFlagsOff();

            Dictionary<string, List<Text>> textEffects = session.GetTextEffects();
            foreach (DynamicPanel p in dynamicPanels) {
                p.Update(textEffects);
            }

            loaded = true;
            RefreshWeight();
            UpdateSubsystemTabs();
        }

        private void RefreshWeight() {
            foreach (var weight in locationWeights) {
                weight.Value.Text = $"Count weight ({session.WeightAtLocation(weight.Key)} lbs.)";
            }

            encumbrancePanel.UpdateLoad(session.GetCarryingCapacityStatus());
        }

        private void RemoveLocationGroup(string locationKey) {
            GroupBox locationGroup = locationGroups[locationKey];

            locationGroup.Controls.Remove(locationLists[locationKey]);
            locationLists.Remove(locationKey);

            locationGroup.Controls.Remove(locationWeights[locationKey]);
            locationWeights.Remove(locationKey);

            locationGroup.Controls.Remove(addItemButtons[locationKey]);
            addItemButtons.Remove(locationKey);

            pagInventory.Controls.Remove(locationGroup);
            locationGroups.Remove(locationKey);
        }

        private void InitializeInventory() {
            foreach (string locationKey in locationGroups.Keys.ToList()) {
                RemoveLocationGroup(locationKey);
            }

            int locationTop = grpSampleLocation.Top;
            int locationLeft = grpSampleLocation.Left;
            int locationBuffer = grpSampleLocation2.Left - grpSampleLocation.Right;
            locationWidthBuffer = grpSampleLocation.Width - lstSampleItems.Width;
            foreach (var location in session.Character.inventory) {
                GroupBox locationBox = AddLocationGroup(locationTop, locationLeft, location.Key, location.Value);
                locationLeft += locationBox.Width + locationBuffer;
            }
            DisplayGold();
            RefreshEquipment();
        }

        private EventHandler AddItem(string locationName, InventoryLocation location) {
            return (object sender, EventArgs e) => {
                DialogResult result = addItemDialog.ShowDialog();
                if (result == DialogResult.Cancel) {
                    return;
                }

                if (addItemDialog.tabAddItem.SelectedTab == addItemDialog.pagWeapons) {
                    List<string> properties = new List<string>();
                    foreach (object o in addItemDialog.lstWeaponProperties.SelectedItems) {
                        properties.Add((string)o);
                    }
                    session.AddItem(locationName, new WeaponChoice {
                        Name = (string)addItemDialog.lstAddWeapon.SelectedItem,
                        SizeCategory = session.Catalog.GetRace(session.Character.race).SizeCategory,
                        MeleeProperties = properties
                    });
                } else if (addItemDialog.tabAddItem.SelectedTab == addItemDialog.pagArmor) {
                    List<string> properties = new List<string>();
                    foreach (object o in addItemDialog.lstArmorProperties.SelectedItems) {
                        properties.Add((string)o);
                    }
                    session.AddItem(locationName, new ArmorChoice {
                        Name = (string)addItemDialog.lstAddArmor.SelectedItem,
                        SizeCategory = session.Catalog.GetRace(session.Character.race).SizeCategory,
                        ArmorProperties = properties
                    });
                } else if (addItemDialog.tabAddItem.SelectedTab == addItemDialog.pagShields) {
                    List<string> properties = new List<string>();
                    foreach (object o in addItemDialog.lstShieldProperties.SelectedItems) {
                        properties.Add((string)o);
                    }
                    session.AddItem(locationName, new ArmorChoice {
                        Name = (string)addItemDialog.lstAddShield.SelectedItem,
                        SizeCategory = session.Catalog.GetRace(session.Character.race).SizeCategory,
                        ArmorProperties = properties,
                        IsShield = true
                    });
                } else if (addItemDialog.tabAddItem.SelectedTab == addItemDialog.pagItems) {
                    session.AddItem(locationName, (string)addItemDialog.lstAddItem.SelectedItem);
                }
                
                ListLocation(location, locationLists[locationName], locationGroups[locationName]);
                RefreshWeight();
            };
        }

        private EventHandler DeleteLocation(string locationName) {
            return (object sender, EventArgs e) => {
                session.RemoveLocation(locationName);
                RemoveLocationGroup(locationName);
            };
        }

        private EventHandler DeleteItemFrom(string locationName) {
            return (object sender, EventArgs e) => {
                ListBox locationList = locationLists[locationName];
                if (!(locationList.SelectedItem is ItemDrag selected)) {
                    return;
                }
                session.RemoveItem(locationName, selected.item);
                ListLocation(session.Character.inventory[locationName], locationList, locationGroups[locationName]);
            };
        }

        private GroupBox AddLocationGroup(int top, int left, string name, InventoryLocation location) {
            GroupBox locationBox = new GroupBox {
                Text = name,
                Top = top,
                Left = left,
                Width = 100,
                Height = 0,
                AutoSize = true,
                Cursor = grpSampleLocation.Cursor,
            };
            locationBox.MouseDown += new MouseEventHandler(Location_MouseDown);
            locationBox.MouseUp += new MouseEventHandler(Location_MouseUp);
            locationBox.MouseMove += new MouseEventHandler(Location_MouseMove);

            ToolStripMenuItem deleteLocation = new ToolStripMenuItem {
                Text = $"Delete location {name}"
            };
            deleteLocation.Click += DeleteLocation(name);
            locationBox.ContextMenuStrip = new ContextMenuStrip();
            locationBox.ContextMenuStrip.Items.Add(deleteLocation);

            CheckBox countWeight = new CheckBox() {
                Text = chkWeightCounts.Text,
                Location = chkWeightCounts.Location,
                Checked = location.weighs,
                AutoSize = true,
                Cursor = chkWeightCounts.Cursor,
            };
            countWeight.CheckedChanged += CountWeight_CheckedChanged(name);
            locationWeights[name] = countWeight;
            locationBox.Controls.Add(countWeight);

            ListBox locationList = new ListBox() {
                AllowDrop = true,
                AutoSize = true,
                Location = lstSampleItems.Location,
                Height = 1,
                Cursor = lstSampleItems.Cursor,
            };
            locationList.MouseMove += new MouseEventHandler(LocationItem_MouseMove);
            locationList.DragEnter += new DragEventHandler(Location_DragEnter);
            locationList.DragDrop += new DragEventHandler(Location_DragDrop);
            ToolStripMenuItem deleteItem = new ToolStripMenuItem {
                Text = "Remove item"
            };
            deleteItem.Click += DeleteItemFrom(name);
            locationList.ContextMenuStrip = new ContextMenuStrip();
            locationList.ContextMenuStrip.Items.Add(deleteItem);
            locationLists[name] = locationList;
            locationBox.Controls.Add(locationList);

            Button addItem = new Button() {
                Location = btnAddItem.Location,
                Size = btnAddItem.Size,
                Anchor = btnAddItem.Anchor,
                Text = btnAddItem.Text,
                Cursor = btnAddItem.Cursor,
            };
            addItem.Click += AddItem(name, location);
            addItemButtons[name] = addItem;
            locationBox.Controls.Add(addItem);

            ListLocation(location, locationList, locationBox);
            pagInventory.Controls.Add(locationBox);
            locationGroups[name] = locationBox;
            return locationBox;
        }

        private EventHandler CountWeight_CheckedChanged(string location) {
            return (object sender, EventArgs e) => {
                session.CountWeight(location, ((CheckBox)sender).Checked);
                RefreshEffects();
            };
        }

        private bool DraggingFromLocation() {
            if (!(draggingItemFrom is ListBox)) {
                return false;
            }
            return draggingItemFrom != lstSlotless;
        }

        // Begin dragging a location
        private void Location_MouseDown(object sender, MouseEventArgs e) {
            draggingFrom = new Size(e.Location);
            dragging = (Control)sender;
            ((Control)sender).BringToFront();
        }

        // Drag a location
        private void Location_MouseMove(object sender, MouseEventArgs e) {
            if (dragging == sender) {
                Point offset = e.Location - draggingFrom;
                ((Control)sender).Left += offset.X;
                ((Control)sender).Top += offset.Y;
            }
        }

        // Drop a location
        private void Location_MouseUp(object sender, MouseEventArgs e) {
            dragging = null;
        }

        // Begin dragging an item from a location
        private void LocationItem_MouseMove(object sender, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) {
                return;
            }

            ListBox list = (ListBox)sender;
            int index = list.IndexFromPoint(e.Location);
            if (index < 0) {
                return;
            }

            draggingItemFrom = list;
            numberDragging = (e.Button == MouseButtons.Right) ? 10 : 1;
            list.DoDragDrop(list.Items[index], DragDropEffects.Move);
        }

        // Drag an item into a location
        private void Location_DragEnter(object sender, DragEventArgs e) {
            e.Effect = DragDropEffects.Move;
        }

        // Drop an item into a location
        private void Location_DragDrop(object sender, DragEventArgs e) {
            ListBox targetList = (ListBox)sender;
            ItemDrag item = (ItemDrag) e.Data.GetData(typeof(ItemDrag));
            string to = targetList.Parent.Text;

            if (draggingItemFrom is ListBox fromList) {
                if (fromList == lstSlotless) {
                    session.Unequip((string)item.item, to);
                } else {
                    session.MoveItem(fromList.Parent.Text, to, item.item, numberDragging);
                }
            } else if (draggingItemFrom is Label fromSlot) {
                if (fromSlot == txtPrimaryWeapon) {
                    session.Unequip(EquipmentSlot.PrimaryHand, to);
                } else if (fromSlot == txtOffHandWeapon) {
                    session.Unequip(EquipmentSlot.OffHand, to);
                } else if (fromSlot == txtArmor) {
                    session.Unequip(EquipmentSlot.Armor, to);
                } else if (fromSlot == txtShield) {
                    session.Unequip(EquipmentSlot.Shield, to);
                } else {
                    session.Unequip(EquipmentSlotExtensions.FromEquippedSlot(item.slot), to);
                }
            }

            draggingItemFrom = null;
            RefreshInventory();
        }

        // Begin dragging an equipped weapon
        private void Weapon_MouseDown(object sender, MouseEventArgs e) {
            draggingItemFrom = (Control)sender;
            draggingItemFrom.DoDragDrop(new ItemDrag {
                item = (sender == txtPrimaryWeapon)
                    ? session.Character.equipped.PrimaryHandWeapon
                    : session.Character.equipped.OffHandWeapon
            }, DragDropEffects.Move);
        }

        // Drag a weapon into a hand
        private void Weapon_DragEnter(object sender, DragEventArgs e) {
            ItemDrag item = (ItemDrag) e.Data.GetData(typeof(ItemDrag));
            e.Effect = (item.item is WeaponChoice) ? DragDropEffects.Move : DragDropEffects.None;
        }

        // Drop a weapon into a hand
        private void Weapon_DragDrop(object sender, DragEventArgs e) {
            ItemDrag item = (ItemDrag) e.Data.GetData(typeof(ItemDrag));
            if (!(item.item is WeaponChoice)) { 
                return;
            }

            if (
                ((draggingItemFrom == txtPrimaryWeapon) && (sender == txtOffHandWeapon)) ||
                ((draggingItemFrom == txtOffHandWeapon) && (sender == txtPrimaryWeapon))
            ) {
                session.SwapWeapons();
            } else {
                bool primary = sender == txtPrimaryWeapon;
                session.Equip(draggingItemFrom.Parent.Text, primary ? EquipmentSlot.PrimaryHand : EquipmentSlot.OffHand, (WeaponChoice)item.item);
            }
            draggingItemFrom = null;
            RefreshInventory();
        }

        // Begin dragging donned armor
        private void Armor_MouseDown(object sender, MouseEventArgs e) {
            draggingItemFrom = (Control)sender;
            draggingItemFrom.DoDragDrop(
                new ItemDrag { item = session.Character.equipped.DonnedArmor },
                DragDropEffects.Move
            );
        }

        // Drag an armor into the armor box
        private void Armor_DragEnter(object sender, DragEventArgs e) {
            ItemDrag item = (ItemDrag)e.Data.GetData(typeof(ItemDrag));
            e.Effect = (item.item is ArmorChoice) ? DragDropEffects.Move : DragDropEffects.None;
        }

        // Drop an armor into the armor box
        private void Armor_DragDrop(object sender, DragEventArgs e) {
            ItemDrag item = (ItemDrag) e.Data.GetData(typeof(ItemDrag));
            if (!(item.item is ArmorChoice) || !DraggingFromLocation()) {
                return;
            }

            session.Equip(draggingItemFrom.Parent.Text, EquipmentSlot.Armor, (ArmorChoice)item.item);
            draggingItemFrom = null;
            RefreshInventory();
        }

        // Begin dragging equipped shield
        private void Shield_MouseDown(object sender, MouseEventArgs e) {
            draggingItemFrom = (Control)sender;
            draggingItemFrom.DoDragDrop(
                new ItemDrag { item = session.Character.equipped.OffHandShield },
                DragDropEffects.Move
            );
        }

        // Drag a shield into the shield box
        private void Shield_DragEnter(object sender, DragEventArgs e) {
            ItemDrag item = (ItemDrag)e.Data.GetData(typeof(ItemDrag));
            e.Effect = (item.item is ArmorChoice armor && armor.IsShield) ? DragDropEffects.Move : DragDropEffects.None;
        }

        // Drop an shield into the shield box
        private void Shield_DragDrop(object sender, DragEventArgs e) {
            ItemDrag item = (ItemDrag)e.Data.GetData(typeof(ItemDrag));
            if (!(item.item is ArmorChoice armor && armor.IsShield) || !DraggingFromLocation()) {
                return;
            }

            session.Equip(draggingItemFrom.Parent.Text, EquipmentSlot.Shield, armor);
            draggingItemFrom = null;
            RefreshInventory();
        }

        // Begin dragging an item from a slot
        private void Slot_MouseDown(object sender, MouseEventArgs e) {
            draggingItemFrom = (Control)sender;
            draggingItemFrom.DoDragDrop(
                new ItemDrag {
                    item = draggingItemFrom.Text, // is this cheating?
                    slot = (Equipped.Slot) draggingItemFrom.Tag
                }, 
                DragDropEffects.Move
            );
        }

        // Drag an item into a slot
        private void Slot_DragEnter(object sender, DragEventArgs e) {
            Label targetBox = (Label)sender;
            ItemDrag item = (ItemDrag) e.Data.GetData(typeof(ItemDrag));
            e.Effect = (item.slot == (Equipped.Slot)targetBox.Tag) ? DragDropEffects.Move : DragDropEffects.None;
        }

        // Drop an item into a slot
        private void Slot_DragDrop(object sender, DragEventArgs e) {
            Label targetBox = (Label)sender;
            Equipped.Slot slot = (Equipped.Slot)(targetBox.Tag);
            ItemDrag itemDrag = (ItemDrag)e.Data.GetData(typeof(ItemDrag));
            if (slot != itemDrag.slot || !DraggingFromLocation()) {
                return;
            }

            string item = (string) (itemDrag.item);
            session.Equip(draggingItemFrom.Parent.Text, EquipmentSlotExtensions.FromEquippedSlot(slot), item);
            draggingItemFrom = null;
            RefreshInventory();
        }

        // Begin dragging an item from slotless
        private void Slotless_MouseDown(object sender, MouseEventArgs e) {
            ListBox list = (ListBox)sender;
            int index = list.IndexFromPoint(e.Location);
            if (index < 0) {
                return;
            }

            draggingItemFrom = list;
            numberDragging = 1;
            list.DoDragDrop(list.Items[index], DragDropEffects.Move);
        }

        // Drag an item into slotless
        private void Slotless_DragEnter(object sender, DragEventArgs e) {
            ItemDrag item = (ItemDrag) e.Data.GetData(typeof(ItemDrag));
            e.Effect = ((item.slot == Equipped.Slot.SLOTLESS) && (item.item is string))
                ? DragDropEffects.Move
                : DragDropEffects.None;
        }

        // Drop an item into slotless
        private void Slotless_DragDrop(object sender, DragEventArgs e) {
            if (!DraggingFromLocation()) {
                return;
            }

            ItemDrag item = (ItemDrag)e.Data.GetData(typeof(ItemDrag));
            if (!(item.item is string)) {
                return;
            }

            ListBox targetList = (ListBox)sender;
            session.Equip(draggingItemFrom.Parent.Text, EquipmentSlot.Slotless, (string)item.item);
            draggingItemFrom = null;
            RefreshInventory();
        }

        private void RefreshInventory() {
            foreach (var location in session.Character.inventory) {
                ListLocation(location.Value, locationLists[location.Key], locationGroups[location.Key]);
            }
            RefreshEquipment();
        }

        private void DisplayGold(bool scrollToBottom = true) {
            ledgerGold.ViewModel.BindSession(session, LedgerKind.Gold);
            if (scrollToBottom) {
                ledgerGold.ScrollToBottom();
            }
        }

        private void AddTransaction_Click(object sender, EventArgs e) {
            HandleLedgerAdd(ledgerGold, dtpTransactionDate, txtTransactionDesc, txtTransactionGp);
        }

        private void HandleLedgerAdd(
            TabularLedgerPanel ledger,
            DateOverridePicker datePicker,
            TextBox descBox,
            TextBox amountBox
        ) {
            if (ledger.ViewModel.TryAddEntry(amountBox.Text, descBox.Text, datePicker.SelectedDate)) {
                amountBox.BackColor = SystemColors.Window;
                descBox.Text = "";
                amountBox.Text = "";
                datePicker.Reset();
                descBox.Focus();
                ledger.ScrollToBottom();
            } else {
                amountBox.BackColor = Color.Red;
            }
        }

        private void TransactionGp_KeyDown(object sender, KeyEventArgs e) {
            if (e.KeyCode == Keys.Enter) {
                e.SuppressKeyPress = true;
                e.Handled = true;
                btnAddTransaction.PerformClick();
            }
        }

        private void AddLocation_Click(object sender, EventArgs e) {
            string newName = txtLocationName.Text;
            if (newName == "" || session.Character.inventory.ContainsKey(newName)) {
                txtLocationName.BackColor = Color.Red;
                return;
            }

            txtLocationName.BackColor = SystemColors.Window;
            txtLocationName.Text = "";
            session.AddLocation(newName);
            AddLocationGroup(this.Height / 2, this.Width / 2, newName, session.Character.inventory[newName]);
        }

        private void ListItems<T>(List<T> items, ListBox locationBox) {
            foreach (object item in items) {
                locationBox.Items.Add(new ItemDrag { item = item });
            }
        }

        private void ListItems(Dictionary<string, int> itemQuantities, ListBox locationBox) {
            foreach (var item in itemQuantities) {
                if (item.Value == 0) {
                    continue;
                }
                locationBox.Items.Add(new ItemDrag {
                    item = item.Key,
                    qty = item.Value,
                    slot = session.SlotForItem(item.Key)
                });
            }
        }

        private void ListLocation(InventoryLocation location, ListBox locationBox, GroupBox locationGroup) {
            locationBox.Items.Clear();
            ListItems(location.weapons, locationBox);
            ListItems(location.armor, locationBox);
            ListItems(location.shields, locationBox);
            ListItems(location.items, locationBox);
            locationGroup.ContextMenuStrip.Items[0].Visible = location.IsEmpty();
        }

        private void RefreshEquipment() {
            EquippedChoices equipped = session.Character.equipped;
            txtPrimaryWeapon.Text = equipped.PrimaryHandWeapon?.FullName() ?? "";
            txtOffHandWeapon.Text = equipped.OffHandWeapon?.FullName() ?? "";
            txtArmor.Text = equipped.DonnedArmor?.FullName() ?? "";
            txtShield.Text = equipped.OffHandShield?.FullName() ?? "";

            foreach (Label slotBox in slotBoxes) {
                if (equipped.SlottedItems.ContainsKey((Equipped.Slot)slotBox.Tag)) {
                    slotBox.Text = equipped.SlottedItems[(Equipped.Slot)slotBox.Tag];
                } else {
                    slotBox.Text = "";
                }
            }
            lstSlotless.Items.Clear();
            foreach (string itemName in session.Character.equipped.SlotlessItems) {
                lstSlotless.Items.Add(new ItemDrag { item = itemName });
            }
            // XXX: why in the world does this need to be one higher????
            if (lstSlotless.Items.Count > 2) {
                lstSlotless.Height = lstSlotless.ItemHeight * (lstSlotless.Items.Count + 1);
            }
            RefreshEffects();
            RefreshWeight();
        }
        
        private void TabSwitch(object sender, TabControlEventArgs e) {
            session.Recalculate();
            RefreshEffects();
        }

        private void MainForm_Load(object sender, EventArgs e) {
            UpdateXpLedgerBounds();

            // this "buffer" is actually the difference between the left side of the points label and
            // the left side of a hypothetical "extra" ranks box -- makes the math easier.
            skillLabelOffset = lblSkill2.Left - lblSkill1.Left;

            levelBuffer = cboBonusLanguage.Top - txtAutomaticLanguages.Top;
            skillBufferLeft = lblTotalRanks.Left - lblTotalHp.Left;

            // Remove all subsystem pages.  We will re-add them when the character gains access to the systems.
            RemoveSubsystemTabs();

            session = session ?? new CharacterSession(new Character(), new GameRulesCatalog());
            presenter = new CharacterSheetPresenter(session);

            foreach (string race in presenter.AvailableRaces) {
                cboRace.Items.Add(race);
            }

            TOOLTIP.SetToolTip(lblRolledHp, "Die roll only (do not include CON bonus)");

            dynamicPanels = new List<DynamicPanel> {
                descriptionPanel, explorationPanel, socialPanel, initiativePanel, sensesPanel, evadePanel, conditionPanel,
                acPanel, acTextPanel, hpPanel, hpTextPanel, reactPanel, resistPanel, immunePanel, srPanel, savesPanel,
                speedPanel, baseCombatPanel1, attacksPanel, atkOptionsPanel, defOptionsPanel, specialActionsPanel, actionsPanel,
                abilityScoresPanel, sqPanel, skillsPanel, skillEffectsPanel,
            };
            foreach (DynamicPanel p in dynamicPanels) {
                p.Initialize(this);
            }
            timelinePanel.Initialize(session, RefreshEffects, RefreshLedgerGameTimes, RefreshActiveSubsystemTabs);

            txtHead.Tag = Equipped.Slot.HEAD;
            txtFace.Tag = Equipped.Slot.FACE;
            txtNeck.Tag = Equipped.Slot.NECK;
            txtTorso.Tag = Equipped.Slot.TORSO;
            txtBody.Tag = Equipped.Slot.BODY;
            txtWaist.Tag = Equipped.Slot.WAIST;
            txtShoulders.Tag = Equipped.Slot.SHOULDERS;
            txtArms.Tag = Equipped.Slot.ARMS;
            txtHands.Tag = Equipped.Slot.HANDS;
            txtRing1.Tag = Equipped.Slot.RING1;
            txtRing2.Tag = Equipped.Slot.RING2;
            txtFeet.Tag = Equipped.Slot.FEET;
            slotBoxes = new List<Label> {
                txtHead, txtFace, txtNeck, txtTorso, txtBody, txtWaist, txtShoulders, txtArms, txtHands, txtRing1, txtRing2, txtFeet
            };

            RefreshEffects();

            session.Catalog.Weapons.Keys.OrderBy(x => x).ToList().ForEach(x => addItemDialog.lstAddWeapon.Items.Add(x));
            session.Catalog.WeaponProperties.Keys.OrderBy(x => x).ToList().ForEach(x => addItemDialog.lstWeaponProperties.Items.Add(x));
            session.Catalog.Armors.Keys.OrderBy(x => x).ToList().ForEach(x => addItemDialog.lstAddArmor.Items.Add(x));
            session.Catalog.Shields.Keys.OrderBy(x => x).ToList().ForEach(x => addItemDialog.lstAddShield.Items.Add(x));
            session.Catalog.ArmorProperties.Keys.OrderBy(x => x).ToList().ForEach(x => {
                addItemDialog.lstArmorProperties.Items.Add(x);
                addItemDialog.lstShieldProperties.Items.Add(x);
            });
            session.Catalog.Items.Keys.OrderBy(x => x).ToList().ForEach(x => addItemDialog.lstAddItem.Items.Add(x));

            if (!string.IsNullOrEmpty(initialCharacterPath) && File.Exists(initialCharacterPath)) {
                string pathToLoad = initialCharacterPath;
                BeginInvoke(new Action(() => LoadCharacter(pathToLoad)));
            }
        }

        private void RemoveSubsystemTabs() {
            foreach (var kvp in activeSubsystemTabs.ToList()) {
                tabMain.TabPages.Remove(kvp.Value);
                activeSubsystemTabs.Remove(kvp.Key);
            }
        }

        private void UpdateSubsystemTabs() {
            if (session == null) return;

            const int SUBSYSTEMS_INDEX = 1;
            var providers = uiRegistry.GetAll();

            foreach (var ui in providers) {
                bool active = ui.IsActive(session);
                bool hasTab = activeSubsystemTabs.TryGetValue(ui.SubsystemId, out var existingTab);

                if (active && !hasTab) {
                    var tab = ui.CreateDedicatedTab(this) as TabPage;
                    if (tab != null) {
                        tab.Font = AppFonts.Default;
                        int insertIndex = Math.Min(SUBSYSTEMS_INDEX, tabMain.TabPages.Count);
                        tabMain.TabPages.Insert(insertIndex, tab);
                        activeSubsystemTabs[ui.SubsystemId] = tab;
                    }
                } else if (!active && hasTab && existingTab != null) {
                    tabMain.TabPages.Remove(existingTab);
                    activeSubsystemTabs.Remove(ui.SubsystemId);
                } else if (active && hasTab && existingTab is ISubsystemTab refreshableTab) {
                    refreshableTab.RefreshTab();
                }
            }
        }

        public bool LoadCharacter(string filePath) {
            lastCharacterDirectory = Path.GetDirectoryName(Path.GetFullPath(filePath));
            using (StreamReader reader = new StreamReader(filePath)) {
                Character loadedCharacter = new Character(JObject.Parse(reader.ReadToEnd()));
                session = new CharacterSession(loadedCharacter, session.Catalog);
                presenter = new CharacterSheetPresenter(session);
                CollapseInlineProgression();
                UpdateSubsystemTabs();
            }
            DisplayCharacter();
            InitializeInventory();
            timelinePanel.Initialize(session, RefreshEffects, RefreshLedgerGameTimes, RefreshActiveSubsystemTabs);
            RefreshEffects();
            return true;
        }

        private bool LoadCharacter() {
            using (OpenFileDialog dialog = new OpenFileDialog()) {
                dialog.Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*";
                dialog.InitialDirectory = !string.IsNullOrEmpty(lastCharacterDirectory) && Directory.Exists(lastCharacterDirectory)
                    ? lastCharacterDirectory
                    : AppDomain.CurrentDomain.BaseDirectory;
                if (dialog.ShowDialog() != DialogResult.OK) {
                    return false;
                }
                return LoadCharacter(dialog.FileName);
            }
        }

        private void LoadCharacter_Click(object sender, EventArgs e) {
            LoadCharacter();
        }

        private bool SaveCharacter() {
            SaveFileDialog saveCharacter = new SaveFileDialog {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                FilterIndex = 1,
                InitialDirectory = !string.IsNullOrEmpty(lastCharacterDirectory) && Directory.Exists(lastCharacterDirectory)
                    ? lastCharacterDirectory
                    : AppDomain.CurrentDomain.BaseDirectory
            };
            if (saveCharacter.ShowDialog() == DialogResult.OK) {
                lastCharacterDirectory = Path.GetDirectoryName(saveCharacter.FileName);
                File.WriteAllText(saveCharacter.FileName, session.Character.ToJson().ToString());
                return true;
            }
            return false;
        }

        private void SaveCharacter_Click(object sender, EventArgs e) {
            SaveCharacter();
        }

        private void ConfigureAttackRoutines_Click(object sender, EventArgs e) {
            using (var dialog = new ConfigureAttackRoutinesDialog(session.Character.RoutinePreferences)) {
                if (dialog.ShowDialog(this) == DialogResult.OK) {
                    RefreshEffects();
                }
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e) {
            if (!loaded) {
                return;
            }
            DialogResult r = MessageBox.Show("Save character first?", "Exiting", MessageBoxButtons.YesNoCancel);
            switch (r) {
                case DialogResult.Yes:
                    e.Cancel = !SaveCharacter();
                    break;
                case DialogResult.Cancel:
                    e.Cancel = true;
                    break;
            }
        }

        class ItemDrag {
            public Equipped.Slot slot = Equipped.Slot.SLOTLESS;
            public object item;
            public int qty = 1;

            public override string ToString() {
                return qty == 1 ? item.ToString() : $"{item} x {qty}";
            }
        }
    }
}
