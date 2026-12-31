using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class CharacterSessionFeatTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void GetFeatSlotLevel_DerivesAcquisitionLevel_FromGetFeatSlots() {
            var character = new Character();
            character.race = "human";
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter"); // Level 3

            var session = new CharacterSession(character, catalog);

            Assert.AreEqual(1, session.GetFeatSlotLevel(ProgressionSlotKey.Advancement(1)));
            Assert.AreEqual(1, session.GetFeatSlotLevel(ProgressionSlotKey.Race("human", 1)));
            Assert.AreEqual(1, session.GetFeatSlotLevel(ProgressionSlotKey.Class("Fighter", 1)));
            Assert.AreEqual(2, session.GetFeatSlotLevel(ProgressionSlotKey.Class("Fighter", 2)));
            Assert.AreEqual(3, session.GetFeatSlotLevel(ProgressionSlotKey.Advancement(3)));
            Assert.AreEqual(0, session.GetFeatSlotLevel(ProgressionSlotKey.Class("Wizard", 1)));
        }

        [TestMethod]
        public void ResolveFeatTargetSource_ZeroAdeptClasses_ResolvesToFeats() {
            var character = new Character();
            character.race = "human";
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");

            var session = new CharacterSession(character, catalog);

            // Level 1 slot on Fighter 1: 0 adept classes in classLevels.Take(1) -> "Feats"
            Assert.AreEqual("Feats", session.ResolveFeatTargetSource(ProgressionSlotKey.Advancement(1)));
        }

        [TestMethod]
        public void ResolveFeatTargetSource_SingleAdeptClass_AutoResolvesToThatClass() {
            var character = new Character();
            character.race = "human";
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Crusader");
            character.classLevels.Add("Crusader"); // Level 3

            var session = new CharacterSession(character, catalog);

            // Level 3 slot: classLevels.Take(3) has [Fighter, Crusader, Crusader] -> exactly 1 adept class
            Assert.AreEqual("Crusader", session.ResolveFeatTargetSource(ProgressionSlotKey.Advancement(3)));
        }

        [TestMethod]
        public void ResolveFeatTargetSource_TwoOrMoreAdeptClasses_ResolvesToChosenClass() {
            var character = new Character();
            character.race = "human";
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.classLevels.Add("Crusader");
            character.classLevels.Add("Crusader"); // Level 3

            var session = new CharacterSession(character, catalog);

            // At level 3, Warblade and Crusader both exist.
            // Before choice is set, defaults or returns first eligible adept class
            var slotLvl3 = ProgressionSlotKey.Advancement(3);
            session.SetFeatChoice(slotLvl3, "class", "Warblade");
            Assert.AreEqual("Warblade", session.ResolveFeatTargetSource(slotLvl3));

            session.SetFeatChoice(slotLvl3, "class", "Crusader");
            Assert.AreEqual("Crusader", session.ResolveFeatTargetSource(slotLvl3));
        }

        [TestMethod]
        public void CompositeKeys_PersistedInFeatChoices_WithFullSchemaStability() {
            var character = new Character();
            character.race = "human";
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");

            var session = new CharacterSession(character, catalog);
            var slotLvl1 = ProgressionSlotKey.Advancement(1);

            session.SetFeatChoice(slotLvl1, "class", "Warblade");
            session.SetFeatChoice(slotLvl1, "maneuver", "Steel Wind");

            Assert.AreEqual("Warblade", session.GetFeatChoice(slotLvl1, "class"));
            Assert.AreEqual("Steel Wind", session.GetFeatChoice(slotLvl1, "maneuver"));
            var assignment = session.Character.feats.First(f => f.Slot.Equals(slotLvl1));
            Assert.AreEqual("Warblade", assignment.Choices["class"]);
            Assert.AreEqual("Steel Wind", assignment.Choices["maneuver"]);

            // Round trip via Character serialization
            var json = session.Character.ToJson();
            var restored = new Character((JObject)json);
            var restoredAssignment = restored.feats.First(f => f.Slot.Equals(slotLvl1));
            Assert.AreEqual("Warblade", restoredAssignment.Choices["class"]);
            Assert.AreEqual("Steel Wind", restoredAssignment.Choices["maneuver"]);
        }

        [TestMethod]
        public void LateMulticlass_AdeptIsolation_PreservesEarlierFeatBinding() {
            var character = new Character();
            character.race = "human";
            character.classLevels.Clear();
            character.classLevels.Add("Fighter"); // Level 1

            var session = new CharacterSession(character, catalog);
            var slot1 = ProgressionSlotKey.Advancement(1);

            // At level 1, taking Martial Study binds to "Feats"
            Assert.AreEqual("Feats", session.ResolveFeatTargetSource(slot1));

            // Later multiclassing into Warblade at level 2..6
            for (int i = 1; i <= 5; i++) {
                session.AddLevel();
                session.SetClassLevel(i, "Warblade");
            }

            // Even though the character is now level 6 with 5 Warblade levels:
            // "Level 1" slot had acquisition level 1 -> 0 adept classes at that moment -> STILL "Feats"
            Assert.AreEqual(1, session.GetFeatSlotLevel(slot1));
            Assert.AreEqual("Feats", session.ResolveFeatTargetSource(slot1));

            // "Level 6" slot has acquisition level 6 -> exactly 1 adept class (Warblade) -> "Warblade"
            var slot6 = ProgressionSlotKey.Advancement(6);
            Assert.AreEqual(6, session.GetFeatSlotLevel(slot6));
            Assert.AreEqual("Warblade", session.ResolveFeatTargetSource(slot6));
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStudy_NonAdept_GrantsCapacityAndInitiatorLevelUnderFeats() {
            var character = new Character();
            character.race = "human";
            character.classLevels.Clear();
            character.classLevels.Add("Fighter"); // Level 1 non-adept
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Martial Study"));

            var session = new CharacterSession(character, catalog);

            Assert.AreEqual("Feats", session.ResolveFeatTargetSource(ProgressionSlotKey.Advancement(1)));
            Assert.AreEqual(1, session.GetStatistic("maneuvers known:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("maneuvers readied:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("initiator level:feats").Value);
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStudy_MartialAdept_GrantsKnownCapacityToAdeptClass_WithoutReadiedOrFeatIL() {
            var character = new Character();
            character.race = "human";
            character.classLevels.Clear();
            character.classLevels.Add("Warblade"); // Level 1 adept
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Martial Study"));

            var session = new CharacterSession(character, catalog);

            Assert.AreEqual("Warblade", session.ResolveFeatTargetSource(ProgressionSlotKey.Advancement(1)));
            // Warblade base known at level 1 is 3. With Martial Study (+1), known is 4.
            Assert.AreEqual(4, session.GetStatistic("maneuvers known:warblade").Value);
            // Warblade readied is unchanged (3).
            Assert.AreEqual(3, session.GetStatistic("maneuvers readied:warblade").Value);
            // Warblade IL is unchanged (1).
            Assert.AreEqual(1, session.GetStatistic("initiator level:warblade").Value);

            // Gated modifiers under "Feats" are NOT active for adept
            Assert.AreEqual(0, session.GetStatistic("initiator level:feats").Value);
            Assert.AreEqual(0, session.GetStatistic("maneuvers readied:feats").Value);
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStudy_LateMulticlass_KeepsFeatPoolIsolated() {
            var character = new Character();
            character.race = "human";
            character.classLevels.Clear();
            character.classLevels.Add("Fighter"); // Level 1
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Martial Study"));

            var session = new CharacterSession(character, catalog);

            Assert.AreEqual("Feats", session.ResolveFeatTargetSource(ProgressionSlotKey.Advancement(1)));
            Assert.AreEqual(1, session.GetStatistic("maneuvers known:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("maneuvers readied:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("initiator level:feats").Value);

            // Multiclass into Warblade at level 2
            session.AddLevel();
            session.SetClassLevel(1, "Warblade");

            // At level 2 (Fighter 1 / Warblade 1):
            // Warblade known is base 3 (feat at level 1 did NOT merge into Warblade)
            Assert.AreEqual(3, session.GetStatistic("maneuvers known:warblade").Value);
            Assert.AreEqual(3, session.GetStatistic("maneuvers readied:warblade").Value);

            // Feat maneuvers remain isolated under Feats pool
            Assert.AreEqual(1, session.GetStatistic("maneuvers known:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("maneuvers readied:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("initiator level:feats").Value);
        }

        // Source: Tome of Battle, pp. 32, 52; Player's Handbook, pp. 58-59, 62; dysfunction:skill-feats-same-level
        [TestMethod]
        public void MartialStudy_AcquiredAtLevel1_GrantsClassSkill_ForLevel1AndSubsequentLevels() {
            var character = new Character();
            character.race = "human";
            character.assignedAbilityScores["INT"] = 10;
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Martial Study", new Dictionary<string, string> { ["maneuver"] = "Steel Wind" }));

            var session = new CharacterSession(character, catalog);

            // Balance is not a Fighter class skill by default, but is granted by Martial Study
            Assert.IsTrue(session.IsClassSkill("Balance", 0), "Balance should be class skill at level 1.");
            Assert.IsTrue(session.IsClassSkill("Balance", 1), "Balance should remain class skill at level 2.");

            // Skill points at level 1: Fighter INT 10 gets (2 + 0) * 4 = 8 points
            session.SetSkillRanks("Balance", 0, 4);
            // 4 ranks * 1 pt (class skill) = 4 spent, 8 - 4 = 4 remaining
            Assert.AreEqual(4, session.SkillPointsRemainingAtLevel(0));

            // Rank cap at level 1: max class ranks = 1 + 3 = 4
            Assert.IsFalse(session.TooManyRanks("Balance", 0), "4 ranks should not exceed cap of 4.");

            session.SetSkillRanks("Balance", 0, 5);
            Assert.IsTrue(session.TooManyRanks("Balance", 0), "5 ranks should exceed cap of 4.");
        }

        // Source: Tome of Battle, pp. 32, 52; Player's Handbook, pp. 58-59, 62; dysfunction:skill-feats-same-level
        [TestMethod]
        public void MartialStudy_AcquiredAtLevel3_GrantsClassSkill_StartingAtLevel3_NotPriorLevels() {
            var character = new Character();
            character.race = "human";
            character.assignedAbilityScores["INT"] = 10;
            character.classLevels.Clear();
            character.classLevels.Add("Fighter"); // Level 1
            character.classLevels.Add("Fighter"); // Level 2
            character.classLevels.Add("Fighter"); // Level 3
            character.classLevels.Add("Fighter"); // Level 4
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(3), "Martial Study", new Dictionary<string, string> { ["maneuver"] = "Steel Wind" }));

            var session = new CharacterSession(character, catalog);

            // Level 1 and 2: Balance was not yet granted and is cross-class
            Assert.IsFalse(session.IsClassSkill("Balance", 0), "Balance is cross-class at level 1.");
            Assert.IsFalse(session.IsClassSkill("Balance", 1), "Balance is cross-class at level 2.");

            // Level 3 and 4: Balance is a class skill starting at acquisition level
            Assert.IsTrue(session.IsClassSkill("Balance", 2), "Balance is class skill at level 3.");
            Assert.IsTrue(session.IsClassSkill("Balance", 3), "Balance remains class skill at level 4.");

            // Skill point costs:
            // At level 1 (cross-class): 2 ranks cost 2 * 2 = 4 points. 8 - 4 = 4 remaining.
            session.SetSkillRanks("Balance", 0, 2);
            session.SetSkillRanks("Balance", 2, 2);
            Assert.AreEqual(4, session.SkillPointsRemainingAtLevel(0));

            // At level 3 (class skill): 2 ranks cost 2 * 1 = 2 points. 2 - 2 = 0 remaining.
            Assert.AreEqual(0, session.SkillPointsRemainingAtLevel(2));

            // Rank caps:
            // At level 1: max cross-class ranks = (1 + 3) / 2 = 2. 2 ranks is allowed.
            Assert.IsFalse(session.TooManyRanks("Balance", 0));

            // If 3 ranks at level 1: exceeds cross-class cap of 2
            session.SetSkillRanks("Balance", 0, 3);
            session.SetSkillRanks("Balance", 2, 1);
            Assert.IsTrue(session.TooManyRanks("Balance", 0), "3 ranks at level 1 should exceed cross-class cap of 2.");

            // At level 3: total ranks = 4, max class ranks = 3 + 3 = 6. Not exceeded.
            Assert.IsFalse(session.TooManyRanks("Balance", 2), "Total 4 ranks at level 3 should not exceed class cap of 6.");
        }

        // Source: Tome of Battle, pp. 32, 52; Player's Handbook, pp. 58-59, 62
        [TestMethod]
        public void MartialStudy_MultipleAcquisitions_GrantsRespectiveDisciplineSkills() {
            var character = new Character();
            character.race = "human";
            character.classLevels.Clear();
            character.classLevels.Add("Fighter"); // Level 1
            character.classLevels.Add("Fighter"); // Level 2
            character.classLevels.Add("Fighter"); // Level 3
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Martial Study", new Dictionary<string, string> { ["maneuver"] = "Crusader's Strike" }));
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(3), "Martial Study", new Dictionary<string, string> { ["maneuver"] = "Steel Wind" }));

            var session = new CharacterSession(character, catalog);

            // Level 1: Intimidate is class skill; Balance is cross-class
            Assert.IsTrue(session.IsClassSkill("Intimidate", 0));
            Assert.IsFalse(session.IsClassSkill("Balance", 0));

            // Level 3: Both are class skills
            Assert.IsTrue(session.IsClassSkill("Intimidate", 2));
            Assert.IsTrue(session.IsClassSkill("Balance", 2));
        }

        [TestMethod]
        public void ChoiceDescriptor_JsonSerializationAndDeserialization_RoundTripsAllFields() {
            var desc = new ChoiceDescriptor("class", "Target Class", "CharacterClasses", "Adept", "Feats", "priorChoice");
            var json = (JObject)desc.ToJson();

            Assert.AreEqual("class", (string?)json["id"]);
            Assert.AreEqual("Target Class", (string?)json["label"]);
            Assert.AreEqual("CharacterClasses", (string?)json["domain"]);
            Assert.AreEqual("Adept", (string?)json["filter"]);
            Assert.AreEqual("Feats", (string?)json["fallback"]);
            Assert.AreEqual("priorChoice", (string?)json["dependsOn"]);

            var restored = new ChoiceDescriptor(json);
            Assert.AreEqual("class", restored.Id);
            Assert.AreEqual("Target Class", restored.Label);
            Assert.AreEqual("CharacterClasses", restored.Domain);
            Assert.AreEqual("Adept", restored.Filter);
            Assert.AreEqual("Feats", restored.Fallback);
            Assert.AreEqual("priorChoice", restored.DependsOn);
            Assert.AreEqual(0, restored.MinimumPrerequisiteCount);
        }

        [TestMethod]
        public void ChoiceDescriptor_JsonSerializationAndDeserialization_PreservesMinimumPrerequisiteCountWhenSet_AndOmitsWhenZero() {
            // When MinimumPrerequisiteCount > 0, serialized output includes it and roundtrips
            var descWithCount = new ChoiceDescriptor("stance", "Choose stance", "SubsystemElements", "stance", dependsOn: "class", minimumPrerequisiteCount: 1);
            Assert.AreEqual(1, descWithCount.MinimumPrerequisiteCount);

            var tokenWithCount = (JObject)descWithCount.ToJson();
            Assert.AreEqual(1, (int)tokenWithCount["minimumPrerequisiteCount"]!);
            var restoredFromToken = new ChoiceDescriptor(tokenWithCount);
            Assert.AreEqual(1, restoredFromToken.MinimumPrerequisiteCount);

            // When MinimumPrerequisiteCount == 0 (default), serialized output omits it
            var descDefault = new ChoiceDescriptor("stance", "Choose stance", "SubsystemElements", "stance");
            Assert.AreEqual(0, descDefault.MinimumPrerequisiteCount);

            var tokenDefault = (JObject)descDefault.ToJson();
            Assert.IsNull(tokenDefault["minimumPrerequisiteCount"], "Zero minimumPrerequisiteCount must be omitted from JSON serialization.");
            var restoredFromDefaultToken = new ChoiceDescriptor(tokenDefault);
            Assert.AreEqual(0, restoredFromDefaultToken.MinimumPrerequisiteCount);
        }

        private static SubsystemElement CreateSyntheticClassTargetedFeat(string featName = "Synthetic Adept Feat", string filter = "Adept", string fallback = "Feats") {
            var feat = new SubsystemElement(new JObject(
                new JProperty("name", featName),
                new JProperty("choices", new JArray(
                    new JObject(
                        new JProperty("id", "class"),
                        new JProperty("label", "Target Class"),
                        new JProperty("domain", "CharacterClasses"),
                        new JProperty("filter", filter),
                        new JProperty("fallback", fallback)
                    )
                ))
            ));
            return feat;
        }

        [TestMethod]
        public void ResolveClassChoice_SyntheticFeat_ZeroQualifyingClasses_ResolvesToFallback() {
            var syntheticFeat = CreateSyntheticClassTargetedFeat();
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(slot1, syntheticFeat.Name));

            var session = new CharacterSession(character, fakeCatalog);

            var resolvedChoice = session.ResolveClassChoice(slot1, syntheticFeat.Choices[0]);
            Assert.AreEqual("Feats", resolvedChoice);
            Assert.AreEqual("Feats", session.ResolveFeatTargetSource(slot1));
        }

        [TestMethod]
        public void ResolveClassChoice_SyntheticFeat_SingleQualifyingClass_AutoResolvesToThatClass() {
            var syntheticFeat = CreateSyntheticClassTargetedFeat();
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Crusader");
            character.classLevels.Add("Crusader");
            var slot3 = ProgressionSlotKey.Advancement(3);
            character.feats.Add(new FeatAssignment(slot3, syntheticFeat.Name));

            var session = new CharacterSession(character, fakeCatalog);

            var resolvedChoice = session.ResolveClassChoice(slot3, syntheticFeat.Choices[0]);
            Assert.AreEqual("Crusader", resolvedChoice);
            Assert.AreEqual("Crusader", session.ResolveFeatTargetSource(slot3));
        }

        [TestMethod]
        public void ResolveClassChoice_SyntheticFeat_MultipleQualifyingClasses_ResolvesToChosenClass() {
            var syntheticFeat = CreateSyntheticClassTargetedFeat();
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.classLevels.Add("Crusader");
            character.classLevels.Add("Crusader");
            var slot3 = ProgressionSlotKey.Advancement(3);
            character.feats.Add(new FeatAssignment(slot3, syntheticFeat.Name));

            var session = new CharacterSession(character, fakeCatalog);

            // Default before explicit choice returns first qualifying class
            Assert.AreEqual("Warblade", session.ResolveClassChoice(slot3, syntheticFeat.Choices[0]));

            session.SetFeatChoice(slot3, "class", "Crusader");
            Assert.AreEqual("Crusader", session.ResolveClassChoice(slot3, syntheticFeat.Choices[0]));

            session.SetFeatChoice(slot3, "class", "Warblade");
            Assert.AreEqual("Warblade", session.ResolveClassChoice(slot3, syntheticFeat.Choices[0]));
        }

        [TestMethod]
        public void ResolveClassChoice_SyntheticFeat_TemporalGating_ResolvesBasedOnAcquisitionLevel() {
            var syntheticFeat = CreateSyntheticClassTargetedFeat();
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");   // Level 1
            character.classLevels.Add("Warblade");  // Level 2
            character.classLevels.Add("Crusader");  // Level 3

            var slot1 = ProgressionSlotKey.Advancement(1);
            var slot3 = ProgressionSlotKey.Advancement(3);
            character.feats.Add(new FeatAssignment(slot1, syntheticFeat.Name));
            character.feats.Add(new FeatAssignment(slot3, syntheticFeat.Name));

            var session = new CharacterSession(character, fakeCatalog);

            // Level 1 slot acquired at level 1: 0 adept classes at level 1 -> Feats
            Assert.AreEqual("Feats", session.ResolveClassChoice(slot1, syntheticFeat.Choices[0]));

            // Level 3 slot acquired at level 3: 2 adept classes at level 3
            session.SetFeatChoice(slot3, "class", "Crusader");
            Assert.AreEqual("Crusader", session.ResolveClassChoice(slot3, syntheticFeat.Choices[0]));

            // Slot acquired at level 1 remains Feats regardless of level 3 progression
            Assert.AreEqual("Feats", session.ResolveClassChoice(slot1, syntheticFeat.Choices[0]));
        }

        [TestMethod]
        public void SyntheticFeat_EffectGeneration_AppliesResolvedChoiceWithoutContentLiteracy() {
            var feat = new SubsystemElement(new JObject(
                new JProperty("name", "Synthetic Adept Focus"),
                new JProperty("effects", new JObject(
                    new JProperty("passive", new JArray(
                        new JObject(
                            new JProperty("name", "Synthetic Adept Focus"),
                            new JProperty("flags", new JArray("SyntheticChoice:$"))
                        )
                    ))
                )),
                new JProperty("choices", new JArray(
                    new JObject(
                        new JProperty("id", "class"),
                        new JProperty("label", "Target Class"),
                        new JProperty("domain", "CharacterClasses"),
                        new JProperty("filter", "Adept"),
                        new JProperty("fallback", "Feats")
                    )
                ))
            ));

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[feat.Name] = feat;

            // Character A: Crusader 1 -> auto-resolves to Crusader
            var charA = new Character { race = "human" };
            charA.classLevels.Clear();
            charA.classLevels.Add("Crusader");
            charA.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), feat.Name));
            var sessionA = new CharacterSession(charA, fakeCatalog);
            Assert.IsTrue(sessionA.HasFlag("SyntheticChoice:Crusader"), "Feat effect should have choice resolved to Crusader.");
            Assert.IsFalse(sessionA.HasFlag("SyntheticChoice:Warblade"));

            // Character B: Warblade 1 -> auto-resolves to Warblade
            var charB = new Character { race = "human" };
            charB.classLevels.Clear();
            charB.classLevels.Add("Warblade");
            charB.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), feat.Name));
            var sessionB = new CharacterSession(charB, fakeCatalog);
            Assert.IsTrue(sessionB.HasFlag("SyntheticChoice:Warblade"), "Feat effect should have choice resolved to Warblade.");
            Assert.IsFalse(sessionB.HasFlag("SyntheticChoice:Crusader"));

            // Character C: Fighter 1 -> 0 adept classes -> fallback to Feats
            var charC = new Character { race = "human" };
            charC.classLevels.Clear();
            charC.classLevels.Add("Fighter");
            charC.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), feat.Name));
            var sessionC = new CharacterSession(charC, fakeCatalog);
            Assert.IsTrue(sessionC.HasFlag("SyntheticChoice:Feats"), "Feat effect should have choice resolved to fallback 'Feats'.");
        }

        [TestMethod]
        public void SyntheticFeat_ClassSkillTemplate_ExpandsResolvedChoiceWithoutContentLiteracy() {
            var feat = new SubsystemElement(new JObject(
                new JProperty("name", "Synthetic Skill Feat"),
                new JProperty("class skills", new JArray("${class}")),
                new JProperty("choices", new JArray(
                    new JObject(
                        new JProperty("id", "class"),
                        new JProperty("label", "Target Class"),
                        new JProperty("domain", "CharacterClasses"),
                        new JProperty("filter", "Adept"),
                        new JProperty("fallback", "Feats")
                    )
                ))
            ));

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[feat.Name] = feat;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), feat.Name));

            var session = new CharacterSession(character, fakeCatalog);
            Assert.IsTrue(session.IsClassSkill("Warblade", 0), "Template ${class} should expand to resolved choice 'Warblade'.");
        }

        private static SubsystemElement CreateSyntheticSubsystemMultiChoiceFeat(
            string featName = "Synthetic Subsystem Feat",
            string elementFilter = "maneuver",
            string elementId = "maneuver",
            string elementLabel = "Choose maneuver",
            string template = "${maneuver.discipline.keySkill}")
        {
            return new SubsystemElement(new JObject(
                new JProperty("name", featName),
                new JProperty("subsystems", new JArray("martial_maneuvers")),
                new JProperty("stats", new JArray(
                    new JObject(new JProperty("name", "initiator level:feats")),
                    new JObject(new JProperty("name", "maneuvers known:feats")),
                    new JObject(new JProperty("name", "maneuvers readied:feats")),
                    new JObject(new JProperty("name", "stances known:feats"))
                )),
                new JProperty("effects", new JObject(
                    new JProperty("passive", new JArray(
                        new JObject(
                            new JProperty("name", featName),
                            new JProperty("slots", new JArray(
                                new JObject(
                                    new JProperty("subsystem", "martial_maneuvers"),
                                    new JProperty("slot_group", "maneuvers"),
                                    new JProperty("element", $"${{{elementId}}}"),
                                    new JProperty("source", "${class}")
                                )
                            )),
                            new JProperty("modifiers", new JArray(
                                new JObject(
                                    new JProperty("affects", "maneuvers known:${class}"),
                                    new JProperty("mod", new JObject(
                                        new JProperty("type", "untyped"),
                                        new JProperty("amounts", new JArray(new JObject(new JProperty("fixed", 1))))
                                    ))
                                ),
                                new JObject(
                                    new JProperty("affects", "initiator level:feats"),
                                    new JProperty("active", new JObject(new JProperty("choice", "Feats"))),
                                    new JProperty("mod", new JObject(
                                        new JProperty("type", "internal"),
                                        new JProperty("amounts", new JArray(new JObject(
                                            new JProperty("largest", new JArray(
                                                new JObject(new JProperty("fixed", 1)),
                                                new JObject(new JProperty("multiply", new JObject(
                                                    new JProperty("variable", new JObject(new JProperty("stat value", "character level"))),
                                                    new JProperty("scalar", 0.5)
                                                )))
                                            ))
                                        )))
                                    ))
                                )
                            ))
                        )
                    ))
                )),
                new JProperty("class skills", new JArray(template)),
                new JProperty("choices", new JArray(
                    new JObject(
                        new JProperty("id", "class"),
                        new JProperty("label", "Target Class"),
                        new JProperty("domain", "CharacterClasses"),
                        new JProperty("filter", "adept"),
                        new JProperty("fallback", "Feats")
                    ),
                    new JObject(
                        new JProperty("id", elementId),
                        new JProperty("label", elementLabel),
                        new JProperty("domain", "SubsystemElements"),
                        new JProperty("filter", elementFilter),
                        new JProperty("dependsOn", "class")
                    )
                ))
            ));
        }

        [TestMethod]
        public void SyntheticMultiChoiceFeat_TargetClassAndSubsystemElement_ResolvesChoicesAndExpandsTemplate() {
            var syntheticFeat = CreateSyntheticSubsystemMultiChoiceFeat();
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(slot1, syntheticFeat.Name, new Dictionary<string, string> { ["maneuver"] = "Steel Wind" }));

            var session = new CharacterSession(character, fakeCatalog);

            // 1. Target class auto-resolves to Warblade
            Assert.AreEqual("Warblade", session.ResolveClassChoice(slot1, syntheticFeat.Choices[0]));
            Assert.AreEqual("Warblade", session.ResolveFeatChoice(slot1, syntheticFeat.Choices[0]));

            // 1b. Maneuver choice resolves to SubsystemElement object
            var resolvedManeuver = session.ResolveFeatChoice(slot1, syntheticFeat.Choices[1]);
            Assert.IsInstanceOfType(resolvedManeuver, typeof(SubsystemElement));
            Assert.AreEqual("Steel Wind", ((SubsystemElement)resolvedManeuver).Name);

            // 2. Class skill template ${maneuver.discipline.keySkill} resolves to Balance (Iron Heart key skill)
            Assert.IsTrue(session.IsClassSkill("Balance", 0), "Template should expand key skill of chosen maneuver to 'Balance'.");

            // 3. Modifier maneuvers known:${class} resolves to maneuvers known:warblade
            Assert.AreEqual(4, session.GetStatValue("maneuvers known:warblade", 0)); // base 3 + 1 from synthetic feat
        }

        [TestMethod]
        public void SyntheticMultiChoiceFeat_SlotProjection_ProjectsIntoSubsystemAsLockedSlot() {
            var syntheticFeat = CreateSyntheticSubsystemMultiChoiceFeat();
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(slot1, syntheticFeat.Name, new Dictionary<string, string> { ["maneuver"] = "Steel Wind" }));

            var session = new CharacterSession(character, fakeCatalog);

            var warbladeSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            var featSlot = warbladeSlots.FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(featSlot, "Synthetic feat should project into Warblade known slots as a feat-bound slot.");
            Assert.AreEqual("Steel Wind", featSlot.Element);
            Assert.AreEqual(slot1, featSlot.GrantSlot);

            // Attempting to overwrite or clear feat-bound slot throws InvalidOperationException
            int slotIndex = warbladeSlots.ToList().IndexOf(featSlot);
            Assert.ThrowsException<InvalidOperationException>(() => {
                session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "unreadied"), new SubsystemTarget(slotIndex: slotIndex, element: "Stone Bones", source: "Warblade"));
            });
        }

        [TestMethod]
        public void SyntheticMultiChoiceFeat_NonAdept_ProjectsIntoFeatsPool_AsLockedSlot() {
            var syntheticFeat = CreateSyntheticSubsystemMultiChoiceFeat();
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(slot1, syntheticFeat.Name, new Dictionary<string, string> { ["maneuver"] = "Moment of Perfect Mind" }));

            var session = new CharacterSession(character, fakeCatalog);

            var featSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Feats");
            var featSlot = featSlots.FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(featSlot, "Synthetic feat on non-adept should project into Feats pool.");
            Assert.AreEqual("Moment of Perfect Mind", featSlot.Element);
            Assert.AreEqual(slot1, featSlot.GrantSlot);
        }

        [TestMethod]
        public void SyntheticMultiChoiceFeat_DependentLevelGating_ValidatesMaxManeuverLevelAgainstTargetClass() {
            var syntheticFeat = CreateSyntheticSubsystemMultiChoiceFeat();
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            // Character 1: Level 1 Fighter (non-adept: IL 1 -> Max Maneuver Level 1)
            var char1 = new Character { race = "human" };
            char1.classLevels.Clear();
            char1.classLevels.Add("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            char1.feats.Add(new FeatAssignment(slot1, syntheticFeat.Name));

            var session1 = new CharacterSession(char1, fakeCatalog);
            var desc = syntheticFeat.Choices[1]; // SubsystemElements choice

            // Level 1 maneuver: valid
            var validWarnings = session1.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Steel Wind",
                slot: slot1,
                targetSource: "Feats",
                descriptor: desc
            ));
            Assert.AreEqual(0, validWarnings.Count, "Level 1 maneuver should have 0 warnings for Feats at level 1.");

            // Level 2 maneuver (Mountain Hammer, level 2 Stone Dragon): exceeds max maneuver level 1 for Feats
            var invalidWarnings = session1.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Mountain Hammer",
                slot: slot1,
                targetSource: "Feats",
                descriptor: desc
            ));
            Assert.IsTrue(invalidWarnings.Count > 0);
            StringAssert.Contains(invalidWarnings[0].Message, "exceeds maximum maneuver level 1 for Feats");

            // Character 2: Level 3 Warblade (IL 3 -> Max Maneuver Level 2)
            var char2 = new Character { race = "human" };
            char2.classLevels.Clear();
            char2.classLevels.Add("Warblade");
            char2.classLevels.Add("Warblade");
            char2.classLevels.Add("Warblade");
            var slot3 = ProgressionSlotKey.Advancement(3);
            char2.feats.Add(new FeatAssignment(slot3, syntheticFeat.Name));

            var session2 = new CharacterSession(char2, fakeCatalog);

            // Mountain Hammer is valid for Warblade at level 3
            var warbladeWarnings = session2.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Mountain Hammer",
                slot: slot3,
                targetSource: "Warblade",
                descriptor: desc
            ));
            Assert.AreEqual(0, warbladeWarnings.Count, "Level 2 maneuver should have 0 warnings for Warblade at level 3.");
        }

        [TestMethod]
        public void ChoiceDescriptor_IsImmutable_HasNoParameterlessConstructor() {
            var type = typeof(ChoiceDescriptor);

            // 1. No parameterless constructor
            var defaultCtor = type.GetConstructor(Type.EmptyTypes);
            Assert.IsNull(defaultCtor, "ChoiceDescriptor must not have a public parameterless constructor.");

            // 2. All properties must be get-only (no public setter)
            var properties = type.GetProperties();
            Assert.IsTrue(properties.Length > 0, "ChoiceDescriptor should have properties.");
            foreach (var prop in properties) {
                Assert.IsNull(prop.GetSetMethod(), $"Property {prop.Name} must be get-only (no public setter).");
            }
        }

        [TestMethod]
        public void Recalculate_FeatWithGenericNonClassChoices_PassesChoicesToFeatEffects() {
            var syntheticFeat = new SubsystemElement(new JObject(
                new JProperty("name", "Synthetic Weapon Focus"),
                new JProperty("effects", new JObject(
                    new JProperty("passive", new JArray(
                        new JObject(
                            new JProperty("name", "Synthetic Weapon Focus"),
                            new JProperty("modifiers", new JArray(
                                new JObject(
                                    new JProperty("affects", "attack bonus:$"),
                                    new JProperty("mod", new JObject(
                                        new JProperty("type", "untyped"),
                                        new JProperty("amounts", new JArray(new JObject(new JProperty("fixed", 1))))
                                    ))
                                )
                            ))
                        )
                    ))
                )),
                new JProperty("choices", new JArray(
                    new JObject(
                        new JProperty("id", "weapon"),
                        new JProperty("label", "Choose weapon"),
                        new JProperty("domain", "Weapons")
                    )
                )),
                new JProperty("stats", new JArray(
                    new JObject(new JProperty("name", "attack bonus:Longsword"))
                ))
            ));

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(slot1, syntheticFeat.Name, new Dictionary<string, string> { ["weapon"] = "Longsword" }));

            var session = new CharacterSession(character, fakeCatalog);
            // Verify that the effect was generated with the choice 'Longsword' applied to $
            var stat = session.GetStatistic("attack bonus:Longsword");
            Assert.IsNotNull(stat, "Modifier for attack bonus:Longsword should be generated from generic feat choice.");
            Assert.AreEqual(1, stat.Value, "Attack bonus for chosen weapon should be 1.");
        }

        [TestMethod]
        public void BonusFeat_SwapToClassWithoutBonusFeat_RetainsInMemory_DoesNotProject_DoesNotSerialize() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.assignedAbilityScores["CON"] = 10;
            character.rolledHitDice.Add(10);
            var fighter1Slot = ProgressionSlotKey.Class("Fighter", 1);
            character.feats.Add(new FeatAssignment(fighter1Slot, "Toughness"));

            var session = new CharacterSession(character, catalog);
            // Fighter base HP = 10 (d10), Toughness = +3 -> 13 HP
            Assert.AreEqual(13, session.GetStatistic(Constants.MAX_HP).Value);
            Assert.AreEqual("Toughness", session.GetFeat(fighter1Slot));

            // Swap class from Fighter to Crusader
            session.SetClassLevel(0, "Crusader");

            // 1. Not projected: Crusader base HP is 10 (d10), no Toughness
            Assert.AreEqual(10, session.GetStatistic(Constants.MAX_HP).Value);
            Assert.IsFalse(session.Character.feats.Any(f => f.Slot.Equals(fighter1Slot)), "Inactive feat slot should not be in Character.feats");

            // 2. Retained in memory
            Assert.AreEqual("Toughness", session.GetRememberedFeats()[fighter1Slot].Feat);

            // 3. Not serialized
            var json = (JObject)session.Character.ToJson();
            var featsJson = json.GetRequiredArray("feats");
            Assert.IsFalse(featsJson.Any(t => string.Equals((string?)t["slot"]?["source"], "Fighter", StringComparison.OrdinalIgnoreCase)), "Inactive feat slot must not be serialized when saving");

            // 4. Restored when swapping back to Fighter
            session.SetClassLevel(0, "Fighter");
            Assert.AreEqual(13, session.GetStatistic(Constants.MAX_HP).Value);
            Assert.IsTrue(session.Character.feats.Any(f => f.Slot.Equals(fighter1Slot)));
            Assert.AreEqual("Toughness", session.GetFeat(fighter1Slot));
            Assert.IsFalse(session.GetRememberedFeats().ContainsKey(fighter1Slot));
        }

        [TestMethod]
        public void BonusFeat_WithFeatChoices_SwapClass_RetainsChoicesInMemory_DoesNotSerialize_RestoresOnSwapBack() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var fighter1Slot = ProgressionSlotKey.Class("Fighter", 1);
            character.feats.Add(new FeatAssignment(fighter1Slot, "Weapon Focus", new Dictionary<string, string> { [""] = "Longsword", ["weapon"] = "Longsword" }));

            var session = new CharacterSession(character, catalog);
            Assert.AreEqual("Longsword", session.GetFeatChoice(fighter1Slot, "weapon"));

            // Swap to Crusader
            session.SetClassLevel(0, "Crusader");

            Assert.IsFalse(session.Character.feats.Any(f => f.Slot.Equals(fighter1Slot)));
            Assert.AreEqual("Weapon Focus", session.GetRememberedFeats()[fighter1Slot].Feat);
            Assert.AreEqual("Longsword", session.GetRememberedFeats()[fighter1Slot].Choices["weapon"]);

            var json = (JObject)session.Character.ToJson();
            var featsJson = json.GetRequiredArray("feats");
            Assert.IsFalse(featsJson.Any(t => string.Equals((string?)t["slot"]?["source"], "Fighter", StringComparison.OrdinalIgnoreCase)));
            Assert.IsNull(json["feat choices"]);

            // Swap back to Fighter
            session.SetClassLevel(0, "Fighter");
            Assert.AreEqual("Weapon Focus", session.GetFeat(fighter1Slot));
            Assert.AreEqual("Longsword", session.GetFeatChoice(fighter1Slot, "weapon"));
            Assert.IsFalse(session.GetRememberedFeats().ContainsKey(fighter1Slot));
        }

        [TestMethod]
        public void BonusFeat_ActiveClearing_ClearsMemorySoItDoesNotResurrect() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var fighter1Slot = ProgressionSlotKey.Class("Fighter", 1);
            character.feats.Add(new FeatAssignment(fighter1Slot, "Toughness"));

            var session = new CharacterSession(character, catalog);
            session.SetClassLevel(0, "Crusader");
            Assert.AreEqual("Toughness", session.GetRememberedFeats()[fighter1Slot].Feat);

            session.SetClassLevel(0, "Fighter");
            Assert.AreEqual("Toughness", session.GetFeat(fighter1Slot));

            // Explicitly clear the selection while active
            session.ClearFeat(fighter1Slot);
            Assert.IsFalse(session.GetRememberedFeats().ContainsKey(fighter1Slot));

            // Swap to Crusader and back to Fighter -> should remain unselected, not resurrect Toughness
            session.SetClassLevel(0, "Crusader");
            session.SetClassLevel(0, "Fighter");
            Assert.IsFalse(session.Character.feats.Any(f => f.Slot.Equals(fighter1Slot) && !string.IsNullOrEmpty(f.Feat)));
            Assert.IsFalse(session.GetRememberedFeats().ContainsKey(fighter1Slot));
        }

        [TestMethod]
        public void RacialBonusFeat_SwapRace_RetainsInMemory_DoesNotProject_RestoresOnSwapBack() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Crusader");
            character.assignedAbilityScores["CON"] = 10;
            character.rolledHitDice.Add(10);
            var humanSlot = ProgressionSlotKey.Race("human", 1);
            character.feats.Add(new FeatAssignment(humanSlot, "Toughness"));

            var session = new CharacterSession(character, catalog);
            Assert.AreEqual(13, session.GetStatistic(Constants.MAX_HP).Value);

            session.SetIdentity("", "", "", "elf");
            // Elf has -2 racial CON penalty (CON 8 -> -1 mod), and no Toughness -> 9 HP
            Assert.AreEqual(9, session.GetStatistic(Constants.MAX_HP).Value);
            Assert.IsFalse(session.Character.feats.Any(f => f.Slot.Equals(humanSlot)));
            Assert.AreEqual("Toughness", session.GetRememberedFeats()[humanSlot].Feat);

            var json = (JObject)session.Character.ToJson();
            var featsJson = json.GetRequiredArray("feats");
            Assert.IsFalse(featsJson.Any(t => string.Equals((string?)t["slot"]?["source"], "human", StringComparison.OrdinalIgnoreCase)));

            session.SetIdentity("", "", "", "human");
            Assert.AreEqual(13, session.GetStatistic(Constants.MAX_HP).Value);
            Assert.AreEqual("Toughness", session.GetFeat(humanSlot));
        }

        [TestMethod]
        public void MartialStudy_InBonusFeatSlot_SwapClass_DeactivatesSubsystemAndRestores() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var fighter1Slot = ProgressionSlotKey.Class("Fighter", 1);
            character.feats.Add(new FeatAssignment(fighter1Slot, "Martial Study", new Dictionary<string, string> {
                ["class"] = "Feats",
                ["maneuver"] = "Steel Wind"
            }));

            var session = new CharacterSession(character, catalog);
            Assert.AreEqual(1, session.GetStatistic("maneuvers known:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("initiator level:feats").Value);

            // Swap Fighter to Crusader
            session.SetClassLevel(0, "Crusader");
            Assert.AreEqual(0, session.GetStatistic("maneuvers known:feats").Value);
            Assert.AreEqual(0, session.GetStatistic("initiator level:feats").Value);
            Assert.IsFalse(session.Character.feats.Any(f => f.Slot.Equals(fighter1Slot)));
            Assert.AreEqual("Martial Study", session.GetRememberedFeats()[fighter1Slot].Feat);
            Assert.AreEqual("Steel Wind", session.GetRememberedFeats()[fighter1Slot].Choices["maneuver"]);

            // Swap back to Fighter
            session.SetClassLevel(0, "Fighter");
            Assert.AreEqual(1, session.GetStatistic("maneuvers known:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("initiator level:feats").Value);
            Assert.AreEqual("Martial Study", session.GetFeat(fighter1Slot));
            Assert.AreEqual("Steel Wind", session.GetFeatChoice(fighter1Slot, "maneuver"));
        }

        [TestMethod]
        public void LevelDecrease_StashesHigherLevelFeats_RestoresOnLevelIncrease() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter"); // Level 3: has Level 1, Fighter 1, Fighter 2, Level 3
            var f1 = ProgressionSlotKey.Class("Fighter", 1);
            var f2 = ProgressionSlotKey.Class("Fighter", 2);
            var l3 = ProgressionSlotKey.Advancement(3);
            character.feats.Add(new FeatAssignment(f1, "Toughness"));
            character.feats.Add(new FeatAssignment(f2, "Power Attack"));
            character.feats.Add(new FeatAssignment(l3, "Iron Will"));

            var session = new CharacterSession(character, catalog);
            Assert.IsTrue(session.Character.feats.Any(f => f.Slot.Equals(f2)));
            Assert.IsTrue(session.Character.feats.Any(f => f.Slot.Equals(l3)));

            // Level down to level 1 (remove levels 2 and 3)
            session.RemoveLastLevel();
            session.RemoveLastLevel();

            Assert.IsTrue(session.Character.feats.Any(f => f.Slot.Equals(f1)));
            Assert.IsFalse(session.Character.feats.Any(f => f.Slot.Equals(f2)));
            Assert.IsFalse(session.Character.feats.Any(f => f.Slot.Equals(l3)));
            Assert.AreEqual("Power Attack", session.GetRememberedFeats()[f2].Feat);
            Assert.AreEqual("Iron Will", session.GetRememberedFeats()[l3].Feat);

            // Level back up to level 3
            session.AddLevel();
            session.SetClassLevel(1, "Fighter");
            session.AddLevel();
            session.SetClassLevel(2, "Fighter");

            Assert.IsTrue(session.Character.feats.Any(f => f.Slot.Equals(f2)));
            Assert.IsTrue(session.Character.feats.Any(f => f.Slot.Equals(l3)));
            Assert.AreEqual("Power Attack", session.GetFeat(f2));
            Assert.AreEqual("Iron Will", session.GetFeat(l3));
            Assert.IsFalse(session.GetRememberedFeats().ContainsKey(f2));
            Assert.IsFalse(session.GetRememberedFeats().ContainsKey(l3));
        }

        // Source: Tome of Battle pp. 39, 52; ADR-0017
        [TestMethod]
        public void ValidateProgressionChoice_Level1SlotOnLevel10NonAdept_EmitsWarningWhenManeuverExceedsLevel1Gate() {
            var martialStudyDef = catalog.GetFeat("Martial Study");
            var desc = martialStudyDef.Choices.First(c => c.Id == "maneuver");

            // Level 10 pure Fighter (non-adept)
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 10; i++) character.classLevels.Add("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(slot1, "Martial Study"));

            var session = new CharacterSession(character, catalog);

            // Candidate maneuver level 1 (Steel Wind): valid at level 1
            var validWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Steel Wind",
                slot: slot1,
                targetSource: "Feats",
                descriptor: desc
            ));
            Assert.AreEqual(0, validWarnings.Count, "Level 1 maneuver must have 0 warnings for Level 1 slot.");

            // Candidate maneuver level 2 (Mountain Hammer): exceeds Level 1 acquisition gate (max level 1)
            var invalidWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Mountain Hammer",
                slot: slot1,
                targetSource: "Feats",
                descriptor: desc
            ));
            Assert.IsTrue(invalidWarnings.Count > 0, "Level 2 maneuver must emit warning for Level 1 slot on Level 10 character.");
            StringAssert.Contains(invalidWarnings[0].Message, "exceeds maximum maneuver level 1 for Feats");

            // On the same Level 10 character, a Level 6 slot has IL 3 -> max level 2
            var slot6 = ProgressionSlotKey.Advancement(6);
            character.feats.Add(new FeatAssignment(slot6, "Martial Study"));
            var validLvl6Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Mountain Hammer",
                slot: slot6,
                targetSource: "Feats",
                descriptor: desc
            ));
            Assert.AreEqual(0, validLvl6Warnings.Count, "Level 2 maneuver is valid for Level 6 slot (IL 3).");

            // Level 3 maneuver (Iron Heart Surge) exceeds Level 6 gate (max level 2) even though character level 10 IL is 5
            var invalidLvl6Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Iron Heart Surge",
                slot: slot6,
                targetSource: "Feats",
                descriptor: desc
            ));
            Assert.IsTrue(invalidLvl6Warnings.Count > 0, "Level 3 maneuver must emit warning for Level 6 slot.");
            StringAssert.Contains(invalidLvl6Warnings[0].Message, "exceeds maximum maneuver level 2 for Feats");
        }

        // Source: Tome of Battle pp. 39, 52; ADR-0017
        [TestMethod]
        public void ValidateProgressionChoice_Level1SlotOnLevel10MartialAdept_EmitsWarningWhenExceedingAcquisitionLevelGate() {
            var martialStudyDef = catalog.GetFeat("Martial Study");
            var desc = martialStudyDef.Choices.First(c => c.Id == "maneuver");

            // Level 10 pure Warblade
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 10; i++) character.classLevels.Add("Warblade");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(slot1, "Martial Study"));

            var session = new CharacterSession(character, catalog);

            // Candidate maneuver level 1: valid for Level 1 slot
            var validWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Steel Wind",
                slot: slot1,
                targetSource: "Warblade",
                descriptor: desc
            ));
            Assert.AreEqual(0, validWarnings.Count, "Level 1 maneuver must have 0 warnings for Level 1 Warblade slot.");

            // Candidate maneuver level 2 (Mountain Hammer): exceeds Level 1 Warblade gate (IL 1 -> max level 1)
            var invalidWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Mountain Hammer",
                slot: slot1,
                targetSource: "Warblade",
                descriptor: desc
            ));
            Assert.IsTrue(invalidWarnings.Count > 0, "Level 2 maneuver must emit warning for Level 1 slot on Level 10 Warblade.");
            StringAssert.Contains(invalidWarnings[0].Message, "exceeds maximum maneuver level 1 for Warblade");

            // Level 3 slot has Warblade IL 3 -> max level 2
            var slot3 = ProgressionSlotKey.Advancement(3);
            character.feats.Add(new FeatAssignment(slot3, "Martial Study"));
            var validLvl3 = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Mountain Hammer",
                slot: slot3,
                targetSource: "Warblade",
                descriptor: desc
            ));
            Assert.AreEqual(0, validLvl3.Count, "Level 2 maneuver is valid for Level 3 Warblade slot.");

            var invalidLvl3 = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Iron Heart Surge",
                slot: slot3,
                targetSource: "Warblade",
                descriptor: desc
            ));
            Assert.IsTrue(invalidLvl3.Count > 0, "Level 3 maneuver must emit warning for Level 3 Warblade slot (max level 2).");
            StringAssert.Contains(invalidLvl3[0].Message, "exceeds maximum maneuver level 2 for Warblade");
        }

        // Source: Tome of Battle pp. 39, 52; ADR-0017
        [TestMethod]
        public void ValidateProgressionChoice_MulticlassAdept_EvaluatesInitiatorLevelAndSourceAsOfAcquisitionLevel() {
            var martialStudyDef = catalog.GetFeat("Martial Study");
            var desc = martialStudyDef.Choices.First(c => c.Id == "maneuver");

            // Multiclass: 4 levels Fighter, then 1 level Warblade, then 5 levels Fighter (total level 10)
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 4; i++) character.classLevels.Add("Fighter");
            character.classLevels.Add("Warblade"); // Level 5
            for (int i = 0; i < 5; i++) character.classLevels.Add("Fighter"); // Levels 6..10

            var session = new CharacterSession(character, catalog);

            // Level 1 slot (Fighter 1): non-adept, source resolves to "Feats", IL 1 -> max level 1
            var slot1 = ProgressionSlotKey.Advancement(1);
            var lvl1Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Mountain Hammer",
                slot: slot1,
                targetSource: "Feats",
                descriptor: desc
            ));
            Assert.IsTrue(lvl1Warnings.Count > 0, "Level 2 maneuver must emit warning for Level 1 slot on multiclass character.");
            StringAssert.Contains(lvl1Warnings[0].Message, "exceeds maximum maneuver level 1 for Feats");

            // Level 6 slot (after gaining Warblade at level 5): Warblade IL is 1 + (4/2) = 3 -> max level 2
            // Candidate level 2 (Mountain Hammer) is valid for Warblade
            var slot6 = ProgressionSlotKey.Advancement(6);
            var lvl6Valid = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Mountain Hammer",
                slot: slot6,
                targetSource: "Warblade",
                descriptor: desc
            ));
            Assert.AreEqual(0, lvl6Valid.Count, "Level 2 maneuver is valid for Level 6 Warblade slot with IL 3.");

            // Candidate level 3 (Iron Heart Surge) exceeds Warblade max level 2 at level 6
            var lvl6Invalid = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Iron Heart Surge",
                slot: slot6,
                targetSource: "Warblade",
                descriptor: desc
            ));
            Assert.IsTrue(lvl6Invalid.Count > 0, "Level 3 maneuver must emit warning for Level 6 Warblade slot.");
            StringAssert.Contains(lvl6Invalid[0].Message, "exceeds maximum maneuver level 2 for Warblade");
        }

        // Source: Tome of Battle pp. 39, 44; ADR-0017
        [TestMethod]
        public void ValidateProgressionChoice_DisciplinePrerequisites_EnforcedAsOfAcquisitionLevel() {
            var martialStanceDef = catalog.GetFeat("Martial Stance");
            var stanceDesc = martialStanceDef.Choices.First(c => c.Id == "stance");

            // Multiclass: Level 1 Fighter, Level 2 Crusader, Levels 3..10 Fighter
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Crusader");
            for (int i = 0; i < 8; i++) character.classLevels.Add("Fighter");

            // Crusader learned a Devoted Spirit maneuver at level 2
            var crusaderState = new SubsystemState();
            crusaderState.Slots["maneuvers"] = new List<SubsystemSlot> {
                new SubsystemSlot("Crusader's Strike", "unreadied", "Crusader") // Devoted Spirit
            };
            character.Subsystems["martial_maneuvers"] = crusaderState;

            var session = new CharacterSession(character, catalog);

            // Level 1 slot (Fighter 1): Crusader not yet taken, Devoted Spirit known = 0
            // Martial Stance for Martial Spirit (Devoted Spirit stance, requires 1 Devoted Spirit maneuver)
            var slot1 = ProgressionSlotKey.Advancement(1);
            var lvl1Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: slot1,
                targetSource: "Feats",
                descriptor: stanceDesc
            ));
            Assert.IsTrue(lvl1Warnings.Count > 0, "Level 1 slot must fail Devoted Spirit prerequisite since Crusader was not yet taken.");
            StringAssert.Contains(lvl1Warnings[0].Message, "Requires 1 Devoted Spirit maneuver (have 0, need 1)");

            // Level 3 slot (Fighter 1 / Crusader 1 / Fighter 1): Crusader was taken at level 2 -> Devoted Spirit known = 1
            var slot3 = ProgressionSlotKey.Advancement(3);
            var lvl3Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: slot3,
                targetSource: "Feats",
                descriptor: stanceDesc
            ));
            Assert.AreEqual(0, lvl3Warnings.Count, "Level 3 slot satisfies Devoted Spirit prerequisite from Level 2 Crusader grant.");
        }

        // Source: Tome of Battle pp. 39, 44; ADR-0017
        [TestMethod]
        public void ValidateProgressionChoice_AdeptClassSlots_TrimmedToCapacityAtAcquisitionLevel_ForDisciplinePrereqs() {
            var martialStanceDef = catalog.GetFeat("Martial Stance");
            var stanceDesc = martialStanceDef.Choices.First(c => c.Id == "stance");

            // Level 10 Warblade (has 9 maneuver slots total, but only 3 at Level 1)
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 10; i++) character.classLevels.Add("Warblade");

            // Slots 0..2 are Iron Heart maneuvers; Slot 3 (learned at later level) is Devoted Spirit
            var warbladeState = new SubsystemState();
            warbladeState.Slots["maneuvers"] = new List<SubsystemSlot> {
                new SubsystemSlot("Steel Wind", "unreadied", "Warblade"),      // Iron Heart (Slot 0)
                new SubsystemSlot("Steely Strike", "unreadied", "Warblade"),   // Iron Heart (Slot 1)
                new SubsystemSlot("Disarming Strike", "unreadied", "Warblade"),// Iron Heart (Slot 2)
                new SubsystemSlot("Crusader's Strike", "unreadied", "Warblade")// Devoted Spirit (Slot 3 - beyond Level 1 capacity)
            };
            character.Subsystems["martial_maneuvers"] = warbladeState;

            var session = new CharacterSession(character, catalog);

            // Level 1 slot: Warblade Level 1 capacity is 3. Slot 3 is pruned in the Level 1 snapshot.
            // Devoted Spirit maneuvers known at Level 1 is 0.
            var slot1 = ProgressionSlotKey.Advancement(1);
            var lvl1Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: slot1,
                targetSource: "Warblade",
                descriptor: stanceDesc
            ));
            Assert.IsTrue(lvl1Warnings.Count > 0, "Level 1 slot must prune maneuvers beyond Level 1 capacity (Slot 3) so Devoted Spirit prereq is unmet.");
            StringAssert.Contains(lvl1Warnings[0].Message, "Requires 1 Devoted Spirit maneuver (have 0, need 1)");

            // Level 9 slot: Warblade Level 9 capacity is 8. Slot 3 is within capacity.
            var slot9 = ProgressionSlotKey.Advancement(9);
            var lvl9Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: slot9,
                targetSource: "Warblade",
                descriptor: stanceDesc
            ));
            Assert.AreEqual(0, lvl9Warnings.Count, "Level 9 slot retains Slot 3 so Devoted Spirit prereq is satisfied.");
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void ValidateProgressionChoice_MartialStance_RequiresOneManeuverInDisciplineViaChoiceDescriptorMinimumPrereqCount() {
            var martialStance = catalog.GetFeat("Martial Stance");
            Assert.IsNotNull(martialStance);
            var stanceDescriptor = martialStance.Choices.FirstOrDefault(c => c.Id == "stance");
            Assert.IsNotNull(stanceDescriptor);
            Assert.AreEqual(1, stanceDescriptor.MinimumPrerequisiteCount, "Martial Stance descriptor in feats.json must declare minimumPrerequisiteCount: 1.");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");

            var session = new CharacterSession(character, catalog);
            var slot1 = ProgressionSlotKey.Advancement(1);

            // 1. With Martial Stance descriptor (minimumPrerequisiteCount = 1), selecting a 0-prereq stance (e.g. Martial Spirit)
            // with 0 Devoted Spirit maneuvers known emits a prerequisite warning.
            var warningsWithMinimum = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: slot1,
                targetSource: "Feats",
                descriptor: stanceDescriptor
            ));
            Assert.AreEqual(1, warningsWithMinimum.Count);
            Assert.AreEqual(ValidationCategory.Prerequisite, warningsWithMinimum[0].Category);
            StringAssert.Contains(warningsWithMinimum[0].Message, "Requires 1 Devoted Spirit maneuver (have 0, need 1)");

            // 2. Data-driven: With a descriptor that has minimumPrerequisiteCount = 0 (or null), selecting Martial Spirit
            // does NOT emit a prerequisite warning because Martial Spirit has intrinsic prerequisiteCount = 0.
            var zeroPrereqDescriptor = new ChoiceDescriptor("stance", "Choose stance", "SubsystemElements", "stance", minimumPrerequisiteCount: 0);
            var warningsWithoutMinimum = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: slot1,
                targetSource: "Feats",
                descriptor: zeroPrereqDescriptor
            ));
            Assert.AreEqual(0, warningsWithoutMinimum.Count, "0-minimum descriptor must not impose stance prerequisite threshold when element has 0 prereqs.");
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void ValidateProgressionChoice_InFlightOverlay_LiveSession_SatisfiesPeerPrerequisites() {
            var martialStance = catalog.GetFeat("Martial Stance");
            var stanceDescriptor = martialStance.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var humanSlot = ProgressionSlotKey.Race("human", 1);
            var lvl1Slot = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(humanSlot, "Martial Study"));
            character.feats.Add(new FeatAssignment(lvl1Slot, "Martial Stance"));

            var session = new CharacterSession(character, catalog);

            // 1. Without in-flight choices, Flame's Blessing in Level 1 has 0 Desert Wind maneuvers known -> warning
            var warningsWithout = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor
            ));
            Assert.AreEqual(1, warningsWithout.Count);
            Assert.AreEqual(ValidationCategory.Prerequisite, warningsWithout[0].Category);
            StringAssert.Contains(warningsWithout[0].Message, "Requires 1 Desert Wind maneuver (have 0, need 1)");

            // 2. With in-flight CurrentChoices containing Burning Blade for Human slot, Flame's Blessing in Level 1 satisfies prerequisite
            var inFlightAssignments = new List<FeatAssignment> {
                new FeatAssignment(humanSlot, "Martial Study", new Dictionary<string, string> { ["maneuver"] = "Burning Blade" }),
                new FeatAssignment(lvl1Slot, "Martial Stance", new Dictionary<string, string> { ["stance"] = "Flame's Blessing" })
            };
            var warningsWith = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor,
                overlayAssignments: inFlightAssignments
            ));
            Assert.AreEqual(0, warningsWith.Count, "In-flight peer choice (Burning Blade in Human slot) must satisfy Desert Wind prerequisite for Level 1 stance.");

            // 3. Vice versa: validating Human slot does NOT see itself or satisfy its own prerequisite
            var humanStanceChar = new Character { race = "human" };
            humanStanceChar.classLevels.Clear();
            humanStanceChar.classLevels.Add("Fighter");
            humanStanceChar.feats.Add(new FeatAssignment(humanSlot, "Martial Stance"));

            var humanStanceSession = new CharacterSession(humanStanceChar, catalog);
            var selfAssignments = new List<FeatAssignment> {
                new FeatAssignment(humanSlot, "Martial Stance", new Dictionary<string, string> { ["stance"] = "Flame's Blessing" })
            };
            var selfWarnings = humanStanceSession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: humanSlot,
                targetSource: "Feats",
                descriptor: stanceDescriptor,
                overlayAssignments: selfAssignments
            ));
            Assert.AreEqual(1, selfWarnings.Count, "Validating Human slot must omit its own in-flight choice so it cannot satisfy its own prerequisite.");
            Assert.AreEqual(ValidationCategory.Prerequisite, selfWarnings[0].Category);
            StringAssert.Contains(selfWarnings[0].Message, "Requires 1 Desert Wind maneuver (have 0, need 1)");
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void ValidateProgressionChoice_InFlightOverlay_SnapshotSession_SatisfiesPeerPrerequisites() {
            var martialStance = catalog.GetFeat("Martial Stance");
            var stanceDescriptor = martialStance.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var humanSlot = ProgressionSlotKey.Race("human", 1);
            var lvl1Slot = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(humanSlot, "Martial Study"));
            character.feats.Add(new FeatAssignment(lvl1Slot, "Martial Stance"));

            var session = new CharacterSession(character, catalog);
            var snapSession = session.GetSessionAtLevel(1);

            // 1. Without in-flight choices on snapshot -> warning
            var warningsWithout = snapSession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor
            ));
            Assert.AreEqual(1, warningsWithout.Count);
            Assert.AreEqual(ValidationCategory.Prerequisite, warningsWithout[0].Category);

            // 2. With in-flight choices on snapshot -> 0 warnings
            var inFlightAssignments = new List<FeatAssignment> {
                new FeatAssignment(humanSlot, "Martial Study", new Dictionary<string, string> { ["maneuver"] = "Burning Blade" }),
                new FeatAssignment(lvl1Slot, "Martial Stance", new Dictionary<string, string> { ["stance"] = "Flame's Blessing" })
            };
            var warningsWith = snapSession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor,
                overlayAssignments: inFlightAssignments
            ));
            Assert.AreEqual(0, warningsWith.Count, "In-flight overlay on snapshot session must project peer choices and satisfy prerequisites.");
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void ValidateProgressionChoice_InFlightOverlay_DoesNotPolluteLazyLevelSessionCache() {
            var martialStance = catalog.GetFeat("Martial Stance");
            var stanceDescriptor = martialStance.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var humanSlot = ProgressionSlotKey.Race("human", 1);
            var lvl1Slot = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(humanSlot, "Martial Study"));
            character.feats.Add(new FeatAssignment(lvl1Slot, "Martial Stance"));

            var session = new CharacterSession(character, catalog);

            // Prime lazy cache
            var cachedSnapBefore = session.GetSessionAtLevel(1);
            Assert.IsFalse(cachedSnapBefore.Character.feats.First(f => f.Slot.Equals(humanSlot)).Choices.ContainsKey("maneuver"));

            // Validate with in-flight overlay
            var inFlightAssignments = new List<FeatAssignment> {
                new FeatAssignment(humanSlot, "Martial Study", new Dictionary<string, string> { ["maneuver"] = "Burning Blade" })
            };
            var warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor,
                overlayAssignments: inFlightAssignments
            ));
            Assert.AreEqual(0, warnings.Count);

            // Cached snapshot must remain clean and unpolluted
            var cachedSnapAfter = session.GetSessionAtLevel(1);
            Assert.AreSame(cachedSnapBefore, cachedSnapAfter, "Clean snapshot must still be retrieved from lazy cache.");
            Assert.IsFalse(cachedSnapAfter.Character.feats.First(f => f.Slot.Equals(humanSlot)).Choices.ContainsKey("maneuver"), "Cache must not be polluted with in-flight overlay choices.");

            // Validating on clean cached snapshot without CurrentChoices must still emit prerequisite warning
            var cleanWarnings = cachedSnapAfter.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor
            ));
            Assert.AreEqual(1, cleanWarnings.Count);
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void ValidateProgressionChoice_InFlightOverlay_ExcludesPreviouslyCommittedSlotChoices() {
            var martialStance = catalog.GetFeat("Martial Stance");
            var stanceDescriptor = martialStance.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var humanSlot = ProgressionSlotKey.Race("human", 1);
            var lvl1Slot = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(humanSlot, "Martial Study"));
            character.feats.Add(new FeatAssignment(lvl1Slot, "Martial Stance", new Dictionary<string, string> { ["stance"] = "Flame's Blessing" }));

            var session = new CharacterSession(character, catalog);

            // When validating Level 1 slot (with 0 Desert Wind maneuvers), the slot currently being validated
            // must be excluded from the snapshot's active slots/choices so it does not satisfy itself
            var warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor,
                overlayAssignments: new List<FeatAssignment> {
                    new FeatAssignment(lvl1Slot, "Martial Stance", new Dictionary<string, string> { ["stance"] = "Flame's Blessing" })
                }
            ));

            Assert.AreEqual(1, warnings.Count, "Pre-committed choice on the slot being validated must be excluded so it cannot satisfy itself.");
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "Requires 1 Desert Wind maneuver (have 0, need 1)");
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void ValidateProgressionChoice_InFlightOverlay_ProjectsGrantedSlotsIntoSubsystemEngineActiveSlots() {
            var martialStance = catalog.GetFeat("Martial Stance");
            var stanceDescriptor = martialStance.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var humanSlot = ProgressionSlotKey.Race("human", 1);
            var lvl1Slot = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(humanSlot, "Martial Study"));
            character.feats.Add(new FeatAssignment(lvl1Slot, "Martial Stance"));

            var session = new CharacterSession(character, catalog);

            var inFlightAssignments = new List<FeatAssignment> {
                new FeatAssignment(humanSlot, "Martial Study", new Dictionary<string, string> { ["maneuver"] = "Burning Blade" }),
                new FeatAssignment(lvl1Slot, "Martial Stance", new Dictionary<string, string> { ["stance"] = "Flame's Blessing" })
            };

            var warningsWithPeer = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor,
                overlayAssignments: inFlightAssignments));
            Assert.AreEqual(0, warningsWithPeer.Count, "Peer feat (Martial Study in Human slot) must project granted slot to satisfy Desert Wind stance.");

            var selfOnlyAssignments = new List<FeatAssignment> {
                new FeatAssignment(lvl1Slot, "Martial Stance", new Dictionary<string, string> { ["stance"] = "Flame's Blessing" })
            };
            var warningsWithoutPeer = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor,
                overlayAssignments: selfOnlyAssignments));
            Assert.AreEqual(1, warningsWithoutPeer.Count, "Slot being validated (Level 1) must not project its own active slot to satisfy itself.");
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void ValidateProgressionChoice_InFlightOverlay_DualPassSatisfiedByGear_CategorizesAsItemDependent() {
            var itemEffect = new Effect("Ring of the Desert Sun")
                .AddSlot(new SubsystemSlotGrant("martial_maneuvers", "maneuvers", "Burning Blade", "Item"));
            var ringItem = new Item(ItemSlotKind.RING, itemEffect, "Grants Burning Blade maneuver", weight: 1);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Ring of the Desert Sun"] = ringItem;

            var martialStanceDef = fakeCatalog.GetFeat("Martial Stance");
            var stanceDesc = martialStanceDef.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var humanSlot = ProgressionSlotKey.Race("human", 1);
            var lvl1Slot = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(humanSlot, "Martial Study"));
            character.feats.Add(new FeatAssignment(lvl1Slot, "Martial Stance"));
            character.equipped.SlottedItems[Equipped.Slot.RING1] = "Ring of the Desert Sun";

            var session = new CharacterSession(character, fakeCatalog);

            // In-flight Human slot has Vanguard Strike (Devoted Spirit)
            // Equipped ring grants Burning Blade (Desert Wind)
            // Validating Flame's Blessing (level 1 Desert Wind stance requiring 1 Desert Wind maneuver) in Level 1 slot:
            // Intrinsic: in-flight overlay gives Vanguard Strike, 0 Desert Wind maneuvers -> unmet
            // Equipped: overlay gives Vanguard Strike + Ring gives Burning Blade -> 1 Desert Wind maneuver -> satisfied -> ItemDependent
            var inFlightAssignments = new List<FeatAssignment> {
                new FeatAssignment(humanSlot, "Martial Study", new Dictionary<string, string> { ["maneuver"] = "Vanguard Strike" })
            };

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDesc,
                overlayAssignments: inFlightAssignments
            );

            var warnings = session.ValidateProgressionChoice(context);

            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.ItemDependent, warnings[0].Kind, "Prerequisite satisfied by combining in-flight peer choice with gear must be ItemDependent.");
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "Requires 1 Desert Wind maneuver (have 0, need 1).");
        }

        // Source: Tome of Battle: The Book of Nine Swords, p. 31
        [TestMethod]
        public void ValidateProgressionChoice_MartialStance_EmitsCapacityWarning_WhenCapacityExceeded() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            var humanSlot = ProgressionSlotKey.Race("human", 1);
            var lvl1Slot = ProgressionSlotKey.Advancement(1);
            var lvl3Slot = ProgressionSlotKey.Advancement(3);
            character.feats.Add(new FeatAssignment(humanSlot, "Martial Study", new Dictionary<string, string> {
                ["class"] = "Feats",
                ["maneuver"] = "Burning Blade"
            }));
            character.feats.Add(new FeatAssignment(lvl1Slot, "Martial Stance", new Dictionary<string, string> {
                ["class"] = "Feats",
                ["stance"] = "Flame's Blessing"
            }));

            var session = new CharacterSession(character, catalog);
            var martialStance = catalog.GetFeat("Martial Stance");
            var stanceDescriptor = martialStance.Choices.First(c => c.Id == "stance");

            // Validating Level 1 re-selection does not warn on capacity
            var reselectWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl1Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor
            ));
            Assert.IsFalse(reselectWarnings.Any(w => w.Category == ValidationCategory.Capacity),
                "Re-selecting within same slot must exclude currently assigned slot and not warn on capacity.");

            // Validating a stance choice for Feats in a slot that does not grant stance capacity (e.g. Level 3 has Iron Will) exceeds capacity (1)
            var currentAssignments = new List<FeatAssignment> {
                new FeatAssignment(lvl3Slot, "Iron Will")
            };
            var exceedWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                slot: lvl3Slot,
                targetSource: "Feats",
                descriptor: stanceDescriptor,
                overlayAssignments: currentAssignments
            ));
            Assert.IsTrue(exceedWarnings.Any(w => w.Category == ValidationCategory.Capacity && w.Message.Contains("Selection exceeds stances capacity (1) for Feats.")),
                "Candidate choice exceeding slot group capacity must emit ValidationCategory.Capacity.");
        }

        [TestMethod]
        public void OdricJson_AdheresToCanonicalArrayFormat_WithInlinedChoicesAndNoFeatChoices() {
            var odricPath = TestEnvironment.FindOdricJsonPath();
            var rawJsonText = System.IO.File.ReadAllText(odricPath);
            var json = JObject.Parse(rawJsonText);

            // Raw JSON assertions per ADR-0008 and ADR-0021
            Assert.IsNotNull(json["feats"], "feats array must be present in Odric.json");
            Assert.IsTrue(json["feats"] is JArray, "feats must be a JArray in Odric.json");
            Assert.IsNull(json["feat choices"], "feat choices dictionary must NOT exist in Odric.json");

            var character = new Character(json);
            Assert.AreEqual(4, character.feats.Count, "Odric should have 4 feat assignments.");

            var adv1 = character.feats.FirstOrDefault(f => f.Slot.Equals(ProgressionSlotKey.Advancement(1)));
            Assert.IsNotNull(adv1);
            Assert.AreEqual("Improved Binding", adv1.Feat);
            Assert.AreEqual(0, adv1.Choices.Count);

            var adv3 = character.feats.FirstOrDefault(f => f.Slot.Equals(ProgressionSlotKey.Advancement(3)));
            Assert.IsNotNull(adv3);
            Assert.AreEqual("Constant Guardian", adv3.Feat);
            Assert.AreEqual(0, adv3.Choices.Count);

            var fig1 = character.feats.FirstOrDefault(f => f.Slot.Equals(ProgressionSlotKey.Class("Fighter", 1)));
            Assert.IsNotNull(fig1);
            Assert.AreEqual("Endurance", fig1.Feat);
            Assert.AreEqual(0, fig1.Choices.Count);

            var fig2 = character.feats.FirstOrDefault(f => f.Slot.Equals(ProgressionSlotKey.Class("Fighter", 2)));
            Assert.IsNotNull(fig2);
            Assert.AreEqual("Weapon Focus", fig2.Feat);
            Assert.AreEqual(1, fig2.Choices.Count);
            Assert.AreEqual("dagger", fig2.Choices["weapon"]);

            // Round-trip verification
            var roundTripJson = (JObject)character.ToJson();
            Assert.IsNull(roundTripJson["feat choices"]);
            var restored = new Character(roundTripJson);
            CollectionAssert.AreEqual(character.feats, restored.feats);
        }

        [TestMethod]
        public void OdricFixtures_UseStandardBarbarianWithSpiritualTotemLionAndWhirlingFrenzy() {
            var repoRoot = TestEnvironment.FindRepoRoot();
            var fixtureFiles = new[] { "Odric.json", "Odric-5.json" };
            var barb1 = ProgressionSlotKey.Class("Barbarian", 1);

            foreach (var fileName in fixtureFiles) {
                var path = System.IO.Path.Combine(repoRoot, fileName);
                var json = JObject.Parse(System.IO.File.ReadAllText(path));
                var character = new Character(json);
                var session = new CharacterSession(character, catalog);

                CollectionAssert.Contains(character.classLevels, "Barbarian", $"{fileName} should use standard Barbarian.");
                Assert.IsTrue(
                    character.classLevels.All(c => catalog.TryGetClass(c, out _)),
                    $"{fileName} must only reference classes present in the catalog.");

                Assert.IsTrue(
                    character.featureModifications.Any(fm => fm.Slot.Equals(barb1) && fm.ModificationId == "spiritual_totem"),
                    $"{fileName} must apply spiritual_totem at Barbarian 1.");
                Assert.IsTrue(
                    character.featureModifications.Any(fm => fm.Slot.Equals(barb1) && fm.ModificationId == "whirling_frenzy"),
                    $"{fileName} must apply whirling_frenzy at Barbarian 1.");
                Assert.AreEqual(
                    "Lion Totem",
                    session.GetClassFeatureChoice(barb1, "Spiritual Totem", "totem"),
                    $"{fileName} must select Lion Totem for Spiritual Totem.");

                var textEffects = session.GetTextEffects();
                Assert.IsTrue(
                    textEffects.TryGetValue(Constants.ATK_OPTIONS, out var atkOptions)
                        && atkOptions.Any(t => string.Equals(t.Name, "pounce", StringComparison.OrdinalIgnoreCase)),
                    $"{fileName} must project pounce in Atk Options.");
                Assert.IsTrue(
                    session.GetControllableFlags().Any(f => f.Name == "whirling frenzy"),
                    $"{fileName} must expose whirling frenzy controllable flag.");

                var resolved = ClassModificationResolver.Resolve(character, catalog);
                Assert.AreEqual(0, resolved.InvalidatedEntries.Count, $"{fileName} must resolve with zero invalidated modifications.");
                var barbLevel1Features = resolved.Levels
                    .First(cl => cl.BaseClassName == "Barbarian" && cl.ClassLevel == 1)
                    .Features;
                Assert.IsFalse(
                    barbLevel1Features.Any(f => string.Equals(f.Feature.Name, "fast movement", StringComparison.OrdinalIgnoreCase)),
                    $"{fileName} must not retain fast movement after spiritual_totem.");
            }
        }

        // Source: Tome of Battle, pp. 43-44, 86, 89-90; Player's Handbook, p. 87
        [TestMethod]
        public void ValidateProgressionChoice_SameLevelWarbladeManeuvers_GatewaySatisfiesDependent_AndRejectsCircularBootstrapping() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);

            var session = new CharacterSession(character, catalog);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Wolf Fang Strike");

            var maneuverDesc = new ChoiceDescriptor("maneuvers", "Maneuvers Known", "SubsystemElements", filter: "maneuver", slotGroup: "maneuvers");
            var stanceDesc = new ChoiceDescriptor("stances", "Stances Known", "SubsystemElements", filter: "stance", slotGroup: "stances");

            // 1. Wolf Fang Strike in slot 0 satisfies Sudden Leap in slot 1 at the same level
            var suddenLeapWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Sudden Leap",
                acquisitionLevel: 1,
                targetSource: "Warblade",
                descriptor: maneuverDesc,
                slot: wb1,
                slotIndex: 1
            ));
            Assert.AreEqual(0, suddenLeapWarnings.Count, "Wolf Fang Strike in Warblade 1 slot 0 must satisfy Sudden Leap in Warblade 1 slot 1.");

            // 2. Editing slot 0 (replacing Wolf Fang Strike) must NOT count Wolf Fang Strike toward Sudden Leap
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 1, "Sudden Leap");
            var replaceWithSuddenLeap = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Sudden Leap",
                acquisitionLevel: 1,
                targetSource: "Warblade",
                descriptor: maneuverDesc,
                slot: wb1,
                slotIndex: 0
            ));
            Assert.IsTrue(replaceWithSuddenLeap.Any(w => w.Category == ValidationCategory.Prerequisite),
                "Replacing slot 0 (Wolf Fang Strike) with Sudden Leap must fail prerequisite check.");

            // 3. Replacing slot 0 (Wolf Fang Strike) with a 0-prereq maneuver (Steel Wind) is valid in the picker
            var replaceWithSteelWind = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Steel Wind",
                acquisitionLevel: 1,
                targetSource: "Warblade",
                descriptor: maneuverDesc,
                slot: wb1,
                slotIndex: 0
            ));
            Assert.AreEqual(0, replaceWithSteelWind.Count, "Replacing gateway slot with Steel Wind must not warn on Steel Wind itself.");

            // 4. Circular bootstrapping: Sudden Leap alone (prereq 1) cannot satisfy Blood in the Water (prereq 1)
            session.ClearProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0);
            var circularWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Blood in the Water",
                acquisitionLevel: 1,
                targetSource: "Warblade",
                descriptor: stanceDesc,
                slot: wb1,
                slotIndex: 0
            ));
            Assert.AreEqual(1, circularWarnings.Count);
            Assert.AreEqual(ValidationCategory.Prerequisite, circularWarnings[0].Category);
            StringAssert.Contains(circularWarnings[0].Message, "Requires 1 Tiger Claw maneuver (have 0, need 1)");
        }

        // Source: Tome of Battle, pp. 43-44, 86, 90
        [TestMethod]
        public void ValidateProgressionChoice_SameLevelManeuverAndStance_CrossQualify() {
            var maneuverDesc = new ChoiceDescriptor("maneuvers", "Maneuvers Known", "SubsystemElements", filter: "maneuver", slotGroup: "maneuvers");
            var stanceDesc = new ChoiceDescriptor("stances", "Stances Known", "SubsystemElements", filter: "stance", slotGroup: "stances");

            // 1. Warblade 1: Wolf Fang Strike (maneuver) qualifies Blood in the Water (stance)
            var wbChar = new Character { race = "human" };
            wbChar.classLevels.Clear();
            wbChar.classLevels.Add("Warblade");
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            var wbSession = new CharacterSession(wbChar, catalog);
            wbSession.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Wolf Fang Strike");

            var stanceWarnings = wbSession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Blood in the Water",
                acquisitionLevel: 1,
                targetSource: "Warblade",
                descriptor: stanceDesc,
                slot: wb1,
                slotIndex: 0
            ));
            Assert.AreEqual(0, stanceWarnings.Count, "Same-level Wolf Fang Strike must satisfy Blood in the Water stance prerequisite.");

            // 2. Swordsage 1: Child of Shadow (stance) qualifies Clinging Shadow Strike (maneuver)
            var ssChar = new Character { race = "human" };
            ssChar.classLevels.Clear();
            ssChar.classLevels.Add("Swordsage");
            var ss1 = ProgressionSlotKey.Class("Swordsage", 1);
            var ssSession = new CharacterSession(ssChar, catalog);
            ssSession.SetProgressionSlot("martial_maneuvers", "stances", ss1, 0, "Child of Shadow");

            var strikeWarnings = ssSession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Clinging Shadow Strike",
                acquisitionLevel: 1,
                targetSource: "Swordsage",
                descriptor: maneuverDesc,
                slot: ss1,
                slotIndex: 0
            ));
            Assert.AreEqual(0, strikeWarnings.Count, "Same-level Child of Shadow stance must satisfy Clinging Shadow Strike maneuver prerequisite.");
        }

        // Source: Player's Handbook, pp. 90-100; Tome of Magic, p. 73
        [TestMethod]
        public void ValidateProgressionChoice_Feat_StatFeatureSkillProseAndDualPass_EvaluatedAtAcquisitionLevel() {
            var character = new Character { race = "Human" };
            character.assignedAbilityScores["STR"] = 12;
            character.assignedAbilityScores["DEX"] = 10;
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.skillRanks["Intimidate"] = new List<int> { 4 };

            var session = new CharacterSession(character, catalog);
            var slot1 = ProgressionSlotKey.Advancement(1);

            // 1. STR 12 -> Power Attack (STR 13) is Unmet
            var paUnmet = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Power Attack", acquisitionLevel: 1, slot: slot1));
            Assert.AreEqual(1, paUnmet.Count);
            Assert.AreEqual(WarningKind.Unmet, paUnmet[0].Kind);
            Assert.AreEqual(ValidationCategory.Prerequisite, paUnmet[0].Category);
            StringAssert.Contains(paUnmet[0].Message, "STR 13");

            // 2. Equip a +2 STR item -> Power Attack becomes ItemDependent
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Gauntlets of Ogre Power"] = new Item(
                ItemSlotKind.HANDS,
                new Effect("Gauntlets of Ogre Power")
                    .AddModifier(Constants.STR_SCORE, new Modifier(2, ModifierTypes.ENHANCEMENT)),
                "+2 enhancement bonus to Strength",
                weight: 1);
            character.equipped.SlottedItems[Equipped.Slot.HANDS] = "Gauntlets of Ogre Power";
            var equippedSession = new CharacterSession(character, fakeCatalog);

            var paItemDep = equippedSession.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Power Attack", acquisitionLevel: 1, slot: slot1));
            Assert.AreEqual(1, paItemDep.Count);
            Assert.AreEqual(WarningKind.ItemDependent, paItemDep[0].Kind);
            Assert.AreEqual(ValidationCategory.Prerequisite, paItemDep[0].Category);
            StringAssert.Contains(paItemDep[0].Message, "STR 13");

            // 3. Improved Binding (Soul Binding + Intimidate 4 ranks): Fighter fails Soul Binding, Binder passes
            var ibFighter = equippedSession.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Improved Binding", acquisitionLevel: 1, slot: slot1));
            Assert.AreEqual(1, ibFighter.Count);
            StringAssert.Contains(ibFighter[0].Message, "Soul Binding");

            var binderChar = new Character { race = "Human" };
            binderChar.classLevels.Clear();
            binderChar.classLevels.Add("Binder");
            binderChar.skillRanks["Intimidate"] = new List<int> { 4 };
            var binderSession = new CharacterSession(binderChar, catalog);
            var ibBinder = binderSession.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Improved Binding", acquisitionLevel: 1, slot: slot1));
            Assert.AreEqual(0, ibBinder.Count, $"Expected Binder 1 with 4 Intimidate ranks to qualify for Improved Binding, got: {string.Join("; ", ibBinder.Select(w => w.Message))}");

            // 4. Prose prerequisite (Scribe Scroll: Caster level 1st) evaluates as Advisory -> zero unmet warnings
            var scribeWarnings = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Scribe Scroll", acquisitionLevel: 1, slot: slot1));
            Assert.AreEqual(0, scribeWarnings.Count, "Prose prerequisite clauses must evaluate as Advisory, never Unmet.");
        }

        // Source: Player's Handbook, pp. 92, 98 (Cleave, Power Attack)
        [TestMethod]
        public void ValidateProgressionChoice_Feat_IntraLevelCoVisibility_AndExcludesReplacedOwnSlot() {
            var character = new Character { race = "Human" };
            character.assignedAbilityScores["STR"] = 14;
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var adv1 = ProgressionSlotKey.Advancement(1);
            var ftr1 = ProgressionSlotKey.Class("Fighter", 1);
            character.feats.Add(new FeatAssignment(adv1, "Power Attack"));

            var session = new CharacterSession(character, catalog);

            // Peer feat at the same acquisition level (Advancement 1 -> Fighter 1) is co-visible
            var cleaveInPeerSlot = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Cleave", acquisitionLevel: 1, slot: ftr1));
            Assert.AreEqual(0, cleaveInPeerSlot.Count, "Peer feat Power Attack at Level 1 must satisfy Cleave in another Level 1 slot.");

            // Replacing the slot that currently holds Power Attack must NOT let the replaced slot satisfy Cleave
            var cleaveReplacingPowerAttack = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Cleave", acquisitionLevel: 1, slot: adv1));
            Assert.AreEqual(1, cleaveReplacingPowerAttack.Count);
            Assert.AreEqual(ValidationCategory.Prerequisite, cleaveReplacingPowerAttack[0].Category);
            StringAssert.Contains(cleaveReplacingPowerAttack[0].Message, "Power Attack");
        }

        // Source: Player's Handbook, pp. 89, 95, 102 (Augment Summoning, Greater Spell Focus, Weapon Specialization)
        [TestMethod]
        public void ValidateProgressionChoice_Feat_ChoiceDependentChains_BoundUnboundAndBlankRejection() {
            var character = new Character { race = "Human" };
            character.assignedAbilityScores["STR"] = 14;
            character.classLevels.Clear();
            for (int i = 0; i < 4; i++) character.classLevels.Add("Fighter");

            var adv1 = ProgressionSlotKey.Advancement(1);
            var adv3 = ProgressionSlotKey.Advancement(3);
            var ftr4 = ProgressionSlotKey.Class("Fighter", 4);

            // 1. Blank choice on Weapon Focus must NOT satisfy Weapon Specialization
            character.feats.Add(new FeatAssignment(adv1, "Weapon Focus", new Dictionary<string, string> { { "", "" } }));
            var session = new CharacterSession(character, catalog);

            var wsBlank = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Weapon Specialization", acquisitionLevel: 4, slot: ftr4));
            Assert.IsTrue(wsBlank.Any(w => w.Category == ValidationCategory.Prerequisite && w.Message.Contains("Weapon Focus")),
                $"Blank Weapon Focus choice must be rejected, got: {string.Join("; ", wsBlank.Select(w => w.Message))}");

            // 2. Bind Weapon Focus to Longsword -> Weapon Specialization passes unbound AND bound to Longsword, fails bound to Greataxe
            session.SetFeatChoice(adv1, "", "Longsword");

            var wsUnbound = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Weapon Specialization", acquisitionLevel: 4, slot: ftr4));
            Assert.AreEqual(0, wsUnbound.Count, $"Unbound Weapon Specialization should unify on Longsword, got: {string.Join("; ", wsUnbound.Select(w => w.Message))}");

            var wsBoundLongsword = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(
                    ProgressionChoiceDomain.Feat,
                    "Weapon Specialization",
                    acquisitionLevel: 4,
                    slot: ftr4,
                    currentChoices: new Dictionary<string, string> { { "", "Longsword" } }));
            Assert.AreEqual(0, wsBoundLongsword.Count);

            var wsBoundGreataxe = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(
                    ProgressionChoiceDomain.Feat,
                    "Weapon Specialization",
                    acquisitionLevel: 4,
                    slot: ftr4,
                    currentChoices: new Dictionary<string, string> { { "", "Greataxe" } }));
            Assert.AreEqual(1, wsBoundGreataxe.Count);
            StringAssert.Contains(wsBoundGreataxe[0].Message, "Weapon Focus");

            // 3. Spell Focus -> Greater Spell Focus & Augment Summoning
            session.SetFeat(adv3, "Spell Focus");
            session.SetFeatChoice(adv3, "", "evocation");
            var gsfUnbound = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Greater Spell Focus", acquisitionLevel: 4, slot: ftr4));
            Assert.AreEqual(0, gsfUnbound.Count);

            var augmentFail = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Augment Summoning", acquisitionLevel: 4, slot: ftr4));
            Assert.AreEqual(1, augmentFail.Count);
            StringAssert.Contains(augmentFail[0].Message, "Spell Focus (conjuration)");

            session.SetFeatChoice(adv3, "", "conjuration");
            var augmentPass = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Augment Summoning", acquisitionLevel: 4, slot: ftr4));
            Assert.AreEqual(0, augmentPass.Count);
        }

        // Source: Tome of Battle, p. 31 (Martial Stance)
        [TestMethod]
        public void ValidateProgressionChoice_Feat_MartialStance_RequiresOneMartialManeuver() {
            var fighterChar = new Character { race = "Human" };
            fighterChar.classLevels.Clear();
            fighterChar.classLevels.Add("Fighter");
            var fighterSession = new CharacterSession(fighterChar, catalog);
            var slot1 = ProgressionSlotKey.Advancement(1);

            var fighterWarnings = fighterSession.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Martial Stance", acquisitionLevel: 1, slot: slot1));
            Assert.AreEqual(1, fighterWarnings.Count);
            Assert.AreEqual(ValidationCategory.Prerequisite, fighterWarnings[0].Category);
            StringAssert.Contains(fighterWarnings[0].Message, "1 martial maneuver");

            var warbladeChar = new Character { race = "Human" };
            warbladeChar.classLevels.Clear();
            warbladeChar.classLevels.Add("Warblade");
            var warbladeSession = new CharacterSession(warbladeChar, catalog);
            warbladeSession.SetProgressionSlot("martial_maneuvers", "maneuvers", ProgressionSlotKey.Class("Warblade", 1), 0, "Steel Wind");

            var warbladeWarnings = warbladeSession.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "Martial Stance", acquisitionLevel: 1, slot: slot1));
            Assert.AreEqual(0, warbladeWarnings.Count, $"Warblade with 1 maneuver must qualify for Martial Stance, got: {string.Join("; ", warbladeWarnings.Select(w => w.Message))}");
        }

        // Source: Player's Handbook, pp. 90-102
        [TestMethod]
        public void ValidateProgressionChoices_FeatBatch_MatchesSingleValidation_WithLazyEquippedDualPass() {
            var character = new Character { race = "Human" };
            character.assignedAbilityScores["STR"] = 12;
            character.assignedAbilityScores["DEX"] = 10;
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Gauntlets of Ogre Power"] = new Item(
                ItemSlotKind.HANDS,
                new Effect("Gauntlets of Ogre Power")
                    .AddModifier(Constants.STR_SCORE, new Modifier(2, ModifierTypes.ENHANCEMENT)),
                "+2 enhancement bonus to Strength",
                weight: 1);
            character.equipped.SlottedItems[Equipped.Slot.HANDS] = "Gauntlets of Ogre Power";

            var session = new CharacterSession(character, fakeCatalog);
            var slot1 = ProgressionSlotKey.Advancement(1);
            var template = new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, "", acquisitionLevel: 1, slot: slot1);
            var candidates = new[] { "Power Attack", "Cleave", "Dodge", "Scribe Scroll", "Toughness" };

            var batch = session.ValidateProgressionChoices(template, candidates);

            Assert.AreEqual(candidates.Length, batch.Count);
            Assert.AreEqual(1, batch["Power Attack"].Count);
            Assert.AreEqual(WarningKind.ItemDependent, batch["Power Attack"][0].Kind);
            Assert.AreEqual(2, batch["Cleave"].Count); // STR 13 (ItemDependent) + Power Attack (Unmet)
            Assert.IsTrue(batch["Cleave"].Any(w => w.Kind == WarningKind.ItemDependent && w.Message.Contains("STR 13")));
            Assert.IsTrue(batch["Cleave"].Any(w => w.Kind == WarningKind.Unmet && w.Message.Contains("Power Attack")));
            Assert.AreEqual(1, batch["Dodge"].Count);
            Assert.AreEqual(WarningKind.Unmet, batch["Dodge"][0].Kind);
            Assert.AreEqual(0, batch["Scribe Scroll"].Count);
            Assert.AreEqual(0, batch["Toughness"].Count);

            foreach (var feat in candidates) {
                var single = session.ValidateProgressionChoice(
                    new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, feat, acquisitionLevel: 1, slot: slot1));
                CollectionAssert.AreEqual(single.ToList(), batch[feat].ToList(), $"Batch result for '{feat}' must match single validation.");
            }
        }

        // Source: Player's Handbook, pp. 95, 102 (Greater Spell Focus, Weapon Specialization)
        [TestMethod]
        public void ValidateProgressionChoices_FeatBatch_ScopesCurrentChoicesToMatchingCandidateOnly() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            for (int i = 0; i < 4; i++) character.classLevels.Add("Fighter");

            var adv1 = ProgressionSlotKey.Advancement(1);
            var adv3 = ProgressionSlotKey.Advancement(3);
            var ftr4 = ProgressionSlotKey.Class("Fighter", 4);
            character.feats.Add(new FeatAssignment(adv1, "Weapon Focus", new Dictionary<string, string> { { "", "Longsword" } }));
            character.feats.Add(new FeatAssignment(adv3, "Spell Focus", new Dictionary<string, string> { { "", "evocation" } }));

            var session = new CharacterSession(character, catalog);

            // templateContext carries CurrentChoices for "Weapon Specialization" bound to "Greataxe" (which fails WF check).
            // Unrelated candidate "Greater Spell Focus" must NOT inherit "Greataxe" and must unify unbound on "evocation".
            var template = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Weapon Specialization",
                acquisitionLevel: 4,
                slot: ftr4,
                currentChoices: new Dictionary<string, string> { { "", "Greataxe" } });

            var batch = session.ValidateProgressionChoices(template, new[] { "Weapon Specialization", "Greater Spell Focus" });

            Assert.AreEqual(1, batch["Weapon Specialization"].Count,
                "Matching candidate 'Weapon Specialization' should preserve CurrentChoices ('Greataxe') and fail Weapon Focus.");
            StringAssert.Contains(batch["Weapon Specialization"][0].Message, "Weapon Focus");

            Assert.AreEqual(0, batch["Greater Spell Focus"].Count,
                $"Unrelated candidate 'Greater Spell Focus' must evaluate unbound without inheriting 'Greataxe', got: {string.Join("; ", batch["Greater Spell Focus"].Select(w => w.Message))}");
        }
    }
}
