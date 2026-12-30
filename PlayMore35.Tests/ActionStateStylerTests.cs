using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class ActionStateStylerTests {
        [TestMethod]
        public void GetActionState_OutOfCombat_NonDepleted_ReturnsNonAction() {
            Assert.AreEqual(CardActionState.NonAction, ActionStateStyler.GetActionState(inCombat: false, usable: true));
            Assert.AreEqual(CardActionState.NonAction, ActionStateStyler.GetActionState(inCombat: false, usable: false));
        }

        [TestMethod]
        public void GetActionState_InCombat_ResolvesUsableAndUnusable() {
            Assert.AreEqual(CardActionState.Usable, ActionStateStyler.GetActionState(inCombat: true, usable: true));
            Assert.AreEqual(CardActionState.Unusable, ActionStateStyler.GetActionState(inCombat: true, usable: false));
        }

        [TestMethod]
        public void GetActionState_Depleted_AlwaysReturnsUnusable() {
            Assert.AreEqual(CardActionState.Unusable, ActionStateStyler.GetActionState(inCombat: true, usable: true, depleted: true));
            Assert.AreEqual(CardActionState.Unusable, ActionStateStyler.GetActionState(inCombat: false, usable: true, depleted: true));
            Assert.AreEqual(CardActionState.Unusable, ActionStateStyler.GetActionState(inCombat: false, usable: false, depleted: true));
        }

        [TestMethod]
        public void GetActionState_ActionCostTrackingOff_NonDepletedReturnsNonAction_DepletedStaysUnusable() {
            Assert.AreEqual(CardActionState.NonAction, ActionStateStyler.GetActionState(inCombat: true, usable: true, depleted: false, trackActionCosts: false));
            Assert.AreEqual(CardActionState.NonAction, ActionStateStyler.GetActionState(inCombat: true, usable: false, depleted: false, trackActionCosts: false));
            Assert.AreEqual(CardActionState.Unusable, ActionStateStyler.GetActionState(inCombat: true, usable: true, depleted: true, trackActionCosts: false));
        }

        [TestMethod]
        public void ResolveStyle_ReturnsDistinctBehavioralFlagsPerState() {
            ActionVisualStyle usable = ActionStateStyler.ResolveStyle(CardActionState.Usable);
            Assert.AreEqual(CardActionState.Usable, usable.State);
            Assert.IsTrue(usable.ShowLeftRail);
            Assert.IsFalse(usable.IsDimmed);
            Assert.IsTrue(usable.LeftRailColor.HasValue);

            ActionVisualStyle unusable = ActionStateStyler.ResolveStyle(CardActionState.Unusable);
            Assert.AreEqual(CardActionState.Unusable, unusable.State);
            Assert.IsFalse(unusable.ShowLeftRail);
            Assert.IsTrue(unusable.IsDimmed);
            Assert.IsFalse(unusable.LeftRailColor.HasValue);
            Assert.IsTrue(unusable.CardBorderColor.HasValue);

            ActionVisualStyle nonAction = ActionStateStyler.ResolveStyle(CardActionState.NonAction);
            Assert.AreEqual(CardActionState.NonAction, nonAction.State);
            Assert.IsFalse(nonAction.ShowLeftRail);
            Assert.IsFalse(nonAction.IsDimmed);
            Assert.IsFalse(nonAction.LeftRailColor.HasValue);
            Assert.IsFalse(nonAction.CardBorderColor.HasValue);
        }
    }
}
