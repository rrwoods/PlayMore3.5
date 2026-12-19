using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class CharacterTabControlTests {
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
            using var tabControl = new CharacterTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            int stateChangedCount = 0;
            tabControl.CharacterStateChanged += (s, e) => stateChangedCount++;

            tabControl.BindSession(session);

            var header = tabControl.HeaderControl;
            Assert.AreEqual("Valen", header.CharacterNameText);
            Assert.AreEqual("elf", header.RaceText);
            Assert.AreEqual("Chaotic Good", header.AlignmentText);
            Assert.AreEqual("Male", header.GenderText);
            Assert.AreEqual("10", header.GetAssignedAbilityText(Constants.STR));
            Assert.AreEqual("16", header.GetAssignedAbilityText(Constants.DEX));
            Assert.AreEqual("+2", header.GetRacialAbilityText(Constants.DEX));
            Assert.AreEqual("18", header.GetTotalAbilityText(Constants.DEX));
            Assert.AreEqual("–2", header.GetRacialAbilityText(Constants.CON));
            Assert.AreEqual("10", header.GetTotalAbilityText(Constants.CON));
            Assert.AreEqual("0 XP · 1,000 to Lv 2", header.XpPillText);
            Assert.AreEqual(0, stateChangedCount);
        }

        [TestMethod]
        public void EditingIdentityAndAbilities_UpdatesSessionAndRaisesCharacterStateChanged() {
            var session = new CharacterSession(new Character(), catalog);
            using var host = new Form();
            using var tabControl = new CharacterTabControl();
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
            var txtDex = (TextBox)header.Controls.Find("txtAssignedDEX", true).Single();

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
            Assert.AreEqual("17", header.GetTotalAbilityText(Constants.DEX));
            Assert.IsTrue(stateChangedCount >= 5);
        }

        [TestMethod]
        public void RefreshFromSession_UpdatesHeaderWithoutRaisingCharacterStateChanged() {
            var session = new CharacterSession(new Character(), catalog);
            using var host = new Form();
            using var tabControl = new CharacterTabControl();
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
            Assert.AreEqual("1,500 XP · Level Up!", header.XpPillText);
            Assert.AreEqual(0, stateChangedCount);
        }

        [TestMethod]
        public void XpPill_Click_RaisesXpPillClicked() {
            var session = new CharacterSession(new Character(), catalog);
            using var host = new Form();
            using var tabControl = new CharacterTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);

            int clickCount = 0;
            tabControl.HeaderControl.XpPillClicked += (s, e) => clickCount++;

            var btnXpPill = (Button)tabControl.HeaderControl.XpPillControl;
            btnXpPill.PerformClick();

            Assert.AreEqual(1, clickCount);
        }
    }
}
