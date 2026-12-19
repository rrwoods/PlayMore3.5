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

        [TestMethod]
        public void XpPill_Click_TogglesXpOverlayInMainSplitHost() {
            var session = new CharacterSession(new Character(), catalog);
            using var host = new Form();
            using var tabControl = new CharacterTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);

            var overlay = tabControl.XpOverlay;
            var btnXpPill = (Button)tabControl.HeaderControl.XpPillControl;

            Assert.AreSame(tabControl.MainSplitHost, overlay.Parent);
            Assert.IsFalse(overlay.Visible);

            btnXpPill.PerformClick();
            Assert.IsTrue(overlay.Visible);
            Assert.AreEqual(0, tabControl.MainSplitHost.Controls.GetChildIndex(overlay));

            btnXpPill.PerformClick();
            Assert.IsFalse(overlay.Visible);
        }

        [TestMethod]
        public void XpOverlay_ViewAddAndDeleteEntries_UpdatesSessionAndXpPillWithXpOnlyScope() {
            var session = new CharacterSession(new Character(), catalog);
            session.AddXpSession(new XpSessionEntry(600, "Initial quest", 0L, new DateTime(2026, 2, 10)));

            using var host = new Form();
            using var tabControl = new CharacterTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);

            var btnXpPill = (Button)tabControl.HeaderControl.XpPillControl;
            btnXpPill.Focus();
            btnXpPill.PerformClick();

            int stateChangedCount = 0;
            var refreshScopes = new List<RefreshScope>();
            tabControl.CharacterStateChanged += (s, e) => stateChangedCount++;
            tabControl.Coordinator.RefreshRequested += scope => refreshScopes.Add(scope);

            var overlay = tabControl.XpOverlay;
            Assert.AreEqual(1, overlay.RowCount);

            var dtpRealDate = (DateTimePicker)overlay.Controls.Find("dtpRealDate", true).Single();
            var txtDescription = (TextBox)overlay.Controls.Find("txtDescription", true).Single();
            var txtXp = (TextBox)overlay.Controls.Find("txtXp", true).Single();
            var btnAddXp = (Button)overlay.Controls.Find("btnAddXp", true).Single();

            dtpRealDate.Value = new DateTime(2026, 3, 15);
            txtDescription.Text = "Dragon hoard";
            txtXp.Text = "500";
            btnAddXp.PerformClick();

            Assert.AreEqual(2, session.Character.sessions.Count);
            Assert.AreEqual(2, overlay.RowCount);
            Assert.AreEqual("", txtDescription.Text);
            Assert.AreEqual("", txtXp.Text);
            Assert.AreEqual("1,100 XP · Level Up!", tabControl.HeaderControl.XpPillText);
            Assert.AreEqual(0, stateChangedCount);
            CollectionAssert.AreEqual(new[] { RefreshScope.XpOnly }, refreshScopes);

            var deleteButtons = overlay.Controls.Find("btnDeleteXpRow", true).OfType<Button>().ToList();
            Assert.AreEqual(2, deleteButtons.Count);
            deleteButtons[0].PerformClick();

            Assert.AreEqual(1, session.Character.sessions.Count);
            Assert.AreEqual(1, overlay.RowCount);
            Assert.AreEqual("Dragon hoard", session.Character.sessions[0].Description);
            Assert.AreEqual("500 XP · 500 to Lv 2", tabControl.HeaderControl.XpPillText);
            Assert.AreEqual(0, stateChangedCount);
            CollectionAssert.AreEqual(new[] { RefreshScope.XpOnly, RefreshScope.XpOnly }, refreshScopes);
        }

        [TestMethod]
        public void XpOverlay_DismissesViaCloseButtonEscapeAndOutsideClick_WithXpPillAndDatePickerGuards() {
            const int WM_KEYDOWN = 0x0100;
            const int WM_LBUTTONDOWN = 0x0201;
            const int WM_REFLECT_NOTIFY = 0x204E;
            const int DTN_DROPDOWN = -754;
            const int DTN_CLOSEUP = -753;

            var session = new CharacterSession(new Character(), catalog);
            using var host = new Form();
            using var tabControl = new CharacterTabControl();
            using var outsideSibling = new Panel();
            tabControl.MainSplitHost.Controls.Add(outsideSibling);
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);

            var overlay = tabControl.XpOverlay;
            var btnXpPill = (Button)tabControl.HeaderControl.XpPillControl;
            var btnClose = (Button)overlay.Controls.Find("btnClose", true).Single();
            var txtXp = (TextBox)overlay.Controls.Find("txtXp", true).Single();
            var dtpRealDate = (DateTimePicker)overlay.Controls.Find("dtpRealDate", true).Single();

            // 1. Dismiss via × button
            btnXpPill.PerformClick();
            Assert.IsTrue(overlay.Visible);
            btnClose.PerformClick();
            Assert.IsFalse(overlay.Visible);

            // 2. Dismiss via Escape key through IMessageFilter
            btnXpPill.PerformClick();
            Assert.IsTrue(overlay.Visible);
            var escapeMsg = Message.Create(txtXp.Handle, WM_KEYDOWN, (IntPtr)Keys.Escape, IntPtr.Zero);
            Application.FilterMessage(ref escapeMsg);
            Assert.IsFalse(overlay.Visible);

            // 3. Inside click & XP pill exclusion do not dismiss; outside click dismisses
            btnXpPill.PerformClick();
            Assert.IsTrue(overlay.Visible);

            var insideClick = Message.Create(txtXp.Handle, WM_LBUTTONDOWN, IntPtr.Zero, IntPtr.Zero);
            Application.FilterMessage(ref insideClick);
            Assert.IsTrue(overlay.Visible);

            var pillClick = Message.Create(btnXpPill.Handle, WM_LBUTTONDOWN, IntPtr.Zero, IntPtr.Zero);
            Application.FilterMessage(ref pillClick);
            Assert.IsTrue(overlay.Visible);

            var outsideClick = Message.Create(outsideSibling.Handle, WM_LBUTTONDOWN, IntPtr.Zero, IntPtr.Zero);
            Application.FilterMessage(ref outsideClick);
            Assert.IsFalse(overlay.Visible);

            // 4. DateTimePicker DropDown / CloseUp guard
            btnXpPill.PerformClick();
            Assert.IsTrue(overlay.Visible);

            SendNotifyCode(dtpRealDate.Handle, WM_REFLECT_NOTIFY, DTN_DROPDOWN);

            var clickWhileDropped = Message.Create(outsideSibling.Handle, WM_LBUTTONDOWN, IntPtr.Zero, IntPtr.Zero);
            Application.FilterMessage(ref clickWhileDropped);
            Assert.IsTrue(overlay.Visible, "Outside click must not dismiss overlay while DateTimePicker dropdown is open.");

            SendNotifyCode(dtpRealDate.Handle, WM_REFLECT_NOTIFY, DTN_CLOSEUP);

            var clickAfterCloseUp = Message.Create(outsideSibling.Handle, WM_LBUTTONDOWN, IntPtr.Zero, IntPtr.Zero);
            Application.FilterMessage(ref clickAfterCloseUp);
            Assert.IsFalse(overlay.Visible, "Outside click must dismiss overlay after DateTimePicker CloseUp.");
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NMHDR {
            public IntPtr hwndFrom;
            public IntPtr idFrom;
            public int code;
        }

        private static void SendNotifyCode(IntPtr targetHandle, int msg, int code) {
            var nmhdr = new NMHDR {
                hwndFrom = targetHandle,
                idFrom = IntPtr.Zero,
                code = code
            };
            IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf<NMHDR>());
            try {
                Marshal.StructureToPtr(nmhdr, ptr, false);
                SendMessage(targetHandle, msg, IntPtr.Zero, ptr);
            } finally {
                Marshal.FreeHGlobal(ptr);
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    }
}
