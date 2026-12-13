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
            // Dedicated Sublime Way tab is implemented in #294.
            return null;
        }

        public ISubsystemElementPicker CreateElementPicker(ICharacterSession session, ElementPickerContext context) {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (context == null) throw new ArgumentNullException(nameof(context));
            return new ManeuverPicker(session, context);
        }
    }
}
