using System;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Prerequisites {
    public sealed class PrerequisiteEvaluationContext {
        internal IPrerequisiteStateView State { get; }
        public CandidateContext Candidate { get; }

        internal PrerequisiteEvaluationContext(IPrerequisiteStateView state, CandidateContext? candidate = null) {
            State = state ?? throw new ArgumentNullException(nameof(state));
            Candidate = candidate ?? CandidateContext.Empty;
        }

        internal PrerequisiteEvaluationContext WithBoundChoice(string boundChoice) {
            return new PrerequisiteEvaluationContext(State, Candidate.WithBoundChoice(boundChoice));
        }

        internal static PrerequisiteEvaluationContext FromState(
            PhysicalState physical,
            DynamicState dynamic,
            IRulesCatalog catalog,
            CandidateContext? candidate = null) {
            return new PrerequisiteEvaluationContext(
                new SessionStateView(physical, dynamic, catalog),
                candidate);
        }

        public static PrerequisiteEvaluationContext FromSubsystem(
            SubsystemEnvironment environment,
            SubsystemDefinition definition,
            SubsystemState? state,
            CandidateContext? candidate = null) {
            return new PrerequisiteEvaluationContext(
                new SubsystemStateView(environment, definition, state),
                candidate);
        }
    }
}
