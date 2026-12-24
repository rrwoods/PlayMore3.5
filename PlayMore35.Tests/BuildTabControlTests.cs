using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class BuildTabControlTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void BindSession_PopulatesIdentityAbilitiesAndXpPill() {
            var character = new Character {
                name = "Valen",
                race = "elf",
                alignment = "Chaotic Good",
                gender = "Male"
            };
            character.assignedAbilityScores[Constants.STR] = 10;
            character.assignedAbilityScores[Constants.DEX] = 16;
            character.assignedAbilityScores[Constants.CON] = 12;
            var session = new CharacterSession(character, catalog);

            using var host = new Form();
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            int stateChangedCount = 0;
            tabControl.CharacterStateChanged += (s, e) => stateChangedCount++;

            tabControl.BindSession(session);

            var header = tabControl.HeaderControl;
            var abilities = tabControl.AbilityRail;
            Assert.AreEqual("Valen", header.CharacterNameText);
            Assert.AreEqual("elf", header.RaceText);
            Assert.AreEqual("Chaotic Good", header.AlignmentText);
            Assert.AreEqual("Male", header.GenderText);
            Assert.AreEqual("10", abilities.GetAssignedAbilityText(Constants.STR));
            Assert.AreEqual("16", abilities.GetAssignedAbilityText(Constants.DEX));
            Assert.AreEqual("+2", abilities.GetRacialAbilityText(Constants.DEX));
            Assert.AreEqual("18", abilities.GetTotalAbilityText(Constants.DEX));
            Assert.AreEqual("+4", abilities.GetAbilityModifierText(Constants.DEX));
            Assert.AreEqual("+2 Race", abilities.GetAbilityBreakdownText(Constants.DEX));
            Assert.AreEqual("–2", abilities.GetRacialAbilityText(Constants.CON));
            Assert.AreEqual("10", abilities.GetTotalAbilityText(Constants.CON));
            Assert.AreEqual("+0", abilities.GetAbilityModifierText(Constants.CON));
            Assert.AreEqual("0", tabControl.XpHeaderStrip.TotalXpText);
            Assert.AreEqual("▾ Update XP", tabControl.XpHeaderStrip.ToggleButtonText);
            Assert.AreEqual(320, tabControl.LevelsAndSkillsControl.Width);
            Assert.AreEqual(0, stateChangedCount);
        }

        [TestMethod]
        public void EditingIdentityAndAbilities_UpdatesSessionAndRaisesCharacterStateChanged() {
            var session = new CharacterSession(new Character(), catalog);
            using var host = new Form();
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);

            int stateChangedCount = 0;
            tabControl.CharacterStateChanged += (s, e) => stateChangedCount++;

            var header = tabControl.HeaderControl;
            var txtName = (TextBox)header.Controls.Find("txtName", true).Single();
            var cboRace = (ComboBox)header.Controls.Find("cboRace", true).Single();
            var txtAlignment = (TextBox)header.Controls.Find("txtAlignment", true).Single();
            var txtGender = (TextBox)header.Controls.Find("txtGender", true).Single();
            var txtDex = (TextBox)tabControl.AbilityRail.Controls.Find("txtAssignedDEX", true).Single();

            txtName.Focus();
            txtName.Text = "Kael";
            txtAlignment.Focus();
            txtAlignment.Text = "Neutral";
            txtGender.Focus();
            txtGender.Text = "Non-binary";
            txtDex.Focus();
            txtDex.Text = "15";
            cboRace.Focus();
            cboRace.SelectedItem = "elf";

            Assert.AreEqual("Kael", session.Character.name);
            Assert.AreEqual("Neutral", session.Character.alignment);
            Assert.AreEqual("Non-binary", session.Character.gender);
            Assert.AreEqual("elf", session.Character.race);
            Assert.AreEqual(15, session.Character.assignedAbilityScores[Constants.DEX]);
            Assert.AreEqual("17", tabControl.AbilityRail.GetTotalAbilityText(Constants.DEX));
            Assert.IsTrue(stateChangedCount >= 5);
        }

        [TestMethod]
        public void RefreshFromSession_UpdatesHeaderWithoutRaisingCharacterStateChanged() {
            var session = new CharacterSession(new Character(), catalog);
            using var host = new Form();
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);

            int stateChangedCount = 0;
            tabControl.CharacterStateChanged += (s, e) => stateChangedCount++;

            session.SetIdentity("Lyra", "Lawful Neutral", "Female", "human");
            session.AddXpSession(new XpSessionEntry(1500, "Arena", 1L, new DateTime(2026, 2, 1)));

            tabControl.RefreshFromSession();

            var header = tabControl.HeaderControl;
            Assert.AreEqual("Lyra", header.CharacterNameText);
            Assert.AreEqual("Lawful Neutral", header.AlignmentText);
            Assert.AreEqual("Female", header.GenderText);
            Assert.AreEqual("human", header.RaceText);
            Assert.AreEqual("1,500", tabControl.XpHeaderStrip.TotalXpText);
            Assert.AreEqual("Arena (+1,500)", tabControl.XpHeaderStrip.LatestSessionText);
            Assert.AreEqual("▾ Update XP", tabControl.XpHeaderStrip.ToggleButtonText);
            Assert.AreEqual(0, stateChangedCount);
        }

        [TestMethod]
        public void XpHeaderStrip_Click_RaisesLedgerToggleClicked() {
            var session = new CharacterSession(new Character(), catalog);
            using var host = new Form();
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);

            int clickCount = 0;
            tabControl.XpHeaderStrip.LedgerToggleClicked += (s, e) => clickCount++;

            var btnToggle = (Button)tabControl.XpHeaderStrip.ToggleControl;
            btnToggle.PerformClick();

            Assert.AreEqual(1, clickCount);
        }

        [TestMethod]
        public void XpHeaderStrip_Click_TogglesXpOverlayInMainSplitHost() {
            var session = new CharacterSession(new Character(), catalog);
            using var host = new Form();
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);

            var overlay = tabControl.XpOverlay;
            var btnToggle = (Button)tabControl.XpHeaderStrip.ToggleControl;

            Assert.AreSame(tabControl.MainSplitHost, overlay.Parent);
            Assert.IsFalse(overlay.Visible);

            btnToggle.PerformClick();
            Assert.IsTrue(overlay.Visible);
            Assert.AreEqual("▴ Update XP", tabControl.XpHeaderStrip.ToggleButtonText);
            Assert.AreEqual(0, tabControl.MainSplitHost.Controls.GetChildIndex(overlay));

            btnToggle.PerformClick();
            Assert.IsFalse(overlay.Visible);
            Assert.AreEqual("▾ Update XP", tabControl.XpHeaderStrip.ToggleButtonText);
        }

        [TestMethod]
        public void XpOverlay_ViewAddAndDeleteEntries_UpdatesSessionAndXpStripWithXpOnlyScope() {
            var session = new CharacterSession(new Character(), catalog);
            session.AddXpSession(new XpSessionEntry(600, "Initial quest", 0L, new DateTime(2026, 2, 10)));

            using var host = new Form();
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);

            var btnToggle = (Button)tabControl.XpHeaderStrip.ToggleControl;
            btnToggle.Focus();
            btnToggle.PerformClick();

            int stateChangedCount = 0;
            var refreshScopes = new List<RefreshScope>();
            tabControl.CharacterStateChanged += (s, e) => stateChangedCount++;
            tabControl.Coordinator.RefreshRequested += scope => refreshScopes.Add(scope);

            var overlay = tabControl.XpOverlay;
            Assert.AreEqual(1, overlay.RowCount);

            var dtpRealDate = overlay.DatePicker;
            var txtDescription = (TextBox)overlay.Controls.Find("txtDescription", true).Single();
            var txtXp = (TextBox)overlay.Controls.Find("txtXp", true).Single();
            var btnAddXp = (Button)overlay.Controls.Find("btnAddXp", true).Single();

            dtpRealDate.SelectedDate = new DateTime(2026, 3, 15);
            txtDescription.Text = "Dragon hoard";
            txtXp.Text = "500";
            btnAddXp.PerformClick();

            Assert.AreEqual(2, session.Character.sessions.Count);
            Assert.AreEqual(2, overlay.RowCount);
            Assert.AreEqual("", txtDescription.Text);
            Assert.AreEqual("", txtXp.Text);
            Assert.AreEqual("1,100", tabControl.XpHeaderStrip.TotalXpText);
            Assert.AreEqual("1,100", overlay.TotalExperienceText);
            Assert.AreEqual(0, stateChangedCount);
            CollectionAssert.AreEqual(new[] { RefreshScope.XpOnly }, refreshScopes);

            overlay.LedgerPanel.ViewModel.Rows[0].Delete();

            Assert.AreEqual(1, session.Character.sessions.Count);
            Assert.AreEqual(1, overlay.RowCount);
            Assert.AreEqual("Dragon hoard", session.Character.sessions[0].Description);
            Assert.AreEqual("500", tabControl.XpHeaderStrip.TotalXpText);
            Assert.AreEqual("500", overlay.TotalExperienceText);
            Assert.AreEqual(0, stateChangedCount);
            CollectionAssert.AreEqual(new[] { RefreshScope.XpOnly, RefreshScope.XpOnly }, refreshScopes);
        }

        [TestMethod]
        public void XpOverlay_DismissesViaEscapeAndOutsideClick_WithXpStripExclusionGuard() {
            const int WM_KEYDOWN = 0x0100;
            const int WM_LBUTTONDOWN = 0x0201;

            var session = new CharacterSession(new Character(), catalog);
            using var host = new Form();
            using var tabControl = new BuildTabControl();
            using var outsideSibling = new Panel();
            tabControl.MainSplitHost.Controls.Add(outsideSibling);
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);

            var overlay = tabControl.XpOverlay;
            var btnToggle = (Button)tabControl.XpHeaderStrip.ToggleControl;
            var txtXp = (TextBox)overlay.Controls.Find("txtXp", true).Single();

            // 1. Dismiss via Escape key through IMessageFilter
            btnToggle.PerformClick();
            Assert.IsTrue(overlay.Visible);
            var escapeMsg = Message.Create(txtXp.Handle, WM_KEYDOWN, (IntPtr)Keys.Escape, IntPtr.Zero);
            Application.FilterMessage(ref escapeMsg);
            Assert.IsFalse(overlay.Visible);

            // 2. Inside click & XP strip exclusion do not dismiss; outside click dismisses
            btnToggle.PerformClick();
            Assert.IsTrue(overlay.Visible);

            var insideClick = Message.Create(txtXp.Handle, WM_LBUTTONDOWN, IntPtr.Zero, IntPtr.Zero);
            Application.FilterMessage(ref insideClick);
            Assert.IsTrue(overlay.Visible);

            var stripClick = Message.Create(btnToggle.Handle, WM_LBUTTONDOWN, IntPtr.Zero, IntPtr.Zero);
            Application.FilterMessage(ref stripClick);
            Assert.IsTrue(overlay.Visible);

            var outsideClick = Message.Create(outsideSibling.Handle, WM_LBUTTONDOWN, IntPtr.Zero, IntPtr.Zero);
            Application.FilterMessage(ref outsideClick);
            Assert.IsFalse(overlay.Visible);
        }

        [TestMethod]
        public void DetailsSkillsToggle_TogglesSkillColumnsAndHidesClassHpAbilityInSkillsMode() {
            var character = new Character();
            character.skillRanks[Constants.CLIMB] = new List<int> { 2 };
            var session = new CharacterSession(character, catalog);
            session.AddLevel();
            session.AddLevel();
            session.AddLevel(); // 4 levels; level 4 (index 3) is ability increment eligible

            using var host = new Form { Size = new System.Drawing.Size(1100, 700) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(3);

            var rightHeader = tabControl.RightPaneHeaderBar;
            var grid = tabControl.LevelsAndSkillsControl.Grid;

            Assert.AreEqual(RightPaneMode.Details, tabControl.Coordinator.RightPaneMode);
            Assert.IsTrue(grid.Columns["__level"]!.Frozen);
            Assert.IsTrue(grid.Columns["__level"]!.Visible);
            Assert.IsFalse(grid.Columns[Constants.CLIMB]!.Visible);
            Assert.IsFalse(grid.Columns["__addSkill"]!.Visible);
            Assert.IsTrue(rightHeader.ClassSelector.Visible);
            Assert.IsTrue(rightHeader.HpTextBox.Visible);
            Assert.IsTrue(rightHeader.AbilityIncrementSelector.Visible);
            Assert.IsTrue(rightHeader.DetailsModeButton.Visible);
            Assert.IsTrue(rightHeader.SkillsModeButton.Visible);

            rightHeader.SkillsModeButton.PerformClick();

            Assert.AreEqual(RightPaneMode.Skills, tabControl.Coordinator.RightPaneMode);
            Assert.IsTrue(grid.Columns["__level"]!.Visible);
            Assert.IsTrue(grid.Columns[Constants.CLIMB]!.Visible);
            Assert.AreEqual(Constants.CLIMB, grid.Columns[Constants.CLIMB]!.ToolTipText);
            Assert.IsTrue(grid.Columns["__addSkill"]!.Visible);
            Assert.IsFalse(rightHeader.ClassSelector.Visible);
            Assert.IsFalse(rightHeader.HpTextBox.Visible);
            Assert.IsFalse(rightHeader.AbilityIncrementSelector.Visible);
            Assert.IsTrue(rightHeader.DetailsModeButton.Visible);
            Assert.IsTrue(rightHeader.SkillsModeButton.Visible);

            rightHeader.DetailsModeButton.PerformClick();

            Assert.AreEqual(RightPaneMode.Details, tabControl.Coordinator.RightPaneMode);
            Assert.IsFalse(grid.Columns[Constants.CLIMB]!.Visible);
            Assert.IsTrue(rightHeader.ClassSelector.Visible);
            Assert.IsTrue(rightHeader.HpTextBox.Visible);
        }

        [TestMethod]
        public void RightPaneHeaderBar_EditingClassHpAndAbilityIncrement_UpdatesSession() {
            var session = new CharacterSession(new Character(), catalog);
            session.AddLevel();
            session.AddLevel();
            session.AddLevel(); // 4 levels; level 4 (index 3) is ability increment eligible

            using var host = new Form { Size = new System.Drawing.Size(1100, 700) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(3);

            int stateChangedCount = 0;
            tabControl.CharacterStateChanged += (s, e) => stateChangedCount++;

            var rightHeader = tabControl.RightPaneHeaderBar;
            rightHeader.ClassSelector.SelectedItem = "Fighter";
            rightHeader.HpTextBox.Focus();
            rightHeader.HpTextBox.Text = "8";
            rightHeader.AbilityIncrementSelector.Focus();
            rightHeader.AbilityIncrementSelector.SelectedItem = Constants.DEX;

            Assert.AreEqual("Fighter", session.Character.classLevels[3]);
            Assert.AreEqual(8, session.Character.rolledHitDice[3]);
            Assert.AreEqual(Constants.DEX, session.Character.abilityScoreIncrements[4]);
            Assert.IsTrue(stateChangedCount >= 3);
        }

        [TestMethod]
        public void LevelsAndSkillsControl_StepperAndKeyboardEdit_UpdateRanksAndRemainingPoints() {
            var session = new CharacterSession(new Character(), catalog);
            session.SetAssignedAbilityScore(Constants.INT, 10);
            session.SetClassLevel(0, "Fighter");
            session.SetSkillRanks(Constants.CLIMB, 0, 0);

            using var host = new Form { Size = new System.Drawing.Size(1100, 700) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);
            tabControl.RightPaneHeaderBar.SkillsModeButton.PerformClick();

            var levelsControl = tabControl.LevelsAndSkillsControl;
            var grid = levelsControl.Grid;
            int colIdx = grid.Columns[Constants.CLIMB]!.Index;
            var cell = (SkillRankCell)grid.Rows[0].Cells[colIdx];

            int initialRemaining = tabControl.Coordinator.GetLevelRow(0).RemainingSkillPoints;
            Assert.AreEqual($"{initialRemaining} remaining\nskill points", LevelsAndSkillsControl.FormatRemainingPointsText(initialRemaining));
            Assert.AreEqual("", LevelsAndSkillsControl.FormatRemainingPointsText(0));
            Assert.AreEqual("2 too many\nskill points", LevelsAndSkillsControl.FormatRemainingPointsText(-2));

            // Simulate stepper click (+) on cell
            var cellRect = grid.GetCellDisplayRectangle(colIdx, 0, false);
            cell.TriggerMouseDownForTest(new DataGridViewCellMouseEventArgs(
                colIdx, 0, cellRect.Width - 8, cellRect.Height / 4,
                new MouseEventArgs(MouseButtons.Left, 1, cellRect.Width - 8, cellRect.Height / 4, 0)));

            Assert.IsTrue(cell.SuppressBeginEditFromStepper);
            Assert.AreEqual(1, session.Character.skillRanks[Constants.CLIMB][0]);
            Assert.AreEqual(initialRemaining - 1, tabControl.Coordinator.GetLevelRow(0).RemainingSkillPoints);

            // Simulate entering numeric edit mode and verifying steppers stay visible in Panel editing control
            cell.TriggerMouseUpForTest(new DataGridViewCellMouseEventArgs(
                colIdx, 0, 8, cellRect.Height / 2,
                new MouseEventArgs(MouseButtons.Left, 1, 8, cellRect.Height / 2, 0)));
            Assert.IsFalse(cell.SuppressBeginEditFromStepper);

            grid.CurrentCell = cell;
            Assert.IsTrue(grid.BeginEdit(true));
            var editor = grid.EditingControl as SkillRankEditingControl;
            Assert.IsNotNull(editor);
            Assert.IsTrue(editor!.PlusButton.Visible);
            Assert.IsTrue(editor.MinusButton.Visible);

            editor.InputTextBox.Text = "3";
            grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            grid.EndEdit();

            Assert.AreEqual(3, session.Character.skillRanks[Constants.CLIMB][0]);
            Assert.AreEqual(initialRemaining - 3, tabControl.Coordinator.GetLevelRow(0).RemainingSkillPoints);
        }

        [TestMethod]
        public void LevelsAndSkillsControl_AddLevelLastRow_AlwaysEnabledAndPreservesSkillsMode() {
            var session = new CharacterSession(new Character(), catalog);
            // 0 XP: ExperienceToNextLevel > 0, yet + Add Level N must still be enabled per Enable, Don't Enforce
            using var host = new Form { Size = new System.Drawing.Size(1100, 700) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);
            tabControl.RightPaneHeaderBar.SkillsModeButton.PerformClick();

            var levelsControl = tabControl.LevelsAndSkillsControl;
            var grid = levelsControl.Grid;
            int lastRowIndex = grid.Rows.Count - 1;

            Assert.AreEqual("1,000 XP to level 2", levelsControl.GetAddLevelRowLabel());
            Assert.AreEqual(1, tabControl.Coordinator.CurrentLevelCount);
            Assert.AreEqual(0, tabControl.Coordinator.SelectedLevelIndex);

            levelsControl.TriggerCellClickForTest(0, lastRowIndex);

            Assert.AreEqual(2, tabControl.Coordinator.CurrentLevelCount);
            Assert.AreEqual(1, tabControl.Coordinator.SelectedLevelIndex);
            Assert.AreEqual(RightPaneMode.Skills, tabControl.Coordinator.RightPaneMode);
        }

        [TestMethod]
        public void SkillsButton_TurnsCtaGreen_OnlyWhenSelectedLevelHasUnspentSkillPoints() {
            var ch = new Character { race = "human" };
            ch.assignedAbilityScores[Constants.INT] = 10;
            ch.classLevels[0] = "Barbarian";
            var session = new CharacterSession(ch, catalog);
            session.Recalculate();

            using var host = new Form { Size = new System.Drawing.Size(1100, 700) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);
            var btnSkills = tabControl.RightPaneHeaderBar.SkillsModeButton;

            // Level 1 Barbarian has unspent skill points -> Skills button text is CTA green
            Assert.AreEqual(BuildTabPalette.Forest, btnSkills.ForeColor);

            // Spend all skill points at level 1 -> returns to Ink
            int remaining = tabControl.Coordinator.GetLevelRow(0).RemainingSkillPoints;
            tabControl.Coordinator.SetSkillRanks(Constants.CLIMB, 0, remaining);
            Assert.AreEqual(BuildTabPalette.Ink, btnSkills.ForeColor);

            // Overspend skill points -> stays Ink (not green, not red)
            tabControl.Coordinator.SetSkillRanks(Constants.JUMP, 0, 1);
            Assert.AreEqual(BuildTabPalette.Ink, btnSkills.ForeColor);

            // Active Skills mode -> White text on Crimson
            btnSkills.PerformClick();
            Assert.AreEqual(System.Drawing.Color.White, btnSkills.ForeColor);
        }

        [TestMethod]
        public void LevelDetailsControl_RemainsScrollable_WhenPickerDrawerIsOpen() {
            var ch = new Character { race = "human" };
            ch.classLevels.Add("Warblade");
            var session = new CharacterSession(ch, catalog);
            session.Recalculate();

            using var host = new Form { ClientSize = new System.Drawing.Size(900, 520) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);
            int closedHeight = tabControl.LevelDetailsControl.Height;
            tabControl.LevelDetailsControl.FeatSlotCards[0].TriggerClick();
            Application.DoEvents();

            Assert.IsTrue(tabControl.PickerDrawerControl.Visible);
            Assert.IsTrue(tabControl.LevelDetailsControl.Height < closedHeight,
                $"Opening picker drawer must shrink LevelDetailsControl height. closed={closedHeight}, open={tabControl.LevelDetailsControl.Height}");
            Assert.IsTrue(tabControl.LevelDetailsControl.Bottom <= tabControl.PickerDrawerControl.Top,
                $"Picker drawer must not occlude LevelDetailsControl. details.Bottom={tabControl.LevelDetailsControl.Bottom}, drawer.Top={tabControl.PickerDrawerControl.Top}");
            var scrollHost = (Panel)tabControl.LevelDetailsControl.Controls.Find("flpLevelDetails", true).Single();
            Assert.IsTrue(scrollHost.AutoScroll);
            Assert.IsTrue(scrollHost.VerticalScroll.Visible,
                $"Details pane must show vertical scrollbar when picker drawer reduces height. " +
                $"scrollHost.ClientSize={scrollHost.ClientSize}, AutoScrollMinSize={scrollHost.AutoScrollMinSize}");
        }
    }
}
