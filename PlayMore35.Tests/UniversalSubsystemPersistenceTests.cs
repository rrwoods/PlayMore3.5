using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class UniversalSubsystemPersistenceTests {
        private (CharacterSession session, FakeRulesCatalog catalog, SubsystemEngine engine) CreateSyntheticSession() {
            var baseCatalog = new GameRulesCatalog();
            var catalog = new FakeRulesCatalog(inner: baseCatalog);
            var syntheticDef = FakeRulesCatalog.CreateSyntheticAlchemySubsystem();
            catalog.RegisterSubsystem(syntheticDef);

            var character = new Character();
            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("synthetic_alchemy")!;
            return (session, catalog, engine);
        }

        [TestMethod]
        public void UniversalSlotModel_SerializesAndDeserializesExplicitly_WithOptionalGrantSlot() {
            // Slot with GrantSlot
            var grantKey = ProgressionSlotKey.Class("GuildAlchemist", 1);
            var slotWithGrant = new SubsystemSlot("Acid Flask", "prepared", "GuildAlchemist", grantKey);
            var jsonWithGrant = (JObject)slotWithGrant.ToJson();

            Assert.AreEqual("Acid Flask", (string?)jsonWithGrant["element"]);
            Assert.AreEqual("prepared", (string?)jsonWithGrant["state"]);
            Assert.AreEqual("GuildAlchemist", (string?)jsonWithGrant["source"]);
            Assert.IsNotNull(jsonWithGrant["slot"]);
            Assert.AreEqual("Class", (string?)jsonWithGrant["slot"]!["kind"]);
            Assert.AreEqual("GuildAlchemist", (string?)jsonWithGrant["slot"]!["source"]);
            Assert.AreEqual(1, (int)jsonWithGrant["slot"]!["level"]!);

            var restoredWithGrant = new SubsystemSlot(jsonWithGrant);
            Assert.AreEqual(slotWithGrant, restoredWithGrant);
            Assert.AreEqual(grantKey, restoredWithGrant.GrantSlot);

            // Slot without GrantSlot omits slot property
            var slotWithoutGrant = new SubsystemSlot("Fire Flask", "available", "HedgeWizard");
            var jsonWithoutGrant = (JObject)slotWithoutGrant.ToJson();

            Assert.AreEqual("Fire Flask", (string?)jsonWithoutGrant["element"]);
            Assert.AreEqual("available", (string?)jsonWithoutGrant["state"]);
            Assert.AreEqual("HedgeWizard", (string?)jsonWithoutGrant["source"]);
            Assert.IsNull(jsonWithoutGrant["slot"], "slot should be omitted from JSON when null.");

            var restoredWithoutGrant = new SubsystemSlot(jsonWithoutGrant);
            Assert.AreEqual(slotWithoutGrant, restoredWithoutGrant);
            Assert.IsNull(restoredWithoutGrant.GrantSlot);
        }

        [TestMethod]
        public void UniversalPoolModel_KeyedByPoolId_SerializesAndDeserializesIntegerValues() {
            var state = new SubsystemState();
            state.Pools["catalyst"] = 8;
            state.Pools["heat"] = 3;

            var json = (JObject)state.ToJson();
            Assert.IsNotNull(json["pools"]);
            var poolsObj = json.GetRequiredObject("pools");
            Assert.AreEqual(8, (int)poolsObj["catalyst"]!);
            Assert.AreEqual(3, (int)poolsObj["heat"]!);

            var restored = new SubsystemState(json);
            Assert.AreEqual(2, restored.Pools.Count);
            Assert.AreEqual(8, restored.Pools["catalyst"]);
            Assert.AreEqual(3, restored.Pools["heat"]);

            // ADR-0008: Strict integer token validation - string-encoded numbers must be rejected with zero fallback
            var nonIntJson = new JObject(
                new JProperty("pools", new JObject(
                    new JProperty("valid_int", 5),
                    new JProperty("string_encoded", "5")
                ))
            );
            var nonIntRestored = new SubsystemState(nonIntJson);
            Assert.IsTrue(nonIntRestored.Pools.ContainsKey("valid_int"));
            Assert.IsFalse(nonIntRestored.Pools.ContainsKey("string_encoded"), "String-encoded numbers must not be parsed via fallback shims.");
        }

        [TestMethod]
        public void Character_Subsystems_StoresUniformMapOfSubsystemState_SerializingToNormalizedJsonObject() {
            var character = new Character { name = "Universal Tester" };

            var alchemyState = new SubsystemState();
            alchemyState.Slots["flasks"] = new List<SubsystemSlot> {
                new SubsystemSlot("Acid Flask", "prepared", "GuildAlchemist"),
                new SubsystemSlot("Fire Flask", "empty", "HedgeWizard")
            };
            alchemyState.Pools["catalyst"] = 7;
            alchemyState.Pools["heat"] = 4;

            character.Subsystems["synthetic_alchemy"] = alchemyState;

            var json = (JObject)character.ToJson();
            Assert.IsNotNull(json["subsystems"]);
            var subObj = json.GetRequiredObject("subsystems");
            Assert.IsNotNull(subObj["synthetic_alchemy"]);

            var alchemyJson = subObj.GetRequiredObject("synthetic_alchemy");
            var slotsObj = alchemyJson.GetRequiredObject("slots");
            var poolsObj = alchemyJson.GetRequiredObject("pools");

            var flasksJson = slotsObj.GetRequiredArray("flasks");
            Assert.AreEqual(2, flasksJson.Count);
            Assert.AreEqual("Acid Flask", (string?)flasksJson[0]["element"]);
            Assert.AreEqual("Fire Flask", (string?)flasksJson[1]["element"]);

            Assert.AreEqual(7, (int)poolsObj["catalyst"]!);
            Assert.AreEqual(4, (int)poolsObj["heat"]!);

            // Deserialization via explicit constructor
            var restored = new Character(json);
            Assert.IsTrue(restored.Subsystems.ContainsKey("synthetic_alchemy"));
            var restoredState = restored.Subsystems["synthetic_alchemy"];
            Assert.IsNotNull(restoredState);
            Assert.AreEqual(2, restoredState.Slots["flasks"].Count);
            Assert.AreEqual("Acid Flask", restoredState.Slots["flasks"][0].Element);
            Assert.AreEqual("prepared", restoredState.Slots["flasks"][0].State);
            Assert.AreEqual("Fire Flask", restoredState.Slots["flasks"][1].Element);
            Assert.AreEqual("empty", restoredState.Slots["flasks"][1].State);
            Assert.AreEqual(7, restoredState.Pools["catalyst"]);
            Assert.AreEqual(4, restoredState.Pools["heat"]);
        }

        [TestMethod]
        public void Character_Deserialization_RejectsLegacyBespokeShapes_WithZeroFallbackShims() {
            // Start from valid character JSON and inject pre-ADR-0006 legacy bespoke subsystem shapes
            var baseChar = new Character { name = "Legacy Hero" };
            var legacyJson = (JObject)baseChar.ToJson();

            legacyJson["subsystems"] = new JObject(
                // Legacy pact magic shape: "slots" is JArray directly under subsystem
                new JProperty("pact_magic", new JObject(
                    new JProperty("slots", new JArray(
                        new JObject(new JProperty("name", "Amon"), new JProperty("state", "GOOD_PACT"))
                    ))
                )),
                // Legacy martial maneuvers shape: "sources" instead of "slots"
                new JProperty("martial_maneuvers", new JObject(
                    new JProperty("sources", new JObject(
                        new JProperty("Warblade", new JObject(
                            new JProperty("known", new JArray())
                        ))
                    ))
                ))
            );

            var character = new Character(legacyJson);

            // SubsystemState parsed via explicit constructor with zero fallback shims
            // In pact_magic: "slots" was a JArray instead of JObject mapping slot groups -> Slots map is empty
            Assert.IsTrue(character.Subsystems.ContainsKey("pact_magic"));
            Assert.AreEqual(0, character.Subsystems["pact_magic"].Slots.Count, "Legacy array slots must NOT be parsed via fallback shims.");

            // In martial_maneuvers: "sources" is ignored since only "slots" and "pools" are parsed
            Assert.IsTrue(character.Subsystems.ContainsKey("martial_maneuvers"));
            Assert.AreEqual(0, character.Subsystems["martial_maneuvers"].Slots.Count, "Legacy sources property must NOT be parsed via fallback shims.");
        }

        [TestMethod]
        public void CharacterSession_InitializesEnginesFromCharacterSubsystems() {
            var baseCatalog = new GameRulesCatalog();
            var catalog = new FakeRulesCatalog(inner: baseCatalog);
            var syntheticDef = FakeRulesCatalog.CreateSyntheticAlchemySubsystem();
            catalog.RegisterSubsystem(syntheticDef);

            var character = new Character();
            var state = new SubsystemState();
            state.Slots["flasks"] = new List<SubsystemSlot> {
                new SubsystemSlot("Acid Flask", "prepared", "GuildAlchemist"),
                new SubsystemSlot("Fire Flask", "empty", "HedgeWizard")
            };
            state.Pools["catalyst"] = 4;
            state.Pools["heat"] = 2;
            character.Subsystems["synthetic_alchemy"] = state;

            // CharacterSession reads from character.Subsystems
            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("synthetic_alchemy");
            Assert.IsNotNull(engine);

            Assert.AreEqual("Acid Flask", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.Element);
            Assert.AreEqual("prepared", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State);
            Assert.AreEqual("GuildAlchemist", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.Source);

            Assert.AreEqual("Fire Flask", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.Element);
            Assert.AreEqual("empty", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.State);
            Assert.AreEqual("HedgeWizard", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.Source);

            Assert.AreEqual(4, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));
            Assert.AreEqual(2, session.GetSubsystemPoolValue("synthetic_alchemy", "heat"));
        }

        [TestMethod]
        public void CharacterSession_StatelessEngine_MutatesCharacterSubsystemsDirectly() {
            var (session, _, engine) = CreateSyntheticSession();
            var character = session.Character;

            // 1. Assign slot updates subsystem state directly
            session.ExecuteSubsystemStep("synthetic_alchemy",
                SubsystemStep.Assign("flasks", "prepared"),
                new SubsystemTarget(slotIndex: 0, element: "Acid Flask", source: "GuildAlchemist"));
            var slot = session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0, "GuildAlchemist");
            Assert.IsNotNull(slot);
            Assert.AreEqual("Acid Flask", slot.Element);
            Assert.AreEqual("prepared", slot.State);
            Assert.AreEqual("GuildAlchemist", slot.Source);

            // 2. Pool operations update subsystem state directly
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "set", 6));
            Assert.AreEqual(6, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "consume", 2));
            Assert.AreEqual(4, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "recharge", 5));
            Assert.AreEqual(9, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            // 3. Transitions update subsystem state directly
            session.ExecuteSubsystemStep("synthetic_alchemy",
                SubsystemStep.Transition("flasks", "expended", fromState: "prepared", selector: "invoked"),
                new SubsystemTarget(slotIndex: 0));
            Assert.AreEqual("expended", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0, "GuildAlchemist")?.State);
        }

        [TestMethod]
        public void CharacterSession_RoundTrip_PreservesAllSubsystemSlotAssignmentsStatesSourcesAndPools() {
            var (session, catalog, engine) = CreateSyntheticSession();

            // Setup state
            session.ExecuteSubsystemStep("synthetic_alchemy",
                SubsystemStep.Assign("flasks", "prepared"),
                new SubsystemTarget(slotIndex: 0, element: "Acid Flask", source: "GuildAlchemist"));
            session.ExecuteSubsystemStep("synthetic_alchemy",
                SubsystemStep.Assign("flasks", "empty"),
                new SubsystemTarget(slotIndex: 1, element: "Fire Flask", source: "HedgeWizard"));
            session.ExecuteSubsystemStep("synthetic_alchemy",
                SubsystemStep.Assign("infusions", "active"),
                new SubsystemTarget(slotIndex: 0, element: "Speed Infusion", source: "Alchemist"));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "set", 7));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("heat", "set", 3));

            session.Recalculate();
            int activeDex = session.GetStatistic("DEX score").Value;

            // Serialize character
            var json = (JObject)session.Character.ToJson();

            // Deserialize into new character and session
            var restoredChar = new Character(json);
            var restoredSession = new CharacterSession(restoredChar, catalog);
            var restoredEngine = restoredSession.GetSubsystem("synthetic_alchemy");

            Assert.IsNotNull(restoredEngine);
            Assert.AreEqual("Acid Flask", restoredSession.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.Element);
            Assert.AreEqual("prepared", restoredSession.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State);
            Assert.AreEqual("GuildAlchemist", restoredSession.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.Source);

            Assert.AreEqual("Fire Flask", restoredSession.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.Element);
            Assert.AreEqual("empty", restoredSession.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.State);
            Assert.AreEqual("HedgeWizard", restoredSession.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.Source);

            Assert.AreEqual("Speed Infusion", restoredSession.GetSubsystemSlot("synthetic_alchemy", "infusions", 0)?.Element);
            Assert.AreEqual("active", restoredSession.GetSubsystemSlot("synthetic_alchemy", "infusions", 0)?.State);
            Assert.AreEqual("Alchemist", restoredSession.GetSubsystemSlot("synthetic_alchemy", "infusions", 0)?.Source);

            Assert.AreEqual(7, restoredSession.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));
            Assert.AreEqual(3, restoredSession.GetSubsystemPoolValue("synthetic_alchemy", "heat"));

            // Verify projected effect (active Speed Infusion projects +4 DEX)
            Assert.AreEqual(activeDex, restoredSession.GetStatistic("DEX score").Value);
        }

        [TestMethod]
        public void CharacterSession_InactiveCatalogEngine_DoesNotPopulateEmptySubsystemInCharacter() {
            var baseCatalog = new GameRulesCatalog();
            var catalog = new FakeRulesCatalog(inner: baseCatalog);
            var inactiveDef = new SubsystemDefinition("dormant_system", "Dormant System");
            inactiveDef.SlotGroups["dormant_slots"] = new SlotGroupDefinition(
                name: "dormant_slots",
                capacityStat: "dormant_slots_count", // resolves to 0
                fixedCapacity: 0
            );
            inactiveDef.Pools["dormant_pool"] = new PoolDefinition(
                id: "dormant_pool",
                capacityStat: "dormant_pool_cap", // resolves to 0
                defaultCapacity: 0
            );
            catalog.RegisterSubsystem(inactiveDef);

            var character = new Character();
            var session = new CharacterSession(character, catalog);

            var engine = session.GetSubsystem("dormant_system");
            Assert.IsNotNull(engine);
            Assert.IsFalse(session.IsSubsystemActive("dormant_system"));
            Assert.IsFalse(character.Subsystems.ContainsKey("dormant_system"), "Inactive catalog subsystems must not populate empty entries in Character.Subsystems.");
        }

        [TestMethod]
        public void SubsystemDefinition_MinimalConstructor_InitializesEmptyCollectionsAndIdAndName() {
            var minimalDef = new SubsystemDefinition("martial_maneuvers");
            Assert.AreEqual("martial_maneuvers", minimalDef.Id);
            Assert.AreEqual("martial_maneuvers", minimalDef.Name);
            Assert.IsNull(minimalDef.PrerequisiteUnit);
            Assert.IsNull(minimalDef.PrerequisiteProperty);
            Assert.AreSame(LevelGatingDefinition.None, minimalDef.LevelGating);
            Assert.IsFalse(minimalDef.LevelGating.IsEnabled);
            Assert.IsNotNull(minimalDef.SlotGroups);
            Assert.AreEqual(0, minimalDef.SlotGroups.Count);
            Assert.IsNotNull(minimalDef.Verbs);
            Assert.AreEqual(0, minimalDef.Verbs.Count);
            Assert.IsNotNull(minimalDef.DefaultElementVerbs);
            Assert.AreEqual(0, minimalDef.DefaultElementVerbs.Count);
            Assert.IsNotNull(minimalDef.Pools);
            Assert.AreEqual(0, minimalDef.Pools.Count);
            Assert.IsNotNull(minimalDef.EffectTemplates);
            Assert.AreEqual(0, minimalDef.EffectTemplates.Count);
            Assert.IsNotNull(minimalDef.Projections);
            Assert.AreEqual(0, minimalDef.Projections.Count);
            Assert.IsNotNull(minimalDef.RequiredElementProperties);
            Assert.AreEqual(0, minimalDef.RequiredElementProperties.Count);
            Assert.IsNotNull(minimalDef.ElementStatistics);
            Assert.AreEqual(0, minimalDef.ElementStatistics.Count);
            Assert.IsNotNull(minimalDef.Taxonomies);
            Assert.AreEqual(0, minimalDef.Taxonomies.Count);
            Assert.IsNotNull(minimalDef.Elements);
            Assert.AreEqual(0, minimalDef.Elements.Count);

            var namedDef = new SubsystemDefinition("pact_magic", "Pact Magic");
            Assert.AreEqual("pact_magic", namedDef.Id);
            Assert.AreEqual("Pact Magic", namedDef.Name);
            Assert.AreEqual(0, namedDef.SlotGroups.Count);
        }

        [TestMethod]
        public void SubsystemDefinition_DirectJsonDeserialization_PopulatesAllPropertiesDirectly() {
            var json = new JObject {
                ["subsystem"] = new JObject {
                    ["id"] = "test_sub",
                    ["name"] = "Test Subsystem",
                    ["prerequisite_unit"] = "unit_x",
                    ["prerequisite_property"] = "prop_y",
                    ["level_gating"] = new JObject {
                        ["element_statistic"] = "level",
                        ["max_level_label"] = "Max Level"
                    },
                    ["taxonomies"] = new JObject {
                        ["discipline"] = new JObject {
                            ["Iron Heart"] = new JObject {
                                ["key"] = "iron_heart"
                            }
                        }
                    },
                    ["slot_groups"] = new JObject {
                        ["group1"] = new JObject {
                            ["name"] = "group1",
                            ["fixed_capacity"] = 4,
                            ["allow_duplicates"] = false
                        }
                    },
                    ["verbs"] = new JObject {
                        ["verb1"] = new JArray(new JObject { ["type"] = "transition", ["to"] = "ready" })
                    },
                    ["default_element_verbs"] = new JObject {
                        ["elem_verb1"] = new JArray(new JObject { ["type"] = "invoke" })
                    },
                    ["pools"] = new JObject {
                        ["pool1"] = new JObject { ["id"] = "pool1", ["default_capacity"] = 10 }
                    },
                    ["effect_templates"] = new JObject {
                        ["tmpl1"] = new JObject { ["name"] = "template_effect" }
                    },
                    ["projections"] = new JArray(
                        new JObject { ["slot_group"] = "group1", ["state"] = "ready", ["effects"] = new JArray("eff1") }
                    ),
                    ["system_effects"] = new JArray(
                        new JObject {
                            ["slot_group"] = "group1",
                            ["state"] = "ready",
                            ["filter"] = new JObject { ["prop_a"] = new JArray("val_a") },
                            ["action_type_property"] = "actionProp",
                            ["category"] = "React",
                            ["name"] = "{count} ready",
                            ["text"] = "Ready: {elements}"
                        }
                    ),
                    ["required_element_properties"] = new JArray("prop_a"),
                    ["element_statistics"] = new JObject {
                        ["level"] = new JArray("tag1")
                    }
                },
                ["elements"] = new JArray(
                    new JObject {
                        ["name"] = "Element1",
                        ["prop_a"] = "val_a",
                        ["level"] = 1,
                        ["discipline"] = "Iron Heart"
                    }
                )
            };

            var def = new SubsystemDefinition(json);

            Assert.AreEqual("test_sub", def.Id);
            Assert.AreEqual("Test Subsystem", def.Name);
            Assert.AreEqual("unit_x", def.PrerequisiteUnit);
            Assert.AreEqual("prop_y", def.PrerequisiteProperty);
            Assert.IsNotNull(def.LevelGating);
            Assert.AreEqual("level", def.LevelGating.ElementStatistic);
            Assert.AreEqual("Max Level", def.LevelGating.MaxLevelLabel);
            Assert.IsTrue(def.Taxonomies.ContainsKey("discipline"));
            Assert.AreEqual("iron_heart", def.Taxonomies["discipline"]["Iron Heart"].GetProperty<string>("key"));
            Assert.IsTrue(def.SlotGroups.ContainsKey("group1"));
            Assert.AreEqual(4, def.SlotGroups["group1"].FixedCapacity);
            Assert.IsTrue(def.Verbs.ContainsKey("verb1"));
            Assert.AreEqual(1, def.Verbs["verb1"].Count);
            Assert.IsTrue(def.DefaultElementVerbs.ContainsKey("elem_verb1"));
            Assert.AreEqual(1, def.DefaultElementVerbs["elem_verb1"].Count);
            Assert.IsTrue(def.Pools.ContainsKey("pool1"));
            Assert.AreEqual(10, def.Pools["pool1"].DefaultCapacity);
            Assert.IsTrue(def.EffectTemplates.ContainsKey("tmpl1"));
            Assert.AreEqual(1, def.Projections.Count);
            Assert.AreEqual(1, def.SystemEffects.Count);
            Assert.AreEqual("group1", def.SystemEffects[0].SlotGroup);
            Assert.AreEqual("ready", def.SystemEffects[0].State);
            CollectionAssert.AreEqual(new[] { "val_a" }, def.SystemEffects[0].Filter["prop_a"]);
            Assert.AreEqual("actionProp", def.SystemEffects[0].ActionTypeProperty);
            Assert.AreEqual("React", def.SystemEffects[0].Category);
            Assert.AreEqual("{count} ready", def.SystemEffects[0].Name);
            Assert.AreEqual("Ready: {elements}", def.SystemEffects[0].Text);

            var roundTripped = new SubsystemDefinition((JObject)def.ToJson());
            Assert.AreEqual(1, roundTripped.SystemEffects.Count);
            Assert.AreEqual("React", roundTripped.SystemEffects[0].Category);
            CollectionAssert.AreEqual(new[] { "val_a" }, roundTripped.SystemEffects[0].Filter["prop_a"]);
            CollectionAssert.AreEqual(new[] { "prop_a" }, def.RequiredElementProperties);
            Assert.IsTrue(def.ElementStatistics.ContainsKey("level"));
            Assert.IsTrue(def.Elements.ContainsKey("Element1"));
            Assert.AreEqual("Iron Heart", def.Elements["Element1"].Properties["discipline"]?.ToString());
        }

        [TestMethod]
        public void SubsystemDefinition_DirectJsonDeserialization_EnforcesInvariants() {
            // 1. Missing required property on element throws
            var missingPropJson = new JObject {
                ["subsystem"] = new JObject {
                    ["id"] = "test_sub",
                    ["required_element_properties"] = new JArray("mandatory_prop")
                },
                ["elements"] = new JArray(
                    new JObject { ["name"] = "Elem1" }
                )
            };
            var ex1 = Assert.ThrowsException<InvalidOperationException>(() => new SubsystemDefinition(missingPropJson));
            Assert.IsTrue(ex1.Message.Contains("missing required property 'mandatory_prop'"));

            // 2. Missing element statistic on element throws
            var missingStatJson = new JObject {
                ["subsystem"] = new JObject {
                    ["id"] = "test_sub",
                    ["element_statistics"] = new JObject {
                        ["level"] = new JArray()
                    }
                },
                ["elements"] = new JArray(
                    new JObject { ["name"] = "Elem1" }
                )
            };
            var ex2 = Assert.ThrowsException<InvalidOperationException>(() => new SubsystemDefinition(missingStatJson));
            Assert.IsTrue(ex2.Message.Contains("missing required element statistic 'level'"));

            // 3. Non-numeric element statistic on element throws
            var nonNumericStatJson = new JObject {
                ["subsystem"] = new JObject {
                    ["id"] = "test_sub",
                    ["element_statistics"] = new JObject {
                        ["level"] = new JArray()
                    }
                },
                ["elements"] = new JArray(
                    new JObject { ["name"] = "Elem1", ["level"] = "not_a_number" }
                )
            };
            var ex3 = Assert.ThrowsException<InvalidOperationException>(() => new SubsystemDefinition(nonNumericStatJson));
            Assert.IsTrue(ex3.Message.Contains("must be numeric"));

            // 4. Level gating referencing undefined element statistic throws
            var undefinedLevelGatingJson = new JObject {
                ["subsystem"] = new JObject {
                    ["id"] = "test_sub",
                    ["level_gating"] = new JObject {
                        ["element_statistic"] = "grade"
                    },
                    ["element_statistics"] = new JObject {
                        ["level"] = new JArray()
                    }
                }
            };
            var ex4 = Assert.ThrowsException<InvalidOperationException>(() => new SubsystemDefinition(undefinedLevelGatingJson));
            Assert.IsTrue(ex4.Message.Contains("level gating references element statistic 'grade' which is not defined in element_statistics"));
        }
    }
}
