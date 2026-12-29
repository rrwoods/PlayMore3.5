using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    public interface ISubjectMatcher<MatchType> : IJsonable {
        bool Matches(MatchType thing);
        ISubjectMatcher<MatchType> ApplyChoices(string[] choices);
        ISubjectMatcher<MatchType> ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope);
    }
}
