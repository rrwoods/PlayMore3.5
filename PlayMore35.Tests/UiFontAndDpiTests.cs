using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;
using PlayMore35.UI.Subsystems.PactMagic;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;

namespace PlayMore35.Tests {
    [TestClass]
    public class UiFontAndDpiTests {
        private static string RepoRoot => Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", ".."));

        [TestMethod]
        public void AppFonts_LoadsScalaSans_WithExpectedBaseSizeAndStyles() {
            Assert.IsNotNull(AppFonts.ScalaFamily);
            Assert.AreEqual(9.75f, AppFonts.Default.Size, 0.01f);
            Assert.AreEqual(AppFonts.ScalaFamily.Name, AppFonts.Default.FontFamily.Name);

            var bold = AppFonts.Scala(11f, FontStyle.Bold);
            var italic = AppFonts.Scala(8.5f, FontStyle.Italic);
            Assert.AreEqual(AppFonts.ScalaFamily.Name, bold.FontFamily.Name);
            Assert.AreEqual(FontStyle.Bold, bold.Style);
            Assert.AreEqual(11f, bold.Size, 0.01f);

            Assert.AreEqual(AppFonts.ScalaFamily.Name, italic.FontFamily.Name);
            Assert.AreEqual(FontStyle.Italic, italic.Style);
            Assert.AreEqual(8.5f, italic.Size, 0.01f);

            Assert.AreSame(bold, AppFonts.Scala(11f, FontStyle.Bold));
        }

        [TestMethod]
        public void AppConfigAndManifest_DeclarePerMonitorV2DpiAwareness() {
            string appConfigPath = Path.Combine(RepoRoot, "PlayMore35", "App.config");
            var configDoc = XDocument.Load(appConfigPath);
            var appConfigSection = configDoc.Root?.Element("System.Windows.Forms.ApplicationConfigurationSection");
            Assert.IsNotNull(appConfigSection, "App.config should declare System.Windows.Forms.ApplicationConfigurationSection.");
            var dpiAdd = appConfigSection.Elements("add")
                .FirstOrDefault(e => (string?)e.Attribute("key") == "DpiAwareness");
            Assert.AreEqual("PerMonitorV2", (string?)dpiAdd?.Attribute("value"));

            string manifestPath = Path.Combine(RepoRoot, "PlayMore35", "app.manifest");
            Assert.IsTrue(File.Exists(manifestPath), "PlayMore35/app.manifest should exist.");
            var manifestDoc = XDocument.Load(manifestPath);
            XNamespace smi2016 = "http://schemas.microsoft.com/SMI/2016/WindowsSettings";
            var dpiAwarenessElem = manifestDoc.Descendants(smi2016 + "dpiAwareness").FirstOrDefault();
            Assert.AreEqual("PerMonitorV2", dpiAwarenessElem?.Value?.Trim());
        }

        [TestMethod]
        public void PactMagicUI_UsesScalaSansAndDoesNotOverlapOrClip() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Add("Binder");
            var session = new CharacterSession(character, catalog);
            session.Recalculate();

            var picker = new PactMagicElementPicker(session, new ElementPickerContext {
                ElementType = "vestige"
            });

            using (var host = new Form { Size = new Size(1280, 720) }) {
                host.Font = AppFonts.Default;
                host.Controls.Add(picker);
                host.Show();
                Application.DoEvents();

                AssertAllControlsUseFontFamily(picker, AppFonts.ScalaFamily.Name);

                var hideUnavailable = FindControls<CheckBox>(picker).Single(c => c.Text == "Hide unavailable");
                var levelFilter = FindControls<ComboBox>(picker).Single();
                Assert.IsTrue(
                    hideUnavailable.Right <= levelFilter.Left,
                    $"Hide unavailable checkbox (Right={hideUnavailable.Right}) should not overlap level filter (Left={levelFilter.Left}).");

                var dahlverCard = FindControls<VestigeCardControl>(picker)
                    .FirstOrDefault(c => c.ViewModel.Vestige.Name == "Dahlver-Nar");
                Assert.IsNotNull(dahlverCard, "Expected Dahlver-Nar card to be populated.");
                Assert.IsTrue(dahlverCard.Width >= 250, $"Expected wider card width, got {dahlverCard.Width}.");

                var titleLabel = FindControls<Label>(dahlverCard)
                    .Single(l => l.Text == dahlverCard.ViewModel.CardTitleText);
                Assert.IsTrue(
                    titleLabel.Height >= titleLabel.PreferredHeight,
                    $"Title '{titleLabel.Text}' height {titleLabel.Height} should fit PreferredHeight {titleLabel.PreferredHeight}.");

                var signLabel = FindControls<Label>(dahlverCard)
                    .Single(l => l.Text == dahlverCard.ViewModel.CardSignText);
                Assert.IsTrue(
                    signLabel.Height >= signLabel.PreferredHeight,
                    $"Sign '{signLabel.Text}' height {signLabel.Height} should fit PreferredHeight {signLabel.PreferredHeight}.");

                var powersLabel = FindControls<Label>(dahlverCard)
                    .Single(l => l.Text == dahlverCard.ViewModel.CardAbilitiesExcerpt);
                Assert.AreEqual(9.75f, powersLabel.Font.Size, 0.01f);

                foreach (var btn in FindControls<Button>(dahlverCard)) {
                    Assert.IsTrue(
                        btn.Right <= btn.Parent!.ClientSize.Width,
                        $"Button '{btn.Text}' Right={btn.Right} overflows parent ClientWidth={btn.Parent.ClientSize.Width}.");
                }
                var capacityNotice = FindControls<Label>(dahlverCard)
                    .Single(l => l.Text == dahlverCard.ViewModel.CapacityNoticeText);
                Assert.IsTrue(
                    capacityNotice.Right <= capacityNotice.Parent!.ClientSize.Width,
                    $"Capacity notice Right={capacityNotice.Right} overflows parent ClientWidth={capacityNotice.Parent.ClientSize.Width}.");
            }
        }

        [TestMethod]
        public void EncumbrancePanelAndDefaultElementPicker_UseScalaSans() {
            using (var host = new Form { Font = AppFonts.Default }) {
                var encumbrance = new EncumbrancePanel();
                var catalog = new GameRulesCatalog();
                var session = new CharacterSession(new Character(), catalog);
                var picker = new DefaultElementPicker(session, new ElementPickerContext {
                    ElementType = "maneuver"
                });

                host.Controls.Add(encumbrance);
                host.Controls.Add(picker);
                host.Show();
                Application.DoEvents();

                AssertAllControlsUseFontFamily(encumbrance, AppFonts.ScalaFamily.Name);
                AssertAllControlsUseFontFamily(picker, AppFonts.ScalaFamily.Name);
            }
        }

        [TestMethod]
        public void MainForm_SwitchingBetweenStatsAndVestiges_PreservesScalaFontAndLabelWidths() {
            var catalog = new GameRulesCatalog();
            var character = new Character {
                name = "ODRIC GREATSHIELD",
                race = "human"
            };
            character.classLevels.Add("Binder");
            var session = new CharacterSession(character, catalog);
            session.Recalculate();

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var tabMain = FindControls<TabControl>(form).Single();
                var pagStats = tabMain.TabPages.Cast<TabPage>().Single(t => t.Text == "Stats");
                var pagVestiges = tabMain.TabPages.Cast<TabPage>().Single(t => t.Text == "Vestiges");

                tabMain.SelectedTab = pagStats;
                Application.DoEvents();

                AssertAllControlsUseFontFamily(form, AppFonts.ScalaFamily.Name);

                var nameLabelBefore = FindControls<Label>(pagStats).First(l => l.Text.Contains("ODRIC GREATSHIELD"));
                int widthBefore = nameLabelBefore.Width;
                float fontSizeBefore = nameLabelBefore.Font.Size;

                tabMain.SelectedTab = pagVestiges;
                Application.DoEvents();

                tabMain.SelectedTab = pagStats;
                Application.DoEvents();

                var nameLabelAfter = FindControls<Label>(pagStats).First(l => l.Text.Contains("ODRIC GREATSHIELD"));
                Assert.AreEqual(AppFonts.ScalaFamily.Name, nameLabelAfter.Font.FontFamily.Name);
                Assert.AreEqual(fontSizeBefore, nameLabelAfter.Font.Size, 0.01f);
                Assert.IsTrue(nameLabelAfter.Width >= widthBefore,
                    $"Label width shrank after tab switch: before={widthBefore}, after={nameLabelAfter.Width}.");
                Assert.IsTrue(nameLabelAfter.Width >= nameLabelAfter.PreferredWidth,
                    $"Label width {nameLabelAfter.Width} is smaller than PreferredWidth {nameLabelAfter.PreferredWidth}.");
            }
        }

        [TestMethod]
        public void Dialogs_UseScalaSansAndDpiAutoScale() {
            var catalog = new GameRulesCatalog();
            var session = new CharacterSession(new Character(), catalog);

            using (var addItem = new AddItemDialog())
            using (var levelDetails = new LevelDetailsDialog(session))
            using (var pickTime = new PickTime())
            using (var routines = new ConfigureAttackRoutinesDialog()) {
                Form[] dialogs = { addItem, levelDetails, pickTime, routines };
                foreach (var dialog in dialogs) {
                    AssertAllControlsUseFontFamily(dialog, AppFonts.ScalaFamily.Name);
                }
            }
        }

        private static void AssertAllControlsUseFontFamily(Control root, string expectedFamily) {
            foreach (Control c in GetAllDescendants(root)) {
                Assert.AreEqual(
                    expectedFamily,
                    c.Font.FontFamily.Name,
                    $"Control '{c.Name}' ({c.GetType().Name}, text='{c.Text}') used '{c.Font.FontFamily.Name}' instead of '{expectedFamily}'.");
            }
        }

        private static IEnumerable<T> FindControls<T>(Control root) where T : Control {
            return GetAllDescendants(root).OfType<T>();
        }

        private static IEnumerable<Control> GetAllDescendants(Control root) {
            yield return root;
            foreach (Control child in root.Controls) {
                foreach (var desc in GetAllDescendants(child)) {
                    yield return desc;
                }
            }
        }
    }
}
