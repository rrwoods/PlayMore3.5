using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class EffectProjectionAndNestedChoicesTests {
        private IRulesCatalog baseCatalog = null!;

        [TestInitialize]
        public void Setup() {
            baseCatalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void SubsystemElement_Aspects_RoundTripAndExcludeFromProperties() {
            var json = new JObject {
                ["name"] = "Valor",
                ["type"] = "domain",
                ["devotion_feat"] = "Valor Devotion",
                ["aspects"] = new JObject {
                    ["granted_power"] = new JObject {
                        ["class skills"] = new JArray("Intimidate"),
                        ["flags"] = new JArray {
                            new JObject {
                                ["name"] = "Valor Aura",
                                ["category"] = "Domain",
                                ["description"] = "Aura active."
                            }
                        },
                        ["slots"] = new JArray {
                            new JObject {
                                ["subsystem"] = "maneuvers",
                                ["slot_group"] = "known",
                                ["element"] = "Steel Wind",
                                ["source"] = "Cleric"
                            }
                        },
                        ["choices"] = new JArray {
                            new JObject {
                                ["id"] = "favored_weapon",
                                ["label"] = "Favored Weapon",
                                ["domain"] = "CatalogChoices",
                                ["filter"] = "weapons"
                            }
                        },
                        ["effects"] = new JArray {
                            new JObject {
                                ["name"] = "Valor Weapon Focus",
                                ["attack"] = new JArray {
                                    new JObject {
                                        ["affects"] = new JObject { ["name"] = new JArray("${choice:local:favored_weapon}") },
                                        ["mod"] = new JObject { ["type"] = "untyped", ["amounts"] = new JArray { new JObject { ["fixed"] = 1 } } }
                                    }
                                }
                            }
                        }
                    }
                }
            };

            var elem = new SubsystemElement(json);
            Assert.IsFalse(elem.Properties.ContainsKey("aspects"), "Dedicated 'aspects' key must not leak into Properties.");
            Assert.IsTrue(elem.Aspects.ContainsKey("granted_power"));

            var aspect = elem.Aspects["granted_power"];
            Assert.AreEqual(1, aspect.ClassSkills.Count);
            Assert.AreEqual("Intimidate", aspect.ClassSkills[0]);
            Assert.AreEqual(1, aspect.Flags.Count);
            Assert.AreEqual("Valor Aura", aspect.Flags[0].Name);
            Assert.AreEqual(1, aspect.Slots.Count);
            Assert.AreEqual("Steel Wind", aspect.Slots[0].Element);
            Assert.AreEqual(1, aspect.Choices.Count);
            Assert.AreEqual("favored_weapon", aspect.Choices[0].Id);
            Assert.AreEqual(1, aspect.Effects.Count);
            Assert.AreEqual("Valor Weapon Focus", aspect.Effects[0].Name);

            var roundTripped = new SubsystemElement((JObject)elem.ToJson());
            Assert.IsFalse(roundTripped.Properties.ContainsKey("aspects"));
            Assert.IsTrue(roundTripped.TryGetAspect("granted_power", out var rtAspect));
            Assert.IsNotNull(rtAspect);
            Assert.AreEqual(1, rtAspect!.ClassSkills.Count);
            Assert.AreEqual("Intimidate", rtAspect.ClassSkills[0]);
            Assert.AreEqual(1, rtAspect.Flags.Count);
            Assert.AreEqual(1, rtAspect.Slots.Count);
            Assert.AreEqual(1, rtAspect.Choices.Count);
            Assert.AreEqual(1, rtAspect.Effects.Count);
        }

        [TestMethod]
        public void SubsystemElement_TryGetAspect_FallsBackToTopLevelPassiveOnFeat() {
            var featJson = new JObject {
                ["name"] = "Valor Devotion",
                ["type"] = "Domain",
                ["class skills"] = new JArray("Diplomacy"),
                ["flags"] = new JArray {
                    new JObject {
                        ["name"] = "Valor Devotion Active",
                        ["category"] = "Feats",
                        ["description"] = "Devotion aura."
                    }
                },
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "devotion_style",
                        ["label"] = "Devotion Style",
                        ["domain"] = "FreeText"
                    }
                },
                ["effects"] = new JObject {
                    ["passive"] = new JArray {
                        new JObject {
                            ["name"] = "Valor Devotion Bonus",
                            ["modifiers"] = new JArray {
                                new JObject {
                                    ["affects"] = Constants.FORT_SAVES,
                                    ["mod"] = new JObject { ["type"] = "sacred", ["amounts"] = new JArray { new JObject { ["fixed"] = 2 } } }
                                }
                            }
                        }
                    }
                }
            };

            var feat = new SubsystemElement(featJson);
            Assert.IsTrue(feat.TryGetAspect("passive", out var passiveAspect));
            Assert.IsNotNull(passiveAspect);
            Assert.AreEqual(1, passiveAspect!.Effects.Count);
            Assert.AreEqual("Valor Devotion Bonus", passiveAspect.Effects[0].Name);
            Assert.AreEqual(1, passiveAspect.ClassSkills.Count);
            Assert.AreEqual("Diplomacy", passiveAspect.ClassSkills[0]);
            Assert.AreEqual(1, passiveAspect.Flags.Count);
            Assert.AreEqual("Valor Devotion Active", passiveAspect.Flags[0].Name);
            Assert.AreEqual(1, passiveAspect.Choices.Count);
            Assert.AreEqual("devotion_style", passiveAspect.Choices[0].Id);
        }

        [TestMethod]
        public void Effect_Projection_RoundTripsThroughJsonAndSurvivesApplyChoicesAndBindings() {
            var effectJson = new JObject {
                ["name"] = "Project Domain Devotion",
                ["active"] = new JObject {
                    ["choice"] = new JObject {
                        ["key"] = "domain_1_mode",
                        ["scope"] = "local",
                        ["equals"] = "Trade"
                    }
                },
                ["projection"] = new JObject {
                    ["from"] = "domain_1.devotion_feat",
                    ["catalog"] = "feats",
                    ["aspect"] = "passive"
                }
            };

            var effect = new Effect(effectJson);
            Assert.IsNotNull(effect.Projection);
            Assert.AreEqual("domain_1.devotion_feat", effect.Projection!.From);
            Assert.AreEqual("feats", effect.Projection.Catalog);
            Assert.AreEqual("passive", effect.Projection.Aspect);

            var roundTripped = new Effect((JObject)effect.ToJson());
            Assert.IsNotNull(roundTripped.Projection);
            Assert.AreEqual("domain_1.devotion_feat", roundTripped.Projection!.From);
            Assert.AreEqual("feats", roundTripped.Projection.Catalog);
            Assert.AreEqual("passive", roundTripped.Projection.Aspect);

            var afterChoices = effect.ApplyChoices(new[] { "Valor" });
            Assert.IsNotNull(afterChoices.Projection);
            Assert.AreEqual("domain_1.devotion_feat", afterChoices.Projection!.From);

            var afterBindings = afterChoices.ApplyBindings(ChoiceBindingIndex.Empty, ChoiceBindingScope.Character());
            Assert.IsNotNull(afterBindings.Projection);
            Assert.AreEqual("domain_1.devotion_feat", afterBindings.Projection!.From);
            Assert.AreEqual("feats", afterBindings.Projection.Catalog);
            Assert.AreEqual("passive", afterBindings.Projection.Aspect);
        }

        private static SubsystemDefinition CreateSyntheticBonusSubsystem() {
            var def = new SubsystemDefinition("synthetic_boons", "Synthetic Boons") {
                ElementType = "boon"
            };
            def.SlotGroups["granted"] = new SlotGroupDefinition(new JObject {
                ["allow_duplicates"] = true,
                ["fixed_capacity"] = 2
            });
            def.Elements["Boon of Steel"] = new SubsystemElement(new JObject {
                ["name"] = "Boon of Steel",
                ["type"] = "boon"
            });
            return def;
        }

        private static SubsystemDefinition CreateSyntheticDomainsCatalog() {
            var def = new SubsystemDefinition("synthetic_domains", "Synthetic Domains") {
                ElementType = "domain"
            };

            def.Elements["Valor"] = new SubsystemElement(new JObject {
                ["name"] = "Valor",
                ["type"] = "domain",
                ["devotion_feat"] = "Valor Devotion",
                ["aspects"] = new JObject {
                    ["granted_power"] = new JObject {
                        ["class skills"] = new JArray("Intimidate"),
                        ["flags"] = new JArray {
                            new JObject {
                                ["name"] = "Valor Aura",
                                ["category"] = "Domain",
                                ["description"] = "Valor aura active."
                            }
                        },
                        ["slots"] = new JArray {
                            new JObject {
                                ["subsystem"] = "synthetic_boons",
                                ["slot_group"] = "granted",
                                ["element"] = "Boon of Steel",
                                ["source"] = "Templar"
                            }
                        },
                        ["choices"] = new JArray {
                            new JObject {
                                ["id"] = "favored_weapon",
                                ["label"] = "Favored Weapon",
                                ["domain"] = "CatalogChoices",
                                ["filter"] = "weapons"
                            }
                        },
                        ["effects"] = new JArray {
                            new JObject {
                                ["name"] = "Valor Granted Power",
                                ["modifiers"] = new JArray {
                                    new JObject {
                                        ["affects"] = Constants.WILL_SAVES,
                                        ["mod"] = new JObject { ["type"] = "sacred", ["amounts"] = new JArray { new JObject { ["fixed"] = 2 } } }
                                    }
                                },
                                ["text"] = new JArray {
                                    new JObject {
                                        ["category"] = Constants.UNCATEGORIZED,
                                        ["text"] = "Valor local=${choice:local:favored_weapon}; pos=$1"
                                    }
                                }
                            }
                        }
                    }
                }
            });

            def.Elements["Storm"] = new SubsystemElement(new JObject {
                ["name"] = "Storm",
                ["type"] = "domain",
                ["devotion_feat"] = "Storm Devotion",
                ["aspects"] = new JObject {
                    ["granted_power"] = new JObject {
                        ["choices"] = new JArray {
                            new JObject {
                                ["id"] = "favored_weapon",
                                ["label"] = "Storm Weapon",
                                ["domain"] = "CatalogChoices",
                                ["filter"] = "weapons"
                            }
                        },
                        ["effects"] = new JArray {
                            new JObject {
                                ["name"] = "Storm Granted Power",
                                ["text"] = new JArray {
                                    new JObject {
                                        ["category"] = Constants.UNCATEGORIZED,
                                        ["text"] = "Storm local=${choice:local:favored_weapon}; pos=$1"
                                    }
                                }
                            }
                        }
                    }
                }
            });

            def.Elements["Quiet"] = new SubsystemElement(new JObject {
                ["name"] = "Quiet",
                ["type"] = "domain",
                ["aspects"] = new JObject {
                    ["granted_power"] = new JObject {
                        ["effects"] = new JArray {
                            new JObject {
                                ["name"] = "Quiet Granted Power",
                                ["modifiers"] = new JArray {
                                    new JObject {
                                        ["affects"] = Constants.FORT_SAVES,
                                        ["mod"] = new JObject { ["type"] = "insight", ["amounts"] = new JArray { new JObject { ["fixed"] = 1 } } }
                                    }
                                }
                            }
                        }
                    }
                }
            });

            return def;
        }

        private static ClassFeature CreateDomainFeatureWithKeepOrTrade() {
            return new ClassFeature(new JObject {
                ["name"] = "Domains",
                ["description"] = "Choose your domains and whether to keep each granted power or trade it for its devotion feat.",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "domain_1",
                        ["key"] = "domain",
                        ["label"] = "First Domain",
                        ["domain"] = "synthetic_domains"
                    },
                    new JObject {
                        ["id"] = "domain_1_mode",
                        ["label"] = "First Domain Mode",
                        ["domain"] = "FreeText",
                        ["fallback"] = "Keep"
                    },
                    new JObject {
                        ["id"] = "domain_2",
                        ["key"] = "domain",
                        ["label"] = "Second Domain",
                        ["domain"] = "synthetic_domains"
                    }
                },
                ["effects"] = new JArray {
                    new JObject {
                        ["name"] = "Domain 1 Granted Power",
                        ["active"] = new JObject {
                            ["choice"] = new JObject {
                                ["key"] = "domain_1_mode",
                                ["scope"] = "local",
                                ["equals"] = "Keep"
                            }
                        },
                        ["projection"] = new JObject {
                            ["from"] = "domain_1",
                            ["aspect"] = "granted_power"
                        }
                    },
                    new JObject {
                        ["name"] = "Domain 1 Devotion Trade",
                        ["active"] = new JObject {
                            ["choice"] = new JObject {
                                ["key"] = "domain_1_mode",
                                ["scope"] = "local",
                                ["equals"] = "Trade"
                            }
                        },
                        ["projection"] = new JObject {
                            ["from"] = "domain_1.devotion_feat",
                            ["catalog"] = "feats",
                            ["aspect"] = "passive"
                        }
                    },
                    new JObject {
                        ["name"] = "Domain 2 Granted Power",
                        ["projection"] = new JObject {
                            ["from"] = "domain_2",
                            ["aspect"] = "granted_power"
                        }
                    }
                }
            });
        }

        [TestMethod]
        public void MaterializeFeatureEffects_ProjectsAspectEffectsClassSkillsFlagsSlotsAndNestedChoices() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            fake.RegisterSubsystem(CreateSyntheticDomainsCatalog());
            fake.RegisterSubsystem(CreateSyntheticBonusSubsystem());

            var domainFeature = CreateDomainFeatureWithKeepOrTrade();
            fake.ClassesMap["Templar"] = new CharacterClass(name: "Templar", hitDie: 8, classFeatures: new[] { new[] { domainFeature } });

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Templar");

            var session = new CharacterSession(character, fake);
            var slot = ProgressionSlotKey.Class("Templar", 1);

            int baseWill = session.GetStatistic(Constants.WILL_SAVES).Value;
            Assert.IsFalse(session.IsClassSkill("Intimidate", 0));
            Assert.IsFalse(session.GetControllableFlags().Any(f => f.Name == "Valor Aura"));
            Assert.AreEqual(0, session.GetSubsystemSlots("synthetic_boons", "granted").Count(s => !string.IsNullOrEmpty(s.Element)));
            Assert.AreEqual(3, session.ChoiceBindings.GetEffectiveDescriptors(slot, domainFeature).Count);

            // Choose Valor domain (mode defaults to "Keep" via fallback)
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1", "Valor");

            var effective = session.ChoiceBindings.GetEffectiveDescriptors(slot, domainFeature);
            Assert.AreEqual(4, effective.Count, "Active granted_power aspect should expose nested favored_weapon descriptor.");
            Assert.IsTrue(effective.Any(d => d.Id == "domain_1.favored_weapon" && d.Key == "favored_weapon"));

            Assert.AreEqual(baseWill + 2, session.GetStatistic(Constants.WILL_SAVES).Value, "Projected aspect modifier should apply.");
            Assert.IsTrue(session.IsClassSkill("Intimidate", 0), "Projected aspect class skill should apply.");
            Assert.IsTrue(session.GetControllableFlags().Any(f => f.Name == "Valor Aura"), "Projected aspect flag should apply.");
            var boonSlots = session.GetSubsystemSlots("synthetic_boons", "granted").Where(s => !string.IsNullOrEmpty(s.Element)).ToList();
            Assert.AreEqual(1, boonSlots.Count, "Projected aspect subsystem slot should be granted.");
            Assert.AreEqual("Boon of Steel", boonSlots[0].Element);

            // Pick nested favored weapon choice
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1.favored_weapon", "longsword");

            var texts = session.GetTextEffects();
            Assert.IsTrue(texts.TryGetValue(Constants.UNCATEGORIZED, out var domainTexts));
            Assert.IsTrue(domainTexts.Any(t => t.Description == "Valor local=longsword; pos=longsword"),
                "Nested choice must bind unqualified as 'favored_weapon' in aspect local scope and expand $1.");

            // Pass 1 Collect remains immutable and does not contain Pass 2 nested bindings
            var pass1 = ChoiceBindingIndex.Collect(character, fake);
            Assert.AreEqual(0, pass1.GetBindings("domain_1.favored_weapon", ChoiceBindingScope.Character()).Count);
            Assert.IsTrue(session.ChoiceBindings.GetBindings("domain_1.favored_weapon", ChoiceBindingScope.Character()).Any(b => b.Value == "longsword"));
        }

        [TestMethod]
        public void MaterializeFeatureEffects_IsolatesLocalScopeAcrossSiblingProjections() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            fake.RegisterSubsystem(CreateSyntheticDomainsCatalog());
            fake.RegisterSubsystem(CreateSyntheticBonusSubsystem());

            var domainFeature = CreateDomainFeatureWithKeepOrTrade();
            fake.ClassesMap["Templar"] = new CharacterClass(name: "Templar", hitDie: 8, classFeatures: new[] { new[] { domainFeature } });

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Templar");

            var session = new CharacterSession(character, fake);
            var slot = ProgressionSlotKey.Class("Templar", 1);

            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1", "Valor");
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_2", "Storm");
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1.favored_weapon", "longsword");
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_2.favored_weapon", "scimitar");

            var texts = session.GetTextEffects();
            Assert.IsTrue(texts.TryGetValue(Constants.UNCATEGORIZED, out var domainTexts));
            Assert.IsTrue(domainTexts.Any(t => t.Description == "Valor local=longsword; pos=longsword"),
                "Valor aspect local scope must only see domain_1.favored_weapon.");
            Assert.IsTrue(domainTexts.Any(t => t.Description == "Storm local=scimitar; pos=scimitar"),
                "Storm aspect local scope must only see domain_2.favored_weapon.");
        }

        [TestMethod]
        public void CharacterSession_TradeForDerivedFeat_PrunesInactiveNestedChoicesAndRestoresOnUndo() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            fake.RegisterSubsystem(CreateSyntheticDomainsCatalog());
            fake.RegisterSubsystem(CreateSyntheticBonusSubsystem());

            fake.FeatsMap["Valor Devotion"] = new SubsystemElement(new JObject {
                ["name"] = "Valor Devotion",
                ["type"] = "Domain",
                ["class skills"] = new JArray("Diplomacy"),
                ["flags"] = new JArray {
                    new JObject {
                        ["name"] = "Valor Devotion Aura",
                        ["category"] = "Feats",
                        ["description"] = "Devotion active."
                    }
                },
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "devotion_style",
                        ["label"] = "Devotion Style",
                        ["domain"] = "FreeText"
                    }
                },
                ["effects"] = new JObject {
                    ["passive"] = new JArray {
                        new JObject {
                            ["name"] = "Valor Devotion Passive",
                            ["modifiers"] = new JArray {
                                new JObject {
                                    ["affects"] = Constants.FORT_SAVES,
                                    ["mod"] = new JObject { ["type"] = "sacred", ["amounts"] = new JArray { new JObject { ["fixed"] = 3 } } }
                                }
                            },
                            ["text"] = new JArray {
                                new JObject {
                                    ["category"] = Constants.UNCATEGORIZED,
                                    ["text"] = "Devotion style=${choice:local:devotion_style}"
                                }
                            }
                        }
                    }
                }
            });

            var domainFeature = CreateDomainFeatureWithKeepOrTrade();
            fake.ClassesMap["Templar"] = new CharacterClass(name: "Templar", hitDie: 8, classFeatures: new[] { new[] { domainFeature } });

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Templar");

            var session = new CharacterSession(character, fake);
            var slot = ProgressionSlotKey.Class("Templar", 1);
            int baseWill = session.GetStatistic(Constants.WILL_SAVES).Value;
            int baseFort = session.GetStatistic(Constants.FORT_SAVES).Value;

            // Keep Valor granted power and pick favored weapon
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1", "Valor");
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1_mode", "Keep");
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1.favored_weapon", "longsword");

            Assert.AreEqual(baseWill + 2, session.GetStatistic(Constants.WILL_SAVES).Value);
            Assert.AreEqual(baseFort, session.GetStatistic(Constants.FORT_SAVES).Value);
            Assert.IsTrue(session.IsClassSkill("Intimidate", 0));
            Assert.IsFalse(session.IsClassSkill("Diplomacy", 0));
            Assert.AreEqual("longsword", session.GetClassFeatureChoice(slot, domainFeature.Id, "domain_1.favored_weapon"));

            // Trade Valor granted power for Valor Devotion feat
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1_mode", "Trade");

            // Granted power is gone; Valor Devotion passive is projected
            Assert.AreEqual(baseWill, session.GetStatistic(Constants.WILL_SAVES).Value, "Traded granted power bonus must disappear.");
            Assert.AreEqual(baseFort + 3, session.GetStatistic(Constants.FORT_SAVES).Value, "Derived Valor Devotion feat bonus must apply.");
            Assert.IsFalse(session.IsClassSkill("Intimidate", 0), "Traded granted power class skill must disappear.");
            Assert.IsTrue(session.IsClassSkill("Diplomacy", 0), "Derived Valor Devotion class skill must apply.");
            Assert.IsFalse(session.GetControllableFlags().Any(f => f.Name == "Valor Aura"));
            Assert.IsTrue(session.GetControllableFlags().Any(f => f.Name == "Valor Devotion Aura"));
            Assert.AreEqual(0, session.GetSubsystemSlots("synthetic_boons", "granted").Count(s => !string.IsNullOrEmpty(s.Element)));

            // Inactive nested choice 'domain_1.favored_weapon' must be pruned from saved Character.classFeatureChoices
            Assert.IsNull(session.GetClassFeatureChoice(slot, domainFeature.Id, "domain_1.favored_weapon"),
                "Inactive nested choice must be pruned from saved character.");
            var tradeDescriptors = session.ChoiceBindings.GetEffectiveDescriptors(slot, domainFeature);
            Assert.IsFalse(tradeDescriptors.Any(d => d.Id == "domain_1.favored_weapon"));
            Assert.IsTrue(tradeDescriptors.Any(d => d.Id == "domain_1.devotion_style"),
                "Derived feat's nested choice must appear when Trade is active.");

            // Pick derived feat's nested choice
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1.devotion_style", "Vanguard");
            var tradeTexts = session.GetTextEffects()[Constants.UNCATEGORIZED];
            Assert.IsTrue(tradeTexts.Any(t => t.Description == "Devotion style=Vanguard"));

            // Undo trade back to Keep: 'domain_1.favored_weapon' auto-restores and 'domain_1.devotion_style' is pruned
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1_mode", "Keep");

            Assert.AreEqual("longsword", session.GetClassFeatureChoice(slot, domainFeature.Id, "domain_1.favored_weapon"),
                "Parked nested choice must automatically restore when reactivated in-session.");
            Assert.IsNull(session.GetClassFeatureChoice(slot, domainFeature.Id, "domain_1.devotion_style"),
                "Inactive derived feat nested choice must be pruned when switching back to Keep.");
            var restoredTexts = session.GetTextEffects()[Constants.UNCATEGORIZED];
            Assert.IsTrue(restoredTexts.Any(t => t.Description == "Valor local=longsword; pos=longsword"),
                "Restored nested choice must immediately take effect after re-derivation.");

            // Switch back to Trade again: 'domain_1.devotion_style' auto-restores too
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1_mode", "Trade");
            Assert.AreEqual("Vanguard", session.GetClassFeatureChoice(slot, domainFeature.Id, "domain_1.devotion_style"));
        }

        [TestMethod]
        public void MaterializeFeatureEffects_CapsRecursionAtDepthTwo() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            var chainDef = new SubsystemDefinition("chain_catalog", "Chain Catalog") {
                ElementType = "link"
            };

            chainDef.Elements["Link1"] = new SubsystemElement(new JObject {
                ["name"] = "Link1",
                ["type"] = "link",
                ["next_link"] = "Link2",
                ["aspects"] = new JObject {
                    ["power"] = new JObject {
                        ["choices"] = new JArray {
                            new JObject { ["id"] = "c1", ["label"] = "C1", ["domain"] = "FreeText", ["fallback"] = "v1" }
                        },
                        ["effects"] = new JArray {
                            new JObject {
                                ["name"] = "Depth 1 Effect",
                                ["modifiers"] = new JArray {
                                    new JObject {
                                        ["affects"] = Constants.WILL_SAVES,
                                        ["mod"] = new JObject { ["type"] = "untyped", ["amounts"] = new JArray { new JObject { ["fixed"] = 1 } } }
                                    }
                                },
                                ["projection"] = new JObject {
                                    ["from"] = "root.next_link",
                                    ["catalog"] = "chain_catalog",
                                    ["aspect"] = "power"
                                }
                            }
                        }
                    }
                }
            });

            chainDef.Elements["Link2"] = new SubsystemElement(new JObject {
                ["name"] = "Link2",
                ["type"] = "link",
                ["next_link"] = "Link3",
                ["aspects"] = new JObject {
                    ["power"] = new JObject {
                        ["choices"] = new JArray {
                            new JObject { ["id"] = "c2", ["label"] = "C2", ["domain"] = "FreeText", ["fallback"] = "v2" }
                        },
                        ["effects"] = new JArray {
                            new JObject {
                                ["name"] = "Depth 2 Effect",
                                ["modifiers"] = new JArray {
                                    new JObject {
                                        ["affects"] = Constants.WILL_SAVES,
                                        ["mod"] = new JObject { ["type"] = "untyped", ["amounts"] = new JArray { new JObject { ["fixed"] = 2 } } }
                                    }
                                },
                                ["projection"] = new JObject {
                                    ["from"] = "root.next_link",
                                    ["catalog"] = "chain_catalog",
                                    ["aspect"] = "power"
                                }
                            }
                        }
                    }
                }
            });

            chainDef.Elements["Link3"] = new SubsystemElement(new JObject {
                ["name"] = "Link3",
                ["type"] = "link",
                ["aspects"] = new JObject {
                    ["power"] = new JObject {
                        ["choices"] = new JArray {
                            new JObject { ["id"] = "c3", ["label"] = "C3", ["domain"] = "FreeText", ["fallback"] = "v3" }
                        },
                        ["effects"] = new JArray {
                            new JObject {
                                ["name"] = "Depth 3 Effect (Should Not Project)",
                                ["modifiers"] = new JArray {
                                    new JObject {
                                        ["affects"] = Constants.WILL_SAVES,
                                        ["mod"] = new JObject { ["type"] = "untyped", ["amounts"] = new JArray { new JObject { ["fixed"] = 10 } } }
                                    }
                                }
                            }
                        }
                    }
                }
            });

            fake.RegisterSubsystem(chainDef);

            var chainFeature = new ClassFeature(new JObject {
                ["name"] = "Chain Feature",
                ["choices"] = new JArray {
                    new JObject { ["id"] = "root", ["label"] = "Root", ["domain"] = "chain_catalog" }
                },
                ["effects"] = new JArray {
                    new JObject {
                        ["name"] = "Project Link1",
                        ["projection"] = new JObject { ["from"] = "root", ["aspect"] = "power" }
                    }
                }
            });

            fake.ClassesMap["Chainer"] = new CharacterClass(name: "Chainer", hitDie: 8, classFeatures: new[] { new[] { chainFeature } });
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Chainer");

            var session = new CharacterSession(character, fake);
            var slot = ProgressionSlotKey.Class("Chainer", 1);
            int baseWill = session.GetStatistic(Constants.WILL_SAVES).Value;

            session.SetClassFeatureChoice(slot, chainFeature.Id, "root", "Link1");

            // Depth 1 (+1) + Depth 2 (+2) = +3; Depth 3 (+10) must NOT project!
            Assert.AreEqual(baseWill + 3, session.GetStatistic(Constants.WILL_SAVES).Value,
                "Pass 2 must stop at recursion depth 2 and not materialize depth 3 projections.");

            var effective = session.ChoiceBindings.GetEffectiveDescriptors(slot, chainFeature);
            Assert.IsTrue(effective.Any(d => d.Id == "root.c1"));
            Assert.IsTrue(effective.Any(d => d.Id == "root.c2"));
            Assert.IsFalse(effective.Any(d => d.Id == "root.c3"), "Depth 3 nested choice must not be emitted.");
        }

        [TestMethod]
        public void LevelDetailsControl_And_PickerCoordinator_DynamicallyShowHideAndCommitNestedSubChoices() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            fake.RegisterSubsystem(CreateSyntheticDomainsCatalog());
            fake.RegisterSubsystem(CreateSyntheticBonusSubsystem());

            fake.FeatsMap["Valor Devotion"] = new SubsystemElement(new JObject {
                ["name"] = "Valor Devotion",
                ["type"] = "Domain",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "devotion_style",
                        ["label"] = "Devotion Style",
                        ["domain"] = "FreeText"
                    }
                }
            });

            var domainFeature = CreateDomainFeatureWithKeepOrTrade();
            fake.ClassesMap["Templar"] = new CharacterClass(name: "Templar", hitDie: 8, classFeatures: new[] { new[] { domainFeature } });

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Templar");

            var session = new CharacterSession(character, fake);
            var tabCoordinator = new BuildTabCoordinator(session);
            tabCoordinator.SelectLevel(0);

            using var host = new Panel { Size = new Size(900, 700) };
            using var drawer = new PickerDrawerControl();
            using var levelDetails = new LevelDetailsControl();
            host.Controls.Add(levelDetails);
            host.Controls.Add(drawer);

            using var pickerCoordinator = new PickerCoordinator(tabCoordinator, drawer, SubsystemUIRegistry.CreateDefault());
            levelDetails.BindCoordinators(tabCoordinator, pickerCoordinator);

            // Initially only the 3 top-level choices exist on the card
            Assert.AreEqual(1, levelDetails.ClassFeatureSlotCards.Count);
            var initialCard = levelDetails.ClassFeatureSlotCards[0];
            Assert.AreEqual(3, initialCard.SubChoiceNodes.Count);
            Assert.IsFalse(initialCard.SubChoiceNodes.Any(n => n.State.Descriptor.Id == "domain_1.favored_weapon"));

            var slot = ProgressionSlotKey.Class("Templar", 1);
            var granted = session.GetGrantedClassFeatures(0).Single();

            // Select "Valor" via PickerCoordinator for domain_1
            pickerCoordinator.OpenClassFeatureChoicePicker(0, slot, granted.ClassFeature.Id, domainFeature.Choices[0]);
            Assert.IsTrue(drawer.Visible);
            drawer.SearchText = "Valor";
            Assert.AreEqual(1, drawer.VisibleCardCount);
            drawer.SelectVisibleCard(0);

            // LevelDetailsControl rebuilds and now shows nested 'domain_1.favored_weapon' pill inline
            var afterValorCard = levelDetails.ClassFeatureSlotCards[0];
            Assert.AreEqual(4, afterValorCard.SubChoiceNodes.Count, "Active granted_power aspect must surface nested pill inline.");
            var favoredNode = afterValorCard.SubChoiceNodes.FirstOrDefault(n => n.State.Descriptor.Id == "domain_1.favored_weapon");
            Assert.IsNotNull(favoredNode);

            // Open picker for nested 'domain_1.favored_weapon' and commit a weapon
            pickerCoordinator.OpenClassFeatureChoicePicker(0, slot, granted.ClassFeature.Id, favoredNode!.State.Descriptor);
            Assert.IsTrue(drawer.Visible);
            drawer.SearchText = "longsword";
            Assert.IsTrue(drawer.VisibleCardCount >= 1);
            drawer.SelectVisibleCard(0);

            Assert.AreEqual("longsword", session.GetClassFeatureChoice(slot, domainFeature.Id, "domain_1.favored_weapon"));
            var afterWeaponCard = levelDetails.ClassFeatureSlotCards[0];
            Assert.AreEqual("longsword", afterWeaponCard.SubChoiceNodes.First(n => n.State.Descriptor.Id == "domain_1.favored_weapon").State.Value);

            // Toggle domain_1_mode to Trade -> nested favored_weapon pill disappears, devotion_style pill appears
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1_mode", "Trade");
            tabCoordinator.NotifySessionChanged(RefreshScope.CharacterState);

            var tradeCard = levelDetails.ClassFeatureSlotCards[0];
            Assert.IsFalse(tradeCard.SubChoiceNodes.Any(n => n.State.Descriptor.Id == "domain_1.favored_weapon"),
                "Nested favored_weapon pill must hide immediately when aspect effect toggles off.");
            Assert.IsTrue(tradeCard.SubChoiceNodes.Any(n => n.State.Descriptor.Id == "domain_1.devotion_style"),
                "Derived feat nested choice pill must appear when Trade toggles on.");

            // Toggle back to Keep -> favored_weapon pill reappears with restored value
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1_mode", "Keep");
            tabCoordinator.NotifySessionChanged(RefreshScope.CharacterState);

            var restoredCard = levelDetails.ClassFeatureSlotCards[0];
            var restoredNode = restoredCard.SubChoiceNodes.FirstOrDefault(n => n.State.Descriptor.Id == "domain_1.favored_weapon");
            Assert.IsNotNull(restoredNode);
            Assert.AreEqual("longsword", restoredNode!.State.Value);
        }

        [TestMethod]
        public void MaterializeFeatureEffects_UnqualifiedChoiceInProjectedAspect_ResolvesLocalWithoutSiblingLeak() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            var aspectsDef = new SubsystemDefinition("unqualified_domains", "Unqualified Domains") {
                ElementType = "domain"
            };

            aspectsDef.Elements["Valor"] = new SubsystemElement(new JObject {
                ["name"] = "Valor",
                ["type"] = "domain",
                ["aspects"] = new JObject {
                    ["power"] = new JObject {
                        ["choices"] = new JArray {
                            new JObject {
                                ["id"] = "favored_weapon",
                                ["label"] = "Favored Weapon",
                                ["domain"] = "FreeText"
                            }
                        },
                        ["effects"] = new JArray {
                            new JObject {
                                ["name"] = "Valor Power",
                                ["text"] = new JArray {
                                    new JObject {
                                        ["category"] = Constants.UNCATEGORIZED,
                                        ["text"] = "Valor weapon=${choice:favored_weapon}; oath=${choice:oath}"
                                    }
                                }
                            }
                        }
                    }
                }
            });

            aspectsDef.Elements["Storm"] = new SubsystemElement(new JObject {
                ["name"] = "Storm",
                ["type"] = "domain",
                ["aspects"] = new JObject {
                    ["power"] = new JObject {
                        ["choices"] = new JArray {
                            new JObject {
                                ["id"] = "favored_weapon",
                                ["label"] = "Favored Weapon",
                                ["domain"] = "FreeText"
                            }
                        },
                        ["effects"] = new JArray {
                            new JObject {
                                ["name"] = "Storm Power",
                                ["text"] = new JArray {
                                    new JObject {
                                        ["category"] = Constants.UNCATEGORIZED,
                                        ["text"] = "Storm weapon=${choice:favored_weapon}; oath=${choice:oath}"
                                    }
                                }
                            }
                        }
                    }
                }
            });
            fake.RegisterSubsystem(aspectsDef);

            var oathFeature = new ClassFeature(new JObject {
                ["name"] = "Sacred Oath",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "oath_pick",
                        ["key"] = "oath",
                        ["label"] = "Oath",
                        ["domain"] = "FreeText"
                    }
                }
            });
            var domainFeature = new ClassFeature(new JObject {
                ["name"] = "Domains",
                ["choices"] = new JArray {
                    new JObject { ["id"] = "domain_1", ["key"] = "domain", ["label"] = "Domain 1", ["domain"] = "unqualified_domains" },
                    new JObject { ["id"] = "domain_2", ["key"] = "domain", ["label"] = "Domain 2", ["domain"] = "unqualified_domains" }
                },
                ["effects"] = new JArray {
                    new JObject { ["name"] = "Project Domain 1", ["projection"] = new JObject { ["from"] = "local:domain_1", ["aspect"] = "power" } },
                    new JObject { ["name"] = "Project Domain 2", ["projection"] = new JObject { ["from"] = "local:domain_2", ["aspect"] = "power" } }
                }
            });

            fake.ClassesMap["Templar"] = new CharacterClass(
                name: "Templar",
                hitDie: 8,
                classFeatures: new[] { new[] { oathFeature, domainFeature } });

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Templar");

            var session = new CharacterSession(character, fake);
            var slot = ProgressionSlotKey.Class("Templar", 1);

            session.SetClassFeatureChoice(slot, oathFeature.Id, "oath_pick", "Justice");
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1", "Valor");
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_2", "Storm");
            // Select ONLY domain_1's favored_weapon; leave domain_2's unselected.
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_1.favored_weapon", "longsword");

            var texts = session.GetTextEffects()[Constants.UNCATEGORIZED];
            Assert.IsTrue(texts.Any(t => t.Description == "Valor weapon=longsword; oath=Justice"),
                "Selected projected aspect must resolve unqualified ${choice:favored_weapon} locally and fall back to Character for unrelated keys.");
            Assert.IsTrue(texts.Any(t => t.Description == "Storm weapon=; oath=Justice"),
                "Unselected projected aspect must NOT leak sibling aspect's binding for its own declared local nested key.");

            // Now select domain_2's favored_weapon -> both resolve independently without colliding/aggregating.
            session.SetClassFeatureChoice(slot, domainFeature.Id, "domain_2.favored_weapon", "scimitar");

            texts = session.GetTextEffects()[Constants.UNCATEGORIZED];
            Assert.IsTrue(texts.Any(t => t.Description == "Valor weapon=longsword; oath=Justice"),
                "Valor aspect must still see only longsword after Storm selects scimitar.");
            Assert.IsTrue(texts.Any(t => t.Description == "Storm weapon=scimitar; oath=Justice"),
                "Storm aspect must see only scimitar without aggregating Valor's longsword.");
        }

        [TestMethod]
        public void ChoiceDescriptor_When_WithFlagToggle_EvaluatesAgainstRealEffectPool() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            var tranceFeature = new ClassFeature(new JObject {
                ["name"] = "Battle Trance",
                ["flags"] = new JArray {
                    new JObject {
                        ["name"] = "Trance Active",
                        ["category"] = "Class",
                        ["description"] = "Enter battle trance."
                    }
                },
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "trance_focus",
                        ["label"] = "Trance Focus",
                        ["domain"] = "FreeText",
                        ["when"] = new JObject {
                            ["flag"] = "Trance Active"
                        }
                    }
                }
            });

            fake.ClassesMap["Trancer"] = new CharacterClass(
                name: "Trancer",
                hitDie: 10,
                classFeatures: new[] { new[] { tranceFeature } });

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Trancer");

            var session = new CharacterSession(character, fake);
            var slot = ProgressionSlotKey.Class("Trancer", 1);

            // Flag is initially off -> gated descriptor must be inactive
            Assert.AreEqual(0, session.ChoiceBindings.GetEffectiveDescriptors(slot, tranceFeature).Count,
                "FlagToggle-gated ChoiceDescriptor must be hidden when flag is off.");

            // Turn flag on -> real EffectPool evaluates FlagToggle to true
            session.SetFlag("Trance Active", true);
            var activeDescriptors = session.ChoiceBindings.GetEffectiveDescriptors(slot, tranceFeature);
            Assert.AreEqual(1, activeDescriptors.Count,
                "FlagToggle-gated ChoiceDescriptor must become active when character flag is enabled.");
            Assert.AreEqual("trance_focus", activeDescriptors[0].Id);

            // Setting the choice value publishes the binding in Pass 2
            session.SetClassFeatureChoice(slot, tranceFeature.Id, "trance_focus", "Fury");
            var resolved = session.ChoiceBindings.Resolve("trance_focus", ChoiceBindingScope.Local(slot, tranceFeature.Id, "Trancer"));
            Assert.AreEqual(1, resolved.Count);
            Assert.AreEqual("Fury", resolved[0]);

            // Turning flag off deactivates the descriptor again
            session.SetFlag("Trance Active", false);
            Assert.AreEqual(0, session.ChoiceBindings.GetEffectiveDescriptors(slot, tranceFeature).Count,
                "FlagToggle-gated ChoiceDescriptor must hide when flag is turned off.");
        }
    }
}
