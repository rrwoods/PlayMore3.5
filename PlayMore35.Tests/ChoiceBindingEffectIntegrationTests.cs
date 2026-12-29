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
    public class ChoiceBindingEffectIntegrationTests {
        private IRulesCatalog baseCatalog = null!;

        [TestInitialize]
        public void Setup() {
            baseCatalog = new GameRulesCatalog();
        }

        private static SubsystemDefinition CreateSyntheticDisciplinesCatalog() {
            var def = new SubsystemDefinition("synthetic_disciplines", "Synthetic Disciplines") {
                ElementType = "discipline"
            };

            def.Elements["Solar"] = new SubsystemElement(new JObject {
                ["name"] = "Solar",
                ["type"] = "discipline",
                ["key_skill"] = "Spot",
                ["favored_weapon"] = "scimitar",
                ["associated_weapons"] = new JArray("scimitar", "dagger"),
                ["associated_tags"] = new JArray("light", "slashing")
            });

            def.Elements["Lunar"] = new SubsystemElement(new JObject {
                ["name"] = "Lunar",
                ["type"] = "discipline",
                ["key_skill"] = "Listen",
                ["favored_weapon"] = "longbow",
                ["associated_weapons"] = new JArray("longbow", "dagger"),
                ["associated_tags"] = new JArray("ranged")
            });

            def.Elements["Void"] = new SubsystemElement(new JObject {
                ["name"] = "Void",
                ["type"] = "discipline",
                ["key_skill"] = "Hide",
                ["favored_weapon"] = "halberd",
                ["associated_weapons"] = new JArray("halberd"),
                ["associated_tags"] = new JArray("reach")
            });

            return def;
        }

        [TestMethod]
        public void ChoiceToggle_EvaluatesRuntimeBindingsAcrossScopesAndPredicates() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            fake.RegisterSubsystem(CreateSyntheticDisciplinesCatalog());

            var alphaL1Feature = new ClassFeature(new JObject {
                ["name"] = "Primary Focus",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "disc_1",
                        ["key"] = "discipline",
                        ["label"] = "First Discipline",
                        ["domain"] = "synthetic_disciplines"
                    },
                    new JObject {
                        ["id"] = "disc_2",
                        ["key"] = "discipline",
                        ["label"] = "Second Discipline",
                        ["domain"] = "synthetic_disciplines"
                    }
                }
            });
            var betaL1Feature = new ClassFeature(new JObject {
                ["name"] = "Other Focus",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "beta_disc",
                        ["key"] = "discipline",
                        ["label"] = "Beta Discipline",
                        ["domain"] = "synthetic_disciplines"
                    }
                }
            });

            fake.ClassesMap["AlphaClass"] = new CharacterClass(name: "AlphaClass", hitDie: 8, classFeatures: new[] { new[] { alphaL1Feature } });
            fake.ClassesMap["BetaClass"] = new CharacterClass(name: "BetaClass", hitDie: 6, classFeatures: new[] { new[] { betaL1Feature } });

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("AlphaClass");
            character.classLevels.Add("BetaClass");

            var alphaSlot = ProgressionSlotKey.Class("AlphaClass", 1);
            var betaSlot = ProgressionSlotKey.Class("BetaClass", 1);
            var session = new CharacterSession(character, fake);
            session.SetClassFeatureChoice(alphaSlot, "Primary Focus", "disc_1", "Solar");
            session.SetClassFeatureChoice(alphaSlot, "Primary Focus", "disc_2", "Lunar");
            session.SetClassFeatureChoice(betaSlot, "Other Focus", "beta_disc", "Void");

            var pool = session.Dynamic.Effects;
            var alphaLocalScope = ChoiceBindingScope.Local(alphaSlot, "Primary Focus", "AlphaClass");
            var betaLocalScope = ChoiceBindingScope.Local(betaSlot, "Other Focus", "BetaClass");

            // Presence check (Character scope default)
            var presenceToggle = Toggle.FromJson(JObject.Parse(@"{ ""choice"": { ""key"": ""discipline"" } }"))!;
            Assert.IsTrue(presenceToggle.On(pool, new Equipped()));

            // Missing key resolves safely to false without throwing
            var missingToggle = Toggle.FromJson(JObject.Parse(@"{ ""choice"": { ""key"": ""nonexistent_key.prop"" } }"))!;
            Assert.IsFalse(missingToggle.On(pool, new Equipped()));

            // Containment check across Character scope (including dotted multi-value property)
            var containsWeapon = Toggle.FromJson(JObject.Parse(@"{ ""choice"": { ""key"": ""discipline.associated_weapons"", ""contains"": ""scimitar"" } }"))!;
            Assert.IsTrue(containsWeapon.On(pool, new Equipped()));

            var containsMissingWeapon = Toggle.FromJson(JObject.Parse(@"{ ""choice"": { ""key"": ""discipline.associated_weapons"", ""contains"": ""greatsword"" } }"))!;
            Assert.IsFalse(containsMissingWeapon.On(pool, new Equipped()));

            // Source scope isolation: AlphaClass does not see BetaClass's Void
            var sourceVoid = Toggle.FromJson(JObject.Parse(@"{ ""choice"": { ""key"": ""discipline"", ""scope"": ""source"", ""contains"": ""Void"" } }"))!;
            Assert.IsFalse(sourceVoid.ApplyBindings(pool.ChoiceBindings, alphaLocalScope).On(pool, new Equipped()));
            Assert.IsTrue(sourceVoid.ApplyBindings(pool.ChoiceBindings, betaLocalScope).On(pool, new Equipped()));

            // Local scope equality check: disc_1 == Solar on AlphaClass, false on BetaClass
            var localEqualsSolar = Toggle.FromJson(JObject.Parse(@"{ ""choice"": { ""key"": ""disc_1"", ""scope"": ""local"", ""equals"": ""Solar"" } }"))!;
            Assert.IsTrue(localEqualsSolar.ApplyBindings(pool.ChoiceBindings, alphaLocalScope).On(pool, new Equipped()));
            Assert.IsFalse(localEqualsSolar.ApplyBindings(pool.ChoiceBindings, betaLocalScope).On(pool, new Equipped()));

            // Local scope without origin scope safely returns false
            Assert.IsFalse(localEqualsSolar.On(pool, new Equipped()));

            // Equality check fails when multiple distinct values match (discipline has Solar + Lunar in AlphaClass)
            var sourceEqualsSolar = Toggle.FromJson(JObject.Parse(@"{ ""choice"": { ""key"": ""discipline"", ""scope"": ""source"", ""equals"": ""Solar"" } }"))!;
            Assert.IsFalse(sourceEqualsSolar.ApplyBindings(pool.ChoiceBindings, alphaLocalScope).On(pool, new Equipped()));

            // JSON round-trip preserves structured ChoiceToggle
            var roundTripped = Toggle.FromJson(localEqualsSolar.ToJson());
            Assert.IsInstanceOfType(roundTripped, typeof(ChoiceToggle));
            Assert.IsTrue(roundTripped!.ApplyBindings(pool.ChoiceBindings, alphaLocalScope).On(pool, new Equipped()));
        }

        [TestMethod]
        public void Matchers_ExpandMultiValueChoiceBindingsAndResolveUnresolvedSafely() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            fake.RegisterSubsystem(CreateSyntheticDisciplinesCatalog());

            var alphaL1Feature = new ClassFeature(new JObject {
                ["name"] = "Primary Focus",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "disc_1",
                        ["key"] = "discipline",
                        ["label"] = "First Discipline",
                        ["domain"] = "synthetic_disciplines"
                    },
                    new JObject {
                        ["id"] = "disc_2",
                        ["key"] = "discipline",
                        ["label"] = "Second Discipline",
                        ["domain"] = "synthetic_disciplines"
                    }
                }
            });
            fake.ClassesMap["AlphaClass"] = new CharacterClass(name: "AlphaClass", hitDie: 8, classFeatures: new[] { new[] { alphaL1Feature } });

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("AlphaClass");

            var alphaSlot = ProgressionSlotKey.Class("AlphaClass", 1);
            var session = new CharacterSession(character, fake);
            session.SetClassFeatureChoice(alphaSlot, "Primary Focus", "disc_1", "Solar");
            session.SetClassFeatureChoice(alphaSlot, "Primary Focus", "disc_2", "Lunar");

            var bindings = session.ChoiceBindings;
            var alphaScope = ChoiceBindingScope.Local(alphaSlot, "Primary Focus", "AlphaClass");

            // StatisticMatcher multi-value expansion
            var statMatcher = new StatisticMatcher("${choice:discipline.key_skill}");
            var boundStatMatcher = statMatcher.ApplyBindings(bindings, alphaScope);
            Assert.IsTrue(boundStatMatcher.Matches(new Statistic("Spot")));
            Assert.IsTrue(boundStatMatcher.Matches(new Statistic("Listen")));
            Assert.IsFalse(boundStatMatcher.Matches(new Statistic("Hide")));

            // Unresolved StatisticMatcher matches nothing safely
            var unresolvedStatMatcher = new StatisticMatcher("${choice:missing_key.prop}").ApplyBindings(bindings, alphaScope);
            Assert.IsFalse(unresolvedStatMatcher.Matches(new Statistic("Spot")));
            Assert.IsFalse(unresolvedStatMatcher.Matches(new Statistic("")));

            // AttackMatcher (NameMatcher) multi-value expansion from catalog-only SubsystemElement list property
            var nameAttackMatcher = new AttackMatcher(JObject.Parse(@"{ ""name"": [ ""${choice:discipline.associated_weapons}"" ] }"));
            var boundNameMatcher = nameAttackMatcher.ApplyBindings(bindings, alphaScope);
            Assert.IsTrue(boundNameMatcher.Matches(new Attack("scimitar", (0, null))));
            Assert.IsTrue(boundNameMatcher.Matches(new Attack("dagger", (0, null))));
            Assert.IsTrue(boundNameMatcher.Matches(new Attack("longbow", (0, null))));
            Assert.IsFalse(boundNameMatcher.Matches(new Attack("halberd", (0, null))));

            // Unresolved NameMatcher matches nothing safely
            var unresolvedNameMatcher = new AttackMatcher(JObject.Parse(@"{ ""name"": [ ""${choice:missing.weapons}"" ] }"))
                .ApplyBindings(bindings, alphaScope);
            Assert.IsFalse(unresolvedNameMatcher.Matches(new Attack("scimitar", (0, null))));

            // AttackMatcher (TagMatcher) multi-value expansion
            var tagAttackMatcher = new AttackMatcher(JObject.Parse(@"{ ""tag"": ""${choice:discipline.associated_tags}"" }"));
            var boundTagMatcher = tagAttackMatcher.ApplyBindings(bindings, alphaScope);
            Assert.IsTrue(boundTagMatcher.Matches(new Attack("scimitar", (0, null), weaponTags: new[] { "slashing" })));
            Assert.IsTrue(boundTagMatcher.Matches(new Attack("longbow", (0, null), weaponTags: new[] { "ranged" })));
            Assert.IsFalse(boundTagMatcher.Matches(new Attack("halberd", (0, null), weaponTags: new[] { "reach" })));

            // Unresolved TagMatcher matches nothing safely
            var unresolvedTagMatcher = new AttackMatcher(JObject.Parse(@"{ ""tag"": ""${choice:missing.tags}"" }"))
                .ApplyBindings(bindings, alphaScope);
            Assert.IsFalse(unresolvedTagMatcher.Matches(new Attack("scimitar", (0, null), weaponTags: new[] { "slashing" })));
        }

        [TestMethod]
        public void CharacterSession_CrossFeatureAndCrossClassEffects_ExpandFieldsMatchersAndToggles() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            fake.RegisterSubsystem(CreateSyntheticDisciplinesCatalog());

            var alphaL1Feature = new ClassFeature(new JObject {
                ["name"] = "Primary Focus",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "disc_1",
                        ["key"] = "discipline",
                        ["label"] = "Discipline",
                        ["domain"] = "synthetic_disciplines"
                    }
                },
                ["effects"] = new JArray {
                    new JObject {
                        ["name"] = "Focus Grant",
                        ["parameter"] = "$1 (${choice:local:disc_1.favored_weapon})",
                        ["weapon proficiencies"] = new JArray {
                            new JObject { ["name"] = new JArray("${choice:local:disc_1.associated_weapons}") }
                        },
                        ["flags"] = new JArray("focused:$1", "favored:${choice:local:disc_1.favored_weapon}", "missing:${choice:unknown_key}"),
                        ["text"] = new JArray {
                            new JObject {
                                ["category"] = "Special Qualities",
                                ["text"] = "Discipline $1 favors ${choice:local:disc_1.favored_weapon} (missing=${choice:unknown_key.x})."
                            }
                        }
                    }
                }
            });

            var alphaL2Feature = new ClassFeature(new JObject {
                ["name"] = "Discipline Mastery",
                ["effects"] = new JArray {
                    new JObject {
                        ["name"] = "Mastery Bonus",
                        ["active"] = new JObject {
                            ["choice"] = new JObject {
                                ["key"] = "discipline",
                                ["scope"] = "source",
                                ["contains"] = "Solar"
                            }
                        },
                        ["modifiers"] = new JArray {
                            new JObject {
                                ["affects"] = "${choice:source:discipline.key_skill}",
                                ["mod"] = new JObject {
                                    ["type"] = "untyped",
                                    ["amounts"] = new JArray { new JObject { ["fixed"] = 3 } }
                                }
                            }
                        },
                        ["attack"] = new JArray {
                            new JObject {
                                ["affects"] = new JObject { ["name"] = new JArray("${choice:source:discipline.associated_weapons}") },
                                ["mod"] = new JObject {
                                    ["type"] = "untyped",
                                    ["amounts"] = new JArray { new JObject { ["fixed"] = 2 } }
                                }
                            }
                        },
                        ["weapon familiarity"] = new JArray("${choice:source:discipline.associated_weapons}"),
                        ["flags"] = new JArray("mastery:${choice:source:discipline.associated_weapons}"),
                        ["text"] = new JArray {
                            new JObject {
                                ["category"] = "Special Actions",
                                ["text"] = "Mastered weapons: ${choice:source:discipline.associated_weapons}."
                            }
                        }
                    }
                }
            });

            var betaL1Feature = new ClassFeature(new JObject {
                ["name"] = "Cross-Class Resonance",
                ["effects"] = new JArray {
                    new JObject {
                        ["name"] = "Character Scope Bonus",
                        ["active"] = new JObject {
                            ["choice"] = new JObject {
                                ["key"] = "discipline",
                                ["scope"] = "character",
                                ["contains"] = "Solar"
                            }
                        },
                        ["modifiers"] = new JArray {
                            new JObject {
                                ["affects"] = "STR score",
                                ["mod"] = new JObject {
                                    ["type"] = "untyped",
                                    ["amounts"] = new JArray { new JObject { ["fixed"] = 4 } }
                                }
                            }
                        }
                    },
                    new JObject {
                        ["name"] = "Source Scope Isolated Bonus",
                        ["active"] = new JObject {
                            ["choice"] = new JObject {
                                ["key"] = "discipline",
                                ["scope"] = "source",
                                ["contains"] = "Solar"
                            }
                        },
                        ["modifiers"] = new JArray {
                            new JObject {
                                ["affects"] = "DEX score",
                                ["mod"] = new JObject {
                                    ["type"] = "untyped",
                                    ["amounts"] = new JArray { new JObject { ["fixed"] = 6 } }
                                }
                            }
                        }
                    }
                }
            });

            fake.ClassesMap["AlphaClass"] = new CharacterClass(
                name: "AlphaClass",
                hitDie: 8,
                classFeatures: new[] { new[] { alphaL1Feature }, new[] { alphaL2Feature } });
            fake.ClassesMap["BetaClass"] = new CharacterClass(
                name: "BetaClass",
                hitDie: 6,
                classFeatures: new[] { new[] { betaL1Feature } });

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("AlphaClass");
            character.classLevels.Add("AlphaClass");
            character.classLevels.Add("BetaClass");

            var session = new CharacterSession(character, fake);
            var alphaL1Slot = ProgressionSlotKey.Class("AlphaClass", 1);

            int baseSpot = session.GetStatistic("Spot").Value;
            int baseStr = session.GetStatistic("STR score").Value;
            int baseDex = session.GetStatistic("DEX score").Value;

            // Before choosing a discipline, toggles are off and unresolved placeholders don't throw
            Assert.IsFalse(session.Dynamic.Effects.HasFlag("mastery:scimitar", session.Dynamic.EquippedItems));

            // Now select Solar on AlphaClass level 1
            session.SetClassFeatureChoice(alphaL1Slot, "Primary Focus", "disc_1", "Solar");

            var pool = session.Dynamic.Effects;
            var equipped = session.Dynamic.EquippedItems;

            // Same-feature $1 + ${choice:...} co-expansion
            Assert.IsTrue(pool.HasFlag("focused:Solar", equipped));
            Assert.IsTrue(pool.HasFlag("favored:scimitar", equipped));
            Assert.IsFalse(pool.HasFlag("missing:", equipped), "Unresolved multi-value flag should expand to empty, not 'missing:'.");
            Assert.IsTrue(pool.Proficient(equipped, new Attack("scimitar", (0, null))));
            Assert.IsTrue(pool.Proficient(equipped, new Attack("dagger", (0, null))));
            Assert.IsFalse(pool.Proficient(equipped, new Attack("halberd", (0, null))));
            Assert.IsTrue(pool.controllableParameters.ContainsKey("Focus Grant Solar (scimitar)"));

            // Cross-feature (AlphaClass L2 reading AlphaClass L1 choice via Source scope)
            Assert.AreEqual(baseSpot + 3, session.GetStatistic("Spot").Value);
            Assert.IsTrue(pool.Familiar(equipped, "scimitar"));
            Assert.IsTrue(pool.Familiar(equipped, "dagger"));
            Assert.IsTrue(pool.HasFlag("mastery:scimitar", equipped));
            Assert.IsTrue(pool.HasFlag("mastery:dagger", equipped));

            var scimitarAttackMods = pool.GetAttackModifiers(equipped, new Attack("scimitar", (0, null))).ToList();
            Assert.IsTrue(scimitarAttackMods.Any(m => m.Name == "Mastery Bonus" && m.ComputeAmount(pool, equipped) == 2));
            var daggerAttackMods = pool.GetAttackModifiers(equipped, new Attack("dagger", (0, null))).ToList();
            Assert.IsTrue(daggerAttackMods.Any(m => m.Name == "Mastery Bonus" && m.ComputeAmount(pool, equipped) == 2));
            var halberdAttackMods = pool.GetAttackModifiers(equipped, new Attack("halberd", (0, null))).ToList();
            Assert.IsFalse(halberdAttackMods.Any(m => m.Name == "Mastery Bonus"));

            // Cross-class (BetaClass L1 reading AlphaClass L1 via Character scope, but NOT via Source scope)
            Assert.AreEqual(baseStr + 4, session.GetStatistic("STR score").Value);
            Assert.AreEqual(baseDex, session.GetStatistic("DEX score").Value);

            // Dynamic text descriptions
            var texts = pool.GetTextEffects(equipped);
            var sq = texts["Special Qualities"].FirstOrDefault(t => t.Name == "Focus Grant");
            Assert.IsNotNull(sq);
            Assert.AreEqual("Discipline Solar favors scimitar (missing=).", sq!.Description);

            var sa = texts["Special Actions"].FirstOrDefault(t => t.Name == "Mastery Bonus");
            Assert.IsNotNull(sa);
            Assert.AreEqual("Mastered weapons: scimitar, dagger.", sa!.Description);
        }

        [TestMethod]
        public void ChoiceBindingCountAmount_CountsDistinctValuesAcrossScopesInFormulasAndToggles() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            fake.RegisterSubsystem(CreateSyntheticDisciplinesCatalog());

            var alphaL1Feature = new ClassFeature(new JObject {
                ["name"] = "Primary Focus",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "disc_1",
                        ["key"] = "discipline",
                        ["label"] = "First Discipline",
                        ["domain"] = "synthetic_disciplines"
                    },
                    new JObject {
                        ["id"] = "disc_2",
                        ["key"] = "discipline",
                        ["label"] = "Second Discipline",
                        ["domain"] = "synthetic_disciplines"
                    }
                },
                ["effects"] = new JArray {
                    new JObject {
                        ["name"] = "Dual Discipline Bonus",
                        ["active"] = new JObject {
                            ["conditional"] = new JObject {
                                ["left"] = new JObject {
                                    ["choice binding count"] = new JObject {
                                        ["key"] = "discipline",
                                        ["scope"] = "local"
                                    }
                                },
                                ["relation"] = "GREATER_THAN_OR_EQUAL",
                                ["right"] = new JObject { ["fixed"] = 2 }
                            }
                        },
                        ["modifiers"] = new JArray {
                            new JObject {
                                ["affects"] = "Hide",
                                ["mod"] = new JObject {
                                    ["type"] = "untyped",
                                    ["amounts"] = new JArray { new JObject { ["fixed"] = 5 } }
                                }
                            }
                        }
                    }
                }
            });

            var alphaL2Feature = new ClassFeature(new JObject {
                ["name"] = "Scaling Mastery",
                ["effects"] = new JArray {
                    new JObject {
                        ["name"] = "Source Scaling",
                        ["modifiers"] = new JArray {
                            new JObject {
                                ["affects"] = "Spot",
                                ["mod"] = new JObject {
                                    ["type"] = "untyped",
                                    ["amounts"] = new JArray {
                                        new JObject {
                                            ["multiply"] = new JObject {
                                                ["variable"] = new JObject {
                                                    ["choice binding count"] = new JObject {
                                                        ["key"] = "discipline",
                                                        ["scope"] = "source"
                                                    }
                                                },
                                                ["scalar"] = 2
                                            }
                                        }
                                    }
                                }
                            },
                            new JObject {
                                ["affects"] = "Listen",
                                ["mod"] = new JObject {
                                    ["type"] = "untyped",
                                    ["amounts"] = new JArray {
                                        new JObject {
                                            ["choice binding count"] = new JObject {
                                                ["key"] = "discipline.associated_weapons",
                                                ["scope"] = "character"
                                            }
                                        }
                                    }
                                }
                            },
                            new JObject {
                                ["affects"] = "Jump",
                                ["mod"] = new JObject {
                                    ["type"] = "untyped",
                                    ["amounts"] = new JArray {
                                        new JObject {
                                            ["choice binding count"] = new JObject {
                                                ["key"] = "missing_key.missing_prop",
                                                ["scope"] = "character"
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            });

            var betaL1Feature = new ClassFeature(new JObject {
                ["name"] = "Other Focus",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "beta_disc",
                        ["key"] = "discipline",
                        ["label"] = "Beta Discipline",
                        ["domain"] = "synthetic_disciplines"
                    }
                }
            });

            fake.ClassesMap["AlphaClass"] = new CharacterClass(
                name: "AlphaClass",
                hitDie: 8,
                classFeatures: new[] { new[] { alphaL1Feature }, new[] { alphaL2Feature } });
            fake.ClassesMap["BetaClass"] = new CharacterClass(
                name: "BetaClass",
                hitDie: 6,
                classFeatures: new[] { new[] { betaL1Feature } });

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("AlphaClass");
            character.classLevels.Add("AlphaClass");
            character.classLevels.Add("BetaClass");

            var session = new CharacterSession(character, fake);
            var alphaSlot = ProgressionSlotKey.Class("AlphaClass", 1);
            var betaSlot = ProgressionSlotKey.Class("BetaClass", 1);

            int baseSpot = session.GetStatistic("Spot").Value;
            int baseListen = session.GetStatistic("Listen").Value;
            int baseHide = session.GetStatistic("Hide").Value;
            int baseJump = session.GetStatistic("Jump").Value;

            // Choose only 1 discipline on AlphaClass (Solar: scimitar, dagger) + 1 on BetaClass (Void: halberd)
            session.SetClassFeatureChoice(alphaSlot, "Primary Focus", "disc_1", "Solar");
            session.SetClassFeatureChoice(betaSlot, "Other Focus", "beta_disc", "Void");

            Assert.AreEqual(baseHide, session.GetStatistic("Hide").Value, "Local count is 1 (< 2), so Dual Discipline Bonus must be inactive.");
            Assert.AreEqual(baseSpot + 2, session.GetStatistic("Spot").Value, "Source count for AlphaClass is 1, * 2 = +2.");
            Assert.AreEqual(baseListen + 3, session.GetStatistic("Listen").Value, "Distinct associated_weapons across character: scimitar, dagger, halberd = 3.");
            Assert.AreEqual(baseJump, session.GetStatistic("Jump").Value, "Missing key must resolve safely to 0.");

            // Choose 2nd discipline on AlphaClass (Lunar: longbow, dagger — dagger overlaps with Solar!)
            session.SetClassFeatureChoice(alphaSlot, "Primary Focus", "disc_2", "Lunar");

            Assert.AreEqual(baseHide + 5, session.GetStatistic("Hide").Value, "Local count is now 2 (>= 2), activating Dual Discipline Bonus.");
            Assert.AreEqual(baseSpot + 4, session.GetStatistic("Spot").Value, "Source count for AlphaClass is now 2, * 2 = +4.");
            Assert.AreEqual(baseListen + 4, session.GetStatistic("Listen").Value, "Distinct associated_weapons: scimitar, dagger, longbow, halberd = 4 (dagger deduplicated).");

            // JSON round-trip for ChoiceBindingCountAmount
            var amountJson = JObject.Parse(@"{ ""choice binding count"": { ""key"": ""discipline"", ""scope"": ""source"", ""source"": ""AlphaClass"" } }");
            var amount = Amount.FromJson(amountJson);
            Assert.IsInstanceOfType(amount, typeof(ChoiceBindingCountAmount));
            var roundTripped = Amount.FromJson(amount!.ToJson());
            Assert.IsInstanceOfType(roundTripped, typeof(ChoiceBindingCountAmount));
            Assert.AreEqual(2, roundTripped!.Get(session.Dynamic.Effects, session.Dynamic.EquippedItems));
        }
    }
}
