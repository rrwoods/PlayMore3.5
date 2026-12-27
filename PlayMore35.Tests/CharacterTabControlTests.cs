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
    public class CharacterTabControlTests {
        private IRulesCatalog _catalog = null!;

        [TestInitialize]
        public void Setup() {
            _catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void CharacterSectionControl_RendersUppercaseHeaderRightSlotAndAutoCollapsesWhenEmpty() {
            var fakeCatalog = new FakeRulesCatalog(inner: _catalog);
            fakeCatalog.ExternalEffectsMap["Uncanny Dodge"] = new ExternalEffect(new JObject {
                ["effect"] = new Effect("Uncanny Dodge").AddText(EVADE, "Retain Dex bonus to AC.").ToJson()
            });

            var character = new Character();
            var session = new CharacterSession(character, fakeCatalog);

            using var host = new Form();
            var listView = new EffectListView(EVADE, session, () => { });
            using var section = new CharacterSectionControl("Evade", listView);
            var rightBadge = new Label { Name = "lblRightSlot", Text = "Tag", AutoSize = true };
            section.SetHeaderRightControl(rightBadge);
            host.Controls.Add(section);
            host.Show();

            Assert.AreEqual("EVADE", section.HeaderLabel.Text);
            Assert.AreEqual(BuildTabPalette.InkMuted, section.HeaderLabel.ForeColor);
            Assert.IsTrue(section.HeaderRightSlot.Controls.Contains(rightBadge));

            // Empty -> auto-collapsed
            listView.Update(session.GetTextEffects());
            Assert.IsFalse(section.Visible);

            // Populated -> auto-visible
            character.externalEffects.Add("Uncanny Dodge");
            session.Recalculate();
            listView.Update(session.GetTextEffects());
            Assert.IsTrue(section.Visible);
        }

        [TestMethod]
        public void HeroStatCard_RendersTitleValueSubtitleAndTooltip() {
            using var host = new Form();
            using var card = new HeroStatCard {
                Title = "Armor Class",
                HeroValue = "18",
                Subtitle = "Touch 14 · Flat 14",
                HeroTooltip = "10 + 4 armor + 4 Dex"
            };
            host.Controls.Add(card);
            host.Show();

            Assert.AreEqual("ARMOR CLASS", card.TitleLabel.Text);
            Assert.AreEqual("18", card.ValueLabel.Text);
            Assert.AreEqual("Touch 14 · Flat 14", card.SubtitleLabel.Text);
            Assert.AreEqual("10 + 4 armor + 4 Dex", FormUtils.TOOLTIP.GetToolTip(card));
            Assert.AreEqual("10 + 4 armor + 4 Dex", FormUtils.TOOLTIP.GetToolTip(card.TitleLabel));
            Assert.AreEqual("10 + 4 armor + 4 Dex", FormUtils.TOOLTIP.GetToolTip(card.ValueLabel));
            var valueRow = card.Controls.Find("tblCardValueRow", true).Single();
            var valueFlow = card.Controls.Find("pnlCardValueFlow", true).Single();
            Assert.AreEqual("10 + 4 armor + 4 Dex", FormUtils.TOOLTIP.GetToolTip(valueRow));
            Assert.AreEqual("10 + 4 armor + 4 Dex", FormUtils.TOOLTIP.GetToolTip(valueFlow));
            Assert.AreEqual("", FormUtils.TOOLTIP.GetToolTip(card.SubtitleLabel));
        }

        [TestMethod]
        public void HeroStatCard_ActionState_UpdatesColorsRailAndPill() {
            using var host = new Form();
            using var card = new HeroStatCard {
                Title = "Speed",
                HeroValue = "30 ft."
            };
            host.Controls.Add(card);
            host.Show();

            // Default NonAction state: neutral Ink on BgTint, no pill
            Assert.AreEqual(CardActionState.NonAction, card.ActionState);
            Assert.AreEqual(BuildTabPalette.BgTint, card.BackColor);
            Assert.AreEqual(BuildTabPalette.Ink, card.ValueLabel.ForeColor);
            Assert.IsFalse(card.ActionPillLabel.Visible);

            // Usable state: ForestBg fill, Ink value, visible MOVE pill
            card.ActionPillText = "MOVE";
            card.ActionState = CardActionState.Usable;
            Assert.AreEqual(BuildTabPalette.ForestBg, card.BackColor);
            Assert.AreEqual(BuildTabPalette.Ink, card.ValueLabel.ForeColor);
            Assert.IsTrue(card.ActionPillLabel.Visible);
            Assert.AreEqual("MOVE", card.ActionPillLabel.Text);
            Assert.AreEqual(BuildTabPalette.Forest, card.ActionPillLabel.BackColor);
            Assert.AreEqual(Color.White, card.ActionPillLabel.ForeColor);

            // Unusable state: dimmed fill (BgTint), InkFaint foreground, muted pill
            card.ActionState = CardActionState.Unusable;
            Assert.AreEqual(BuildTabPalette.BgTint, card.BackColor);
            Assert.AreEqual(BuildTabPalette.InkFaint, card.ValueLabel.ForeColor);
            Assert.AreEqual(BuildTabPalette.InkFaint, card.TitleLabel.ForeColor);
            Assert.IsTrue(card.ActionPillLabel.Visible);
            Assert.AreEqual(BuildTabPalette.BgDeep, card.ActionPillLabel.BackColor);
            Assert.AreEqual(BuildTabPalette.InkFaint, card.ActionPillLabel.ForeColor);
        }

        [TestMethod]
        public void CharacterTabControl_WiresFourColumnsAndAllTwelveTextEffectSections_AndCollapsesEmpty() {
            var fakeCatalog = new FakeRulesCatalog(inner: _catalog);
            void AddTextEffect(string name, string category, string desc) {
                fakeCatalog.ExternalEffectsMap[name] = new ExternalEffect(new JObject {
                    ["effect"] = new Effect(name).AddText(category, desc).ToJson()
                });
            }

            AddTextEffect("Evasion", EVADE, "No damage on successful Reflex save.");
            AddTextEffect("Shaken Note", CONDITION, "-2 on attacks and saves.");
            AddTextEffect("Immediate Counter", REACT, "Counter as immediate action.");
            AddTextEffect("Fire Resist", RESIST, "fire 10");
            AddTextEffect("Poison Immune", IMMUNE, "poison");
            AddTextEffect("Spell Resist", SR, "SR 15");
            AddTextEffect("Power Attack Note", ATK_OPTIONS, "Trade attack for damage.");
            AddTextEffect("Combat Expertise Note", DEF_OPTIONS, "Trade attack for AC.");
            AddTextEffect("Breath Weapon", SPECIAL_ACTIONS, "3d6 fire cone.");
            AddTextEffect("Haste Extra", ACTIONS, "One extra attack.");
            AddTextEffect("Darkvision", SQ, "Darkvision 60 ft.");
            AddTextEffect("Trapfinding", SKILLS, "+2 Search for traps.");

            var character = new Character();
            foreach (string key in fakeCatalog.ExternalEffectsMap.Keys) {
                character.externalEffects.Add(key);
            }
            var session = new CharacterSession(character, fakeCatalog);

            using var host = new Form { Size = new Size(1200, 700) };
            using var tab = new CharacterTabControl(session, () => { });
            host.Controls.Add(tab);
            host.Show();

            // Verify 4 columns exist and are AutoScroll
            Assert.IsTrue(tab.NonCombatColumn.AutoScroll);
            Assert.IsTrue(tab.EnemyTurnColumn.AutoScroll);
            Assert.IsTrue(tab.MyTurnColumn.AutoScroll);
            Assert.IsTrue(tab.MiscColumn.AutoScroll);

            // Verify all 12 sections are wired in the expected columns and visible when populated
            AssertSectionInColumn(tab.NonCombatColumn, "EVADE", visible: true);
            AssertSectionInColumn(tab.NonCombatColumn, "CONDITION", visible: true);

            AssertSectionInColumn(tab.EnemyTurnColumn, "REACT", visible: true);
            AssertSectionInColumn(tab.EnemyTurnColumn, "RESIST", visible: true);
            AssertSectionInColumn(tab.EnemyTurnColumn, "IMMUNE", visible: true);
            AssertSectionInColumn(tab.EnemyTurnColumn, "SR", visible: true);

            AssertSectionInColumn(tab.MyTurnColumn, "ATK OPTIONS", visible: true);
            AssertSectionInColumn(tab.MyTurnColumn, "DEF OPTIONS", visible: true);
            AssertSectionInColumn(tab.MyTurnColumn, "SPECIAL ACTIONS", visible: true);
            AssertSectionInColumn(tab.MyTurnColumn, "ACTIONS", visible: true);

            var myTurnOrder = tab.MyTurnColumn.Controls.OfType<CharacterSectionControl>()
                .OrderBy(s => s.Top)
                .Select(s => s.HeaderLabel.Text)
                .ToArray();
            CollectionAssert.AreEqual(
                new[] { "MOVEMENT", "ATTACKS", "ATK OPTIONS", "DEF OPTIONS", "SPECIAL ACTIONS", "ACTIONS" },
                myTurnOrder
            );

            AssertSectionInColumn(tab.MiscColumn, "SPECIAL QUALITIES", visible: true);
            AssertSectionInColumn(tab.MiscColumn, "SKILL EFFECTS", visible: true);

            // Verify empty sections collapse automatically
            character.externalEffects.Clear();
            session.Recalculate();
            tab.RefreshFromSession();

            AssertSectionInColumn(tab.NonCombatColumn, "EVADE", visible: false);
            AssertSectionInColumn(tab.EnemyTurnColumn, "SR", visible: false);
            AssertSectionInColumn(tab.MyTurnColumn, "SPECIAL ACTIONS", visible: false);
            AssertSectionInColumn(tab.MiscColumn, "SKILL EFFECTS", visible: false);
        }

        [TestMethod]
        public void CharacterTabControl_ResizeAcrossWidths_AvoidsHorizontalScrollbarJitter() {
            var character = new Character { name = "Resized Barbarian" };
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            var session = new CharacterSession(character, _catalog);

            using var host = new Form { Size = new Size(1280, 600) };
            using var tab = new CharacterTabControl(session, () => { });
            host.Controls.Add(tab);
            host.Show();

            foreach (int width in new[] { 900, 1280, 1024, 1400 }) {
                host.Size = new Size(width, 600);
                Application.DoEvents();

                Assert.IsFalse(tab.NonCombatColumn.HorizontalScroll.Visible, $"NonCombat horizontal scroll appeared at width {width}");
                Assert.IsFalse(tab.EnemyTurnColumn.HorizontalScroll.Visible, $"EnemyTurn horizontal scroll appeared at width {width}");
                Assert.IsFalse(tab.MyTurnColumn.HorizontalScroll.Visible, $"MyTurn horizontal scroll appeared at width {width}");
                Assert.IsFalse(tab.MiscColumn.HorizontalScroll.Visible, $"Misc horizontal scroll appeared at width {width}");
            }
        }

        private static void AssertSectionInColumn(Panel column, string expectedHeader, bool visible) {
            var section = column.Controls.OfType<CharacterSectionControl>()
                .FirstOrDefault(s => s.HeaderLabel.Text == expectedHeader);
            Assert.IsNotNull(section, $"Section '{expectedHeader}' should exist in column '{column.Name}'.");
            Assert.AreEqual(visible, section.Visible, $"Section '{expectedHeader}' visibility mismatch.");
        }
    }
}
