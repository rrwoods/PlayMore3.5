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
    public class SubsystemEngineTests {
        [TestMethod]
        public void SubsystemEngine_Constructor_ThrowsArgumentNullException_OnNullDefinition() {
            Assert.ThrowsException<ArgumentNullException>(() => new SubsystemEngine(null));
            Assert.ThrowsException<ArgumentNullException>(() => new SubsystemEngine(null, new Random()));
        }

        [TestMethod]
        public void SubsystemSlotGroup_Slots_AreGuaranteedNonNullInstances() {
            var group = new SubsystemSlotGroup<SubsystemSlot>(3);
            Assert.AreEqual(3, group.Slots.Count);
            foreach (var slot in group.Slots) {
                Assert.IsNotNull(slot);
                Assert.AreEqual("", slot.Element);
            }

            group.ClearSlot(1);
            Assert.IsNotNull(group[1]);
            Assert.AreEqual("", group[1].Element);
        }

        [TestMethod]
        public void SubsystemSlotGrant_SerializationRoundTrip_AndEquality() {
            var grant = new SubsystemSlotGrant("martial_maneuvers", "maneuvers", "${maneuver}", "${class}");
            Assert.AreEqual("martial_maneuvers", grant.Subsystem);
            Assert.AreEqual("maneuvers", grant.SlotGroup);
            Assert.AreEqual("${maneuver}", grant.Element);
            Assert.AreEqual("${class}", grant.Source);

            var json = (JObject)grant.ToJson();
            Assert.AreEqual("martial_maneuvers", (string)json["subsystem"]);
            Assert.AreEqual("maneuvers", (string)json["slot_group"]);
            Assert.AreEqual("${maneuver}", (string)json["element"]);
            Assert.AreEqual("${class}", (string)json["source"]);

            var deserialized = new SubsystemSlotGrant(json);
            Assert.AreEqual(grant, deserialized);
            Assert.AreEqual(grant.GetHashCode(), deserialized.GetHashCode());

            var applied = grant.ApplyChoice("Warblade");
            Assert.AreEqual("Warblade", applied.Source);
            Assert.AreEqual("${maneuver}", applied.Element);
        }

        [TestMethod]
        public void Effect_Slots_SerializationAndDeserialization() {
            var effect = new Effect("Martial Grant")
                .AddSlot(new SubsystemSlotGrant("martial_maneuvers", "maneuvers", "${maneuver}", "${class}"))
                .AddSlot(new SubsystemSlotGrant("martial_maneuvers", "stances", "${stance}", "${class}"));

            Assert.AreEqual(2, effect.Slots.Count);
            var json = (JObject)effect.ToJson();
            Assert.IsNotNull(json["slots"]);
            var slotsArr = (JArray)json["slots"];
            Assert.AreEqual(2, slotsArr.Count);

            var roundTripped = new Effect(json);
            Assert.AreEqual(2, roundTripped.Slots.Count);
            Assert.AreEqual("martial_maneuvers", roundTripped.Slots[0].Subsystem);
            Assert.AreEqual("maneuvers", roundTripped.Slots[0].SlotGroup);
            Assert.AreEqual("${maneuver}", roundTripped.Slots[0].Element);
            Assert.AreEqual("${class}", roundTripped.Slots[0].Source);

            var applied = roundTripped.ApplyChoice("Crusader");
            Assert.AreEqual(2, applied.Slots.Count);
            Assert.AreEqual("Crusader", applied.Slots[0].Source);
        }

        [TestMethod]
        public void SubsystemSlotGroup_AllowsDecoupledAccessAndCapacityTracking_Dynamically() {
            int dynamicCapacity = 2;
            var slotGroup = new SubsystemSlotGroup<string>(() => dynamicCapacity);

            Assert.AreEqual(2, slotGroup.Capacity);
            Assert.AreEqual(2, slotGroup.Slots.Count);

            slotGroup[0] = "Item A";
            slotGroup[1] = "Item B";
            Assert.AreEqual("Item A", slotGroup[0]);
            Assert.AreEqual("Item B", slotGroup[1]);

            // Negative index throws
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => {
                var _ = slotGroup[-1];
            });
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => {
                slotGroup[-1] = "Item Invalid";
            });

            // Index beyond capacity does not throw: auto-expands storage
            slotGroup[2] = "Item C";
            Assert.AreEqual("Item C", slotGroup[2]);
            Assert.AreEqual(3, slotGroup.Slots.Count);

            // Dynamically expand capacity
            dynamicCapacity = 4;
            Assert.AreEqual(4, slotGroup.Capacity);
            Assert.AreEqual(4, slotGroup.Slots.Count);
            Assert.AreEqual("Item C", slotGroup[2]);
            Assert.IsNull(slotGroup[3]);

            // Dynamically shrink capacity below populated count preserves occupied slots
            dynamicCapacity = 1;
            Assert.AreEqual(1, slotGroup.Capacity);
            Assert.AreEqual(4, slotGroup.Slots.Count);
            Assert.AreEqual("Item A", slotGroup[0]);
            Assert.AreEqual("Item B", slotGroup[1]);
            Assert.AreEqual("Item C", slotGroup[2]);

            // Clear slot
            slotGroup.ClearSlot(0);
            Assert.IsNull(slotGroup[0]);
        }

        [TestMethod]
        public void SubsystemSlotGroup_FixedCapacity_InitializesAndSetsSlots() {
            var slotGroup = new SubsystemSlotGroup<string>(3);

            Assert.AreEqual(3, slotGroup.Capacity);
            Assert.AreEqual(3, slotGroup.Slots.Count);

            slotGroup[0] = "Alpha";
            slotGroup[1] = "Beta";
            slotGroup[2] = "Gamma";

            Assert.AreEqual("Alpha", slotGroup[0]);
            Assert.AreEqual("Beta", slotGroup[1]);
            Assert.AreEqual("Gamma", slotGroup[2]);

            var items = slotGroup.Slots;
            Assert.AreEqual("Alpha", items[0]);
            Assert.AreEqual("Beta", items[1]);
            Assert.AreEqual("Gamma", items[2]);
        }

        [TestMethod]
        public void SubsystemSlotGroup_ClearSlot_ResetsSpecificSlotToDefault() {
            var slotGroup = new SubsystemSlotGroup<string>(3);
            slotGroup[0] = "One";
            slotGroup[1] = "Two";
            slotGroup[2] = "Three";

            slotGroup.ClearSlot(1);

            Assert.AreEqual("One", slotGroup[0]);
            Assert.IsNull(slotGroup[1]);
            Assert.AreEqual("Three", slotGroup[2]);

            // Negative index throws
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => slotGroup.ClearSlot(-1));
            // Non-negative index beyond current count does not throw
            slotGroup.ClearSlot(3);
        }

        [TestMethod]
        public void SubsystemSlotGroup_ClearAll_ResetsAllSlotsToDefault() {
            var slotGroup = new SubsystemSlotGroup<string>(3);
            slotGroup[0] = "First";
            slotGroup[1] = "Second";
            slotGroup[2] = "Third";

            slotGroup.ClearAll();

            Assert.AreEqual(3, slotGroup.Slots.Count);
            Assert.IsNull(slotGroup[0]);
            Assert.IsNull(slotGroup[1]);
            Assert.IsNull(slotGroup[2]);
        }

        [TestMethod]
        public void SubsystemSlotGroup_NegativeCapacity_ClampsToZero_AndAllowsSlotAccess() {
            var slotGroup = new SubsystemSlotGroup<int>(() => -5);

            Assert.AreEqual(0, slotGroup.Capacity);
            Assert.AreEqual(0, slotGroup.Slots.Count);

            // Setting and getting at non-negative indices succeeds and auto-expands storage
            slotGroup[0] = 42;
            Assert.AreEqual(42, slotGroup[0]);
            Assert.AreEqual(1, slotGroup.Slots.Count);
            Assert.AreEqual(42, slotGroup.Slots[0]);

            // Negative indices throw
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => {
                var _ = slotGroup[-1];
            });
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => {
                slotGroup[-1] = 99;
            });
        }

        [TestMethod]
        public void SubsystemSlotGroup_ZeroCapacity_AllowsPopulatingAndReadingSlots() {
            var slotGroup = new SubsystemSlotGroup<string>(0);
            Assert.AreEqual(0, slotGroup.Capacity);
            Assert.AreEqual(0, slotGroup.Slots.Count);

            // Populating index 2 auto-expands backing list
            slotGroup[2] = "Echo";
            Assert.AreEqual(0, slotGroup.Capacity);
            Assert.AreEqual(3, slotGroup.Slots.Count);
            Assert.IsNull(slotGroup[0]);
            Assert.IsNull(slotGroup[1]);
            Assert.AreEqual("Echo", slotGroup[2]);

            // Accessing unpopulated index returns default and auto-expands
            var read = slotGroup[4];
            Assert.IsNull(read);
            Assert.AreEqual(5, slotGroup.Slots.Count);
        }

        [TestMethod]
        public void SubsystemSlotGroup_CapacityTransitions_PreserveOccupiedSlotsAndPadEmptySlots() {
            int dynamicCapacity = 2;
            var slotGroup = new SubsystemSlotGroup<string>(() => dynamicCapacity);

            slotGroup[0] = "Alpha";
            slotGroup[1] = "Beta";

            // Capacity expands from 2 to 4: pads with empty slots
            dynamicCapacity = 4;
            Assert.AreEqual(4, slotGroup.Capacity);
            Assert.AreEqual(4, slotGroup.Slots.Count);
            Assert.AreEqual("Alpha", slotGroup.Slots[0]);
            Assert.AreEqual("Beta", slotGroup.Slots[1]);
            Assert.IsNull(slotGroup.Slots[2]);
            Assert.IsNull(slotGroup.Slots[3]);

            // Set slot 3
            slotGroup[3] = "Delta";
            Assert.AreEqual("Delta", slotGroup.Slots[3]);

            // Capacity drops to 0 (e.g. temporary stat penalty or uninitialized state)
            dynamicCapacity = 0;
            Assert.AreEqual(0, slotGroup.Capacity);
            // Slots retains all occupied slots up to highest populated index
            Assert.AreEqual(4, slotGroup.Slots.Count);
            Assert.AreEqual("Alpha", slotGroup.Slots[0]);
            Assert.AreEqual("Beta", slotGroup.Slots[1]);
            Assert.IsNull(slotGroup.Slots[2]);
            Assert.AreEqual("Delta", slotGroup.Slots[3]);

            // Modifying retained slots at zero capacity succeeds without throwing
            slotGroup[1] = "Beta-Modified";
            Assert.AreEqual("Beta-Modified", slotGroup[1]);
            Assert.AreEqual("Beta-Modified", slotGroup.Slots[1]);
        }

        [TestMethod]
        public void SubsystemSlotGroup_NullCapacityProvider_ThrowsArgumentNullException() {
            Assert.ThrowsException<ArgumentNullException>(() => new SubsystemSlotGroup<string>((Func<int>)null));
        }

        [TestMethod]
        public void CharacterSession_InitializesSubsystemsWithDefaults() {
            var session = new CharacterSession(new Character(), new PlayMore35.Rules.GameRulesCatalog());
            Assert.AreEqual(3, session.Subsystems.Count());
            Assert.IsNotNull(session.GetSubsystem("pact_magic"));
            Assert.IsNotNull(session.GetSubsystem("martial_maneuvers"));
            Assert.IsNotNull(session.GetSubsystem("feats"));
            Assert.IsNull(session.GetSubsystem("vestige"));
            Assert.IsNull(session.GetSubsystem("maneuver"));
        }

        [TestMethod]
        public void ActionParserSeam_SerializedManeuverActions_DeserializeIntoStronglyTypedRepresentations() {
            var maneuverJson = new JObject(
                new JProperty("name", "Wind Stride"),
                new JProperty("subsystem", "martial_maneuvers"),
                new JProperty("verb", "expend"),
                new JProperty("slot_group", "maneuvers"),
                new JProperty("element", "Wind Stride"),
                new JProperty("source", "Swordsage")
            );
            var deserialized = SheetAction.FromJson(maneuverJson);

            Assert.IsNotNull(deserialized);
            Assert.AreEqual("martial_maneuvers", deserialized.Subsystem);
            Assert.AreEqual("expend", deserialized.Verb);
            Assert.AreEqual("Wind Stride", deserialized.Element);
            Assert.AreEqual("Swordsage", deserialized.Source);
            Assert.AreEqual("Wind Stride", deserialized.Name);
        }

        private class TestSlottedElement {
            public string Name { get; set; }
            public int Level { get; set; }
        }

        [TestMethod]
        public void SubsystemSlotGroup_DefaultMaxLevel_IsIntMaxValue_WhenNoProviderSupplied() {
            var slotGroup = new SubsystemSlotGroup<string>(3);
            Assert.AreEqual(int.MaxValue, slotGroup.MaxLevel);

            var dynamicSlotGroup = new SubsystemSlotGroup<string>(() => 3);
            Assert.AreEqual(int.MaxValue, dynamicSlotGroup.MaxLevel);
        }

        // Source: Tome of Battle, pp. 37–46
        [TestMethod]
        public void GameRulesCatalog_CanLoadFullManeuverCatalog_AndResolveAllNineDisciplines() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            Assert.IsNotNull(martialDef);
            var maneuvers = martialDef.Elements.Values.ToList();

            Assert.IsTrue(maneuvers.Count >= 190, $"Expected at least 190 maneuvers, got {maneuvers.Count}");

            string[] disciplines = {
                "Desert Wind", "Devoted Spirit", "Diamond Mind",
                "Iron Heart", "Setting Sun", "Shadow Hand",
                "Stone Dragon", "Tiger Claw", "White Raven"
            };

            foreach (var disc in disciplines) {
                var discManeuvers = maneuvers.Where(m => m.GetProperty<string>("discipline") == disc).ToList();
                Assert.IsTrue(discManeuvers.Count >= 15, $"Discipline '{disc}' should have at least 15 maneuvers, found {discManeuvers.Count}");
                var first = discManeuvers.First();
                var fetched = martialDef.Elements.TryGetValue(first.Name, out var elem) ? elem : null;
                Assert.IsNotNull(fetched, $"Failed to fetch maneuver '{first.Name}' via catalog");
                Assert.AreEqual(first.Name, fetched.Name);
            }
        }

        [TestMethod]
        public void SubsystemDefinition_Throws_WhenLevelGatingStatisticNotFoundInElementStatistics() {
            var json = new JObject(
                new JProperty("subsystem", new JObject(
                    new JProperty("id", "test_subsystem"),
                    new JProperty("name", "Test Subsystem"),
                    new JProperty("level_gating", new JObject(
                        new JProperty("element_statistic", "level")
                    ))
                ))
            );

            var ex = Assert.ThrowsException<InvalidOperationException>(() => new SubsystemDefinition(json));
            StringAssert.Contains(ex.Message, "level gating references element statistic 'level'");
        }

        [TestMethod]
        public void SubsystemDefinition_Throws_WhenLevelGatingStatisticIsEmptyOrMissing() {
            var json = new JObject(
                new JProperty("subsystem", new JObject(
                    new JProperty("id", "test_subsystem"),
                    new JProperty("name", "Test Subsystem"),
                    new JProperty("level_gating", new JObject())
                ))
            );

            var ex = Assert.ThrowsException<InvalidOperationException>(() => new SubsystemDefinition(json));
            StringAssert.Contains(ex.Message, "level gating references element statistic ''");
        }

        // Source: Tome of Magic, p. 11 (Table 1–1: The Binder)
        [TestMethod]
        public void SubsystemDefinition_ParsesLevelGatingAndSlotGroupMaxLevelAndEffects() {
            var json = new JObject(
                new JProperty("subsystem", new JObject(
                    new JProperty("id", "pact_magic"),
                    new JProperty("name", "Pact Magic"),
                    new JProperty("element_statistics", new JObject(
                        new JProperty("level", new JArray())
                    )),
                    new JProperty("level_gating", new JObject(
                        new JProperty("element_statistic", "level")
                    )),
                    new JProperty("slot_groups", new JObject(
                        new JProperty("vestiges", new JObject(
                            new JProperty("allow_duplicates", false),
                            new JProperty("max_level", new JObject(
                                new JProperty("stat", "maximum vestige level"),
                                new JProperty("base", 0)
                            )),
                            new JProperty("effects", new JArray(
                                new JObject(
                                    new JProperty("name", "max level effect"),
                                    new JProperty("modifiers", new JArray(
                                        new JObject(
                                            new JProperty("affects", "maximum vestige level"),
                                            new JProperty("mod", new JObject(
                                                new JProperty("type", "untyped"),
                                                new JProperty("amounts", new JArray(
                                                    new JObject(new JProperty("fixed", 5))
                                                ))
                                            ))
                                        )
                                    ))
                                )
                            ))
                        ))
                    ))
                ))
            );

            var def = new SubsystemDefinition(json);
            Assert.IsNotNull(def.LevelGating);
            Assert.AreEqual("level", def.LevelGating.ElementStatistic);
            var group = def.SlotGroups["vestiges"];
            Assert.IsNotNull(group.MaxLevel);
            Assert.AreEqual("maximum vestige level", group.MaxLevel.Stat);
            Assert.AreEqual(0, group.MaxLevel.Base);
            Assert.AreEqual(1, group.Effects.Count);
            Assert.AreEqual("max level effect", group.Effects[0].Name);

            var serialized = (JObject)def.ToJson();
            var roundTrip = new SubsystemDefinition(serialized);
            Assert.AreEqual("level", roundTrip.LevelGating.ElementStatistic);
            Assert.AreEqual("maximum vestige level", roundTrip.SlotGroups["vestiges"].MaxLevel.Stat);
            Assert.AreEqual(1, roundTrip.SlotGroups["vestiges"].Effects.Count);
        }

        [TestMethod]
        public void LevelGatingDefinition_None_HasDisabledState_AndIsDefaultOnSubsystemDefinition() {
            Assert.IsFalse(LevelGatingDefinition.None.IsEnabled);
            Assert.AreEqual(string.Empty, LevelGatingDefinition.None.ElementStatistic);
            Assert.IsNull(LevelGatingDefinition.None.MaxLevelLabel);

            var def = new SubsystemDefinition("test");
            Assert.AreSame(LevelGatingDefinition.None, def.LevelGating);
            Assert.IsFalse(def.LevelGating.IsEnabled);
        }

        // Source: Tome of Magic, p. 11 (Table 1–1: The Binder)
        [TestMethod]
        public void SubsystemEngine_ContributeEffects_RegistersSlotGroupMaxLevelAndContributesSlotGroupEffects() {
            var def = new SubsystemDefinition("pact_magic", "Pact Magic");
            var group = new SlotGroupDefinition(
                name: "vestiges",
                maxLevel: new MaxLevelDefinition("maximum vestige level", 0)
            );
            var maxLevelEffect = new Effect("Max Vestige Level Progression")
                .AddModifier("maximum vestige level", new Modifier(ModifierTypes.UNTYPED, new[] { new LookupAmount(new VariableAmount("EBL for max vestige level"), new Dictionary<int, int> { { 1, 1 }, { 3, 2 } }, -1, 0) }));
            group.Effects.Add(maxLevelEffect);
            def.SlotGroups["vestiges"] = group;

            var character = new Character { race = "human" };
            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            var pool = new EffectPool(character);
            pool.AddStat(new Statistic("EBL for max vestige level"));
            pool.AddEffect(new Effect("EBL").AddModifier("EBL for max vestige level", new Modifier(3, ModifierTypes.BASE)));

            engine.ContributeEffects(state, pool);

            Assert.IsTrue(pool.stats.ContainsKey("maximum vestige level"), "Slot group max level stat should be registered in pool.");
            Assert.AreEqual(2, pool.GetStatValue("maximum vestige level", null), "Max level stat should be modified by slot group effects.");
        }

        // Source: Tome of Magic, p. 11 (Table 1–1: The Binder)
        [TestMethod]
        public void SubsystemEngine_ValidateChoice_EmitsAdvisoryWarning_WhenElementExceedsMaxLevel() {
            var def = new SubsystemDefinition("pact_magic", "Pact Magic") {
                LevelGating = new LevelGatingDefinition("level")
            };
            def.ElementStatistics["level"] = new List<string>();
            var group = new SlotGroupDefinition(
                name: "vestiges",
                fixedCapacity: 1,
                maxLevel: new MaxLevelDefinition("maximum vestige level", 1)
            );
            def.SlotGroups["vestiges"] = group;

            var elem1 = new SubsystemElement();
            elem1.Name = "Amon";
            elem1.SetProperty("level", 1);
            def.Elements["Amon"] = elem1;

            var elem2 = new SubsystemElement();
            elem2.Name = "Savnok";
            elem2.SetProperty("level", 2);
            def.Elements["Savnok"] = elem2;

            var character = new Character { race = "human" };
            var effects = new EffectPool(character);
            effects.AddStat(new Statistic("maximum vestige level"));
            effects.AddEffect(new Effect("Base Max Level").AddModifier("maximum vestige level", new Modifier(1, ModifierTypes.BASE)));
            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            var env = new SubsystemEnvironment(effects: effects, character: character);

            var descriptor = new ChoiceDescriptor("vestige", "Choose Vestige", "SubsystemElements", "pact_magic");

            // Amon is level 1 <= 1 -> no warnings
            var warningsAmon = engine.ValidateChoice(state, descriptor, "Amon", "Binder", env: env);
            Assert.AreEqual(0, warningsAmon.Count);

            // Savnok is level 2 > 1 -> advisory warning
            var warningsSavnok = engine.ValidateChoice(state, descriptor, "Savnok", "Binder", env: env);
            Assert.AreEqual(1, warningsSavnok.Count);
            Assert.AreEqual(ValidationCategory.LevelGate, warningsSavnok[0].Category);
            StringAssert.Contains(warningsSavnok[0].Message, "Level 2 exceeds maximum 1 for Binder.");

            // Unknown element -> invalid element warning
            var warningsUnknown = engine.ValidateChoice(state, descriptor, "Nonexistent", "Binder", env: env);
            Assert.AreEqual(1, warningsUnknown.Count);
            Assert.AreEqual(ValidationCategory.Invalid, warningsUnknown[0].Category);
            StringAssert.Contains(warningsUnknown[0].Message, "'Nonexistent' is not a valid element in subsystem 'Pact Magic'.");
        }

        // Source: Tome of Battle, pp. 43–44 (Stances and Maneuver types)
        [TestMethod]
        public void SubsystemEngine_ValidateChoice_EmitsInvalidWarning_WhenElementDoesNotMatchFilter() {
            var def = new SubsystemDefinition("martial_maneuvers", "Martial Maneuvers");
            var strike = new SubsystemElement { Name = "Steel Strike", Type = "Strike" };
            var stance = new SubsystemElement { Name = "Punishing Stance", Type = "Stance" };
            def.Elements["Steel Strike"] = strike;
            def.Elements["Punishing Stance"] = stance;

            var engine = new SubsystemEngine(def);
            var stanceDescriptor = new ChoiceDescriptor("stance", "Choose Stance", "SubsystemElements", filter: "Stance");

            var warnings = engine.ValidateChoice(null, stanceDescriptor, "Steel Strike", "Warblade");
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(ValidationCategory.Invalid, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "'Steel Strike' is not a valid Stance in subsystem 'Martial Maneuvers'.");
        }

        [TestMethod]
        public void SubsystemDefinition_EffectTemplates_RoundTripsAndResolvesElementEffectsWithMergedText() {
            var json = JObject.Parse(@"{
              ""subsystem"": {
                ""id"": ""test_subsystem"",
                ""name"": ""Test Subsystem"",
                ""effect_templates"": {
                  ""custom_stance"": {
                    ""name"": ""${element} Stance"",
                    ""parameter"": ""active"",
                    ""actions"": [
                      {
                        ""name"": ""Toggle ${element} Stance"",
                        ""adjust"": {
                          ""${element} Stance active"": 1
                        }
                      }
                    ]
                  }
                }
              },
              ""elements"": [
                {
                  ""name"": ""Iron Shell"",
                  ""effects"": {
                    ""custom_stance"": [
                      {
                        ""text"": [
                          {
                            ""category"": ""Stance"",
                            ""text"": ""You gain resistance while in Iron Shell stance.""
                          }
                        ]
                      }
                    ]
                  }
                }
              ]
            }");

            var def = new SubsystemDefinition(json);
            Assert.IsTrue(def.EffectTemplates.ContainsKey("custom_stance"));
            Assert.IsNotNull(def.EffectTemplates["custom_stance"]);

            // Round trip test
            var roundTripped = new SubsystemDefinition((JObject)def.ToJson());
            Assert.IsTrue(roundTripped.EffectTemplates.ContainsKey("custom_stance"));

            var element = def.Elements["Iron Shell"];
            var effects = def.GetElementEffects(element, "custom_stance").ToList();
            Assert.AreEqual(1, effects.Count);

            var effect = effects[0];
            Assert.AreEqual("Iron Shell Stance", effect.Name);
            Assert.AreEqual("Iron Shell Stance active", effect.ParameterName);
            Assert.AreEqual(1, effect.associatedAction.Count);
            Assert.AreEqual("Toggle Iron Shell Stance", effect.associatedAction[0].Name);

            // Merged prompt text from the element
            Assert.AreEqual(1, effect.Text.Count);
            Assert.AreEqual("Stance", effect.Text[0].Category);
            Assert.AreEqual("You gain resistance while in Iron Shell stance.", effect.Text[0].Description);

            // Parameter names discovery
            var paramNames = def.GetElementParameterNames(element).ToList();
            CollectionAssert.Contains(paramNames, "Iron Shell Stance active");
        }

        [TestMethod]
        public void SubsystemEngine_ContributeEffects_ProjectsTemplateEffectsAndResetsParametersGenerically() {
            var json = JObject.Parse(@"{
              ""subsystem"": {
                ""id"": ""synthetic"",
                ""name"": ""Synthetic Subsystem"",
                ""slot_groups"": {
                  ""stances"": {
                    ""allow_duplicates"": false,
                    ""states"": [""inactive"", ""active""],
                    ""default_state"": ""inactive""
                  }
                },
                ""projections"": [
                  {
                    ""slot_group"": ""stances"",
                    ""state"": ""active"",
                    ""effects"": [""stance_effect""]
                  }
                ],
                ""effect_templates"": {
                  ""stance_effect"": {
                    ""name"": ""${element} Stance"",
                    ""parameter"": ""active"",
                    ""actions"": [
                      {
                        ""name"": ""Toggle ${element} Stance"",
                        ""adjust"": {
                          ""${element} Stance active"": 1
                        }
                      }
                    ],
                    ""modifiers"": [
                      {
                        ""affects"": ""Fort saves"",
                        ""mod"": {
                          ""type"": ""untyped"",
                          ""amounts"": [
                            {
                              ""multiply"": {
                                ""variable"": {
                                  ""controllable"": ""${element} Stance active""
                                },
                                ""scalar"": -1
                              }
                            }
                          ]
                        }
                      }
                    ]
                  }
                }
              },
              ""elements"": [
                {
                  ""name"": ""Iron Shell"",
                  ""effects"": {
                    ""stance_effect"": [
                      {
                        ""text"": [
                          {
                            ""category"": ""Stance"",
                            ""text"": ""You gain resistance in Iron Shell stance.""
                          }
                        ]
                      }
                    ]
                  }
                }
              ]
            }");

            var def = new SubsystemDefinition(json);
            var catalog = new FakeRulesCatalog(inner: new GameRulesCatalog());
            catalog.SubsystemsMap[def.Id] = def;
            var character = new Character { race = "human" };
            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem(def.Id)!;

            // Inactive slot -> no projection
            session.ExecuteSubsystemStep(def.Id, SubsystemStep.Assign("stances", "inactive"), new SubsystemTarget(slotIndex: 0, element: "Iron Shell"));
            Assert.IsFalse(session.GetControllableParameters().Any(p => p.Name == "Iron Shell Stance active"));

            // Active slot -> generic projection of template effect
            session.ExecuteSubsystemStep(def.Id, SubsystemStep.Transition("stances", "active", fromState: "inactive", selector: "invoked"), new SubsystemTarget(slotIndex: 0));
            Assert.IsTrue(session.GetControllableParameters().Any(p => p.Name == "Iron Shell Stance active"));
            int baseFort = session.GetStatistic(PlayMore35.Effects.Constants.FORT_SAVES).Value;

            // Parameter value scaling
            session.SetParameter("Iron Shell Stance active", 3);
            Assert.AreEqual(baseFort - 3, session.GetStatistic(PlayMore35.Effects.Constants.FORT_SAVES).Value);

            // Parameter reset clears parameter on the character and effects
            engine.ResetElementParameters("Iron Shell", new SubsystemEnvironment(character: character, catalog: catalog));
            session.Recalculate();
            Assert.AreEqual(0, session.GetControllableParameters().First(p => p.Name == "Iron Shell Stance active").Value);
            Assert.AreEqual(baseFort, session.GetStatistic(PlayMore35.Effects.Constants.FORT_SAVES).Value);
        }

        [TestMethod]
        public void SubsystemEngine_HasNoProjectFeatSlotsMethod() {
            var method = typeof(SubsystemEngine).GetMethod("ProjectFeatSlots", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static);
            Assert.IsNull(method, "SubsystemEngine must have zero knowledge of feats and no ProjectFeatSlots method.");
        }

        [TestMethod]
        public void SubsystemEngine_GrantSlot_And_PruneStaleGrantedSlots_OperateDeterministically() {
            var catalog = new GameRulesCatalog();
            var subDef = catalog.GetSubsystem("martial_maneuvers");
            Assert.IsNotNull(subDef);

            var character = new Character { race = "Human" };
            character.classLevels.Add("Warblade");
            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);
            var state = new SubsystemState();
            var env = new SubsystemEnvironment(character: character, catalog: catalog);

            // Grant slot for Warblade
            var slot1 = ProgressionSlotKey.Advancement(1);
            engine.GrantSlot(state, "maneuvers", "Steel Wind", "Warblade", slot1, env: env);
            var slots = engine.GetSlots(state, "maneuvers", "Warblade", env: env);
            var granted = slots.FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(granted);
            Assert.AreEqual("Steel Wind", granted.Element);
            Assert.AreEqual(slot1, granted.GrantSlot);

            // Update granted slot element
            engine.GrantSlot(state, "maneuvers", "Mountain Hammer", "Warblade", slot1, env: env);
            slots = engine.GetSlots(state, "maneuvers", "Warblade", env: env);
            granted = slots.FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(granted);
            Assert.AreEqual("Mountain Hammer", granted.Element);

            // Pruning removes when not active
            engine.PruneStaleGrantedSlots(state, Enumerable.Empty<(string, string, ProgressionSlotKey)>());
            slots = engine.GetSlots(state, "maneuvers", "Warblade", env: env);
            Assert.IsFalse(slots.Any(s => s != null && s.IsFeatBound));
        }

        [TestMethod]
        public void CharacterSession_MartialStudyAndStance_AssignSlotsWithoutEngineFeatInspection() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.classLevels.Add("Warblade");
            character.classLevels.Add("Warblade");
            var slot1 = ProgressionSlotKey.Advancement(1);
            var slot3 = ProgressionSlotKey.Advancement(3);
            character.feats.Add(new FeatAssignment(
                slot1,
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Steel Wind" } }));
            character.feats.Add(new FeatAssignment(
                slot3,
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Punishing Stance" } }));

            var session = new CharacterSession(character, catalog);

            var maneuvers = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            var maneuverSlot = maneuvers.FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(maneuverSlot);
            Assert.AreEqual("Steel Wind", maneuverSlot.Element);
            Assert.AreEqual(slot1, maneuverSlot.GrantSlot);

            var stances = session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade");
            var stanceSlot = stances.FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(stanceSlot);
            Assert.AreEqual("Punishing Stance", stanceSlot.Element);
            Assert.AreEqual(slot3, stanceSlot.GrantSlot);
        }

        [TestMethod]
        public void CharacterSession_IsClassEligible_ChecksTags_Subsystems_AndName() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "Human" };
            var session = new CharacterSession(character, catalog);

            Assert.IsTrue(session.IsClassEligible("Warblade", "adept"));
            Assert.IsFalse(session.IsClassEligible("Fighter", "adept"));

            Assert.IsTrue(session.IsClassEligible("Warblade", "martial_maneuvers"));
            Assert.IsFalse(session.IsClassEligible("Fighter", "martial_maneuvers"));

            Assert.IsTrue(session.IsClassEligible("Fighter", "Fighter"));
            Assert.IsFalse(session.IsClassEligible("Fighter", "Wizard"));

            Assert.IsTrue(session.IsClassEligible("Fighter", ""));
            Assert.IsTrue(session.IsClassEligible("Fighter", null));
        }

        [TestMethod]
        public void CharacterSession_And_ICharacterSession_HaveNoIsAdeptClassMethod() {
            var sessionMethod = typeof(CharacterSession).GetMethod("IsAdeptClass", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(sessionMethod, "CharacterSession must not define IsAdeptClass.");

            var interfaceMethod = typeof(ICharacterSession).GetMethod("IsAdeptClass", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(interfaceMethod, "ICharacterSession must not define IsAdeptClass.");
        }

        [TestMethod]
        public void SubsystemEngine_And_CharacterSession_HaveNoGetAccessibleElementsMethods() {
            var engineMethod = typeof(SubsystemEngine).GetMethod("GetAccessibleElements", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(engineMethod, "SubsystemEngine must not define GetAccessibleElements.");

            var sessionMethod = typeof(CharacterSession).GetMethod("GetAccessibleSubsystemElements", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(sessionMethod, "CharacterSession must not define GetAccessibleSubsystemElements.");

            var interfaceMethod = typeof(ICharacterSession).GetMethod("GetAccessibleSubsystemElements", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(interfaceMethod, "ICharacterSession must not define GetAccessibleSubsystemElements.");
        }

        [TestMethod]
        public void SubsystemEngine_HasNoInitiatorLevelFormulas() {
            var ilMethod = typeof(SubsystemEngine).GetMethod("GetInitiatorLevelAtCharacterLevel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(ilMethod, "SubsystemEngine must not hardcode GetInitiatorLevelAtCharacterLevel.");

            var evalMethod = typeof(SubsystemEngine).GetMethod("EvaluateMaxLevelForInitiatorLevel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(evalMethod, "SubsystemEngine must not hardcode EvaluateMaxLevelForInitiatorLevel.");
        }

        [TestMethod]
        public void SubsystemEngine_GetActiveSources_DiscoversFromClassesAndFeats() {
            var catalog = new GameRulesCatalog();

            // 1. Pure Fighter with no subsystem feats -> zero sources
            var fighterChar = new Character { race = "Human" };
            fighterChar.classLevels.Add("Fighter");
            var fighterSession = new CharacterSession(fighterChar, catalog);
            var fighterSources = fighterSession.GetSubsystemActiveSources("martial_maneuvers");
            Assert.AreEqual(0, fighterSources.Count);

            // 2. Pure Fighter with Martial Study -> discovers "Feats" source
            var slot1 = ProgressionSlotKey.Advancement(1);
            fighterChar.feats.Add(new FeatAssignment(slot1, "Martial Study"));
            fighterSession.Recalculate();
            fighterSources = fighterSession.GetSubsystemActiveSources("martial_maneuvers");
            Assert.AreEqual(1, fighterSources.Count);
            Assert.AreEqual("Feats", fighterSources[0]);

            // 3. Warblade with no feats -> discovers "Warblade" source
            var warbladeChar = new Character { race = "Human" };
            warbladeChar.classLevels.Clear();
            warbladeChar.classLevels.Add("Warblade");
            var warbladeSession = new CharacterSession(warbladeChar, catalog);
            var warbladeSources = warbladeSession.GetSubsystemActiveSources("martial_maneuvers");
            Assert.AreEqual(1, warbladeSources.Count);
            Assert.AreEqual("Warblade", warbladeSources[0]);

            // 4. Warblade with Martial Study assigned to Warblade -> only "Warblade" source
            warbladeChar.feats.Add(new FeatAssignment(
                slot1,
                "Martial Study",
                new Dictionary<string, string> { { "class", "Warblade" } }));
            warbladeSession.Recalculate();
            warbladeSources = warbladeSession.GetSubsystemActiveSources("martial_maneuvers");
            Assert.AreEqual(1, warbladeSources.Count);
            Assert.AreEqual("Warblade", warbladeSources[0]);
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void SubsystemEngine_ValidateChoice_WorksPurelyThroughDeclarativeActiveSlotState() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            var engine = new SubsystemEngine(martialDef);
            var state = new SubsystemState();
            var env = new SubsystemEnvironment(catalog: catalog);

            var stanceDescriptor = new ChoiceDescriptor("stance", "Choose Stance", "martial_maneuvers", filter: "Stance", minimumPrerequisiteCount: 1);

            // Without any active slots, selecting Flame's Blessing (Desert Wind stance) requires 1 Desert Wind maneuver
            var warningsBefore = engine.ValidateChoice(state, stanceDescriptor, "Flame's Blessing", "Feats", env: env);
            Assert.AreEqual(1, warningsBefore.Count);
            Assert.AreEqual(ValidationCategory.Prerequisite, warningsBefore[0].Category);
            StringAssert.Contains(warningsBefore[0].Message, "Requires 1 Desert Wind maneuver, but only 0 known.");

            // Directly grant a Desert Wind maneuver slot to the state (declarative active slot state)
            var slot1 = ProgressionSlotKey.Advancement(1);
            engine.GrantSlot(state, "maneuvers", "Burning Blade", "Feats", slot1, env: env);

            // Now validating Flame's Blessing purely checks state without any temporal slicing or character feats lookup
            var warningsAfter = engine.ValidateChoice(state, stanceDescriptor, "Flame's Blessing", "Feats", env: env);
            Assert.AreEqual(0, warningsAfter.Count, "Active slot in engine must satisfy discipline prerequisite purely through declarative slot state.");
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void CharacterSession_MartialStudyAndStance_PrerequisiteValidation_IdenticalOnLiveSessionAndSnapshots() {
            var catalog = new GameRulesCatalog();
            var martialStance = catalog.GetFeat("Martial Stance");
            var stanceDescriptor = martialStance.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            var slot3 = ProgressionSlotKey.Advancement(3);
            character.feats.Add(new FeatAssignment(
                slot1,
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Burning Blade" } }));
            character.feats.Add(new FeatAssignment(slot3, "Martial Stance"));

            var liveSession = new CharacterSession(character, catalog);
            var snapSession = liveSession.GetSessionAtLevel(3);

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                targetSource: "Feats",
                descriptor: stanceDescriptor,
                slot: slot3
            );

            var liveWarnings = liveSession.ValidateProgressionChoice(context);
            var snapWarnings = snapSession.ValidateProgressionChoice(context);

            Assert.AreEqual(0, liveWarnings.Count, "Live session must pass prerequisite validation.");
            Assert.AreEqual(0, snapWarnings.Count, "Snapshot session must pass prerequisite validation identically to live session.");
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void CharacterSession_MartialStance_PrerequisiteValidation_FailsOnSnapshotPriorToStudyAcquisition() {
            var catalog = new GameRulesCatalog();
            var martialStance = catalog.GetFeat("Martial Stance");
            var stanceDescriptor = martialStance.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            var slot3 = ProgressionSlotKey.Advancement(3);
            character.feats.Add(new FeatAssignment(slot1, "Martial Stance"));
            character.feats.Add(new FeatAssignment(
                slot3,
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Burning Blade" } }));

            var liveSession = new CharacterSession(character, catalog);

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                targetSource: "Feats",
                descriptor: stanceDescriptor,
                slot: slot1
            );

            var warnings = liveSession.ValidateProgressionChoice(context);
            Assert.AreEqual(1, warnings.Count, "Validating Level 1 feat choice must fail because prerequisite feat was acquired at Level 3.");
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "Requires 1 Desert Wind maneuver, but only 0 known.");
        }

        [TestMethod]
        public void SubsystemDefinition_PrerequisiteProperty_SerializationRoundTrip() {
            var def = new SubsystemDefinition("shadow_magic", "Shadow Magic") {
                PrerequisiteProperty = "path",
                PrerequisiteUnit = "mystery"
            };

            var json = (JObject)def.ToJson();
            var subJson = (JObject?)json["subsystem"];
            Assert.IsNotNull(subJson);
            Assert.AreEqual("path", (string?)subJson["prerequisite_property"]);
            Assert.AreEqual("mystery", (string?)subJson["prerequisite_unit"]);

            var deserialized = new SubsystemDefinition(json);
            Assert.AreEqual("path", deserialized.PrerequisiteProperty);
            Assert.AreEqual("mystery", deserialized.PrerequisiteUnit);

            // Null / omitted property round-trip
            var defOmitted = new SubsystemDefinition("psionics", "Psionics");
            var jsonOmitted = (JObject)defOmitted.ToJson();
            var subJsonOmitted = (JObject?)jsonOmitted["subsystem"];
            Assert.IsNotNull(subJsonOmitted);
            Assert.IsNull(subJsonOmitted["prerequisite_property"]);

            var deserializedOmitted = new SubsystemDefinition(jsonOmitted);
            Assert.IsNull(deserializedOmitted.PrerequisiteProperty);
        }

        [TestMethod]
        public void ManeuversResource_DeclaresPrerequisiteProperty() {
            var catalog = new GameRulesCatalog();
            var def = catalog.GetSubsystem("martial_maneuvers");
            Assert.IsNotNull(def);
            Assert.AreEqual("discipline", def.PrerequisiteProperty);
            Assert.AreEqual("maneuver", def.PrerequisiteUnit);
        }

        [TestMethod]
        public void SubsystemEngine_CountSamePropertyKnown_PartitionsByConfiguredProperty() {
            var def = new SubsystemDefinition("test_magic", "Test Magic") {
                PrerequisiteProperty = "discipline"
            };
            var group = new SlotGroupDefinition(
                name: "powers",
                fixedCapacity: 5
            );
            def.SlotGroups["powers"] = group;

            var elem1 = new SubsystemElement { Name = "Power A" };
            elem1.SetProperty("discipline", "Psychokinesis");
            var elem2 = new SubsystemElement { Name = "Power B" };
            elem2.SetProperty("discipline", "Psychokinesis");
            var elem3 = new SubsystemElement { Name = "Power C" };
            elem3.SetProperty("discipline", "Telepathy");

            def.Elements["Power A"] = elem1;
            def.Elements["Power B"] = elem2;
            def.Elements["Power C"] = elem3;

            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            engine.AssignSlot(state, "powers", 0, "Power A");
            engine.AssignSlot(state, "powers", 1, "Power B");
            engine.AssignSlot(state, "powers", 2, "Power C");

            // Counts for Psychokinesis
            Assert.AreEqual(2, engine.CountSamePropertyKnown(state, "discipline", "Psychokinesis"));
            // Counts for Telepathy
            Assert.AreEqual(1, engine.CountSamePropertyKnown(state, "discipline", "Telepathy"));
            // Counts for unknown discipline
            Assert.AreEqual(0, engine.CountSamePropertyKnown(state, "discipline", "Clairsentience"));

            // Null or empty property name -> counts all known distinct elements across slot groups
            Assert.AreEqual(3, engine.CountSamePropertyKnown(state, null, null));
            Assert.AreEqual(3, engine.CountSamePropertyKnown(state, "", ""));

            // Exclude element name
            Assert.AreEqual(1, engine.CountSamePropertyKnown(state, "discipline", "Psychokinesis", excludeElementName: "Power A"));
            Assert.AreEqual(2, engine.CountSamePropertyKnown(state, null, null, excludeElementName: "Power A"));
        }

        [TestMethod]
        public void SubsystemEngine_ValidateChoice_DynamicPrerequisitePropertyAndWarningFormatting() {
            var def = new SubsystemDefinition("shadow_magic", "Shadow Magic") {
                PrerequisiteProperty = "path",
                PrerequisiteUnit = "mystery"
            };
            var group = new SlotGroupDefinition(
                name: "mysteries",
                fixedCapacity: 5
            );
            def.SlotGroups["mysteries"] = group;

            var m1 = new SubsystemElement { Name = "Shadow Skin" };
            m1.SetProperty("path", "Cloak of Shadows");
            m1.SetProperty("prerequisiteCount", 0);

            var m2 = new SubsystemElement { Name = "Shadow Veil" };
            m2.SetProperty("path", "Cloak of Shadows");
            m2.SetProperty("prerequisiteCount", 1);

            def.Elements["Shadow Skin"] = m1;
            def.Elements["Shadow Veil"] = m2;

            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();

            // 0 Cloak of Shadows known -> warns for 1 mystery
            var warnings = engine.ValidateChoice(state, null, "Shadow Veil");
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            Assert.AreEqual("Requires 1 Cloak of Shadows mystery, but only 0 known.", warnings[0].Message);

            // Learn m1 -> satisfies prerequisite
            engine.AssignSlot(state, "mysteries", 0, "Shadow Skin");
            var satisfied = engine.ValidateChoice(state, null, "Shadow Veil");
            Assert.AreEqual(0, satisfied.Count);
        }

        [TestMethod]
        public void SubsystemEngine_ValidateChoice_UnpartitionedPrerequisites_WhenPrerequisitePropertyNull() {
            var def = new SubsystemDefinition("truenaming", "Truenaming") {
                PrerequisiteUnit = "utterance"
            };
            var group = new SlotGroupDefinition(
                name: "utterances",
                fixedCapacity: 5
            );
            def.SlotGroups["utterances"] = group;

            var u1 = new SubsystemElement { Name = "Word of Minor Nurture" };
            u1.SetProperty("prerequisiteCount", 0);

            var u2 = new SubsystemElement { Name = "Word of Moderate Nurture" };
            u2.SetProperty("prerequisiteCount", 2);

            def.Elements["Word of Minor Nurture"] = u1;
            def.Elements["Word of Moderate Nurture"] = u2;

            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();

            // 0 utterances known -> requires 2 utterances (plural)
            var warnings0 = engine.ValidateChoice(state, null, "Word of Moderate Nurture");
            Assert.AreEqual(1, warnings0.Count);
            Assert.AreEqual("Requires 2 utterances, but only 0 known.", warnings0[0].Message);

            // Learn 1 utterance -> requires 2 utterances, only 1 known
            engine.AssignSlot(state, "utterances", 0, "Word of Minor Nurture");
            var warnings1 = engine.ValidateChoice(state, null, "Word of Moderate Nurture");
            Assert.AreEqual(1, warnings1.Count);
            Assert.AreEqual("Requires 2 utterances, but only 1 known.", warnings1[0].Message);
        }

        [TestMethod]
        public void SubsystemEngine_Validate_EvaluatesDynamicPrerequisites() {
            var def = new SubsystemDefinition("shadow_magic", "Shadow Magic") {
                PrerequisiteProperty = "path",
                PrerequisiteUnit = "mystery"
            };
            var group = new SlotGroupDefinition(
                name: "mysteries",
                fixedCapacity: 5
            );
            def.SlotGroups["mysteries"] = group;

            var m1 = new SubsystemElement { Name = "Shadow Veil" };
            m1.SetProperty("path", "Cloak of Shadows");
            m1.SetProperty("prerequisiteCount", 1);
            def.Elements["Shadow Veil"] = m1;

            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            engine.AssignSlot(state, "mysteries", 0, "Shadow Veil");

            var warnings = engine.Validate(state);
            Assert.IsTrue(warnings.Any(w => w.Contains("Shadow Veil requires 1 Cloak of Shadows mystery, but only 1 known.") == false &&
                                            w.Contains("Shadow Veil requires 1 Cloak of Shadows mystery, but only 0 known.")),
                $"Expected prerequisite warning from Validate, got: {string.Join(", ", warnings)}");
        }

        [TestMethod]
        public void StateCapacityDefinition_ExplicitConstructorAndJson_RoundTrips() {
            var def = new StateCapacityDefinition(new[] { "available", "expended", "withheld" }, "maneuvers readied:{source}", "readied");
            Assert.AreEqual(3, def.States.Count);
            Assert.AreEqual("available", def.States[0]);
            Assert.AreEqual("expended", def.States[1]);
            Assert.AreEqual("withheld", def.States[2]);
            Assert.AreEqual("maneuvers readied:{source}", def.Stat);
            Assert.AreEqual("readied", def.Label);

            var json = def.ToJson();
            Assert.AreEqual("maneuvers readied:{source}", (string?)json["stat"]);
            Assert.AreEqual("readied", (string?)json["label"]);
            var statesArr = json["states"] as JArray;
            Assert.IsNotNull(statesArr);
            Assert.AreEqual(3, statesArr!.Count);

            var deserialized = new StateCapacityDefinition(json);
            Assert.AreEqual(3, deserialized.States.Count);
            Assert.AreEqual("available", deserialized.States[0]);
            Assert.AreEqual("expended", deserialized.States[1]);
            Assert.AreEqual("withheld", deserialized.States[2]);
            Assert.AreEqual("maneuvers readied:{source}", deserialized.Stat);
            Assert.AreEqual("readied", deserialized.Label);

            // Null json constructor test
            var empty = new StateCapacityDefinition((JObject)null!);
            Assert.AreEqual(0, empty.States.Count);
            Assert.AreEqual(string.Empty, empty.Stat);
            Assert.AreEqual(string.Empty, empty.Label);
        }

        [TestMethod]
        public void SlotGroupDefinition_StateCapacities_JsonRoundTrip() {
            var group = new SlotGroupDefinition(
                name: "maneuvers",
                capacityStat: "maneuvers known:{source}",
                defaultState: "unreadied",
                states: new[] { "unreadied", "available", "expended", "withheld" },
                stateCapacities: new[] {
                    new StateCapacityDefinition(
                        new[] { "available", "expended", "withheld" },
                        "maneuvers readied:{source}",
                        "readied"
                    )
                }
            );

            var json = (JObject)group.ToJson();
            var scArr = json["state_capacities"] as JArray;
            Assert.IsNotNull(scArr);
            Assert.AreEqual(1, scArr.Count);

            var deserialized = new SlotGroupDefinition(json);
            Assert.AreEqual(1, deserialized.StateCapacities.Count);
            Assert.AreEqual("readied", deserialized.StateCapacities[0].Label);
            Assert.AreEqual("maneuvers readied:{source}", deserialized.StateCapacities[0].Stat);
            Assert.AreEqual(3, deserialized.StateCapacities[0].States.Count);
        }

        [TestMethod]
        public void SubsystemEngine_Validate_GenericStateCapacities_EmitsDynamicCapacityWarning() {
            var def = new SubsystemDefinition("custom_magic", "Custom Magic");
            var group = new SlotGroupDefinition(
                name: "auras",
                fixedCapacity: 5,
                defaultState: "dormant",
                states: new[] { "dormant", "radiating" },
                stateCapacities: new[] {
                    new StateCapacityDefinition(
                        new[] { "radiating" },
                        "active auras:{source}",
                        "radiant"
                    )
                }
            );
            def.SlotGroups["auras"] = group;

            def.Elements["Solar Flare"] = new SubsystemElement { Name = "Solar Flare" };
            def.Elements["Lunar Beam"] = new SubsystemElement { Name = "Lunar Beam" };

            var character = new Character();
            character.paramValues["active auras:paladin"] = 1;
            var env = new SubsystemEnvironment(character: character);

            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            engine.AssignSlot(state, "auras", 0, "Solar Flare", "radiating", "Paladin", env: env);
            engine.AssignSlot(state, "auras", 1, "Lunar Beam", "radiating", "Paladin", env: env);

            var warnings = engine.Validate(state, env);
            Assert.IsTrue(warnings.Any(w => w.Contains("Paladin has 2 radiant auras, exceeding maximum of 1.")),
                $"Expected capacity warning, got: {string.Join("; ", warnings)}");
        }

        [TestMethod]
        public void SubsystemEngine_TransitionSlot_ActiveStateClamping_UsesStateCapacities() {
            var def = new SubsystemDefinition("custom_magic", "Custom Magic");
            var group = new SlotGroupDefinition(
                name: "stances",
                fixedCapacity: 5,
                defaultState: "inactive",
                states: new[] { "inactive", "active" },
                stateCapacities: new[] {
                    new StateCapacityDefinition(
                        new[] { "active" },
                        "max active stances",
                        "active"
                    )
                }
            );
            def.SlotGroups["stances"] = group;

            def.Elements["Stance 1"] = new SubsystemElement { Name = "Stance 1" };
            def.Elements["Stance 2"] = new SubsystemElement { Name = "Stance 2" };

            def.Verbs["adopt"] = new List<SubsystemStep> {
                new SubsystemStep(type: "transition", slotGroup: "stances", selector: "invoked", fromState: "*", toState: "active")
            };

            var character = new Character();
            character.paramValues["max active stances"] = 1;
            var env = new SubsystemEnvironment(character: character);

            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            engine.AssignSlot(state, "stances", 0, "Stance 1", "active", env: env);
            engine.AssignSlot(state, "stances", 1, "Stance 2", "inactive", env: env);

            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, env: env));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 1, env: env));

            // Adopting second stance should clamp and deactivate the first stance
            engine.ExecuteVerb(state, "adopt", "stances", 1, env: env);

            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 0, env: env));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 1, env: env));
        }

        [TestMethod]
        public void ChoiceDescriptor_SlotGroup_RoundTripSerialization() {
            var descriptor = new ChoiceDescriptor("stance", "Choose stance", "SubsystemElements", slotGroup: "stances");
            Assert.AreEqual("stances", descriptor.SlotGroup);

            var json = descriptor.ToJson() as JObject;
            Assert.IsNotNull(json);
            Assert.AreEqual("stances", (string?)json["slotGroup"]);

            var deserialized = new ChoiceDescriptor(json);
            Assert.AreEqual("stances", deserialized.SlotGroup);
        }

        [TestMethod]
        public void FeatsResource_MartialStanceAndStudy_DeclareSlotGroup() {
            var catalog = new GameRulesCatalog();
            var stance = catalog.GetFeat("Martial Stance");
            var stanceChoice = stance.Choices.FirstOrDefault(c => c.Id == "stance");
            Assert.IsNotNull(stanceChoice);
            Assert.AreEqual("stances", stanceChoice.SlotGroup);

            var study = catalog.GetFeat("Martial Study");
            var maneuverChoice = study.Choices.FirstOrDefault(c => c.Id == "maneuver");
            Assert.IsNotNull(maneuverChoice);
            Assert.AreEqual("maneuvers", maneuverChoice.SlotGroup);
        }

        private static void SetStat(EffectPool pool, string statName, int value) {
            if (!pool.stats.ContainsKey(statName)) {
                pool.AddStat(new Statistic(statName));
            }
            pool.AddEffect(new Effect($"Base {statName}").AddModifier(statName, new Modifier(value, ModifierTypes.UNTYPED)));
        }

        [TestMethod]
        public void SubsystemEngine_ValidateChoice_EmitsCapacityWarning_WhenSlotGroupCapacityReached() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            var effects = new EffectPool(new Character());
            SetStat(effects, "stances known:feats", 1);
            var env = new SubsystemEnvironment(effects: effects, catalog: catalog);
            var engine = new SubsystemEngine(martialDef);
            var state = new SubsystemState();

            var stanceDescriptor = new ChoiceDescriptor("stance", "Choose stance", "SubsystemElements", filter: "stance", slotGroup: "stances");

            // When 0 slots assigned, candidate choice passes without capacity warning
            var warnings0 = engine.ValidateChoice(state, stanceDescriptor, "Punishing Stance", "Feats", env: env);
            Assert.IsFalse(warnings0.Any(w => w.Category == ValidationCategory.Capacity));

            var slot1 = ProgressionSlotKey.Advancement(1);
            var slot3 = ProgressionSlotKey.Advancement(3);

            // Assign 1 slot for Feats bound to "Level 1"
            engine.GrantSlot(state, "stances", "Punishing Stance", "Feats", slot1, env: env);

            // Validating for another slot ("Level 3") exceeds capacity (1)
            var warnings1 = engine.ValidateChoice(state, stanceDescriptor, "Blood in the Water", "Feats", slot3, env: env);
            Assert.IsTrue(warnings1.Any(w => w.Category == ValidationCategory.Capacity && w.Message.Contains("Selection exceeds stances capacity (1) for Feats.")));

            // Validating for the same slot ("Level 1") excludes it and does NOT warn
            var warningsReSelect = engine.ValidateChoice(state, stanceDescriptor, "Blood in the Water", "Feats", slot1, env: env);
            Assert.IsFalse(warningsReSelect.Any(w => w.Category == ValidationCategory.Capacity));
        }

        [TestMethod]
        public void SubsystemEngine_ValidateChoice_CapacityWarning_FormatsWithoutSource_WhenSourceNullOrEmpty() {
            var def = new SubsystemDefinition("custom_auras", "Custom Auras");
            var group = new SlotGroupDefinition(
                name: "auras",
                fixedCapacity: 1,
                capacityStat: "max auras"
            );
            def.SlotGroups["auras"] = group;
            def.Elements["Solar Flare"] = new SubsystemElement { Name = "Solar Flare" };
            def.Elements["Lunar Beam"] = new SubsystemElement { Name = "Lunar Beam" };

            var descriptor = new ChoiceDescriptor("aura", "Choose aura", "SubsystemElements", slotGroup: "auras");
            var state = new SubsystemState();
            var env = new SubsystemEnvironment(new EffectPool(new Character()), new Equipped(), new Character(), new FakeRulesCatalog());
            var engine = new SubsystemEngine(def);
            engine.AssignSlot(state, "auras", 0, "Solar Flare", env: env);

            var warnings = engine.ValidateChoice(state, descriptor, "Lunar Beam", null, env: env);
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(ValidationCategory.Capacity, warnings[0].Category);
            Assert.AreEqual("Selection exceeds auras capacity (1).", warnings[0].Message);
        }

        [TestMethod]
        public void SubsystemEngine_Validate_EmitsCharacterCapacityWarning_WhenDistinctSourcesNotOne() {
            var def = new SubsystemDefinition("martial_maneuvers", "Martial Maneuvers");
            var group = new SlotGroupDefinition(
                name: "stances",
                fixedCapacity: 5,
                defaultState: "inactive",
                states: new[] { "inactive", "active" },
                stateCapacities: new[] {
                    new StateCapacityDefinition(
                        new[] { "active" },
                        "active stances",
                        "active"
                    )
                }
            );
            def.SlotGroups["stances"] = group;

            def.Elements["Punishing Stance"] = new SubsystemElement { Name = "Punishing Stance" };
            def.Elements["Flame's Blessing"] = new SubsystemElement { Name = "Flame's Blessing" };

            var character = new Character();
            character.paramValues["active stances"] = 1;
            var env = new SubsystemEnvironment(character: character);

            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "active", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 1, "Flame's Blessing", "active", "Swordsage", env: env);

            var warnings = engine.Validate(state, env);
            Assert.IsTrue(warnings.Any(w => w == "Character has 2 active stances, exceeding maximum of 1."),
                $"Expected 'Character has 2 active stances, exceeding maximum of 1.', got: {string.Join("; ", warnings)}");
        }

        [TestMethod]
        public void SubsystemEngine_TransitionSlot_DynamicStateClamping_CustomNonActiveState() {
            var def = new SubsystemDefinition("custom_auras", "Custom Auras");
            var group = new SlotGroupDefinition(
                name: "auras",
                fixedCapacity: 5,
                defaultState: "dormant",
                states: new[] { "dormant", "radiating" },
                stateCapacities: new[] {
                    new StateCapacityDefinition(
                        new[] { "radiating" },
                        "max radiating auras",
                        "radiant"
                    )
                }
            );
            def.SlotGroups["auras"] = group;

            def.Elements["Solar Flare"] = new SubsystemElement { Name = "Solar Flare" };
            def.Elements["Lunar Beam"] = new SubsystemElement { Name = "Lunar Beam" };

            def.Verbs["radiate"] = new List<SubsystemStep> {
                new SubsystemStep(type: "transition", slotGroup: "auras", selector: "invoked", fromState: "*", toState: "radiating")
            };

            var character = new Character();
            character.paramValues["max radiating auras"] = 1;
            var env = new SubsystemEnvironment(character: character);

            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            engine.AssignSlot(state, "auras", 0, "Solar Flare", "radiating", env: env);
            engine.AssignSlot(state, "auras", 1, "Lunar Beam", "dormant", env: env);

            Assert.AreEqual("radiating", engine.GetSlotState(state, "auras", 0, env: env));
            Assert.AreEqual("dormant", engine.GetSlotState(state, "auras", 1, env: env));

            // Radiating second aura should clamp and demote the first aura to dormant
            engine.ExecuteVerb(state, "radiate", "auras", 1, env: env);

            Assert.AreEqual("dormant", engine.GetSlotState(state, "auras", 0, env: env));
            Assert.AreEqual("radiating", engine.GetSlotState(state, "auras", 1, env: env));
        }

        [TestMethod]
        public void DispatchLifecycle_ResolvesClassOverrideWithDefinitionFallback_PerSource() {
            var def = new SubsystemDefinition("test_sub", "Test Sub");
            def.SlotGroups["slots"] = new SlotGroupDefinition(
                name: "slots",
                capacityStat: "cap:{source}",
                states: new[] { "ready", "spent", "dealt" },
                defaultState: "ready");
            def.Verbs["reset_all"] = new List<SubsystemStep> {
                SubsystemStep.Transition("slots", "ready", fromState: "*", selector: "all")
            };
            def.Verbs["deal_all"] = new List<SubsystemStep> {
                SubsystemStep.Transition("slots", "dealt", fromState: "*", selector: "all")
            };
            def.Lifecycle["on_combat_start"] = "reset_all";
            def.Lifecycle["on_combat_end"] = "reset_all";
            def.Elements["Alpha"] = new SubsystemElement { Name = "Alpha" };
            def.Elements["Beta"] = new SubsystemElement { Name = "Beta" };
            Assert.AreEqual("reset_all", def.Lifecycle["on_combat_start"]);
            Assert.AreEqual("reset_all", def.Lifecycle["on_combat_end"]);

            var featureA = new SubsystemFeature();
            featureA.Lifecycle["on_combat_start"] = "deal_all";
            var classA = new CharacterClass(
                name: "ClassA",
                hitDie: 8,
                skillPoints: 2,
                baseAttackBonus: CharacterClass.BonusProgression.FAST,
                baseFortSave: CharacterClass.BonusProgression.FAST,
                baseRefSave: CharacterClass.BonusProgression.SLOW,
                baseWillSave: CharacterClass.BonusProgression.SLOW,
                subsystems: new Dictionary<string, SubsystemFeature> {
                    ["test_sub"] = featureA
                });
            var classB = new CharacterClass(
                name: "ClassB",
                hitDie: 8,
                skillPoints: 2,
                baseAttackBonus: CharacterClass.BonusProgression.FAST,
                baseFortSave: CharacterClass.BonusProgression.FAST,
                baseRefSave: CharacterClass.BonusProgression.SLOW,
                baseWillSave: CharacterClass.BonusProgression.SLOW,
                subsystems: new Dictionary<string, SubsystemFeature> {
                    ["test_sub"] = new SubsystemFeature()
                });
            Assert.AreEqual("deal_all", classA.Subsystems["test_sub"].Lifecycle["on_combat_start"]);
            Assert.AreEqual(0, classB.Subsystems["test_sub"].Lifecycle.Count);

            var fakeCatalog = new FakeRulesCatalog();
            fakeCatalog.ClassesMap["ClassA"] = classA;
            fakeCatalog.ClassesMap["ClassB"] = classB;
            fakeCatalog.SubsystemsMap["test_sub"] = def;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("ClassA");
            character.classLevels.Add("ClassB");
            character.paramValues["cap:classa"] = 1;
            character.paramValues["cap:classb"] = 1;

            var env = new SubsystemEnvironment(new EffectPool(character), new Equipped(), character, fakeCatalog);
            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            engine.AssignSlot(state, "slots", 0, "Alpha", "spent", "ClassA", env: env);
            engine.AssignSlot(state, "slots", 0, "Beta", "spent", "ClassB", env: env);

            var req = engine.DispatchLifecycle(state, "on_combat_start", env);
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            Assert.AreEqual("dealt", engine.GetSlotState(state, "slots", 0, "ClassA", env));
            Assert.AreEqual("ready", engine.GetSlotState(state, "slots", 0, "ClassB", env));

            var noOpReq = engine.DispatchLifecycle(state, "on_combat_round", env);
            Assert.AreEqual(TimelineRefreshRequirement.None, noOpReq);

            var endReq = engine.DispatchLifecycle(state, "on_combat_end", env);
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, endReq);
            Assert.AreEqual("ready", engine.GetSlotState(state, "slots", 0, "ClassA", env));
            Assert.AreEqual("ready", engine.GetSlotState(state, "slots", 0, "ClassB", env));
        }

        // Source: Tome of Battle, pp. 43-44, 86, 89-90
        [TestMethod]
        public void SubsystemEngine_Validate_RejectsCircularSameDisciplineBootstrapping_AndAcceptsGatewayChain() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:warblade", 3);
            SetStat(effects, "stances known:warblade", 1);
            SetStat(effects, "max maneuver level:warblade", 1);
            SetStat(effects, "max stance level:warblade", 1);
            var env = new SubsystemEnvironment(effects: effects, catalog: catalog);

            var engine = new SubsystemEngine(martialDef);
            var state = new SubsystemState();
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            engine.SetProgressionSlot(state, "maneuvers", "Warblade", wb1, 0, "Sudden Leap", env);
            engine.SetProgressionSlot(state, "stances", "Warblade", wb1, 0, "Blood in the Water", env);

            // 1. Sudden Leap (prereq 1) + Blood in the Water (prereq 1) with no 0-prereq gateway -> both warn
            var circularWarnings = engine.Validate(state, env);
            Assert.IsTrue(circularWarnings.Any(w => w.Contains("Sudden Leap requires 1 Tiger Claw maneuver, but only 0 known")),
                "Sudden Leap must not be satisfied by Blood in the Water alone.");
            Assert.IsTrue(circularWarnings.Any(w => w.Contains("Blood in the Water requires 1 Tiger Claw maneuver, but only 0 known")),
                "Blood in the Water must not be satisfied by Sudden Leap alone.");

            // 2. Adding Wolf Fang Strike (prereq 0) resolves the chain cleanly
            engine.SetProgressionSlot(state, "maneuvers", "Warblade", wb1, 1, "Wolf Fang Strike", env);
            var validWarnings = engine.Validate(state, env);
            Assert.IsFalse(validWarnings.Any(w => w.Contains("Tiger Claw")),
                "Adding Wolf Fang Strike must satisfy both Sudden Leap and Blood in the Water.");
        }

        [TestMethod]
        public void PoolDefinition_Levels_SerializesWhenNonEmpty_AndOmitsWhenEmpty() {
            var leveled = new PoolDefinition(
                id: "spell_slots",
                name: "Spell Slots",
                capacityStat: "{source} spell slots level {level}",
                defaultCapacity: 0,
                levels: new[] { 0, 1, 2 });

            var json = (JObject)leveled.ToJson();
            Assert.IsNotNull(json["levels"]);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, json["levels"]!.Select(t => (int)t).ToArray());

            var roundTripped = new PoolDefinition(json);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, roundTripped.Levels.ToArray());

            var flat = new PoolDefinition(id: "ki", name: "Ki", capacityStat: "ki_max");
            var flatJson = (JObject)flat.ToJson();
            Assert.IsNull(flatJson["levels"]);
            Assert.AreEqual(0, flat.Levels.Count);
        }

        [TestMethod]
        public void PoolOperations_SourceAndLevelScoped_IsolateCapacityValueConsumeRechargeAndPersistence() {
            var def = new SubsystemDefinition("magic", "Magic");
            def.Pools["spell_slots"] = new PoolDefinition(
                id: "spell_slots",
                name: "Spell Slots",
                capacityStat: "{source} spell slots level {level}",
                defaultCapacity: 0,
                levels: new[] { 0, 1, 2 });

            var character = new Character();
            var effects = new EffectPool(character);
            SetStat(effects, "wizard spell slots level 0", 4);
            SetStat(effects, "wizard spell slots level 1", 3);
            SetStat(effects, "cleric spell slots level 1", 2);

            var env = new SubsystemEnvironment(effects, new Equipped(), character, new FakeRulesCatalog());
            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();

            Assert.AreEqual(4, engine.GetPoolCapacity("spell_slots", "Wizard", 0, env));
            Assert.AreEqual(3, engine.GetPoolCapacity("spell_slots", "Wizard", 1, env));
            Assert.AreEqual(2, engine.GetPoolCapacity("spell_slots", "Cleric", 1, env));
            Assert.AreEqual(0, engine.GetPoolCapacity("spell_slots", "Wizard", 2, env));

            Assert.AreEqual(4, engine.GetPoolValue(state, "spell_slots", "Wizard", 0, env));
            Assert.AreEqual(3, engine.GetPoolValue(state, "spell_slots", "Wizard", 1, env));
            Assert.AreEqual(2, engine.GetPoolValue(state, "spell_slots", "Cleric", 1, env));

            engine.ConsumePool(state, "spell_slots", 1, "Wizard", 1, env);
            Assert.AreEqual(2, engine.GetPoolValue(state, "spell_slots", "Wizard", 1, env));
            Assert.AreEqual(4, engine.GetPoolValue(state, "spell_slots", "Wizard", 0, env), "Other level must remain isolated.");
            Assert.AreEqual(2, engine.GetPoolValue(state, "spell_slots", "Cleric", 1, env), "Other source must remain isolated.");

            engine.RechargePool(state, "spell_slots", 1, "Wizard", 1, env);
            Assert.AreEqual(3, engine.GetPoolValue(state, "spell_slots", "Wizard", 1, env));

            engine.SetPoolValue(state, "spell_slots", 1, "Cleric", 1, env);
            Assert.AreEqual(1, engine.GetPoolValue(state, "spell_slots", "Cleric", 1, env));
            engine.SetPoolValue(state, "spell_slots", 99, "Cleric", 1, env);
            Assert.AreEqual(2, engine.GetPoolValue(state, "spell_slots", "Cleric", 1, env), "SetPoolValue must clamp to scoped capacity.");
            engine.ConsumePool(state, "spell_slots", 1, "Cleric", 1, env);
            Assert.AreEqual(1, engine.GetPoolValue(state, "spell_slots", "Cleric", 1, env));

            // Persistence round-trip via SubsystemState JSON
            var reloadedState = new SubsystemState((JObject)state.ToJson());
            Assert.AreEqual(1, engine.GetPoolValue(reloadedState, "spell_slots", "Cleric", 1, env));
            Assert.AreEqual(3, engine.GetPoolValue(reloadedState, "spell_slots", "Wizard", 1, env));
        }

        [TestMethod]
        public void SlotGroupDefinition_MissingAllowDuplicates_ThrowsInvalidOperationException() {
            var json = JObject.Parse(@"{
                ""name"": ""infusions"",
                ""fixed_capacity"": 2
            }");

            Assert.ThrowsException<InvalidOperationException>(() => new SlotGroupDefinition(json));
        }

        [TestMethod]
        public void SlotGroupDefinition_AllowDuplicates_JsonRoundTrip() {
            var groupTrue = new SlotGroupDefinition(name: "infusions", allowDuplicates: true);
            var jsonTrue = (JObject)groupTrue.ToJson();
            Assert.AreEqual(true, (bool?)jsonTrue["allow_duplicates"]);
            var roundTrippedTrue = new SlotGroupDefinition(jsonTrue);
            Assert.IsTrue(roundTrippedTrue.AllowDuplicates);

            var groupFalse = new SlotGroupDefinition(name: "maneuvers", allowDuplicates: false);
            var jsonFalse = (JObject)groupFalse.ToJson();
            Assert.AreEqual(false, (bool?)jsonFalse["allow_duplicates"]);
            var roundTrippedFalse = new SlotGroupDefinition(jsonFalse);
            Assert.IsFalse(roundTrippedFalse.AllowDuplicates);
        }

        [TestMethod]
        public void SubsystemEngine_ValidateChoice_AllowDuplicatesTrue_PermitsRepeatedElement_WhileFalseWarnsSourceConflict() {
            var defRepeatable = new SubsystemDefinition("custom_infusions", "Custom Infusions");
            defRepeatable.SlotGroups["infusions"] = new SlotGroupDefinition(
                name: "infusions",
                fixedCapacity: 3,
                allowDuplicates: true
            );
            defRepeatable.Elements["Cure Light Wounds"] = new SubsystemElement { Name = "Cure Light Wounds" };

            var repeatableEngine = new SubsystemEngine(defRepeatable);
            var repeatableState = new SubsystemState();
            repeatableEngine.AssignSlot(repeatableState, "infusions", 0, "Cure Light Wounds", "Artificer");
            var descriptor = new ChoiceDescriptor("infusion", "Choose infusion", "SubsystemElements", slotGroup: "infusions");

            var repeatableWarnings = repeatableEngine.ValidateChoice(repeatableState, descriptor, "Cure Light Wounds", "Artificer");
            Assert.IsFalse(repeatableWarnings.Any(w => w.Category == ValidationCategory.SourceConflict));

            var defUnique = new SubsystemDefinition("custom_infusions", "Custom Infusions");
            defUnique.SlotGroups["infusions"] = new SlotGroupDefinition(
                name: "infusions",
                fixedCapacity: 3,
                allowDuplicates: false
            );
            defUnique.Elements["Cure Light Wounds"] = new SubsystemElement { Name = "Cure Light Wounds" };

            var uniqueEngine = new SubsystemEngine(defUnique);
            var uniqueState = new SubsystemState();
            uniqueEngine.AssignSlot(uniqueState, "infusions", 0, "Cure Light Wounds", "Artificer");

            var uniqueWarnings = uniqueEngine.ValidateChoice(uniqueState, descriptor, "Cure Light Wounds", "Artificer");
            Assert.IsTrue(uniqueWarnings.Any(w => w.Category == ValidationCategory.SourceConflict));
        }

        [TestMethod]
        public void SubsystemEngine_Validate_AllowDuplicatesTrue_PermitsRepeatedElement_WhileFalseWarnsDuplicate() {
            var defRepeatable = new SubsystemDefinition("custom_infusions", "Custom Infusions");
            defRepeatable.SlotGroups["infusions"] = new SlotGroupDefinition(
                name: "infusions",
                fixedCapacity: 3,
                allowDuplicates: true
            );
            defRepeatable.Elements["Cure Light Wounds"] = new SubsystemElement { Name = "Cure Light Wounds" };

            var repeatableEngine = new SubsystemEngine(defRepeatable);
            var repeatableState = new SubsystemState();
            repeatableEngine.AssignSlot(repeatableState, "infusions", 0, "Cure Light Wounds", "Artificer");
            repeatableEngine.AssignSlot(repeatableState, "infusions", 1, "Cure Light Wounds", "Artificer");

            var repeatableWarnings = repeatableEngine.Validate(repeatableState);
            Assert.IsFalse(repeatableWarnings.Any(w => w.Contains("Duplicate element")));

            var defUnique = new SubsystemDefinition("custom_infusions", "Custom Infusions");
            defUnique.SlotGroups["infusions"] = new SlotGroupDefinition(
                name: "infusions",
                fixedCapacity: 3,
                allowDuplicates: false
            );
            defUnique.Elements["Cure Light Wounds"] = new SubsystemElement { Name = "Cure Light Wounds" };

            var uniqueEngine = new SubsystemEngine(defUnique);
            var uniqueState = new SubsystemState();
            uniqueEngine.AssignSlot(uniqueState, "infusions", 0, "Cure Light Wounds", "Artificer");
            uniqueEngine.AssignSlot(uniqueState, "infusions", 1, "Cure Light Wounds", "Artificer");

            var uniqueWarnings = uniqueEngine.Validate(uniqueState);
            Assert.IsTrue(uniqueWarnings.Any(w => w.Contains("Duplicate element 'Cure Light Wounds' in slot group 'infusions'")));
        }

        [TestMethod]
        public void SlotGroupDefinition_Levels_SerializesWhenNonEmpty_AndOmitsWhenEmpty() {
            var leveled = new SlotGroupDefinition(
                name: "prepared_spells",
                capacityStat: "{source} spell slots level {level}",
                allowDuplicates: true,
                levels: new[] { 0, 1, 2 });

            var json = (JObject)leveled.ToJson();
            Assert.IsNotNull(json["levels"]);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, json["levels"]!.Select(t => (int)t).ToArray());

            var roundTripped = new SlotGroupDefinition(json);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, roundTripped.Levels.ToArray());

            var flat = new SlotGroupDefinition(name: "maneuvers", allowDuplicates: false);
            var flatJson = (JObject)flat.ToJson();
            Assert.IsNull(flatJson["levels"]);
            Assert.AreEqual(0, flat.Levels.Count);
        }

        [TestMethod]
        public void SlotGroup_LeveledCapacity_ExpandsSourceAndLevel_AndIsolatesSlotsByLevel() {
            var def = new SubsystemDefinition("magic", "Magic");
            def.SlotGroups["prepared_spells"] = new SlotGroupDefinition(
                name: "prepared_spells",
                capacityStat: "{source} spell slots level {level}",
                allowDuplicates: true,
                levels: new[] { 0, 1, 2 });
            def.Elements["Prestidigitation"] = new SubsystemElement { Name = "Prestidigitation" };
            def.Elements["Magic Missile"] = new SubsystemElement { Name = "Magic Missile" };

            var character = new Character();
            var effects = new EffectPool(character);
            SetStat(effects, "wizard spell slots level 0", 4);
            SetStat(effects, "wizard spell slots level 1", 2);
            SetStat(effects, "cleric spell slots level 1", 1);

            var env = new SubsystemEnvironment(effects, new Equipped(), character, new FakeRulesCatalog());
            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();

            Assert.AreEqual(4, engine.GetSlotCapacity("prepared_spells", "Wizard", 0, env));
            Assert.AreEqual(2, engine.GetSlotCapacity("prepared_spells", "Wizard", 1, env));
            Assert.AreEqual(0, engine.GetSlotCapacity("prepared_spells", "Wizard", 2, env));
            Assert.AreEqual(1, engine.GetSlotCapacity("prepared_spells", "Cleric", 1, env));
            Assert.AreEqual(6, engine.GetSlotCapacity("prepared_spells", "Wizard", env: env));

            engine.AssignSlot(state, "prepared_spells", 0, "Prestidigitation", source: "Wizard", level: 0, env: env);
            engine.AssignSlot(state, "prepared_spells", 0, "Magic Missile", source: "Wizard", level: 1, env: env);

            var wizL0 = engine.GetSlots(state, "prepared_spells", "Wizard", 0, env);
            var wizL1 = engine.GetSlots(state, "prepared_spells", "Wizard", 1, env);
            Assert.AreEqual(4, wizL0.Count);
            Assert.AreEqual("Prestidigitation", wizL0[0].Element);
            Assert.AreEqual(0, wizL0[0].Level);
            Assert.AreEqual(2, wizL1.Count);
            Assert.AreEqual("Magic Missile", wizL1[0].Element);
            Assert.AreEqual(1, wizL1[0].Level);

            var reloadedState = new SubsystemState((JObject)state.ToJson());
            var reloadedL1 = engine.GetSlots(reloadedState, "prepared_spells", "Wizard", 1, env);
            Assert.AreEqual("Magic Missile", reloadedL1[0].Element);
            Assert.AreEqual(1, reloadedL1[0].Level);
        }

        [TestMethod]
        public void SlotGroup_LeveledMaxLevel_ExpandsSourceAndLevel() {
            var def = new SubsystemDefinition("magic", "Magic");
            def.SlotGroups["prepared_spells"] = new SlotGroupDefinition(
                name: "prepared_spells",
                capacityStat: "{source} spell slots level {level}",
                maxLevel: new MaxLevelDefinition("{source} max spell level {level}", 0),
                allowDuplicates: true,
                levels: new[] { 0, 1, 2 });

            var character = new Character();
            var effects = new EffectPool(character);
            SetStat(effects, "wizard max spell level 0", 0);
            SetStat(effects, "wizard max spell level 1", 1);
            SetStat(effects, "cleric max spell level 1", 2);

            var env = new SubsystemEnvironment(effects, new Equipped(), character, new FakeRulesCatalog());
            var engine = new SubsystemEngine(def);

            Assert.AreEqual(0, engine.GetMaxLevel("prepared_spells", "Wizard", 0, env));
            Assert.AreEqual(1, engine.GetMaxLevel("prepared_spells", "Wizard", 1, env));
            Assert.AreEqual(2, engine.GetMaxLevel("prepared_spells", "Cleric", 1, env));
        }

        private static SubsystemElement CreateLeveledElement(string name, int level) {
            var elem = new SubsystemElement { Name = name };
            elem.SetProperty("level", level);
            return elem;
        }

        [TestMethod]
        public void ValidateChoice_LeveledSlot_AllowsLowerOrEqualLevel_AndWarnsLevelGateWhenExceeded() {
            var def = new SubsystemDefinition("magic", "Magic") {
                LevelGating = new LevelGatingDefinition("level", "maximum spell level")
            };
            def.ElementStatistics["level"] = new List<string>();
            def.SlotGroups["prepared_spells"] = new SlotGroupDefinition(
                name: "prepared_spells",
                capacityStat: "{source} spell slots level {level}",
                allowDuplicates: true,
                levels: new[] { 0, 1, 2 });
            def.Elements["Prestidigitation"] = CreateLeveledElement("Prestidigitation", 0);
            def.Elements["Magic Missile"] = CreateLeveledElement("Magic Missile", 1);
            def.Elements["Fireball"] = CreateLeveledElement("Fireball", 3);

            var character = new Character();
            var effects = new EffectPool(character);
            SetStat(effects, "wizard spell slots level 2", 2);
            var env = new SubsystemEnvironment(effects, new Equipped(), character, new FakeRulesCatalog());
            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            var descriptor = new ChoiceDescriptor("spell", "Choose spell", "SubsystemElements", slotGroup: "prepared_spells");

            var lowerWarnings = engine.ValidateChoice(state, descriptor, "Magic Missile", "Wizard", slotLevel: 2, env: env);
            Assert.IsFalse(lowerWarnings.Any(w => w.Category == ValidationCategory.LevelGate),
                "Lower-level element (1) must be allowed in higher-level slot (2).");

            var exceededWarnings = engine.ValidateChoice(state, descriptor, "Fireball", "Wizard", slotLevel: 2, env: env);
            Assert.IsTrue(exceededWarnings.Any(w => w.Category == ValidationCategory.LevelGate),
                "Element exceeding slot level (3 > 2) must emit LevelGate warning.");
        }

        [TestMethod]
        public void Validate_LeveledSlot_AllowsLowerOrEqualLevel_AndWarnsWhenExceeded() {
            var def = new SubsystemDefinition("magic", "Magic") {
                LevelGating = new LevelGatingDefinition("level", "maximum spell level")
            };
            def.ElementStatistics["level"] = new List<string>();
            def.SlotGroups["prepared_spells"] = new SlotGroupDefinition(
                name: "prepared_spells",
                capacityStat: "{source} spell slots level {level}",
                allowDuplicates: true,
                levels: new[] { 0, 1, 2 });
            def.Elements["Magic Missile"] = CreateLeveledElement("Magic Missile", 1);
            def.Elements["Fireball"] = CreateLeveledElement("Fireball", 3);

            var character = new Character();
            var effects = new EffectPool(character);
            SetStat(effects, "wizard spell slots level 2", 2);
            var env = new SubsystemEnvironment(effects, new Equipped(), character, new FakeRulesCatalog());
            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();

            engine.AssignSlot(state, "prepared_spells", 0, "Magic Missile", source: "Wizard", level: 2, env: env);
            Assert.AreEqual(0, engine.Validate(state, env).Count, "Lower-level element in higher-level slot must validate cleanly.");

            engine.AssignSlot(state, "prepared_spells", 1, "Fireball", source: "Wizard", level: 2, env: env);
            var warnings = engine.Validate(state, env);
            Assert.IsTrue(warnings.Any(w => w.Contains("Fireball") && w.Contains("slot level 2")),
                $"Expected slot level warning for Fireball, got: [{string.Join("; ", warnings)}]");
        }

        [TestMethod]
        public void ValidateChoice_And_Validate_LeveledSlot_RespectGroupMaxLevel() {
            var def = new SubsystemDefinition("magic", "Magic") {
                LevelGating = new LevelGatingDefinition("level", "maximum spell level")
            };
            def.ElementStatistics["level"] = new List<string>();
            def.SlotGroups["prepared_spells"] = new SlotGroupDefinition(
                name: "prepared_spells",
                capacityStat: "{source} spell slots level {level}",
                maxLevel: new MaxLevelDefinition("{source} max spell level {level}", 0),
                allowDuplicates: true,
                levels: new[] { 0, 1, 2 });
            def.Elements["Web"] = CreateLeveledElement("Web", 2);

            var character = new Character();
            var effects = new EffectPool(character);
            SetStat(effects, "wizard spell slots level 2", 2);
            SetStat(effects, "wizard max spell level 2", 1);
            var env = new SubsystemEnvironment(effects, new Equipped(), character, new FakeRulesCatalog());
            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            var descriptor = new ChoiceDescriptor("spell", "Choose spell", "SubsystemElements", slotGroup: "prepared_spells");

            var choiceWarnings = engine.ValidateChoice(state, descriptor, "Web", "Wizard", slotLevel: 2, env: env);
            Assert.IsTrue(choiceWarnings.Any(w => w.Category == ValidationCategory.LevelGate),
                "Group MaxLevel (1) must still gate level-2 element even in level-2 slot.");

            engine.AssignSlot(state, "prepared_spells", 0, "Web", source: "Wizard", level: 2, env: env);
            var validateWarnings = engine.Validate(state, env);
            Assert.IsTrue(validateWarnings.Any(w => w.Contains("Web") && w.Contains("maximum level 1")),
                $"Expected group MaxLevel warning for Web, got: [{string.Join("; ", validateWarnings)}]");
        }

        [TestMethod]
        public void ValidateChoice_CountBuildableSamePropertyKnown_UsesSlotMinimumPrerequisiteCount_AndContextFallback_WithoutStanceHardcode() {
            var def = new SubsystemDefinition("custom_invocations", "Custom Invocations");
            def.PrerequisiteProperty = "school";
            def.PrerequisiteUnit = "invocation";
            def.SlotGroups["known"] = new SlotGroupDefinition(
                name: "known",
                fixedCapacity: 4,
                allowDuplicates: false
            );
            var least = new SubsystemElement(new JObject {
                ["name"] = "Least Blast",
                ["type"] = "invocation",
                ["school"] = "Eldritch",
                ["prerequisiteCount"] = 0
            });
            def.Elements[least.Name] = least;

            var greater = new SubsystemElement(new JObject {
                ["name"] = "Greater Blast",
                ["type"] = "invocation",
                ["school"] = "Eldritch",
                ["prerequisiteCount"] = 1
            });
            def.Elements[greater.Name] = greater;

            var featGrantKey = ProgressionSlotKey.Advancement(1);
            var descriptor = new ChoiceDescriptor("invocation", "Choose Invocation", "SubsystemElements", "invocation", slotGroup: "known");

            // 1. Slot.MinimumPrerequisiteCount = 1 blocks Least Blast from counting as buildable when no other Eldritch invocation is known.
            var engineSlotPrereq = new SubsystemEngine(def);
            var statePrereq = new SubsystemState();
            engineSlotPrereq.AssignSlot(statePrereq, "known", 0, "Least Blast", source: "Feats", grantSlot: featGrantKey);
            statePrereq.Slots["known"][0].MinimumPrerequisiteCount = 1;

            var slotPrereqWarnings = engineSlotPrereq.ValidateChoice(statePrereq, descriptor, "Greater Blast", "Feats");
            Assert.IsTrue(slotPrereqWarnings.Any(w => w.Category == ValidationCategory.Prerequisite && w.Message.Contains("only 0 known")),
                "Slot.MinimumPrerequisiteCount=1 should prevent 0-prereq element from satisfying Greater Blast without other prerequisites.");

            // 2. Slot.MinimumPrerequisiteCount = 0 falls back to SubsystemEnvironment.GetGrantMinimumPrerequisite(GrantSlot).
            var envWithFallback = new SubsystemEnvironment(grantMinimumPrerequisiteResolver: key => featGrantKey.Equals(key) ? 1 : 0);
            var stateFallback = new SubsystemState();
            engineSlotPrereq.AssignSlot(stateFallback, "known", 0, "Least Blast", source: "Feats", grantSlot: featGrantKey);

            var fallbackWarnings = engineSlotPrereq.ValidateChoice(stateFallback, descriptor, "Greater Blast", "Feats", env: envWithFallback);
            Assert.IsTrue(fallbackWarnings.Any(w => w.Category == ValidationCategory.Prerequisite && w.Message.Contains("only 0 known")),
                "SubsystemEnvironment.GetGrantMinimumPrerequisite fallback should prevent Least Blast from counting as buildable.");

            // 3. When both MinimumPrerequisiteCount and fallback are 0, Least Blast IS buildable and satisfies Greater Blast.
            var stateZero = new SubsystemState();
            engineSlotPrereq.AssignSlot(stateZero, "known", 0, "Least Blast", source: "Feats", grantSlot: featGrantKey);

            var zeroWarnings = engineSlotPrereq.ValidateChoice(stateZero, descriptor, "Greater Blast", "Feats");
            Assert.AreEqual(0, zeroWarnings.Count, "With 0 minimum prerequisite on both slot and environment, Least Blast satisfies Greater Blast.");
        }

        [TestMethod]
        public void AssignSlot_GrantSlot_And_JsonRoundTrip_PreserveMinimumPrerequisiteCount() {
            var def = new SubsystemDefinition("custom_invocations", "Custom Invocations");
            def.SlotGroups["known"] = new SlotGroupDefinition(
                name: "known",
                fixedCapacity: 4,
                allowDuplicates: false
            );
            def.Elements["Least Blast"] = new SubsystemElement(new JObject {
                ["name"] = "Least Blast",
                ["type"] = "invocation"
            });
            def.Elements["Brimstone Blast"] = new SubsystemElement(new JObject {
                ["name"] = "Brimstone Blast",
                ["type"] = "invocation"
            });

            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            var grantKey1 = ProgressionSlotKey.Advancement(1);
            var grantKey2 = ProgressionSlotKey.Advancement(3);

            engine.AssignSlot(state, "known", 0, "Least Blast", source: "Feats", grantSlot: grantKey1, level: 2, minimumPrerequisiteCount: 1);
            Assert.AreEqual(1, state.Slots["known"][0].MinimumPrerequisiteCount);
            Assert.AreEqual(2, state.Slots["known"][0].Level);

            engine.GrantSlot(state, "known", "Brimstone Blast", "Feats", grantKey2, minimumPrerequisiteCount: 2);
            var grantedSlot = state.Slots["known"].First(s => grantKey2.Equals(s.GrantSlot));
            Assert.AreEqual(2, grantedSlot.MinimumPrerequisiteCount);

            // Re-granting the same ProgressionSlotKey updates MinimumPrerequisiteCount.
            engine.GrantSlot(state, "known", "Brimstone Blast", "Feats", grantKey2, minimumPrerequisiteCount: 3);
            Assert.AreEqual(3, grantedSlot.MinimumPrerequisiteCount);

            var roundTripped = new SubsystemState((JObject)state.ToJson());
            Assert.AreEqual(1, roundTripped.Slots["known"][0].MinimumPrerequisiteCount);
            Assert.AreEqual(2, roundTripped.Slots["known"][0].Level);
            Assert.AreEqual(3, roundTripped.Slots["known"].First(s => grantKey2.Equals(s.GrantSlot)).MinimumPrerequisiteCount);
        }

        [TestMethod]
        public void StatelessEngine_MutatesSubsystemStateDirectly_WithoutDualStateSync() {
            var def = new SubsystemDefinition("test_sub", "Test Subsystem");
            def.SlotGroups["stances"] = new SlotGroupDefinition("Stances") { FixedCapacity = 2, DefaultState = "inactive" };
            def.Verbs["adopt"] = new List<SubsystemStep> {
                SubsystemStep.Transition("stances", "active", fromState: "inactive", selector: "invoked")
            };

            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();
            engine.AssignSlot(state, "stances", 0, "Stance A", stateName: "inactive");

            var req = engine.ExecuteVerb(state, "adopt", new SubsystemTarget(slotGroup: "stances", slotIndex: 0));
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            Assert.AreEqual("active", state.Slots["stances"][0].State);
        }
    }
}


