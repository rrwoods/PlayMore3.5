using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Prerequisites;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Tests {
    [TestClass]
    public class PrerequisiteSetTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void FromJson_NullOrEmptyArray_ReturnsNone() {
            Assert.AreSame(PrerequisiteSet.None, PrerequisiteSet.FromJson(null));
            Assert.AreSame(PrerequisiteSet.None, PrerequisiteSet.FromJson(JValue.CreateNull()));
            Assert.AreSame(PrerequisiteSet.None, PrerequisiteSet.FromJson(new JArray()));
            Assert.IsTrue(PrerequisiteSet.None.IsEmpty);
            Assert.AreEqual(string.Empty, PrerequisiteSet.None.FormatDisplay());
            Assert.AreEqual(0, ((JArray)PrerequisiteSet.None.ToJson()).Count);
        }

        [TestMethod]
        public void FromJson_LegacyStringOrMalformedInput_ThrowsFailFast() {
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(new JValue("STR 13, Power Attack")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(new JObject()));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(new JArray("STR 13")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse("[{}]")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse("[{\"type\":\"unknown_kind\"}]")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse("[{\"type\":\"stat\",\"stat\":\"STR score\"}]")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse("[{\"type\":\"all\",\"clauses\":[]}]")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse("[{\"type\":\"not\"}]")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse("[{\"type\":\"proficiency\",\"category\":\"wand\",\"target\":\"fireball\"}]")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse("[{\"type\":\"alignment\",\"rule\":\"purple\"}]")));
        }

        [TestMethod]
        public void FromJson_AllClauseTypes_RoundTripsCleanly() {
            var json = JArray.Parse(@"[
                { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                { ""type"": ""feat"", ""name"": ""Spell Focus"", ""choice"": ""conjuration"" },
                { ""type"": ""feature"", ""name"": ""Soul binding"" },
                { ""type"": ""proficiency"", ""category"": ""armor"", ""target"": ""light"" },
                { ""type"": ""race"", ""name"": ""Goliath"" },
                { ""type"": ""subtype"", ""name"": ""Dragonblood"" },
                { ""type"": ""alignment"", ""rule"": ""non-lawful"" },
                { ""type"": ""prose"", ""text"": ""Caster level 1st"" },
                { ""type"": ""any"", ""label"": ""STR 13 or DEX 13"", ""clauses"": [
                    { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                    { ""type"": ""stat"", ""stat"": ""DEX score"", ""min"": 13 }
                ]},
                { ""type"": ""not"", ""clause"": { ""type"": ""alignment"", ""rule"": ""lawful"" } },
                { ""type"": ""all"", ""clauses"": [
                    { ""type"": ""feat"", ""name"": ""Power Attack"" },
                    { ""type"": ""stat"", ""stat"": ""Base attack bonus"", ""min"": 1 }
                ]}
            ]");

            var set = PrerequisiteSet.FromJson(json);
            Assert.IsFalse(set.IsEmpty);

            var roundTripped = set.ToJson();
            Assert.IsTrue(JToken.DeepEquals(json, roundTripped), $"Expected:\n{json}\nActual:\n{roundTripped}");
        }

        [TestMethod]
        public void PublicSurface_ExposesOnlyApprovedTypes() {
            var exported = typeof(PrerequisiteSet).Assembly
                .GetExportedTypes()
                .Where(t => t.Namespace == "PlayMore35.Prerequisites")
                .Select(t => t.Name)
                .OrderBy(n => n)
                .ToList();

            var expected = new[] {
                "CandidateContext",
                "ClauseResult",
                "ClauseStatus",
                "PrerequisiteEvaluationContext",
                "PrerequisiteResult",
                "PrerequisiteSet"
            };

            CollectionAssert.AreEqual(expected, exported);
        }

        [TestMethod]
        public void FormatDisplay_FormatsAllPredicatesCombinatorsAndLabelOverrides() {
            var set = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                { ""type"": ""stat"", ""stat"": ""Base attack bonus"", ""min"": 4 },
                { ""type"": ""stat"", ""stat"": ""Ride ranks"", ""min"": 1 },
                { ""type"": ""stat"", ""stat"": ""Intimidate ranks"", ""min"": 4 },
                { ""type"": ""stat"", ""stat"": ""character level"", ""min"": 6 },
                { ""type"": ""stat"", ""stat"": ""Fighter level"", ""min"": 12 },
                { ""type"": ""feat"", ""name"": ""Power Attack"" },
                { ""type"": ""feat"", ""name"": ""Spell Focus"", ""choice"": ""conjuration"" },
                { ""type"": ""feat"", ""name"": ""Weapon Focus"", ""choice"": ""$choice"" },
                { ""type"": ""feature"", ""name"": ""Soul binding"" },
                { ""type"": ""proficiency"", ""category"": ""armor"", ""target"": ""light"" },
                { ""type"": ""proficiency"", ""category"": ""shield"", ""target"": ""tower"" },
                { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""heavy crossbow"" },
                { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""$choice"" },
                { ""type"": ""race"", ""name"": ""Goliath"" },
                { ""type"": ""subtype"", ""name"": ""Dragonblood"" },
                { ""type"": ""alignment"", ""rule"": ""non-lawful"" },
                { ""type"": ""prose"", ""text"": ""Caster level 1st"" }
            ]"));

            string expected = string.Join(", ", new[] {
                "STR 13",
                "Base attack bonus +4",
                "Ride 1 rank",
                "Intimidate 4 ranks",
                "Character level 6th",
                "Fighter level 12th",
                "Power Attack",
                "Spell Focus (conjuration)",
                "Weapon Focus (selected)",
                "Soul binding",
                "Light armor proficiency",
                "Tower shield proficiency",
                "Proficiency with heavy crossbow",
                "Proficiency with selected weapon",
                "Race: Goliath",
                "Subtype: Dragonblood",
                "Alignment: non-lawful",
                "Caster level 1st"
            });

            Assert.AreEqual(expected, set.FormatDisplay());

            var combinatorSet = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""any"", ""clauses"": [
                    { ""type"": ""all"", ""clauses"": [
                        { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                        { ""type"": ""feat"", ""name"": ""Power Attack"" }
                    ]},
                    { ""type"": ""stat"", ""stat"": ""DEX score"", ""min"": 15 }
                ]},
                { ""type"": ""not"", ""clause"": { ""type"": ""alignment"", ""rule"": ""lawful"" } },
                { ""type"": ""feat"", ""name"": ""Weapon Focus"", ""choice"": ""$choice"", ""label"": ""Weapon Focus with selected weapon"" }
            ]"));

            Assert.AreEqual(
                "(STR 13, Power Attack) or DEX 15, Not Alignment: lawful, Weapon Focus with selected weapon",
                combinatorSet.FormatDisplay());
        }

        [TestMethod]
        public void Evaluate_StatPredicates_IncludingAbilityBabClassLevelAndSkillRanks() {
            var character = CreateBaseCharacter(str: 12, dex: 14, classes: new[] { "Fighter", "Fighter", "Fighter", "Fighter" });
            character.skillRanks[RIDE] = new List<int> { 1, 0, 0, 0 };
            character.skillRanks[INTIMIDATE] = new List<int> { 2, 1, 0, 0 };

            var set = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                { ""type"": ""stat"", ""stat"": ""DEX score"", ""min"": 13 },
                { ""type"": ""stat"", ""stat"": ""Base attack bonus"", ""min"": 4 },
                { ""type"": ""stat"", ""stat"": ""Fighter level"", ""min"": 4 },
                { ""type"": ""stat"", ""stat"": ""Ride ranks"", ""min"": 1 },
                { ""type"": ""stat"", ""stat"": ""Intimidate ranks"", ""min"": 4 }
            ]"));

            var result = set.Evaluate(CreateContext(character));
            Assert.IsFalse(result.IsSatisfied);
            Assert.AreEqual(ClauseStatus.Unmet, result.Clauses[0].Status);
            Assert.AreEqual("have 12, need 13", result.Clauses[0].Detail);
            Assert.AreEqual(ClauseStatus.Met, result.Clauses[1].Status);
            Assert.AreEqual(ClauseStatus.Met, result.Clauses[2].Status);
            Assert.AreEqual(ClauseStatus.Met, result.Clauses[3].Status);
            Assert.AreEqual(ClauseStatus.Met, result.Clauses[4].Status);
            Assert.AreEqual(ClauseStatus.Unmet, result.Clauses[5].Status);
            Assert.AreEqual("have 3, need 4", result.Clauses[5].Detail);

            // Statelessness (ADR-0004): re-evaluating with updated state reflects new values immediately
            character.assignedAbilityScores[STR] = 13;
            character.skillRanks[INTIMIDATE] = new List<int> { 2, 1, 1, 0 };
            var updated = set.Evaluate(CreateContext(character));
            Assert.IsTrue(updated.IsSatisfied);
            Assert.IsTrue(updated.IsIntrinsicallySatisfied);
            Assert.AreEqual(0, updated.ToWarnings().Count);
        }

        [TestMethod]
        public void Evaluate_FeatPredicate_SimpleLiteralChoiceBlankRejectionAndBoundChoice() {
            var character = CreateBaseCharacter();
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Power Attack"));
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(3), "Spell Focus", new Dictionary<string, string> { ["school of magic"] = "Conjuration" }));
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(6), "Weapon Focus", new Dictionary<string, string> { ["weapon"] = "" }));

            var simpleAndLiteral = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""feat"", ""name"": ""Power Attack"" },
                { ""type"": ""feat"", ""name"": ""Spell Focus"", ""choice"": ""conjuration"" },
                { ""type"": ""feat"", ""name"": ""Spell Focus"", ""choice"": ""evocation"" },
                { ""type"": ""feat"", ""name"": ""Weapon Focus"", ""choice"": ""Longsword"" }
            ]"));

            var res = simpleAndLiteral.Evaluate(CreateContext(character));
            Assert.AreEqual(ClauseStatus.Met, res.Clauses[0].Status);
            Assert.AreEqual(ClauseStatus.Met, res.Clauses[1].Status);
            Assert.AreEqual(ClauseStatus.Unmet, res.Clauses[2].Status);
            Assert.AreEqual(ClauseStatus.Unmet, res.Clauses[3].Status, "Blank choice on existing Weapon Focus must not satisfy Longsword.");

            var choiceDependent = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""feat"", ""name"": ""Weapon Focus"", ""choice"": ""$choice"" }
            ]"));

            // Blank choice alone must not satisfy unbound $choice
            Assert.IsFalse(choiceDependent.Evaluate(CreateContext(character, CandidateContext.Empty)).IsSatisfied);

            // Bound $choice
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(9), "Weapon Focus", new Dictionary<string, string> { ["weapon"] = "Longsword" }));

            Assert.IsTrue(choiceDependent.Evaluate(CreateContext(character, new CandidateContext("longsword"))).IsSatisfied);
            Assert.IsFalse(choiceDependent.Evaluate(CreateContext(character, new CandidateContext("dagger"))).IsSatisfied);
            Assert.IsTrue(choiceDependent.Evaluate(CreateContext(character, CandidateContext.Empty)).IsSatisfied);
        }

        [TestMethod]
        public void Evaluate_BoundChoice_MatchesWeaponArmorShieldAndRejectsWhitespaceFeatChoice() {
            var barb = CreateBaseCharacter(classes: new[] { "Barbarian" });
            barb.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Weapon Focus", new Dictionary<string, string> { ["weapon"] = "   " }));
            barb.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(3), "Weapon Focus", new Dictionary<string, string> { ["weapon"] = "Longsword" }));

            var weaponChain = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""$choice"" },
                { ""type"": ""feat"", ""name"": ""Weapon Focus"", ""choice"": ""$choice"" }
            ]"));

            Assert.IsTrue(weaponChain.Evaluate(CreateContext(barb, new CandidateContext("LONGSWORD"))).IsSatisfied);
            Assert.IsFalse(weaponChain.Evaluate(CreateContext(barb, new CandidateContext("Dagger"))).IsSatisfied);
            Assert.IsFalse(weaponChain.Evaluate(CreateContext(barb, new CandidateContext("Spiked Chain"))).IsSatisfied);

            var armorChoice = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""proficiency"", ""category"": ""armor"", ""target"": ""$choice"" }
            ]"));
            Assert.IsTrue(armorChoice.Evaluate(CreateContext(barb, new CandidateContext("light"))).IsSatisfied);
            Assert.IsTrue(armorChoice.Evaluate(CreateContext(barb, new CandidateContext("Medium"))).IsSatisfied);
            Assert.IsFalse(armorChoice.Evaluate(CreateContext(barb, new CandidateContext("heavy"))).IsSatisfied);

            var shieldChoice = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""proficiency"", ""category"": ""shield"", ""target"": ""$choice"" }
            ]"));
            Assert.IsTrue(shieldChoice.Evaluate(CreateContext(barb, new CandidateContext("normal"))).IsSatisfied);
            Assert.IsFalse(shieldChoice.Evaluate(CreateContext(barb, new CandidateContext("tower"))).IsSatisfied);

            // Whitespace-only feat choice must never satisfy a targeted feat prerequisite
            var whitespaceOnly = CreateBaseCharacter(classes: new[] { "Fighter" });
            whitespaceOnly.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Weapon Focus", new Dictionary<string, string> { ["weapon"] = "  \t " }));
            var literalFeat = PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""feat"", ""name"": ""Weapon Focus"", ""choice"": ""Longsword"" }]"));
            Assert.IsFalse(literalFeat.Evaluate(CreateContext(whitespaceOnly)).IsSatisfied);
            Assert.IsFalse(weaponChain.Evaluate(CreateContext(whitespaceOnly, new CandidateContext("Longsword"))).IsSatisfied);
        }

        [TestMethod]
        public void Evaluate_UnboundChoice_PerformsCorrelatedExistentialUnification() {
            // Binder has Simple weapon proficiency (e.g. Dagger) but NOT Martial (Longsword).
            var binderWithMismatch = CreateBaseCharacter(classes: new[] { "Binder" });
            binderWithMismatch.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Weapon Focus", new Dictionary<string, string> { ["weapon"] = "Longsword" }));

            var wrappedAll = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""all"", ""clauses"": [
                    { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""$choice"" },
                    { ""type"": ""feat"", ""name"": ""Weapon Focus"", ""choice"": ""$choice"" }
                ]}
            ]"));

            var topLevel = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""$choice"" },
                { ""type"": ""feat"", ""name"": ""Weapon Focus"", ""choice"": ""$choice"" }
            ]"));

            // Proficient with Dagger + Weapon Focus (Longsword) must FAIL correlated existential unification
            Assert.IsFalse(wrappedAll.Evaluate(CreateContext(binderWithMismatch, CandidateContext.Empty)).IsSatisfied);
            Assert.IsFalse(topLevel.Evaluate(CreateContext(binderWithMismatch, CandidateContext.Empty)).IsSatisfied);

            // Proficient with Longsword (Fighter) + Weapon Focus (Longsword) must PASS
            var fighterWithMatch = CreateBaseCharacter(classes: new[] { "Fighter" });
            fighterWithMatch.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Weapon Focus", new Dictionary<string, string> { ["weapon"] = "Longsword" }));
            Assert.IsTrue(wrappedAll.Evaluate(CreateContext(fighterWithMatch, CandidateContext.Empty)).IsSatisfied);
            Assert.IsTrue(topLevel.Evaluate(CreateContext(fighterWithMatch, CandidateContext.Empty)).IsSatisfied);

            // AvailableChoices constrains the candidate domain (e.g. Rapid Reload hand/light crossbow vs exotic)
            var profOnly = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""$choice"" }
            ]"));
            Assert.IsTrue(profOnly.Evaluate(CreateContext(binderWithMismatch, new CandidateContext(availableChoices: new[] { "hand crossbow", "light crossbow" }))).IsSatisfied);
            Assert.IsFalse(profOnly.Evaluate(CreateContext(binderWithMismatch, new CandidateContext(availableChoices: new[] { "spiked chain", "hand crossbow" }))).IsSatisfied);

            // Armor and shield unbound $choice unification
            var armorChoice = PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""proficiency"", ""category"": ""armor"", ""target"": ""$choice"" }]"));
            var shieldChoice = PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""proficiency"", ""category"": ""shield"", ""target"": ""$choice"" }]"));
            Assert.IsTrue(armorChoice.Evaluate(CreateContext(binderWithMismatch, new CandidateContext(availableChoices: new[] { "light", "heavy" }))).IsSatisfied);
            Assert.IsFalse(armorChoice.Evaluate(CreateContext(binderWithMismatch, new CandidateContext(availableChoices: new[] { "heavy" }))).IsSatisfied);
            Assert.IsTrue(shieldChoice.Evaluate(CreateContext(fighterWithMatch, new CandidateContext(availableChoices: new[] { "normal", "tower" }))).IsSatisfied);
            Assert.IsFalse(shieldChoice.Evaluate(CreateContext(binderWithMismatch, new CandidateContext(availableChoices: new[] { "normal", "tower" }))).IsSatisfied);

            // Unbound $choice works cleanly with CombineDualPass (intrinsic mismatch vs equipped match -> ItemDependent)
            var intrinsicRes = topLevel.Evaluate(CreateContext(binderWithMismatch, CandidateContext.Empty));
            var equippedRes = topLevel.Evaluate(CreateContext(fighterWithMatch, CandidateContext.Empty));
            var combined = PrerequisiteResult.CombineDualPass(intrinsicRes, equippedRes);
            Assert.IsTrue(combined.IsSatisfied);
            Assert.IsFalse(combined.IsIntrinsicallySatisfied);
            Assert.IsTrue(combined.ToWarnings().Any(w => w.Kind == WarningKind.ItemDependent));
        }

        [TestMethod]
        public void CombineDualPass_UnboundChoice_AlignsIntrinsicResultToEquippedWinningWitness() {
            // Binder is proficient with Dagger (simple), NOT Bastard Sword (exotic), and has Weapon Focus (Bastard Sword).
            // With availableChoices = ["Dagger", "Bastard Sword"], intrinsic evaluation ties at 1 unmet clause each:
            //   - "Dagger":        proficiency = Met,   feat = Unmet
            //   - "Bastard Sword": proficiency = Unmet, feat = Met
            // Equipped pass grants Bastard Sword proficiency, so equipped succeeds on witness "Bastard Sword".
            // CombineDualPass must align intrinsic to "Bastard Sword" so proficiency is ItemDependent and feat is Met.
            var intrinsicChar = CreateBaseCharacter(classes: new[] { "Binder" });
            intrinsicChar.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Weapon Focus",
                new Dictionary<string, string> { ["weapon"] = "Bastard Sword" }));

            var equippedChar = CreateBaseCharacter(classes: new[] { "Binder" });
            equippedChar.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Weapon Focus",
                new Dictionary<string, string> { ["weapon"] = "Bastard Sword" }));
            equippedChar.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(3),
                "Exotic Weapon Proficiency",
                new Dictionary<string, string> { ["weapon"] = "Bastard Sword" }));

            var prereqSet = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""$choice"" },
                { ""type"": ""feat"", ""name"": ""Weapon Focus"", ""choice"": ""$choice"" }
            ]"));

            var candidate = new CandidateContext(availableChoices: new[] { "Dagger", "Bastard Sword" });
            var intrinsicRes = prereqSet.Evaluate(CreateContext(intrinsicChar, candidate));
            var equippedRes = prereqSet.Evaluate(CreateContext(equippedChar, candidate));
            var combined = PrerequisiteResult.CombineDualPass(intrinsicRes, equippedRes);

            Assert.IsTrue(combined.IsSatisfied);
            Assert.IsFalse(combined.IsIntrinsicallySatisfied);
            Assert.AreEqual(ClauseStatus.ItemDependent, combined.Clauses[0].Status, "Proficiency should be ItemDependent on aligned witness 'Bastard Sword'.");
            Assert.AreEqual(ClauseStatus.Met, combined.Clauses[1].Status, "Weapon Focus (Bastard Sword) was intrinsically Met.");
        }

        [TestMethod]
        public void Evaluate_FeaturePredicate_SupportsDirectFeatureAndCfvCountsAs() {
            var fighter = CreateBaseCharacter(classes: new[] { "Fighter" });
            var barbWithWhirlingFrenzy = CreateBaseCharacter(classes: new[] { "Barbarian" });
            barbWithWhirlingFrenzy.featureModifications.Add(
                new FeatureModificationAssignment(ProgressionSlotKey.Class("Barbarian", 1), "whirling_frenzy"));

            var ragePrereq = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""feature"", ""name"": ""Rage"" }
            ]"));

            Assert.IsFalse(ragePrereq.Evaluate(CreateContext(fighter)).IsSatisfied);
            Assert.IsTrue(ragePrereq.Evaluate(CreateContext(barbWithWhirlingFrenzy)).IsSatisfied);
        }

        [TestMethod]
        public void Evaluate_ProficiencyPredicate_WeaponArmorAndShield() {
            var fighter = CreateBaseCharacter(classes: new[] { "Fighter" });
            fighter.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Tower Shield Proficiency"));
            var barb = CreateBaseCharacter(classes: new[] { "Barbarian" });

            var profSet = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""proficiency"", ""category"": ""armor"", ""target"": ""light"" },
                { ""type"": ""proficiency"", ""category"": ""armor"", ""target"": ""heavy"" },
                { ""type"": ""proficiency"", ""category"": ""shield"", ""target"": ""normal"" },
                { ""type"": ""proficiency"", ""category"": ""shield"", ""target"": ""tower"" },
                { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""longsword"" },
                { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""heavy crossbow"" },
                { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""spiked chain"" }
            ]"));

            var fighterRes = profSet.Evaluate(CreateContext(fighter));
            Assert.AreEqual(ClauseStatus.Met, fighterRes.Clauses[0].Status, "Fighter has light armor");
            Assert.AreEqual(ClauseStatus.Met, fighterRes.Clauses[1].Status, "Fighter has heavy armor");
            Assert.AreEqual(ClauseStatus.Met, fighterRes.Clauses[2].Status, "Fighter has normal shield");
            Assert.AreEqual(ClauseStatus.Met, fighterRes.Clauses[3].Status, "Fighter with Tower Shield Proficiency feat has tower shield");
            Assert.AreEqual(ClauseStatus.Met, fighterRes.Clauses[4].Status, "Fighter has martial longsword");
            Assert.AreEqual(ClauseStatus.Met, fighterRes.Clauses[5].Status, "Fighter has simple heavy crossbow");
            Assert.AreEqual(ClauseStatus.Unmet, fighterRes.Clauses[6].Status, "Fighter lacks exotic spiked chain");

            var barbRes = profSet.Evaluate(CreateContext(barb));
            Assert.AreEqual(ClauseStatus.Met, barbRes.Clauses[0].Status, "Barbarian has light armor");
            Assert.AreEqual(ClauseStatus.Unmet, barbRes.Clauses[1].Status, "Barbarian lacks heavy armor");
            Assert.AreEqual(ClauseStatus.Met, barbRes.Clauses[2].Status, "Barbarian has normal shield");
            Assert.AreEqual(ClauseStatus.Unmet, barbRes.Clauses[3].Status, "Barbarian lacks tower shield");
        }

        [TestMethod]
        public void Evaluate_RaceSubtypeAlignmentAndProsePredicates() {
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.RacesMap["Goliath"] = new Race(JObject.Parse(@"{
                ""name"": ""Goliath"",
                ""type"": ""Monstrous Humanoid"",
                ""subtypes"": [""Dragonblood""],
                ""size"": 0,
                ""speed"": 30,
                ""STR"": 4, ""DEX"": -2, ""CON"": 2, ""INT"": 0, ""WIS"": 0, ""CHA"": 0,
                ""automatic languages"": [""Common""],
                ""bonus languages"": []
            }"));

            var character = CreateBaseCharacter(race: "Goliath", alignment: "Chaotic Good");

            var set = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""race"", ""name"": ""Goliath"" },
                { ""type"": ""subtype"", ""name"": ""Dragonblood"" },
                { ""type"": ""subtype"", ""name"": ""Elf"" },
                { ""type"": ""alignment"", ""rule"": ""non-lawful"" },
                { ""type"": ""alignment"", ""rule"": ""good"" },
                { ""type"": ""alignment"", ""rule"": ""CG"" },
                { ""type"": ""alignment"", ""rule"": ""lawful"" },
                { ""type"": ""alignment"", ""rule"": ""any"" },
                { ""type"": ""prose"", ""text"": ""DM approval required"" }
            ]"));

            var physical = new PhysicalState(character);
            var dynamic = DynamicState.Derive(physical, customCatalog);
            var ctx = PrerequisiteEvaluationContext.FromState(physical, dynamic, customCatalog);

            var res = set.Evaluate(ctx);
            Assert.AreEqual(ClauseStatus.Met, res.Clauses[0].Status);
            Assert.AreEqual(ClauseStatus.Met, res.Clauses[1].Status);
            Assert.AreEqual(ClauseStatus.Unmet, res.Clauses[2].Status);
            Assert.AreEqual(ClauseStatus.Met, res.Clauses[3].Status);
            Assert.AreEqual(ClauseStatus.Met, res.Clauses[4].Status);
            Assert.AreEqual(ClauseStatus.Met, res.Clauses[5].Status);
            Assert.AreEqual(ClauseStatus.Unmet, res.Clauses[6].Status);
            Assert.AreEqual("current: Chaotic Good", res.Clauses[6].Detail);
            Assert.AreEqual(ClauseStatus.Met, res.Clauses[7].Status);
            Assert.AreEqual(ClauseStatus.Advisory, res.Clauses[8].Status);
            Assert.IsTrue(res.HasProseClauses);

            // Prose alone never fails IsSatisfied and produces zero warnings
            var proseOnly = PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""prose"", ""text"": ""Caster level 1st"" }]"));
            var proseRes = proseOnly.Evaluate(ctx);
            Assert.IsTrue(proseRes.IsSatisfied);
            Assert.IsTrue(proseRes.IsIntrinsicallySatisfied);
            Assert.IsTrue(proseRes.HasProseClauses);
            Assert.AreEqual(0, proseRes.ToWarnings().Count);
        }

        [TestMethod]
        public void Evaluate_Combinators_AssignDeterministicClauseIdsAndTruthTables() {
            var character = CreateBaseCharacter(str: 10, dex: 15, alignment: "Chaotic Good");

            var set = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""any"", ""clauses"": [
                    { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                    { ""type"": ""stat"", ""stat"": ""DEX score"", ""min"": 13 }
                ]},
                { ""type"": ""not"", ""clause"": { ""type"": ""alignment"", ""rule"": ""lawful"" } },
                { ""type"": ""all"", ""clauses"": [
                    { ""type"": ""stat"", ""stat"": ""DEX score"", ""min"": 13 },
                    { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 }
                ]}
            ]"));

            var res = set.Evaluate(CreateContext(character));
            Assert.AreEqual("0", res.Clauses[0].ClauseId);
            Assert.AreEqual("0.0", res.Clauses[0].Children[0].ClauseId);
            Assert.AreEqual("0.1", res.Clauses[0].Children[1].ClauseId);
            Assert.AreEqual(ClauseStatus.Met, res.Clauses[0].Status);

            Assert.AreEqual("1", res.Clauses[1].ClauseId);
            Assert.AreEqual("1.0", res.Clauses[1].Children[0].ClauseId);
            Assert.AreEqual(ClauseStatus.Met, res.Clauses[1].Status);

            Assert.AreEqual("2", res.Clauses[2].ClauseId);
            Assert.AreEqual("2.0", res.Clauses[2].Children[0].ClauseId);
            Assert.AreEqual("2.1", res.Clauses[2].Children[1].ClauseId);
            Assert.AreEqual(ClauseStatus.Unmet, res.Clauses[2].Status);

            var warnings = res.ToWarnings();
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.Unmet, warnings[0].Kind);
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            Assert.AreEqual("Requires STR 13 (have 10, need 13).", warnings[0].Message);
        }

        [TestMethod]
        public void CombineDualPass_PromotesItemDependentAndPropagatesAcrossCombinators() {
            var set = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                { ""type"": ""any"", ""clauses"": [
                    { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                    { ""type"": ""stat"", ""stat"": ""DEX score"", ""min"": 15 }
                ]},
                { ""type"": ""any"", ""clauses"": [
                    { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                    { ""type"": ""stat"", ""stat"": ""CON score"", ""min"": 12 }
                ]},
                { ""type"": ""all"", ""clauses"": [
                    { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                    { ""type"": ""stat"", ""stat"": ""INT score"", ""min"": 15 }
                ]},
                { ""type"": ""not"", ""clause"": { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 } },
                { ""type"": ""prose"", ""text"": ""Special training"" }
            ]"));

            // Intrinsic: STR 11, DEX 10, CON 14, INT 10
            // Equipped:  STR 13 (+2 from item), DEX 10, CON 14, INT 10
            var intrinsicChar = CreateBaseCharacter(str: 11, dex: 10, con: 14, intel: 10);
            var equippedChar = CreateBaseCharacter(str: 13, dex: 10, con: 14, intel: 10);

            var intrinsicRes = set.Evaluate(CreateContext(intrinsicChar));
            var equippedRes = set.Evaluate(CreateContext(equippedChar));
            var combined = PrerequisiteResult.CombineDualPass(intrinsicRes, equippedRes);

            Assert.AreEqual(ClauseStatus.ItemDependent, combined.Clauses[0].Status, "Leaf met only with gear -> ItemDependent");
            Assert.AreEqual(ClauseStatus.ItemDependent, combined.Clauses[1].Status, "any[ItemDependent, Unmet] -> ItemDependent");
            Assert.AreEqual(ClauseStatus.Met, combined.Clauses[2].Status, "any[ItemDependent, Met] -> Met");
            Assert.AreEqual(ClauseStatus.Unmet, combined.Clauses[3].Status, "all[ItemDependent, Unmet] -> Unmet");
            Assert.AreEqual(ClauseStatus.ItemDependent, combined.Clauses[3].Children[0].Status);
            Assert.AreEqual(ClauseStatus.Unmet, combined.Clauses[3].Children[1].Status);
            Assert.AreEqual(ClauseStatus.Met, combined.Clauses[4].Status, "not(STR 13) was intrinsically Met");
            Assert.AreEqual(ClauseStatus.Advisory, combined.Clauses[5].Status, "prose stays Advisory");

            Assert.IsFalse(combined.IsSatisfied);
            Assert.IsFalse(combined.IsIntrinsicallySatisfied);

            var warnings = combined.ToWarnings();
            Assert.AreEqual(4, warnings.Count);
            Assert.AreEqual(WarningKind.ItemDependent, warnings[0].Kind);
            Assert.AreEqual(WarningKind.ItemDependent, warnings[1].Kind);
            Assert.AreEqual(WarningKind.ItemDependent, warnings[2].Kind);
            Assert.AreEqual(WarningKind.Unmet, warnings[3].Kind);
            Assert.IsTrue(warnings.All(w => w.Category == ValidationCategory.Prerequisite));
        }

        [TestMethod]
        public void CombineDualPass_NotCombinator_BecomesItemDependentWhenMetOnlyEquipped() {
            var intrinsic = new PrerequisiteResult(new[] {
                new ClauseResult("0", "not", ClauseStatus.Unmet, "Not STR 13", null, new[] {
                    new ClauseResult("0.0", "stat", ClauseStatus.Met, "STR 13")
                })
            });
            var equipped = new PrerequisiteResult(new[] {
                new ClauseResult("0", "not", ClauseStatus.Met, "Not STR 13", null, new[] {
                    new ClauseResult("0.0", "stat", ClauseStatus.Unmet, "STR 13")
                })
            });

            var combined = PrerequisiteResult.CombineDualPass(intrinsic, equipped);
            Assert.AreEqual(ClauseStatus.ItemDependent, combined.Clauses[0].Status);
            Assert.IsTrue(combined.IsSatisfied);
            Assert.IsFalse(combined.IsIntrinsicallySatisfied);
        }

        [TestMethod]
        public void CombineDualPass_MismatchedAstShapes_ThrowsArgumentException() {
            var setA = PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 }]"));
            var setB = PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""feat"", ""name"": ""Power Attack"" }]"));
            var setC = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                { ""type"": ""feat"", ""name"": ""Power Attack"" }
            ]"));

            var ctx = CreateContext(CreateBaseCharacter());
            var resA = setA.Evaluate(ctx);
            var resB = setB.Evaluate(ctx);
            var resC = setC.Evaluate(ctx);

            Assert.ThrowsException<ArgumentException>(() => PrerequisiteResult.CombineDualPass(resA, resB));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteResult.CombineDualPass(resA, resC));
        }

        [TestMethod]
        public void SubsystemCount_ParseRoundTripValidationAndFormatDisplay() {
            var json = JArray.Parse(@"[
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""property"": ""discipline"", ""value"": ""Devoted Spirit"", ""min"": 1, ""unit"": ""maneuver"" },
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""property"": ""discipline"", ""value"": ""Iron Heart"", ""min"": 2, ""unit"": ""maneuver"" },
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""min"": 1, ""unit"": ""martial maneuver"" },
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""property"": ""discipline"", ""value"": ""Devoted Spirit"", ""min"": 1 },
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""min"": 2 },
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""min"": 1, ""label"": ""One martial maneuver"" }
            ]");

            var set = PrerequisiteSet.FromJson(json);
            Assert.IsTrue(JToken.DeepEquals(json, set.ToJson()), $"Expected:\n{json}\nActual:\n{set.ToJson()}");

            string expectedDisplay = string.Join(", ", new[] {
                "1 Devoted Spirit maneuver",
                "2 Iron Heart maneuvers",
                "1 martial maneuver",
                "1 Devoted Spirit element",
                "2 martial_maneuvers elements",
                "One martial maneuver"
            });
            Assert.AreEqual(expectedDisplay, set.FormatDisplay());

            // Fail-fast on malformed subsystem_count
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""subsystem_count"", ""min"": 1 }]")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""min"": 0 }]")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""min"": -1 }]")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""property"": ""discipline"", ""min"": 1 }]")));
            Assert.ThrowsException<ArgumentException>(() => PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""value"": ""Iron Heart"", ""min"": 1 }]")));
        }

        [TestMethod]
        public void Evaluate_FromSubsystem_EvaluatesSubsystemCountExclusionsBuildableChainsAndCharacterPredicates() {
            var maneuversDef = catalog.Subsystems["martial_maneuvers"];
            var character = CreateBaseCharacter(str: 14, alignment: "Lawful Good", classes: new[] { "Warblade" });
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Power Attack"));

            var state = new SubsystemState();
            var warbladeL1 = ProgressionSlotKey.Class("Warblade", 1);
            var featL3 = ProgressionSlotKey.Advancement(3);
            state.Slots["maneuvers"] = new List<SubsystemSlot> {
                new SubsystemSlot("Steel Wind", "available", "Warblade", warbladeL1, 1),
                new SubsystemSlot("Steely Strike", "available", "Warblade", warbladeL1, 1),
                new SubsystemSlot("Crusader's Strike", "available", "Martial Study", featL3, 3)
            };
            character.Subsystems["martial_maneuvers"] = state;

            var physical = new PhysicalState(character);
            var dynamic = DynamicState.Derive(physical, catalog);
            var env = new SubsystemEnvironment(
                effects: dynamic.Effects,
                equippedItems: dynamic.EquippedItems,
                character: character,
                catalog: catalog,
                choiceBindings: dynamic.ChoiceBindings);

            // 1. Property-filtered subsystem_count + character predicates via FromSubsystem
            var radiantChargePrereqs = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""property"": ""discipline"", ""value"": ""Devoted Spirit"", ""min"": 1, ""unit"": ""maneuver"" },
                { ""type"": ""alignment"", ""rule"": ""good"" },
                { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 13 },
                { ""type"": ""feat"", ""name"": ""Power Attack"" },
                { ""type"": ""proficiency"", ""category"": ""weapon"", ""target"": ""longsword"" },
                { ""type"": ""race"", ""name"": ""Human"" }
            ]"));

            var subCtx = PrerequisiteEvaluationContext.FromSubsystem(env, maneuversDef, state);
            var radiantRes = radiantChargePrereqs.Evaluate(subCtx);
            Assert.IsTrue(radiantRes.IsSatisfied);

            // 2. Unfiltered subsystem_count works via both FromSubsystem and FromState (e.g. Martial Stance feat)
            var anyManeuverPrereq = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""min"": 3, ""unit"": ""martial maneuver"" }
            ]"));
            Assert.IsTrue(anyManeuverPrereq.Evaluate(subCtx).IsSatisfied);
            Assert.IsTrue(anyManeuverPrereq.Evaluate(CreateContext(character)).IsSatisfied);

            // 3. Self-exclusion via CandidateElement
            var ironHeart2 = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""property"": ""discipline"", ""value"": ""Iron Heart"", ""min"": 2, ""unit"": ""maneuver"" }
            ]"));
            Assert.IsTrue(ironHeart2.Evaluate(subCtx).IsSatisfied);
            var selfExcludedCtx = PrerequisiteEvaluationContext.FromSubsystem(
                env, maneuversDef, state, new CandidateContext(candidateElement: "Steel Wind"));
            var selfExcludedRes = ironHeart2.Evaluate(selfExcludedCtx);
            Assert.IsFalse(selfExcludedRes.IsSatisfied);
            Assert.AreEqual("have 1, need 2", selfExcludedRes.Clauses[0].Detail);

            // 4. Slot exclusion: feat slot excludes Crusader's Strike; class slot + ExcludeSlotIndex excludes only that index
            var featExcludedCtx = PrerequisiteEvaluationContext.FromSubsystem(
                env, maneuversDef, state, new CandidateContext(excludeSlot: featL3));
            Assert.IsFalse(radiantChargePrereqs.Evaluate(featExcludedCtx).IsSatisfied);

            var classSlotIdx0ExcludedCtx = PrerequisiteEvaluationContext.FromSubsystem(
                env, maneuversDef, state, new CandidateContext(excludeSlot: warbladeL1, excludeSlotGroup: "maneuvers", excludeSlotIndex: 0));
            var classSlotIdx0Res = ironHeart2.Evaluate(classSlotIdx0ExcludedCtx);
            Assert.IsFalse(classSlotIdx0Res.IsSatisfied);
            Assert.AreEqual("have 1, need 2", classSlotIdx0Res.Clauses[0].Detail);

            // 5. Buildable-chain cycle safety: two prereq-1 maneuvers with no prereq-0 base yield count 0
            var circularState = new SubsystemState();
            circularState.Slots["maneuvers"] = new List<SubsystemSlot> {
                new SubsystemSlot("Iron Heart Surge", "available", "Warblade", ProgressionSlotKey.Class("Warblade", 3), 3),
                new SubsystemSlot("Exorcism of Steel", "available", "Warblade", ProgressionSlotKey.Class("Warblade", 3), 3)
            };
            var ironHeart1 = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""property"": ""discipline"", ""value"": ""Iron Heart"", ""min"": 1, ""unit"": ""maneuver"" }
            ]"));
            var circularRes = ironHeart1.Evaluate(PrerequisiteEvaluationContext.FromSubsystem(env, maneuversDef, circularState));
            Assert.IsFalse(circularRes.IsSatisfied);
            Assert.AreEqual("have 0, need 1", circularRes.Clauses[0].Detail);
        }

        [TestMethod]
        public void Evaluate_SubsystemCount_MinimumPrerequisiteCountFloorSynthesisAndDualPass() {
            var maneuversDef = catalog.Subsystems["martial_maneuvers"];
            var character = CreateBaseCharacter(alignment: "Lawful Good", classes: new[] { "Warblade" });
            var physical = new PhysicalState(character);
            var dynamic = DynamicState.Derive(physical, catalog);
            var env = new SubsystemEnvironment(
                effects: dynamic.Effects,
                equippedItems: dynamic.EquippedItems,
                character: character,
                catalog: catalog,
                choiceBindings: dynamic.ChoiceBindings);

            var emptyState = new SubsystemState();
            var oneIronHeartState = new SubsystemState();
            oneIronHeartState.Slots["maneuvers"] = new List<SubsystemSlot> {
                new SubsystemSlot("Steel Wind", "available", "Warblade", ProgressionSlotKey.Class("Warblade", 1), 1)
            };

            // 1. Level-1 stance (PrerequisiteSet.None) with Martial Stance MinimumPrerequisiteCount = 1
            var martialStanceCandidate = new CandidateContext(
                candidateElement: "Punishing Stance",
                minimumPrerequisiteCount: 1);

            var emptyRes = PrerequisiteSet.None.Evaluate(
                PrerequisiteEvaluationContext.FromSubsystem(env, maneuversDef, emptyState, martialStanceCandidate));
            Assert.IsFalse(emptyRes.IsSatisfied);
            Assert.AreEqual(1, emptyRes.Clauses.Count);
            Assert.AreEqual("subsystem_count", emptyRes.Clauses[0].Kind);
            Assert.AreEqual("1 Iron Heart maneuver", emptyRes.Clauses[0].DisplayText);
            Assert.AreEqual("have 0, need 1", emptyRes.Clauses[0].Detail);
            Assert.AreEqual("Requires 1 Iron Heart maneuver (have 0, need 1).", emptyRes.ToWarnings()[0].Message);

            var metRes = PrerequisiteSet.None.Evaluate(
                PrerequisiteEvaluationContext.FromSubsystem(env, maneuversDef, oneIronHeartState, martialStanceCandidate));
            Assert.IsTrue(metRes.IsSatisfied);
            Assert.AreEqual(1, metRes.Clauses.Count);
            Assert.AreEqual(ClauseStatus.Met, metRes.Clauses[0].Status);

            // 2. Existing matching subsystem_count raises effective floor without duplicating clause
            var existingIronHeart1 = PrerequisiteSet.FromJson(JArray.Parse(@"[
                { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""property"": ""discipline"", ""value"": ""Iron Heart"", ""min"": 1, ""unit"": ""maneuver"" }
            ]"));
            var floor2Candidate = new CandidateContext(
                candidateElement: "Punishing Stance",
                minimumPrerequisiteCount: 2);
            var raisedRes = existingIronHeart1.Evaluate(
                PrerequisiteEvaluationContext.FromSubsystem(env, maneuversDef, oneIronHeartState, floor2Candidate));
            Assert.IsFalse(raisedRes.IsSatisfied);
            Assert.AreEqual(1, raisedRes.Clauses.Count);
            Assert.AreEqual("2 Iron Heart maneuvers", raisedRes.Clauses[0].DisplayText);
            Assert.AreEqual("have 1, need 2", raisedRes.Clauses[0].Detail);

            // 3. Non-empty set without subsystem_count appends synthesized floor alongside existing clauses
            var alignOnly = PrerequisiteSet.FromJson(JArray.Parse(@"[{ ""type"": ""alignment"", ""rule"": ""good"" }]"));
            var combinedAlignFloor = alignOnly.Evaluate(
                PrerequisiteEvaluationContext.FromSubsystem(env, maneuversDef, emptyState, martialStanceCandidate));
            Assert.IsFalse(combinedAlignFloor.IsSatisfied);
            Assert.AreEqual(2, combinedAlignFloor.Clauses.Count);
            Assert.AreEqual(ClauseStatus.Met, combinedAlignFloor.Clauses[0].Status);
            Assert.AreEqual(ClauseStatus.Unmet, combinedAlignFloor.Clauses[1].Status);

            // 4. CombineDualPass works cleanly with both synthesized floor and explicit subsystem_count
            var dualFloor = PrerequisiteResult.CombineDualPass(emptyRes, metRes);
            Assert.IsTrue(dualFloor.IsSatisfied);
            Assert.IsFalse(dualFloor.IsIntrinsicallySatisfied);
            Assert.AreEqual(ClauseStatus.ItemDependent, dualFloor.Clauses[0].Status);
            Assert.AreEqual(WarningKind.ItemDependent, dualFloor.ToWarnings()[0].Kind);

            var explicitIntrinsic = existingIronHeart1.Evaluate(
                PrerequisiteEvaluationContext.FromSubsystem(env, maneuversDef, emptyState));
            var explicitEquipped = existingIronHeart1.Evaluate(
                PrerequisiteEvaluationContext.FromSubsystem(env, maneuversDef, oneIronHeartState));
            var dualExplicit = PrerequisiteResult.CombineDualPass(explicitIntrinsic, explicitEquipped);
            Assert.IsTrue(dualExplicit.IsSatisfied);
            Assert.IsFalse(dualExplicit.IsIntrinsicallySatisfied);
            Assert.AreEqual(ClauseStatus.ItemDependent, dualExplicit.Clauses[0].Status);
            Assert.AreEqual(WarningKind.ItemDependent, dualExplicit.ToWarnings()[0].Kind);
        }

        private Character CreateBaseCharacter(
            int str = 10,
            int dex = 10,
            int con = 10,
            int intel = 10,
            int wis = 10,
            int cha = 10,
            string race = "Human",
            string alignment = "True Neutral",
            string[]? classes = null) {
            var c = new Character {
                race = race,
                alignment = alignment,
                classLevels = (classes ?? new[] { "Fighter" }).ToList()
            };
            c.assignedAbilityScores[STR] = str;
            c.assignedAbilityScores[DEX] = dex;
            c.assignedAbilityScores[CON] = con;
            c.assignedAbilityScores[INT] = intel;
            c.assignedAbilityScores[WIS] = wis;
            c.assignedAbilityScores[CHA] = cha;
            return c;
        }

        private PrerequisiteEvaluationContext CreateContext(Character character, CandidateContext? candidate = null) {
            var physical = new PhysicalState(character);
            var dynamic = DynamicState.Derive(physical, catalog);
            return PrerequisiteEvaluationContext.FromState(physical, dynamic, catalog, candidate);
        }
    }
}
