using System;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public class SublimeWayUI : ISubsystemUI {
        public string SubsystemId => "martial_maneuvers";

        public bool IsActive(ICharacterSession session) {
            if (session == null) return false;
            var engine = session.GetSubsystem(SubsystemId);
            return engine != null && engine.IsActive;
        }

        public Control? CreateDedicatedTab(ISubsystemUIHost host) {
            if (host == null) throw new ArgumentNullException(nameof(host));
            return new SublimeWayHostTabPage(host);
        }

        private sealed class SublimeWayHostTabPage : TabPage, ISubsystemTab {
            private readonly SublimeWayTabPage _content;

            public SublimeWayHostTabPage(ISubsystemUIHost host) {
                Text = "Maneuvers";
                Font = AppFonts.Default;
                _content = new SublimeWayTabPage(host) {
                    Dock = DockStyle.Fill
                };
                Controls.Add(_content);
                Enter += (s, e) => RefreshTab();
            }

            public void RefreshTab() => _content.RefreshTab();
        }

        public ISubsystemElementPicker CreateElementPicker(ICharacterSession session, ElementPickerContext context) {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (context == null) throw new ArgumentNullException(nameof(context));
            return new ManeuverPicker(session, context);
        }
    }
}
