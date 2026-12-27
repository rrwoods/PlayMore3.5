using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Tests {
    [TestClass]
    public class CharacterTabHybridSectionsTests {
        private IRulesCatalog _catalog = null!;

        [TestInitialize]
        public void Setup() {
            _catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void NonCombatColumn_RendersIdentityExplorationSocialAndSensesWithDisabledStates() {
            var fakeCatalog = new FakeRulesCatalog(inner: _catalog);
            fakeCatalog.ExternalEffectsMap["Blindness"] = new ExternalEffect(new JObject {
                ["effect"] = new Effect("Blindness").ToJson(),
                ["flags"] = new JArray(new JObject { ["name"] = "blinded", ["category"] = CONDITION })
            });
            fakeCatalog.ExternalEffectsMap["Darkvision"] = new ExternalEffect(new JObject {
                ["effect"] = new Effect("Darkvision").AddText(SENSES, "Darkvision 60 ft.").ToJson()
            });

            var character = new Character {
                name = "Valeros",
                gender = "Male",
                race = "Human",
                alignment = "NG"
            };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            character.externalEffects.Add("Darkvision");
            var session = new CharacterSession(character, fakeCatalog);

            using var host = new Form { Size = new Size(1280, 800) };
            using var tab = new CharacterTabControl(session, () => { });
            host.Controls.Add(tab);
            host.Show();

            // Identity block
            var nameLabel = tab.NonCombatColumn.Controls.Find("lblIdentityName", true).OfType<Label>().Single();
            var raceClassLabel = tab.NonCombatColumn.Controls.Find("lblIdentityRaceClass", true).OfType<Label>().Single();
            var alignmentLabel = tab.NonCombatColumn.Controls.Find("lblIdentityAlignmentSizeType", true).OfType<Label>().Single();
            var languagesLabel = tab.NonCombatColumn.Controls.Find("lblIdentityLanguages", true).OfType<Label>().Single();

            Assert.AreEqual("VALEROS", nameLabel.Text);
            StringAssert.Contains(raceClassLabel.Text, "Male Human fighter");
            StringAssert.Contains(alignmentLabel.Text, "NG medium humanoid (human)");
            StringAssert.Contains(languagesLabel.Text, "Languages");

            // Exploration & Social sections
            var explorationSection = tab.NonCombatColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "EXPLORATION");
            Assert.IsTrue(explorationSection.Visible);
            var survivalLabel = explorationSection.Controls.Find("lblSkill_Survival", true).OfType<Label>().Single();
            var searchLabel = explorationSection.Controls.Find("lblSkill_Search", true).OfType<Label>().Single();
            StringAssert.StartsWith(survivalLabel.Text, "Survival ");
            StringAssert.EndsWith(survivalLabel.Text, ",");
            StringAssert.StartsWith(searchLabel.Text, "Search ");
            Assert.IsFalse(string.IsNullOrEmpty(FormUtils.TOOLTIP.GetToolTip(survivalLabel)));

            var socialSection = tab.NonCombatColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "SOCIAL");
            Assert.IsTrue(socialSection.Visible);
            var diplomacyLabel = socialSection.Controls.Find("lblSkill_Diplomacy", true).OfType<Label>().Single();
            var bluffLabel = socialSection.Controls.Find("lblSkill_Bluff", true).OfType<Label>().Single();
            StringAssert.StartsWith(diplomacyLabel.Text, "Diplomacy ");
            StringAssert.StartsWith(bluffLabel.Text, "Bluff ");

            // Senses unified section (Initiative 50%, Listen 25%, Spot 25% + Senses EffectListView)
            var sensesSection = tab.NonCombatColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "SENSES");
            Assert.IsTrue(sensesSection.Visible);
            var initCard = sensesSection.Controls.Find("cardInitiative", true).OfType<HeroStatCard>().Single();
            var listenCard = sensesSection.Controls.Find("cardListen", true).OfType<HeroStatCard>().Single();
            var spotCard = sensesSection.Controls.Find("cardSpot", true).OfType<HeroStatCard>().Single();
            Assert.AreEqual("INITIATIVE", initCard.TitleLabel.Text);
            Assert.AreEqual("LISTEN", listenCard.TitleLabel.Text);
            Assert.AreEqual("SPOT", spotCard.TitleLabel.Text);
            Assert.AreEqual(initCard.ClientSize.Width - initCard.Padding.Horizontal, initCard.TitleLabel.Width);
            Assert.AreEqual(listenCard.ClientSize.Width - listenCard.Padding.Horizontal, listenCard.TitleLabel.Width);
            Assert.AreEqual(spotCard.ClientSize.Width - spotCard.Padding.Horizontal, spotCard.TitleLabel.Width);
            Assert.IsNotNull(sensesSection.Controls.Find("lblEffect_Darkvision", true).OfType<Label>().SingleOrDefault());

            // Blinded disables Spot with em-dash and "Blinded" tooltip
            character.externalEffects.Add("Blindness");
            session.Recalculate();
            session.SetFlag("blinded", true);
            tab.RefreshFromSession();

            Assert.AreEqual("\u2014", spotCard.ValueLabel.Text);
            Assert.AreEqual("Blinded", FormUtils.TOOLTIP.GetToolTip(spotCard.ValueLabel));
        }

        [TestMethod]
        public void EnemyTurnColumn_RendersAcHpSavesAndSrBelowSaves() {
            var fakeCatalog = new FakeRulesCatalog(inner: _catalog);
            fakeCatalog.ExternalEffectsMap["Stone Skin"] = new ExternalEffect(new JObject {
                ["effect"] = new Effect("Stone Skin").AddText(DR, "10/adamantine").ToJson()
            });
            fakeCatalog.ExternalEffectsMap["Spell Resistance"] = new ExternalEffect(new JObject {
                ["effect"] = new Effect("Spell Resistance").AddText(SR, "SR 18").ToJson()
            });

            var character = new Character { name = "Defender" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            character.externalEffects.Add("Stone Skin");
            character.externalEffects.Add("Spell Resistance");
            var session = new CharacterSession(character, fakeCatalog);

            int refreshCount = 0;
            using var host = new Form { Size = new Size(1280, 800) };
            using var tab = new CharacterTabControl(session, () => refreshCount++);
            host.Controls.Add(tab);
            host.Show();

            // AC section with flat-footed header toggle + AC & Touch cards
            var acSection = tab.EnemyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "AC");
            var flatFootedToggle = acSection.HeaderRightSlot.Controls.Find("chkFlatFooted", true).OfType<CheckBox>().Single();
            var acCard = acSection.Controls.Find("cardAc", true).OfType<HeroStatCard>().Single();
            var touchCard = acSection.Controls.Find("cardTouchAc", true).OfType<HeroStatCard>().Single();
            Assert.AreEqual("AC", acCard.TitleLabel.Text);
            Assert.AreEqual("TOUCH", touchCard.TitleLabel.Text);
            Assert.AreEqual(acCard.ClientSize.Width - acCard.Padding.Horizontal, acCard.TitleLabel.Width);
            Assert.AreEqual(touchCard.ClientSize.Width - touchCard.Padding.Horizontal, touchCard.TitleLabel.Width);
            Assert.IsFalse(flatFootedToggle.Checked);

            flatFootedToggle.Checked = true;
            Assert.IsTrue(session.HasFlag(FLAT_FOOTED));
            Assert.AreEqual(1, refreshCount);
            var acContent = (AcSectionControl)acSection.Content;
            Assert.AreEqual(0, acContent.EffectListView.Controls.Find($"chkFlag_{FLAT_FOOTED}", true).Length,
                "flat-footed should not be duplicated inside AC EffectListView.");

            // HP (<hd>) section with HIT POINTS card, Lethal/Nonlethal steppers, and DR line
            var hpSection = tab.EnemyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "HP (2 HD)");
            var hpCard = hpSection.Controls.Find("cardHitPoints", true).OfType<HeroStatCard>().Single();
            Assert.AreEqual("HIT POINTS", hpCard.TitleLabel.Text);
            StringAssert.StartsWith(hpCard.SubtitleLabel.Text, "/ ");
            string currentHpTip = FormUtils.TOOLTIP.GetToolTip(hpCard);
            string maxHpTip = FormUtils.TOOLTIP.GetToolTip(hpCard.SubtitleLabel);
            Assert.IsFalse(string.IsNullOrEmpty(currentHpTip));
            Assert.IsFalse(string.IsNullOrEmpty(maxHpTip));
            Assert.AreNotEqual(currentHpTip, maxHpTip);
            Assert.AreEqual(currentHpTip, FormUtils.TOOLTIP.GetToolTip(hpCard.ValueLabel));
            Assert.AreEqual(currentHpTip, FormUtils.TOOLTIP.GetToolTip(hpCard.TitleLabel));

            var lethalStepper = hpSection.Controls.Find($"stepperParam_{LETHAL_DAMAGE}", true).OfType<ParameterStepper>().Single();
            var nonlethalStepper = hpSection.Controls.Find($"stepperParam_{NONLETHAL_DAMAGE}", true).OfType<ParameterStepper>().Single();
            Assert.IsTrue(hpCard.Right <= lethalStepper.Parent!.Left, "HP steppers should sit to the right of HIT POINTS card.");
            var drLabel = hpSection.Controls.Find("lblDr", true).OfType<Label>().Single();
            Assert.IsTrue(drLabel.Visible);
            Assert.AreEqual("DR 10/adamantine", drLabel.Text);

            var lethalNud = lethalStepper.Controls.OfType<NumericUpDown>().Single();
            lethalNud.Value = 4;
            Assert.AreEqual(4, session.Character.paramValues[LETHAL_DAMAGE]);
            Assert.AreEqual(2, refreshCount);
            Assert.AreEqual(0, nonlethalStepper.Value);

            // Saves section & SR directly below Saves
            var savesSection = tab.EnemyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "SAVES");
            var srSection = tab.EnemyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "SR");
            Assert.IsTrue(savesSection.Visible);
            Assert.IsTrue(srSection.Visible);
            Assert.IsTrue(srSection.Top >= savesSection.Bottom, "SR should be positioned directly below Saves.");
        }

        [TestMethod]
        public void SavesSection_AllSavesGraduation_GraduatesIdenticalVsDeltasAndKeepsAsymmetricOrSingleSaveConditions() {
            // Dwarf in GameRulesCatalog has +2 vs poison and +2 vs spells on Fort/Ref/Will (graduates to All saves:).
            // Endurance feat adds +4 to Fort-only conditional saves (vs cold weather, hot weather, suffocation).
            var character = new Character { name = "Dwarf Test", race = "Dwarf" };
            var session = new CharacterSession(character, _catalog);
            var firstFeatSlot = session.GetFeatSlots().Values.SelectMany(x => x).First();
            session.SetFeat(firstFeatSlot, "Endurance");

            using var host = new Form { Size = new Size(400, 600) };
            using var saves = new SavesSectionControl(session);
            host.Controls.Add(saves);
            host.Show();
            saves.Update();

            // Graduated footer
            Assert.IsTrue(saves.AllSavesFooter.Visible);
            Assert.IsTrue(saves.AllSavesFooter.Height > 0);
            Assert.IsTrue(saves.AllSavesFooterLabel.Height > 0);
            Assert.IsTrue(saves.AllSavesFooter.Top >= saves.FortCard.Bottom);
            Assert.AreEqual("All saves: +2 vs poison, +2 vs spells", saves.AllSavesFooterLabel.Text);
            Assert.IsTrue(saves.FortCard.Right <= saves.RefCard.Left, "Fort and Ref SaveCards should be side-by-side.");
            Assert.IsTrue(saves.RefCard.Right <= saves.WillCard.Left, "Ref and Will SaveCards should be side-by-side.");
            Assert.AreEqual(saves.FortCard.ClientSize.Width - saves.FortCard.Padding.Horizontal, saves.FortCard.TitleLabel.Width);
            Assert.AreEqual(saves.FortCard.ClientSize.Width - saves.FortCard.Padding.Horizontal, saves.FortCard.ValueLabel.Width);
            Assert.AreEqual(saves.RefCard.ClientSize.Width - saves.RefCard.Padding.Horizontal, saves.RefCard.TitleLabel.Width);
            Assert.AreEqual(saves.WillCard.ClientSize.Width - saves.WillCard.Padding.Horizontal, saves.WillCard.TitleLabel.Width);

            // Individual SaveCards omit graduated conditions and keep Fort-only Endurance conditions
            Assert.IsFalse(saves.FortCard.ConditionalsText.Contains("vs spells"));
            Assert.IsFalse(saves.FortCard.ConditionalsText.Contains("vs poison"));
            Assert.IsTrue(saves.FortCard.ConditionalsText.Contains("+4 vs cold weather"));

            Assert.IsFalse(saves.RefCard.ConditionalsText.Contains("vs spells"));
            Assert.AreEqual("", saves.RefCard.ConditionalsText);

            Assert.IsFalse(saves.WillCard.ConditionalsText.Contains("vs spells"));
            Assert.AreEqual("", saves.WillCard.ConditionalsText);
        }

        // Source: Player's Handbook, p. 18
        [TestMethod]
        public void SavesSection_HalfElf_GraduatesRacialEnchantmentSaveBonusToAllSavesFooter() {
            var character = new Character { name = "Half-Elf Test", race = "half-elf" };
            var session = new CharacterSession(character, _catalog);

            using var host = new Form { Size = new Size(400, 600) };
            using var saves = new SavesSectionControl(session);
            host.Controls.Add(saves);
            host.Show();
            saves.Update();

            Assert.IsTrue(saves.AllSavesFooter.Visible);
            Assert.AreEqual("All saves: +2 vs enchantments", saves.AllSavesFooterLabel.Text);
            Assert.AreEqual("", saves.FortCard.ConditionalsText);
            Assert.AreEqual("", saves.RefCard.ConditionalsText);
            Assert.AreEqual("", saves.WillCard.ConditionalsText);
        }

        [TestMethod]
        public void MyTurnColumn_RendersMovementAndAttacksWithBabGrpAndAttackCards() {
            var character = new Character { name = "Warrior", race = "Human" };
            character.classLevels.Clear();
            // Level 6 Fighter -> BAB +6/+1 -> multi-attack FullAttack routine
            for (int i = 0; i < 6; i++) {
                character.classLevels.Add("Fighter");
            }
            var session = new CharacterSession(character, _catalog);
            session.AddLocation("Carried");
            session.AddItem("Carried", "Longsword", 1);
            var longsword = session.Character.inventory["Carried"].weapons.First();
            session.Equip("Carried", PlayMore35.Items.EquipmentSlot.PrimaryHand, longsword);

            using var host = new Form { Size = new Size(1280, 800) };
            using var tab = new CharacterTabControl(session, () => { });
            host.Controls.Add(tab);
            host.Show();

            // Movement section
            var movementSection = tab.MyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "MOVEMENT");
            var speedCard = movementSection.Controls.Find("cardSpeed", true).OfType<HeroStatCard>().Single();
            var spaceLabel = movementSection.Controls.Find("lblSpace", true).OfType<Label>().Single();
            var reachLabel = movementSection.Controls.Find("lblReach", true).OfType<Label>().Single();
            Assert.AreEqual("SPEED", speedCard.TitleLabel.Text);
            StringAssert.EndsWith(speedCard.ValueLabel.Text, " ft.");
            StringAssert.StartsWith(spaceLabel.Text, "Space ");
            StringAssert.EndsWith(spaceLabel.Text, " ft.;");
            StringAssert.StartsWith(reachLabel.Text, "Reach ");
            StringAssert.EndsWith(reachLabel.Text, " ft.");

            // Attacks section
            var attacksSection = tab.MyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "ATTACKS");
            var babLabel = attacksSection.HeaderRightSlot.Controls.Find("lblBab", true).OfType<Label>().Single();
            var grpLabel = attacksSection.HeaderRightSlot.Controls.Find("lblGrp", true).OfType<Label>().Single();
            StringAssert.StartsWith(babLabel.Text, "Base Atk +6");
            StringAssert.StartsWith(grpLabel.Text, "Grp ");

            var attackCards = attacksSection.Controls.Find("cardAttack", true)
                .OfType<AttackCard>()
                .OrderBy(c => c.Top)
                .ToList();
            // Single weapon with iteratives collapses into 1 AttackCard with "+5/+0" (BAB +6, Str 8 -> -1)
            Assert.AreEqual(1, attackCards.Count);
            Assert.AreEqual("MELEE:", attackCards[0].ModeLabel.Text);
            Assert.AreEqual("LONGSWORD", attackCards[0].WeaponLabel.Text);
            Assert.AreEqual("+5/+0", attackCards[0].AttackValueLabel.Text);
            // Longsword threatens 19-20
            Assert.AreEqual("CRIT (19-20)", attackCards[0].CritTitleLabel.Text);
            Assert.IsFalse(attackCards[0].CritValueLabel.Text.Contains("/"));
            Assert.IsFalse(string.IsNullOrEmpty(FormUtils.TOOLTIP.GetToolTip(attackCards[0].AttackValueLabel)));

            // No separate FULL ATTACK group for a single weapon
            var fullAttackHeaders = attacksSection.Controls.Find("lblFullAttackGroup", true);
            Assert.AreEqual(0, fullAttackHeaders.Length);
        }

        [TestMethod]
        public void MiscColumn_RendersAbilitiesWithDmgDrainToggleAndSkillsWithRanksTooltip() {
            var character = new Character { name = "Scholar", race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, _catalog);
            session.SetAssignedAbilityScore(STR, 16);
            session.SetSkillRanks(BALANCE, 0, 2);
            session.SetSkillRanks(CLIMB, 0, 4);

            int refreshCount = 0;
            using var host = new Form { Size = new Size(1280, 800) };
            using var tab = new CharacterTabControl(session, () => refreshCount++);
            host.Controls.Add(tab);
            host.Show();

            // Abilities section
            var abilitiesSection = tab.MiscColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "ABILITIES");
            var abilitiesContent = (AbilitiesSectionControl)abilitiesSection.Content;
            var toggleDmgDrain = abilitiesSection.HeaderRightSlot.Controls.Find("btnToggleDmgDrain", true).OfType<Button>().Single();
            var abilitiesHeaderPanel = abilitiesSection.Controls.Find("pnlSectionHeader", true).OfType<Panel>().Single();
            Assert.IsFalse(abilitiesContent.IsDmgDrainVisible);
            Assert.AreEqual("SHOW DMG / DRAIN", toggleDmgDrain.Text);
            Assert.IsTrue(toggleDmgDrain.Width >= TextRenderer.MeasureText(toggleDmgDrain.Text, toggleDmgDrain.Font).Width);
            Assert.IsTrue(abilitiesSection.HeaderRightSlot.Bottom <= abilitiesHeaderPanel.Height - abilitiesHeaderPanel.Padding.Bottom);

            var strCard = abilitiesSection.Controls.Find($"cardAbility_{STR}", true).OfType<AbilityCard>().Single();
            var dexCard = abilitiesSection.Controls.Find($"cardAbility_{DEX}", true).OfType<AbilityCard>().Single();
            var conCard = abilitiesSection.Controls.Find($"cardAbility_{CON}", true).OfType<AbilityCard>().Single();
            var intCard = abilitiesSection.Controls.Find($"cardAbility_{INT}", true).OfType<AbilityCard>().Single();
            var wisCard = abilitiesSection.Controls.Find($"cardAbility_{WIS}", true).OfType<AbilityCard>().Single();
            var chaCard = abilitiesSection.Controls.Find($"cardAbility_{CHA}", true).OfType<AbilityCard>().Single();
            var abilitiesGrid = abilitiesSection.Controls.Find("tblAbilitiesGrid", true).OfType<TableLayoutPanel>().Single();
            Assert.AreEqual("STRENGTH", strCard.AbilityNameLabel.Text);
            Assert.AreEqual("DEXTERITY", dexCard.AbilityNameLabel.Text);
            Assert.AreEqual("CONSTITUTION", conCard.AbilityNameLabel.Text);
            Assert.AreEqual("INTELLIGENCE", intCard.AbilityNameLabel.Text);
            Assert.AreEqual("WISDOM", wisCard.AbilityNameLabel.Text);
            Assert.AreEqual("CHARISMA", chaCard.AbilityNameLabel.Text);
            Assert.AreEqual(new TableLayoutPanelCellPosition(0, 0), abilitiesGrid.GetPositionFromControl(strCard));
            Assert.AreEqual(new TableLayoutPanelCellPosition(0, 1), abilitiesGrid.GetPositionFromControl(dexCard));
            Assert.AreEqual(new TableLayoutPanelCellPosition(0, 2), abilitiesGrid.GetPositionFromControl(conCard));
            Assert.AreEqual(new TableLayoutPanelCellPosition(1, 0), abilitiesGrid.GetPositionFromControl(intCard));
            Assert.AreEqual(new TableLayoutPanelCellPosition(1, 1), abilitiesGrid.GetPositionFromControl(wisCard));
            Assert.AreEqual(new TableLayoutPanelCellPosition(1, 2), abilitiesGrid.GetPositionFromControl(chaCard));
            Assert.AreEqual("16", strCard.ScoreLabel.Text);
            Assert.AreEqual("+3", strCard.ModBadgeLabel.Text);
            Assert.IsFalse(strCard.DamageStepper.Visible);
            Assert.IsFalse(strCard.DrainStepper.Visible);

            // Toggle Dmg / Drain ON -> steppers become visible
            toggleDmgDrain.PerformClick();
            Assert.IsTrue(abilitiesContent.IsDmgDrainVisible);
            Assert.AreEqual("HIDE DMG / DRAIN", toggleDmgDrain.Text);
            Assert.IsTrue(strCard.DamageStepper.Visible);
            Assert.IsTrue(strCard.DrainStepper.Visible);

            // Setting non-zero damage -> active indicator appears even when toggled OFF
            var dmgNud = strCard.DamageStepper.Controls.OfType<NumericUpDown>().Single();
            dmgNud.Value = 2;
            Assert.AreEqual(2, session.Character.paramValues[STR_DAMAGE]);
            Assert.AreEqual(1, refreshCount);
            tab.RefreshFromSession();
            toggleDmgDrain.PerformClick();
            Assert.IsFalse(abilitiesContent.IsDmgDrainVisible);
            StringAssert.Contains(toggleDmgDrain.Text, "\u25cf");

            // Skills section (alphabetical top-to-bottom: Balance above Climb)
            var skillsSection = tab.MiscColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "SKILLS");
            var balanceLabel = skillsSection.Controls.Find($"lblSkillTotal_{BALANCE}", true).OfType<Label>().Single();
            var climbLabel = skillsSection.Controls.Find($"lblSkillTotal_{CLIMB}", true).OfType<Label>().Single();
            Assert.IsTrue(balanceLabel.Top < climbLabel.Top, "Skills should be ordered alphabetically top-to-bottom.");
            StringAssert.StartsWith(climbLabel.Text, "Climb ");
            string climbTooltip = FormUtils.TOOLTIP.GetToolTip(climbLabel);
            StringAssert.Contains(climbTooltip, "4");
        }

        [TestMethod]
        public void AttackCard_RefreshFromSession_DoesNotClipBottomBorder() {
            var character = new Character { name = "Warrior", race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, _catalog);
            session.AddLocation("Carried");
            session.AddItem("Carried", "Morningstar", 1);
            var morningstar = session.Character.inventory["Carried"].weapons.First();
            session.Equip("Carried", PlayMore35.Items.EquipmentSlot.PrimaryHand, morningstar);

            using var host = new Form { Size = new Size(1280, 800) };
            using var tab = new CharacterTabControl(session, () => { }) { Dock = DockStyle.Fill };
            host.Controls.Add(tab);
            host.Show();
            Application.DoEvents();

            var attacksSection = tab.MyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "ATTACKS");
            var attacksContent = (AttacksSectionControl)attacksSection.Content;

            void AssertBoundsFit(string phase) {
                var card = attacksContent.Controls.Find("cardAttack", true).OfType<AttackCard>().Single();
                string info = $"{phase}: card.Bounds={card.Bounds}, card.Pref={card.PreferredSize}, " +
                    $"content.Size={attacksContent.Size}, content.Pref={attacksContent.PreferredSize}, " +
                    $"section.Size={attacksSection.Size}, section.Pref={attacksSection.PreferredSize}, " +
                    $"section.BottomPad={attacksSection.Padding.Bottom}";
                Assert.IsTrue(card.Bottom <= attacksContent.ClientSize.Height, $"Card clipped by AttacksSectionControl! {info}");
                Assert.IsTrue(attacksContent.Bottom <= attacksSection.ClientSize.Height - attacksSection.Padding.Bottom,
                    $"AttacksSectionControl clipped by CharacterSectionControl! {info}");
            }

            AssertBoundsFit("Initial");

            session.SetAssignedAbilityScore(STR, 16);
            tab.RefreshFromSession();
            Application.DoEvents();

            AssertBoundsFit("AfterRefresh");

            // Narrower width forces headerFlow to wrap onto 2 lines; card and section must both grow.
            host.Size = new Size(720, 800);
            Application.DoEvents();
            tab.RefreshFromSession();
            Application.DoEvents();

            AssertBoundsFit("AfterNarrowRefresh");
        }

        [TestMethod]
        public void AttacksSectionControl_FormatFullAttackHeader_FormatsAllVariants() {
            Assert.AreEqual("FULL ATTACK", AttacksSectionControl.FormatFullAttackHeader((string?)null));
            Assert.AreEqual("FULL ATTACK", AttacksSectionControl.FormatFullAttackHeader(""));
            Assert.AreEqual("FULL ATTACK", AttacksSectionControl.FormatFullAttackHeader("Full Attack"));
            Assert.AreEqual("FULL ATTACK (MORNINGSTAR + SHIELD BASH)",
                AttacksSectionControl.FormatFullAttackHeader("morningstar / Shield Bash Full Attack"));
            Assert.AreEqual("FULL ATTACK (LONGSWORD + SHORTSWORD)",
                AttacksSectionControl.FormatFullAttackHeader("longsword / shortsword Full Attack"));
            Assert.AreEqual("FULL ATTACK (LONGSWORD + ARMOR SPIKES)",
                AttacksSectionControl.FormatFullAttackHeader("longsword + Armor Spikes Full Attack"));
            Assert.AreEqual("FULL ATTACK (LONGSWORD)",
                AttacksSectionControl.FormatFullAttackHeader("longsword Full Attack"));
            Assert.AreEqual("FULL ATTACK (GREATSWORD \u00b7 TWO-HANDED)",
                AttacksSectionControl.FormatFullAttackHeader("greatsword (Two-Handed) Full Attack"));
            Assert.AreEqual("FULL ATTACK (LONGSWORD \u00b7 TWO-WEAPON)",
                AttacksSectionControl.FormatFullAttackHeader("longsword (Two-Weapon) Full Attack"));
            Assert.AreEqual("FULL ATTACK (DAGGER \u00b7 THROWN)",
                AttacksSectionControl.FormatFullAttackHeader("dagger Thrown Full Attack"));
        }

        [TestMethod]
        public void AttacksSectionControl_TwoWeaponWithThrownDagger_LabelsThrownFullAttackHeader() {
            var character = new Character { name = "Warrior", race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, _catalog);
            session.AddLocation("Carried");
            session.AddItem("Carried", "Morningstar", 1);
            session.AddItem("Carried", "Dagger", 1);
            var morningstar = session.Character.inventory["Carried"].weapons.Single(w => w.Name.Equals("morningstar", System.StringComparison.OrdinalIgnoreCase));
            var dagger = session.Character.inventory["Carried"].weapons.Single(w => w.Name.Equals("dagger", System.StringComparison.OrdinalIgnoreCase));
            session.Equip("Carried", PlayMore35.Items.EquipmentSlot.PrimaryHand, morningstar);
            session.Equip("Carried", PlayMore35.Items.EquipmentSlot.OffHand, dagger);

            using var host = new Form { Size = new Size(1280, 800) };
            using var tab = new CharacterTabControl(session, () => { });
            host.Controls.Add(tab);
            host.Show();

            var attacksSection = tab.MyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "ATTACKS");
            var groupHeaders = attacksSection.Controls.Find("lblFullAttackGroup", true)
                .OfType<Label>()
                .Select(l => l.Text)
                .ToList();

            CollectionAssert.Contains(groupHeaders, "FULL ATTACK (MORNINGSTAR + DAGGER)");
            CollectionAssert.Contains(groupHeaders, "FULL ATTACK (MORNINGSTAR + THROWN DAGGER)");
        }

        [TestMethod]
        public void MovementSection_SpeedCard_MoveContextMenuConsumesMoveThenStandardAndUpdatesVisuals() {
            var character = new Character { name = "Runner", race = "Human" };
            var session = new CharacterSession(character, _catalog);

            using var host = new Form { Size = new Size(1280, 800) };
            CharacterTabControl? tab = null;
            tab = new CharacterTabControl(session, () => tab?.RefreshFromSession());
            host.Controls.Add(tab);
            host.Show();

            var speedCard = tab.MyTurnColumn.Controls.Find("cardSpeed", true).OfType<HeroStatCard>().Single();
            var acCard = tab.EnemyTurnColumn.Controls.Find("cardAc", true).OfType<HeroStatCard>().Single();
            var hpCard = tab.EnemyTurnColumn.Controls.Find("cardHitPoints", true).OfType<HeroStatCard>().Single();

            // Out of combat: Speed card stays neutral NonAction
            Assert.AreEqual(CardActionState.NonAction, speedCard.ActionState);

            // Non-action cards stay neutral
            Assert.AreEqual(CardActionState.NonAction, acCard.ActionState);
            Assert.AreEqual(CardActionState.NonAction, hpCard.ActionState);

            // Enter combat + begin turn -> Speed card becomes Usable
            session.StartCombat();
            session.BeginTurn();
            tab.RefreshFromSession();

            Assert.AreEqual(CardActionState.Usable, speedCard.ActionState);

            Assert.IsNotNull(speedCard.ContextMenuStrip);
            var moveItem = speedCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>()
                .Single(i => i.Text == "Move");
            Assert.IsTrue(moveItem.Enabled);

            // First Move consumes 1 move action; standard remains 1 -> still usable
            moveItem.PerformClick();
            Assert.AreEqual(0, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Timeline.StandardActions);
            Assert.AreEqual(CardActionState.Usable, speedCard.ActionState);

            // Second Move falls back to consuming 1 standard action -> now unusable
            moveItem.PerformClick();
            Assert.AreEqual(0, session.Timeline.MoveActions);
            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.AreEqual(CardActionState.Unusable, speedCard.ActionState);

            // Menu item remains enabled/clickable even when dimmed (no hard lock)
            Assert.IsTrue(moveItem.Enabled);
            moveItem.PerformClick();
            Assert.AreEqual(0, session.Timeline.MoveActions);
            Assert.AreEqual(0, session.Timeline.StandardActions);
        }

        [TestMethod]
        public void AttacksSection_UseContextMenusAndThreeStateVisuals_ConsumeStdAndFullRound() {
            var character = new Character { name = "Warrior", race = "Human" };
            character.classLevels.Clear();
            for (int i = 0; i < 6; i++) {
                character.classLevels.Add("Fighter");
            }
            var session = new CharacterSession(character, _catalog);
            session.AddLocation("Carried");
            session.AddItem("Carried", "Longsword", 1);
            var longsword = session.Character.inventory["Carried"].weapons.First();
            session.Equip("Carried", PlayMore35.Items.EquipmentSlot.PrimaryHand, longsword);

            using var host = new Form { Size = new Size(1280, 800) };
            CharacterTabControl? tab = null;
            tab = new CharacterTabControl(session, () => tab?.RefreshFromSession());
            host.Controls.Add(tab);
            host.Show();

            var attacksSection = tab.MyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "ATTACKS");

            var cards = attacksSection.Controls.Find("cardAttack", true)
                .OfType<AttackCard>()
                .OrderBy(c => c.Top)
                .ToList();
            Assert.AreEqual(1, cards.Count);
            var weaponCard = cards[0];
            Assert.AreEqual("+5/+0", weaponCard.AttackValueLabel.Text);

            // Out of combat: AttackCard stays neutral NonAction and both menu items are enabled
            Assert.AreEqual(CardActionState.NonAction, weaponCard.ActionState);
            Assert.IsTrue(weaponCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Attack").Enabled);
            Assert.IsTrue(weaponCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Full Attack").Enabled);

            // Enter combat + begin turn -> usable (1 std, 1 move)
            session.StartCombat();
            session.BeginTurn();
            tab.RefreshFromSession();

            weaponCard = attacksSection.Controls.Find("cardAttack", true).OfType<AttackCard>().Single();
            Assert.AreEqual(CardActionState.Usable, weaponCard.ActionState);

            // Attack consumes 1 standard -> card becomes unusable and both Attack / Full Attack disable
            var attackItem = weaponCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Attack");
            Assert.IsTrue(attackItem.Enabled);
            attackItem.PerformClick();

            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.AreEqual(1, session.Timeline.MoveActions);

            weaponCard = attacksSection.Controls.Find("cardAttack", true).OfType<AttackCard>().Single();
            Assert.AreEqual(CardActionState.Unusable, weaponCard.ActionState);
            Assert.IsFalse(weaponCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Attack").Enabled);
            Assert.IsFalse(weaponCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Full Attack").Enabled);

            // EndTurn + BeginTurn refreshes actions; consuming Move disables Full Attack while Attack stays enabled
            session.EndTurn();
            session.BeginTurn();
            session.ConsumeAction("move");
            tab.RefreshFromSession();

            weaponCard = attacksSection.Controls.Find("cardAttack", true).OfType<AttackCard>().Single();
            Assert.AreEqual(CardActionState.Usable, weaponCard.ActionState);
            Assert.IsTrue(weaponCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Attack").Enabled);
            Assert.IsFalse(weaponCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Full Attack").Enabled);

            // EndTurn + BeginTurn refreshes actions; Full Attack consumes standard + move
            session.EndTurn();
            session.BeginTurn();
            tab.RefreshFromSession();

            weaponCard = attacksSection.Controls.Find("cardAttack", true).OfType<AttackCard>().Single();
            var fullAttackItem = weaponCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Full Attack");
            Assert.IsTrue(fullAttackItem.Enabled);
            fullAttackItem.PerformClick();

            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.AreEqual(0, session.Timeline.MoveActions);
        }

        [TestMethod]
        public void AttackCard_SetAttacks_JoinsIterativeBonusesAndUsesPrimaryTooltip() {
            var primary = new PlayMore35.Items.Attack(
                "longsword",
                (8, new System.Collections.Generic.List<string> { "+6 BAB", "+2 Str" }),
                new PlayMore35.Effects.DiceGroup("1d8+2"),
                criticalMultiplier: 2,
                threatRange: 19);
            var iterative = primary.WithIterativePenalty(-5);

            using var card = new AttackCard();
            card.SetAttacks(new[] { primary, iterative });

            Assert.AreEqual("MELEE:", card.ModeLabel.Text);
            Assert.AreEqual("LONGSWORD", card.WeaponLabel.Text);
            Assert.AreEqual("+8/+3", card.AttackValueLabel.Text);

            string tooltip = FormUtils.TOOLTIP.GetToolTip(card.AttackValueLabel);
            StringAssert.Contains(tooltip, "+6 BAB");
            StringAssert.Contains(tooltip, "+2 Str");
            Assert.IsFalse(tooltip.Contains("-5 iterative"), $"Expected primary tooltip only, got: {tooltip}");
        }

        [TestMethod]
        public void AttacksSection_SingleAttackWeapon_HasOnlyAttackMenuItem() {
            var character = new Character { name = "Novice", race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter"); // BAB +1 -> no iteratives
            var session = new CharacterSession(character, _catalog);
            session.AddLocation("Carried");
            session.AddItem("Carried", "Longsword", 1);
            var longsword = session.Character.inventory["Carried"].weapons.First();
            session.Equip("Carried", PlayMore35.Items.EquipmentSlot.PrimaryHand, longsword);

            using var host = new Form { Size = new Size(1280, 800) };
            using var tab = new CharacterTabControl(session, () => { });
            host.Controls.Add(tab);
            host.Show();

            var attacksSection = tab.MyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "ATTACKS");
            var card = attacksSection.Controls.Find("cardAttack", true).OfType<AttackCard>().Single();
            var menuTexts = card.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Select(i => i.Text).ToList();
            CollectionAssert.AreEqual(new[] { "Attack" }, menuTexts);
        }

        [TestMethod]
        public void AttacksSection_TwoWeaponFullAttack_CollapsesIterativesPerHandAndUsesFullAttackMenu() {
            var character = new Character { name = "Dualist", race = "Human" };
            character.classLevels.Clear();
            for (int i = 0; i < 6; i++) {
                character.classLevels.Add("Fighter");
            }
            var session = new CharacterSession(character, _catalog);
            session.SetAssignedAbilityScore(STR, 14);
            session.AddLocation("Carried");
            session.AddItem("Carried", "Longsword", 1);
            session.AddItem("Carried", "Short sword", 1);
            var longsword = session.Character.inventory["Carried"].weapons.Single(w => w.Name.Equals("longsword", System.StringComparison.OrdinalIgnoreCase));
            var shortsword = session.Character.inventory["Carried"].weapons.Single(w => w.Name.Equals("short sword", System.StringComparison.OrdinalIgnoreCase));
            session.Equip("Carried", PlayMore35.Items.EquipmentSlot.PrimaryHand, longsword);
            session.Equip("Carried", PlayMore35.Items.EquipmentSlot.OffHand, shortsword);

            using var host = new Form { Size = new Size(1280, 800) };
            using var tab = new CharacterTabControl(session, () => { });
            host.Controls.Add(tab);
            host.Show();

            var attacksSection = tab.MyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "ATTACKS");
            var twfHeader = attacksSection.Controls.Find("lblFullAttackGroup", true)
                .OfType<Label>()
                .Single(l => l.Text == "FULL ATTACK (LONGSWORD + SHORT SWORD)");
            CollectionAssert.AreEqual(
                new[] { "Full Attack" },
                twfHeader.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Select(i => i.Text).ToList());

            // 1 standalone Longsword (+8/+3), 1 standalone Short sword (+8), plus 2 TWF cards (Longsword +4/-1, Short sword +0)
            var cards = attacksSection.Controls.Find("cardAttack", true)
                .OfType<AttackCard>()
                .OrderBy(c => c.Top)
                .ToList();
            Assert.AreEqual(4, cards.Count);

            var twfCards = cards.Where(c => c.Top > twfHeader.Parent!.Top).ToList();
            Assert.AreEqual(2, twfCards.Count);
            Assert.AreEqual("LONGSWORD", twfCards[0].WeaponLabel.Text);
            Assert.AreEqual("+4/\u20131", twfCards[0].AttackValueLabel.Text);
            Assert.AreEqual("SHORT SWORD", twfCards[1].WeaponLabel.Text);
            Assert.AreEqual("+0", twfCards[1].AttackValueLabel.Text);
            foreach (var twfCard in twfCards) {
                CollectionAssert.AreEqual(
                    new[] { "Full Attack" },
                    twfCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Select(i => i.Text).ToList());
            }
        }

        [TestMethod]
        public void SkillsSection_StartsEmptyThenBecomesVisibleWhenSkillsAreAdded() {
            var character = new Character { name = "Novice", race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, _catalog);

            using var host = new Form { Size = new Size(1280, 800) };
            using var tab = new CharacterTabControl(session, () => { });
            host.Controls.Add(tab);
            host.Show();

            var skillsSection = tab.MiscColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "SKILLS");
            Assert.IsFalse(skillsSection.Visible, "Skills section should start hidden when no skills are relevant.");

            session.SetSkillRanks(CLIMB, 0, 2);
            tab.RefreshFromSession();

            Assert.IsTrue(skillsSection.Visible, "Skills section should become visible once a skill becomes relevant.");
            var climbLabel = skillsSection.Controls.Find($"lblSkillTotal_{CLIMB}", true).OfType<Label>().Single();
            Assert.IsTrue(climbLabel.Visible);

            var miscOrder = tab.MiscColumn.Controls.OfType<CharacterSectionControl>()
                .Where(s => s.Visible)
                .OrderBy(s => s.Top)
                .Select(s => s.HeaderLabel.Text)
                .ToArray();
            CollectionAssert.AreEqual(new[] { "ABILITIES", "SKILLS" }, miscOrder);
        }

        [TestMethod]
        public void ExplorationAndSocial_RemainVisibleAfterParentTabIsHiddenAndShown() {
            var character = new Character { name = "Traveler", race = "Human" };
            var session = new CharacterSession(character, _catalog);

            using var host = new Form { Size = new Size(1280, 800) };
            using var tabControl = new TabControl { Dock = DockStyle.Fill };
            var pagCharacter = new TabPage("Character");
            var pagBuild = new TabPage("Build");
            tabControl.TabPages.Add(pagCharacter);
            tabControl.TabPages.Add(pagBuild);

            using var tab = new CharacterTabControl(session, () => { });
            pagCharacter.Controls.Add(tab);
            host.Controls.Add(tabControl);
            host.Show();

            // Simulate switching to Build tab (hiding pagCharacter) and refreshing, then switching back.
            tabControl.SelectedTab = pagBuild;
            tab.RefreshFromSession();
            tabControl.SelectedTab = pagCharacter;
            tab.RefreshFromSession();

            var explorationSection = tab.NonCombatColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "EXPLORATION");
            var socialSection = tab.NonCombatColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "SOCIAL");

            Assert.IsTrue(explorationSection.Visible, "Exploration should remain visible after tab hide/show.");
            Assert.IsTrue(socialSection.Visible, "Social should remain visible after tab hide/show.");
            Assert.IsTrue(explorationSection.Height > 0);
            Assert.IsTrue(socialSection.Height > 0);
        }

        [TestMethod]
        public void AttacksSection_CollapsesWhenNoAttacksAndBecomesVisibleWhenWeaponEquipped() {
            var character = new Character { name = "Unarmed", race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, _catalog);

            using var host = new Form { Size = new Size(1280, 800) };
            using var tab = new CharacterTabControl(session, () => { });
            host.Controls.Add(tab);
            host.Show();

            var attacksSection = tab.MyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Single(s => s.HeaderLabel.Text == "ATTACKS");
            Assert.IsFalse(attacksSection.Visible, "Attacks section should collapse when no attacks are available.");

            session.AddLocation("Carried");
            session.AddItem("Carried", "Longsword", 1);
            var longsword = session.Character.inventory["Carried"].weapons.Single();
            session.Equip("Carried", PlayMore35.Items.EquipmentSlot.PrimaryHand, longsword);
            tab.RefreshFromSession();

            Assert.IsTrue(attacksSection.Visible, "Attacks section should become visible once a weapon is equipped.");
            var myTurnOrder = tab.MyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .Where(s => s.Visible)
                .OrderBy(s => s.Top)
                .Select(s => s.HeaderLabel.Text)
                .ToArray();
            CollectionAssert.AreEqual(new[] { "MOVEMENT", "ATTACKS" }, myTurnOrder.Take(2).ToArray());
        }
    }
}
