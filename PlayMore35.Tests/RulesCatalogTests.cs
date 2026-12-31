using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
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
    public class RulesCatalogTests {
        [TestMethod]
        public void GameRulesCatalog_LoadsCoreDefinitionsWithoutCharacter() {
            var catalog = new GameRulesCatalog();

            Assert.IsNotNull(catalog.GetRace("Human"), "Human race should be loaded.");
            Assert.IsNotNull(catalog.GetRace(""), "Default empty race should be loaded.");
            Assert.IsNotNull(catalog.GetClass("Fighter"), "Fighter class should be loaded.");
            Assert.IsNotNull(catalog.GetFeat("Power Attack"), "Power Attack feat should be loaded.");
            Assert.IsNotNull(catalog.GetWeapon("longsword"), "Longsword weapon should be loaded.");
            Assert.IsNotNull(catalog.GetArmor("full plate"), "Full plate armor should be loaded.");
            Assert.IsNotNull(catalog.GetShield("heavy steel shield"), "Heavy steel shield should be loaded.");
            Assert.IsNotNull(catalog.GetItem("marbles"), "Item should be loaded.");

            Assert.IsTrue(catalog.CoreFeatSlots.Count > 0, "Core feat slots should be populated.");
            Assert.IsTrue(catalog.CoreStats.Count > 0, "Core stats should be populated.");
            Assert.IsTrue(catalog.CoreFlags.Count > 0, "Core flags should be populated.");
            Assert.IsTrue(catalog.CoreParameters.Count > 0, "Core parameters should be populated.");
            Assert.IsTrue(catalog.CoreEffects.Count > 0, "Core effects should be populated.");
        }

        [TestMethod]
        public void FlagDefinition_And_ParameterDefinition_StoreOnlyMetadata() {
            var flagJson = new JObject(
                new JProperty("name", "test-flag"),
                new JProperty("category", "test-category"),
                new JProperty("description", "test-description")
            );

            var flagDef = new FlagDefinition(flagJson);
            Assert.AreEqual("test-flag", flagDef.Name);
            Assert.AreEqual("test-category", flagDef.Category);
            Assert.AreEqual("test-description", flagDef.Description);

            // Verify FlagDefinition does not have On property or Character field
            var flagProperties = typeof(FlagDefinition).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            Assert.IsFalse(flagProperties.Any(p => p.Name == "On"), "FlagDefinition must not have On property.");
            var flagFields = typeof(FlagDefinition).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsFalse(flagFields.Any(f => f.FieldType == typeof(Character)), "FlagDefinition must not hold Character reference.");

            var paramJson = new JObject(
                new JProperty("name", "test-param"),
                new JProperty("category", "test-cat"),
                new JProperty("description", "test-desc")
            );

            var paramDef = new ParameterDefinition(paramJson);
            Assert.AreEqual("test-param", paramDef.Name);
            Assert.AreEqual("test-cat", paramDef.Category);
            Assert.AreEqual("test-desc", paramDef.Description);

            // Verify ParameterDefinition does not have Value property or Character field
            var paramProperties = typeof(ParameterDefinition).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            Assert.IsFalse(paramProperties.Any(p => p.Name == "Value"), "ParameterDefinition must not have Value property.");
            var paramFields = typeof(ParameterDefinition).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsFalse(paramFields.Any(f => f.FieldType == typeof(Character)), "ParameterDefinition must not hold Character reference.");
        }

        [TestMethod]
        public void DefinitionClasses_CanBeConstructedWithoutCharacter() {
            var raceJson = new JObject(
                new JProperty("name", "TestRace"),
                new JProperty("type", "Humanoid"),
                new JProperty("flags", new JArray(new JObject(
                    new JProperty("name", "RacialFlag"),
                    new JProperty("category", "Race"),
                    new JProperty("description", "Desc")
                )))
            );

            var race = new Race(raceJson);
            Assert.AreEqual("TestRace", race.Name);
            Assert.AreEqual(1, race.Flags.Count);
            Assert.AreEqual("RacialFlag", race.Flags[0].Name);

            var featJson = new JObject(
                new JProperty("name", "TestFeatEffect"),
                new JProperty("flags", new JArray(new JObject(
                    new JProperty("name", "FeatFlag"),
                    new JProperty("category", "Feat"),
                    new JProperty("description", "Desc")
                ))),
                new JProperty("parameters", new JArray(new JObject(
                    new JProperty("name", "FeatParam"),
                    new JProperty("category", "Feat"),
                    new JProperty("description", "Desc")
                )))
            );

            var feat = new SubsystemElement(featJson);
            Assert.AreEqual("TestFeatEffect", feat.Name);
            Assert.AreEqual(1, feat.Flags.Count);
            Assert.AreEqual(1, feat.Parameters.Count);
        }

        [TestMethod]
        public void GameRulesCatalog_ChoicesForKey_ReturnsExpectedOptions() {
            var catalog = new GameRulesCatalog();

            var crossbows = catalog.ChoicesForKey("hand or light crossbow").ToList();
            CollectionAssert.Contains(crossbows, "hand crossbow");
            CollectionAssert.Contains(crossbows, "light crossbow");

            var weapons = catalog.ChoicesForKey("weapon").ToList();
            Assert.IsTrue(weapons.Count > 0);
            CollectionAssert.Contains(weapons, "longsword");

            var martialWeapons = catalog.ChoicesForKey("martial weapon").ToList();
            Assert.IsTrue(martialWeapons.Count > 0);
            CollectionAssert.Contains(martialWeapons, "longsword");

            var exoticWeapons = catalog.ChoicesForKey("exotic weapon").ToList();
            Assert.IsTrue(exoticWeapons.Count > 0);
            CollectionAssert.Contains(exoticWeapons, "bastard sword");

            var skills = catalog.ChoicesForKey("skill").ToList();
            CollectionAssert.Contains(skills, "Jump");
            CollectionAssert.Contains(skills, "Listen");
        }

        [TestMethod]
        public void GameRulesCatalog_IsImmutableAndThreadSafe() {
            var catalog = new GameRulesCatalog();

            Parallel.For(0, 50, _ => {
                var race = catalog.GetRace("Human");
                Assert.IsNotNull(race);
                Assert.AreEqual("human", race.Name);

                var fighter = catalog.GetClass("Fighter");
                Assert.IsNotNull(fighter);
                Assert.AreEqual("Fighter", fighter.Name);

                var weapon = catalog.GetWeapon("longsword");
                Assert.IsNotNull(weapon);
                Assert.AreEqual("longsword", weapon.Name);

                var weapons = catalog.ChoicesForKey("weapon").ToList();
                Assert.IsTrue(weapons.Count > 0);

                var flags = catalog.CoreFlags;
                Assert.IsTrue(flags.ContainsKey("charging"));
            });
        }

        [TestMethod]
        public void Catalog_TextEffectCategories_ExistInConstants() {
            var catalog = new GameRulesCatalog();

            // 1. Invariants: EXPLORATION and SOCIAL must be registered in Constants.TEXT_CATEGORIES
            CollectionAssert.Contains(TEXT_CATEGORIES, EXPLORATION);
            CollectionAssert.Contains(TEXT_CATEGORIES, SOCIAL);

            // 2. Feats catalog: Track and Endurance benefit text effects must have Exploration category
            var track = catalog.GetFeat("Track");
            Assert.IsNotNull(track, "Track feat must be in catalog");
            var trackPassive = track.GetEffects("passive").Single();
            Assert.AreEqual(EXPLORATION, trackPassive.Text[0].Category);

            var endurance = catalog.GetFeat("Endurance");
            Assert.IsNotNull(endurance, "Endurance feat must be in catalog");
            var endurancePassive = endurance.GetEffects("passive").Single();
            Assert.AreEqual(2, endurancePassive.Text.Count, "Endurance text effects should be split into 2");
            Assert.AreEqual(EXPLORATION, endurancePassive.Text[0].Category);
            Assert.AreEqual(SQ, endurancePassive.Text[1].Category);

            // 3. Known valid categories defined in Constants
            var validCategories = new HashSet<string>(TEXT_CATEGORIES, StringComparer.OrdinalIgnoreCase) {
                METAMAGIC,
                MISC_CASTING,
                ITEM_CREATION
            };

            // Assert all text categories loaded from feats.json exist in valid categories
            foreach (var feat in catalog.Feats.Values) {
                foreach (var effect in feat.GetEffects("passive")) {
                    foreach (var text in effect.Text) {
                        Assert.IsTrue(validCategories.Contains(text.Category), $"Unknown feat category: {text.Category}");
                    }
                }
            }

            // Assert all text categories loaded from vestiges.json exist in valid categories
            var pactDef = catalog.GetSubsystem("pact_magic");
            Assert.IsNotNull(pactDef);
            foreach (var vestige in pactDef.Elements.Values) {
                foreach (var influence in vestige.GetEffects("influence")) {
                    foreach (var text in influence.Text) {
                        Assert.IsTrue(validCategories.Contains(text.Category), $"Unknown vestige influence category: {text.Category}");
                    }
                }
                foreach (var ability in vestige.GetEffects("abilities")) {
                    foreach (var text in ability.Text) {
                        Assert.IsTrue(validCategories.Contains(text.Category), $"Unknown vestige ability category: {text.Category}");
                    }
                }
            }

            // Assert all text categories loaded from races.json exist in valid categories
            foreach (var race in catalog.Races.Values) {
                foreach (var effect in race.Effects) {
                    foreach (var text in effect.Text) {
                        Assert.IsTrue(validCategories.Contains(text.Category), $"Unknown race category: {text.Category}");
                    }
                }
            }

            // Assert all text categories loaded from rules.json exist in valid categories
            foreach (var effect in catalog.CoreEffects) {
                foreach (var text in effect.Text) {
                    Assert.IsTrue(validCategories.Contains(text.Category), $"Unknown core effect category: {text.Category}");
                }
            }

            // 4. Verify EffectPool produces only categories registered in Constants.TEXT_CATEGORIES
            var pool = new EffectPool(new Character());
            pool.GenerateFeatEffects(track, "");
            pool.GenerateFeatEffects(endurance, "");
            var textEffects = pool.GetTextEffects(new Equipped());
            foreach (var category in textEffects.Keys) {
                CollectionAssert.Contains(TEXT_CATEGORIES, category);
            }
            Assert.IsTrue(textEffects.ContainsKey(EXPLORATION));
            Assert.IsTrue(textEffects[EXPLORATION].Any(t => t.Name == "Track"));
            Assert.IsTrue(textEffects[EXPLORATION].Any(t => t.Name == "Endurance"));
        }

        [TestMethod]
        public void VestigesCatalog_InfluenceCategories_MatchSection0Requirements() {
            var catalog = new GameRulesCatalog();
            var pactDef = catalog.GetSubsystem("pact_magic");
            Assert.IsNotNull(pactDef);

            var amon = pactDef.Elements["Amon"];
            Assert.IsNotNull(amon);
            Assert.AreEqual(CONDITION, amon.GetEffects("influence")[0].Text[0].Category);

            var aym = pactDef.Elements["Aym"];
            Assert.IsNotNull(aym);
            Assert.AreEqual(SOCIAL, aym.GetEffects("influence")[0].Text[0].Category);

            var leraje = pactDef.Elements["Leraje"];
            Assert.IsNotNull(leraje);
            Assert.AreEqual(SOCIAL, leraje.GetEffects("influence")[0].Text[1].Category);

            var naberius = pactDef.Elements["Naberius"];
            Assert.IsNotNull(naberius);
            Assert.AreEqual(SOCIAL, naberius.GetEffects("influence")[0].Text[0].Category);

            var ronove = pactDef.Elements["Ronove"];
            Assert.IsNotNull(ronove);
            var ronoveInfluence = ronove.GetEffects("influence")[0];
            Assert.AreEqual(2, ronoveInfluence.Text.Count);
            Assert.AreEqual(SOCIAL, ronoveInfluence.Text[0].Category);
            Assert.AreEqual(CONDITION, ronoveInfluence.Text[1].Category);

            var haagenti = pactDef.Elements["Haagenti"];
            Assert.IsNotNull(haagenti);
            Assert.AreEqual(SOCIAL, haagenti.GetEffects("influence")[0].Text[0].Category);

            var malphas = pactDef.Elements["Malphas"];
            Assert.IsNotNull(malphas);
            Assert.AreEqual(SOCIAL, malphas.GetEffects("influence")[0].Text[0].Category);
        }

        [TestMethod]
        public void FeatsCatalog_MartialStudyAndStance_DeclareSubsystemSlotGrants() {
            var catalog = new GameRulesCatalog();
            var martialStudy = catalog.GetFeat("Martial Study");
            Assert.IsNotNull(martialStudy);
            var martialStudyPassive = martialStudy.GetEffects("passive").Single();
            Assert.AreEqual(1, martialStudyPassive.Slots.Count);
            Assert.AreEqual("martial_maneuvers", martialStudyPassive.Slots[0].Subsystem);
            Assert.AreEqual("maneuvers", martialStudyPassive.Slots[0].SlotGroup);
            Assert.AreEqual("${maneuver}", martialStudyPassive.Slots[0].Element);
            Assert.AreEqual("${class}", martialStudyPassive.Slots[0].Source);

            var martialStance = catalog.GetFeat("Martial Stance");
            Assert.IsNotNull(martialStance);
            var martialStancePassive = martialStance.GetEffects("passive").Single();
            Assert.AreEqual(1, martialStancePassive.Slots.Count);
            Assert.AreEqual("martial_maneuvers", martialStancePassive.Slots[0].Subsystem);
            Assert.AreEqual("stances", martialStancePassive.Slots[0].SlotGroup);
            Assert.AreEqual("${stance}", martialStancePassive.Slots[0].Element);
            Assert.AreEqual("${class}", martialStancePassive.Slots[0].Source);
        }

        [TestMethod]
        public void ClassesCatalog_AdeptClasses_DeclareAdeptTags() {
            var catalog = new GameRulesCatalog();
            var warblade = catalog.GetClass("Warblade");
            var crusader = catalog.GetClass("Crusader");
            var swordsage = catalog.GetClass("Swordsage");
            var fighter = catalog.GetClass("Fighter");

            Assert.IsNotNull(warblade);
            Assert.IsTrue(warblade.Tags.Contains("adept"), "Warblade must declare 'adept' tag.");

            Assert.IsNotNull(crusader);
            Assert.IsTrue(crusader.Tags.Contains("adept"), "Crusader must declare 'adept' tag.");

            Assert.IsNotNull(swordsage);
            Assert.IsTrue(swordsage.Tags.Contains("adept"), "Swordsage must declare 'adept' tag.");

            Assert.IsNotNull(fighter);
            Assert.IsFalse(fighter.Tags.Contains("adept"), "Fighter must not declare 'adept' tag.");
        }

        [TestMethod]
        public void FeatsCatalog_MartialStudyAndStance_DeclareSubsystems() {
            var catalog = new GameRulesCatalog();
            var martialStudy = catalog.GetFeat("Martial Study");
            Assert.IsNotNull(martialStudy);
            Assert.IsTrue(martialStudy.Subsystems.Contains("martial_maneuvers"), "Martial Study must declare 'martial_maneuvers' subsystem.");

            var martialStance = catalog.GetFeat("Martial Stance");
            Assert.IsNotNull(martialStance);
            Assert.IsTrue(martialStance.Subsystems.Contains("martial_maneuvers"), "Martial Stance must declare 'martial_maneuvers' subsystem.");
        }

        [TestMethod]
        public void RulesCatalog_FindFeatByChoiceDescriptor_FindsMatchingFeat() {
            var catalog = new GameRulesCatalog();
            var martialStance = catalog.GetFeat("Martial Stance");
            var stanceDescriptor = martialStance.Choices.First(c => c.Id == "stance");

            var found = catalog.FindFeatByChoiceDescriptor(stanceDescriptor);
            Assert.IsNotNull(found);
            Assert.AreEqual("Martial Stance", found.Name);

            // Null or non-matching descriptor returns null
            Assert.IsNull(catalog.FindFeatByChoiceDescriptor(null!));
            Assert.IsNull(catalog.FindFeatByChoiceDescriptor(new ChoiceDescriptor("nonexistent", "dummy", "dummy")));
        }

        [TestMethod]
        public void SubsystemsCatalog_Feats_RegistersCatalogOnlyDefinitionWithDetailsDisplay() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("feats", out var featsDef));
            Assert.AreEqual("feats", featsDef.Id);
            Assert.AreEqual("feat", featsDef.ElementType);
            Assert.AreEqual(0, featsDef.SlotGroups.Count);
            Assert.AreEqual(0, featsDef.Verbs.Count);
            Assert.IsTrue(featsDef.DetailsDisplay.IsExplicit);
            Assert.AreEqual("{descriptors}", featsDef.DetailsDisplay.SubtitleTemplate);

            var brewPotion = catalog.GetFeat("Brew Potion");
            Assert.AreEqual("Item Creation", featsDef.DetailsDisplay.FormatSubtitle(brewPotion));
            var metadata = featsDef.DetailsDisplay.GetMetadataLines(brewPotion);
            Assert.AreEqual(1, metadata.Count);
            Assert.AreEqual("Prerequisites", metadata[0].Label);
            Assert.AreEqual("Caster level 3rd", metadata[0].Value);
            Assert.AreEqual("Player's Handbook, p. 89", featsDef.DetailsDisplay.GetSourceText(brewPotion));
        }

        // Source: Tome of Magic, pp. 16–50
        [TestMethod]
        public void GameRulesCatalog_LoadsVestiges_FromResources() {
            var catalog = new GameRulesCatalog();
            var pactDef = catalog.GetSubsystem("pact_magic");

            Assert.IsNotNull(pactDef, "Pact magic subsystem must be initialized.");
            Assert.IsNotNull(pactDef.Elements, "Vestiges dictionary must be initialized.");
            Assert.IsTrue(pactDef.Elements.Count >= 9, $"Expected at least 9 vestiges, got {pactDef.Elements.Count}");

            Assert.IsTrue(pactDef.Elements.TryGetValue("Amon", out var amon), "Amon should be present in catalog.");
            Assert.AreEqual("Amon", amon.Name);
            Assert.AreEqual(1, amon.GetProperty<int>("level"));
            Assert.AreEqual(20, amon.GetProperty<int>("binding DC"));
            Assert.IsTrue(amon.GetEffects("influence").Count > 0, "Amon should have influence.");
            Assert.IsTrue(amon.GetEffects("abilities").Count > 0, "Amon should have abilities.");

            // Case-insensitive lookup via Dictionary
            Assert.IsTrue(pactDef.Elements.TryGetValue("amon", out var amonLower), "Vestige lookup should be case-insensitive.");
            Assert.AreEqual("Amon", amonLower.Name);

            // Missing / null / empty
            Assert.IsFalse(pactDef.Elements.ContainsKey("NonExistentVestige"));
        }

        [TestMethod]
        public void MartialManeuverEngine_ResolvesCatalogFromContext_OnInit() {
            var customManeuver = new SubsystemElement {
                Name = "Special Strike",
                Type = "Strike"
            };
            customManeuver.SetProperty("discipline", "Iron Heart");
            customManeuver.SetProperty("level", 1);
            var customCatalog = new FakeRulesCatalog(customManeuver);

            // Engine operating with SubsystemEnvironment referencing customCatalog
            var defaultCatalog = new GameRulesCatalog();
            var env = new SubsystemEnvironment(catalog: customCatalog);
            var engine = new SubsystemEngine(defaultCatalog.GetSubsystem("martial_maneuvers"));
            var state = new SubsystemState();

            var postWarnings = engine.ValidateChoice(state, null, "Special Strike", "Warblade", env: env);
            Assert.IsFalse(postWarnings.Any(w => w.Message.Contains("not recognized") || w.Message.Contains("not a valid")), "Engine must recognize maneuver from env.Catalog.");
            Assert.IsNotNull(engine.GetElement("Special Strike", customCatalog));
        }

        [TestMethod]
        public void PactMagicEngine_ResolvesCatalogFromContext_OnInit() {
            var ability = new Effect("Granted Test Power");
            var influence = new Effect("Test Influence");
            var json = new JObject(
                new JProperty("name", "Test Vestige"),
                new JProperty("level", 1),
                new JProperty("binding DC", 22),
                new JProperty("effects", new JObject(
                    new JProperty("abilities", new JArray(ability.ToJson())),
                    new JProperty("influence", new JArray(influence.ToJson()))
                ))
            );
            var customVestige = new SubsystemElement(json);
            var customCatalog = new FakeRulesCatalog(vestiges: new[] { customVestige });

            // Engine operating with SubsystemEnvironment referencing customCatalog
            var defaultCatalog = new GameRulesCatalog();
            var effects = new EffectPool(new Character());
            effects.AddStat(new Statistic("number of vestiges"));
            effects.AddEffect(new Effect("Vestige Slot").AddModifier("number of vestiges", new Modifier(1, ModifierTypes.UNTYPED)));
            effects.AddStat(new Statistic("maximum vestige level"));
            effects.AddEffect(new Effect("Max Level").AddModifier("maximum vestige level", new Modifier(5, ModifierTypes.UNTYPED)));
            var env = new SubsystemEnvironment(effects: effects, catalog: customCatalog);
            var engine = new SubsystemEngine(defaultCatalog.GetSubsystem("pact_magic"));
            var state = new SubsystemState();

            Assert.IsNotNull(engine.GetElement("Test Vestige", customCatalog), "Engine must resolve custom vestige from env.Catalog.");
            Assert.AreEqual(22, engine.GetElement("Test Vestige", customCatalog)!.GetProperty<int>("binding DC"), "Engine must resolve DC from env.Catalog.");

            engine.AssignSlot(state, "vestiges", 0, "Test Vestige", "good_pact", "Binder", env: env);
            Assert.AreEqual("Test Vestige", engine.GetSlotElement(state, "vestiges", 0, env: env));
        }

        [TestMethod]
        public void Catalog_AllModifiers_UseValidModifierTypes() {
            var resourceFiles = new Dictionary<string, byte[]> {
                { "armor.json", Properties.Resources.armor },
                { "armorProperties.json", Properties.Resources.armorProperties },
                { "class_variants.json", Properties.Resources.class_variants },
                { "classes.json", Properties.Resources.classes },
                { "external.json", Properties.Resources.external },
                { "feature_modifications.json", Properties.Resources.feature_modifications },
                { "feats.json", Properties.Resources.feats },
                { "items.json", Properties.Resources.items },
                { "maneuvers.json", Properties.Resources.maneuvers },
                { "races.json", Properties.Resources.races },
                { "rules.json", Properties.Resources.rules },
                { "shields.json", Properties.Resources.shields },
                { "substitution_levels.json", Properties.Resources.substitution_levels },
                { "vestiges.json", Properties.Resources.vestiges },
                { "weaponProperties.json", Properties.Resources.weaponProperties },
                { "weapons.json", Properties.Resources.weapons }
            };

            int checkedModifiers = 0;
            var invalid = new List<string>();
            foreach (var kvp in resourceFiles) {
                if (kvp.Value == null || kvp.Value.Length == 0) continue;
                var json = JToken.Parse(System.Text.Encoding.UTF8.GetString(kvp.Value));
                foreach (var token in json.SelectTokens("$..[?(@.amounts)]")) {
                    if (token is JObject obj && obj["type"] != null) {
                        string modType = obj.GetOptionalString("type") ?? "";
                        if (!ModifierTypes.IsValid(modType)) {
                            invalid.Add($"{kvp.Key}: {modType}");
                        }
                        checkedModifiers++;
                    }
                }
            }
            Assert.AreEqual(0, invalid.Count, $"Invalid modifier types found: {string.Join(", ", invalid)}. A missing modifier type is an unarbitrated Domain Specification requiring human arbitration to add to ModifierTypes and docs/rules/mechanics/stacking-and-modifiers.md.");
            Assert.IsTrue(checkedModifiers > 0, "Should have verified at least one modifier in the catalog.");
        }

        [TestMethod]
        public void ClassModificationCatalogs_AllEntriesHaveSourceBookAndPage() {
            var catalogs = new Dictionary<string, byte[]> {
                { "class_variants.json", Properties.Resources.class_variants },
                { "substitution_levels.json", Properties.Resources.substitution_levels },
                { "feature_modifications.json", Properties.Resources.feature_modifications }
            };

            int entryCount = 0;
            foreach (var kvp in catalogs) {
                var arr = JArray.Parse(System.Text.Encoding.UTF8.GetString(kvp.Value));
                Assert.IsTrue(arr.Count > 0, $"{kvp.Key} should contain at least one entry.");
                foreach (JObject entry in arr.OfType<JObject>()) {
                    string id = (string?)entry["id"] ?? "<missing id>";
                    var source = entry["source"] as JObject;
                    Assert.IsNotNull(source, $"{kvp.Key} entry '{id}' is missing a 'source' object.");
                    string? book = (string?)source!["book"];
                    Assert.IsFalse(string.IsNullOrWhiteSpace(book), $"{kvp.Key} entry '{id}' has empty source.book.");
                    JToken? pageToken = source["page"];
                    Assert.IsNotNull(pageToken, $"{kvp.Key} entry '{id}' is missing source.page.");
                    Assert.IsTrue(
                        (pageToken!.Type == JTokenType.Integer && (int)pageToken > 0) ||
                        (pageToken.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string?)pageToken)),
                        $"{kvp.Key} entry '{id}' has invalid source.page: {pageToken}.");
                    entryCount++;
                }
            }
            Assert.IsTrue(entryCount > 0);
        }

        [TestMethod]
        public void MartialDiscipline_CatalogAndProperties_CorrectlyConfigured() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            Assert.IsNotNull(martialDef);
            Assert.IsTrue(martialDef.Taxonomies.ContainsKey("discipline"));
            var disciplines = martialDef.Taxonomies["discipline"];
            Assert.AreEqual(9, disciplines.Count);

            var ironHeart = disciplines["Iron Heart"];
            Assert.IsNotNull(ironHeart);
            Assert.AreEqual("Iron Heart", ironHeart.Name);
            Assert.AreEqual("Balance", ironHeart.GetProperty<string>("keySkill"));
            var weapons = ironHeart.GetProperty<List<object>>("weapons")?.Select(x => x.ToString()).ToList();
            Assert.IsNotNull(weapons);
            CollectionAssert.Contains(weapons, "bastard sword");

            // Case-insensitive IPropertyProvider
            Assert.AreEqual("Iron Heart", ironHeart.Properties["name"]);
            Assert.AreEqual("Balance", ironHeart.Properties["keyskill"]);
            Assert.AreEqual("Balance", ironHeart.Properties["KEYSKILL"]);
        }

        [TestMethod]
        public void Maneuver_ImplementsIPropertyProvider_WithDisciplineObject() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            Assert.IsNotNull(martialDef);
            var steelWind = martialDef.Elements["Steel Wind"];
            Assert.IsNotNull(steelWind);

            var provider = steelWind as IPropertyProvider;
            Assert.IsNotNull(provider);
            Assert.AreEqual("Steel Wind", provider.Properties["name"]);
            Assert.AreEqual(1, Convert.ToInt32(provider.Properties["level"]));

            var discipline = provider.Properties["discipline"] as TaxonomyEntry;
            Assert.IsNotNull(discipline);
            Assert.AreEqual("Iron Heart", discipline.Name);
            Assert.AreEqual("Balance", discipline.GetProperty<string>("keySkill"));
        }

        [TestMethod]
        public void ResolveTemplate_SimpleVariable_ReturnsChoiceValue() {
            var catalog = new GameRulesCatalog();
            var choices = new Dictionary<string, object> {
                ["class"] = "Warblade"
            };

            Assert.AreEqual("Warblade", catalog.ResolveTemplate("${class}", choices));
            Assert.AreEqual("maneuvers known:Warblade", catalog.ResolveTemplate("maneuvers known:${class}", choices));
        }

        [TestMethod]
        public void ResolveTemplate_DotSeparatedPath_TraversesPropertyProviders() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            var steelWind = martialDef.Elements["Steel Wind"];
            var choices = new Dictionary<string, object> {
                ["maneuver"] = steelWind
            };

            Assert.AreEqual("Balance", catalog.ResolveTemplate("${maneuver.discipline.keySkill}", choices));
            Assert.AreEqual("Iron Heart", catalog.ResolveTemplate("${maneuver.discipline.name}", choices));
            Assert.AreEqual("Steel Wind", catalog.ResolveTemplate("${maneuver.name}", choices));
            Assert.AreEqual("1", catalog.ResolveTemplate("${maneuver.level}", choices));
        }

        [TestMethod]
        public void ResolveTemplate_AllNineDisciplines_ResolveCorrectKeySkills() {
            // Source: Tome of Battle, pp. 41-43; docs/rules/subsystems/maneuvers.md
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            var testCases = new Dictionary<string, string> {
                ["Burning Blade"] = "Tumble",               // Desert Wind
                ["Crusader's Strike"] = "Intimidate",       // Devoted Spirit
                ["Sapphire Nightmare Blade"] = "Concentration", // Diamond Mind
                ["Steel Wind"] = "Balance",                 // Iron Heart
                ["Mighty Throw"] = "Sense Motive",           // Setting Sun
                ["Shadow Blade Technique"] = "Hide",        // Shadow Hand
                ["Stone Bones"] = "Balance",                // Stone Dragon
                ["Wolf Fang Strike"] = "Jump",              // Tiger Claw
                ["Douse the Flames"] = "Diplomacy"          // White Raven
            };

            foreach (var kvp in testCases) {
                var elem = martialDef.Elements[kvp.Key];
                var choices = new Dictionary<string, object> { ["maneuver"] = elem };
                string resolved = catalog.ResolveTemplate("${maneuver.discipline.keySkill}", choices);
                Assert.AreEqual(kvp.Value, resolved, $"Maneuver '{kvp.Key}' should resolve key skill to '{kvp.Value}'");
            }
        }

        [TestMethod]
        public void ResolveTemplate_PrefixedChoiceKey_ResolvesCorrectly() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            var steelWind = martialDef.Elements["Steel Wind"];
            var choices = new Dictionary<string, object> {
                ["Level 1:maneuver"] = steelWind
            };

            Assert.AreEqual("Balance", catalog.ResolveTemplate("${maneuver.discipline.keySkill}", choices));
        }

        [TestMethod]
        public void ResolveTemplate_UnsetOrMissingKey_SafelyReturnsEmptyString() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            var steelWind = martialDef.Elements["Steel Wind"];

            // Empty choices
            Assert.AreEqual("", catalog.ResolveTemplate("${class}", new Dictionary<string, object>()));
            Assert.AreEqual("", catalog.ResolveTemplate("${maneuver.discipline.keySkill}", new Dictionary<string, object>()));

            // Missing entity
            var choices = new Dictionary<string, object> { ["maneuver"] = "NonExistentManeuver" };
            Assert.AreEqual("", catalog.ResolveTemplate("${maneuver.discipline.keySkill}", choices));

            // Missing property
            choices["maneuver"] = steelWind;
            Assert.AreEqual("", catalog.ResolveTemplate("${maneuver.nonexistent.keySkill}", choices));
            Assert.AreEqual("", catalog.ResolveTemplate("${maneuver.discipline.nonexistent}", choices));

            // Null inputs
            Assert.AreEqual("", catalog.ResolveTemplate(null!, choices));
            Assert.AreEqual("", catalog.ResolveTemplate("", choices));
            Assert.AreEqual("", catalog.ResolveTemplate("${class}", null!));
        }

        [TestMethod]
        public void IRulesCatalog_Lookups_ThrowKeyNotFoundException_WhenMissing() {
            var catalog = new GameRulesCatalog();

            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetRace("NonexistentRace"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetClass("NonexistentClass"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetFeat("NonexistentFeat"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetWeapon("NonexistentWeapon"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetArmor("NonexistentArmor"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetShield("NonexistentShield"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetWeaponProperty("NonexistentProp"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetArmorProperty("NonexistentProp"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetItem("NonexistentItem"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetExternalEffect("NonexistentEffect"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetSubsystem("NonexistentSubsystem"));
        }

        [TestMethod]
        public void IRulesCatalog_TryGetMethods_ReturnExpectedValues() {
            var catalog = new GameRulesCatalog();

            Assert.IsTrue(catalog.TryGetRace("human", out var race));
            Assert.IsNotNull(race);
            Assert.AreEqual("human", race.Name);

            Assert.IsFalse(catalog.TryGetRace("NonexistentRace", out var missingRace));
            Assert.IsNull(missingRace);

            Assert.IsTrue(catalog.TryGetClass("Fighter", out var fighter));
            Assert.IsNotNull(fighter);
            Assert.AreEqual("Fighter", fighter.Name);

            Assert.IsFalse(catalog.TryGetClass("NonexistentClass", out var missingClass));
            Assert.IsNull(missingClass);

            Assert.IsTrue(catalog.TryGetFeat("Power Attack", out var feat));
            Assert.IsNotNull(feat);
            Assert.AreEqual("Power Attack", feat.Name);

            Assert.IsFalse(catalog.TryGetFeat("NonexistentFeat", out var missingFeat));
            Assert.IsNull(missingFeat);

            Assert.IsTrue(catalog.TryGetWeapon("longsword", out var weapon));
            Assert.IsNotNull(weapon);
            Assert.AreEqual("longsword", weapon.Name);

            Assert.IsFalse(catalog.TryGetWeapon("NonexistentWeapon", out var missingWeapon));
            Assert.IsNull(missingWeapon);

            Assert.IsTrue(catalog.TryGetArmor("full plate", out var armor));
            Assert.IsNotNull(armor);
            Assert.AreEqual("full plate", armor.Name);

            Assert.IsFalse(catalog.TryGetArmor("NonexistentArmor", out var missingArmor));
            Assert.IsNull(missingArmor);

            Assert.IsTrue(catalog.TryGetShield("heavy steel shield", out var shield));
            Assert.IsNotNull(shield);
            Assert.AreEqual("heavy steel shield", shield.Name);

            Assert.IsFalse(catalog.TryGetShield("NonexistentShield", out var missingShield));
            Assert.IsNull(missingShield);

            Assert.IsTrue(catalog.TryGetWeaponProperty("+1", out var wProp));
            Assert.IsNotNull(wProp);
            Assert.AreEqual("+1", wProp.Name);

            Assert.IsFalse(catalog.TryGetWeaponProperty("NonexistentProp", out var missingWProp));
            Assert.IsNull(missingWProp);

            Assert.IsTrue(catalog.TryGetArmorProperty("+1", out var aProp));
            Assert.IsNotNull(aProp);
            Assert.AreEqual("+1", aProp.Name);

            Assert.IsFalse(catalog.TryGetArmorProperty("NonexistentProp", out var missingAProp));
            Assert.IsNull(missingAProp);

            Assert.IsTrue(catalog.TryGetItem("marbles", out var item));
            Assert.IsNotNull(item);
            Assert.AreEqual("marbles", item.ItemEffect.Name);

            Assert.IsFalse(catalog.TryGetItem("NonexistentItem", out var missingItem));
            Assert.IsNull(missingItem);

            Assert.IsTrue(catalog.TryGetExternalEffect("resistance", out var extEffect));
            Assert.IsNotNull(extEffect);
            Assert.AreEqual("resistance", extEffect.Effect.Name);

            Assert.IsFalse(catalog.TryGetExternalEffect("NonexistentEffect", out var missingExtEffect));
            Assert.IsNull(missingExtEffect);

            Assert.IsTrue(catalog.TryGetSubsystem("pact_magic", out var pactDef));
            Assert.IsNotNull(pactDef);
            Assert.AreEqual("pact_magic", pactDef.Id);

            Assert.IsFalse(catalog.TryGetSubsystem("NonexistentSubsystem", out var missingSubsystem));
            Assert.IsNull(missingSubsystem);
        }

        [TestMethod]
        public void FakeRulesCatalog_ThrowsKeyNotFoundException_WhenMissing() {
            var catalog = new FakeRulesCatalog();

            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetRace("NonexistentRace"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetClass("NonexistentClass"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetFeat("NonexistentFeat"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetWeapon("NonexistentWeapon"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetArmor("NonexistentArmor"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetShield("NonexistentShield"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetWeaponProperty("NonexistentProp"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetArmorProperty("NonexistentProp"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetItem("NonexistentItem"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetExternalEffect("NonexistentEffect"));
            Assert.ThrowsException<KeyNotFoundException>(() => catalog.GetSubsystem("NonexistentSubsystem"));
        }

        [TestMethod]
        public void SavedCharacter_ReferencingNonexistentContent_FailsFastWithInformativeMessage() {
            var catalog = new GameRulesCatalog();

            var charBadRace = new Character { race = "IllithidDragon" };
            var exRace = Assert.ThrowsException<KeyNotFoundException>(() => new CharacterSession(charBadRace, catalog));
            StringAssert.Contains(exRace.Message, "IllithidDragon");

            var charBadClass = new Character { race = "human" };
            charBadClass.classLevels.Clear();
            charBadClass.classLevels.Add("Psion");
            var exClass = Assert.ThrowsException<KeyNotFoundException>(() => new CharacterSession(charBadClass, catalog));
            StringAssert.Contains(exClass.Message, "Psion");

            var charBadFeat = new Character { race = "human" };
            charBadFeat.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "EpicSpellcasting"));
            var exFeat = Assert.ThrowsException<KeyNotFoundException>(() => new CharacterSession(charBadFeat, catalog));
            StringAssert.Contains(exFeat.Message, "EpicSpellcasting");

            var charBadWeapon = new Character { race = "human" };
            charBadWeapon.equipped.PrimaryHandWeapon = new WeaponChoice { Name = "BFG9000" };
            var exWeapon = Assert.ThrowsException<KeyNotFoundException>(() => new CharacterSession(charBadWeapon, catalog));
            StringAssert.Contains(exWeapon.Message, "BFG9000");

            var charBadArmor = new Character { race = "human" };
            charBadArmor.equipped.DonnedArmor = new ArmorChoice { Name = "PoweredExoskeleton" };
            var exArmor = Assert.ThrowsException<KeyNotFoundException>(() => new CharacterSession(charBadArmor, catalog));
            StringAssert.Contains(exArmor.Message, "PoweredExoskeleton");

            var charBadShield = new Character { race = "human" };
            charBadShield.equipped.OffHandShield = new ArmorChoice { Name = "ForceFieldShield", IsShield = true };
            var exShield = Assert.ThrowsException<KeyNotFoundException>(() => new CharacterSession(charBadShield, catalog));
            StringAssert.Contains(exShield.Message, "ForceFieldShield");

            var charBadItem = new Character { race = "human" };
            charBadItem.equipped.SlotlessItems.Add("InfinityGauntlet");
            var exItem = Assert.ThrowsException<KeyNotFoundException>(() => new CharacterSession(charBadItem, catalog));
            StringAssert.Contains(exItem.Message, "InfinityGauntlet");

            var charBadEffect = new Character { race = "human" };
            charBadEffect.externalEffects.Add("WishSpellSuperBuff");
            var exEffect = Assert.ThrowsException<KeyNotFoundException>(() => new CharacterSession(charBadEffect, catalog));
            StringAssert.Contains(exEffect.Message, "WishSpellSuperBuff");
        }

        // Source: Player's Handbook, pp. 25, 38; Unearthed Arcana, p. 66; Tome of Magic, p. 9; Tome of Battle, pp. 8-23
        [TestMethod]
        public void ClassesJson_AllClassFeaturesHaveDescriptions() {
            var catalog = new GameRulesCatalog();
            foreach (var cls in catalog.Classes.Values) {
                for (int levelIdx = 0; levelIdx < cls.ClassFeatures.Count; levelIdx++) {
                    foreach (var feature in cls.ClassFeatures[levelIdx]) {
                        Assert.IsFalse(
                            string.IsNullOrWhiteSpace(feature.Description),
                            $"Class '{cls.Name}' level {levelIdx + 1} feature '{feature.Name}' is missing a description.");
                    }
                }
            }
        }

        [TestMethod]
        public void GameRulesCatalog_ChoicesForKey_SupportsDeclarativeCatalogQueries() {
            var catalog = new GameRulesCatalog();

            // Weapons queries
            var allWeapons = catalog.ChoicesForKey("weapons").ToList();
            CollectionAssert.Contains(allWeapons, "longsword");
            CollectionAssert.Contains(allWeapons, "dagger");

            var martial = catalog.ChoicesForKey("weapons:proficiency=martial").ToList();
            CollectionAssert.Contains(martial, "longsword");
            CollectionAssert.DoesNotContain(martial, "dagger");

            var exotic = catalog.ChoicesForKey("weapons:proficiency=exotic").ToList();
            CollectionAssert.Contains(exotic, "bastard sword");
            CollectionAssert.DoesNotContain(exotic, "longsword");

            var namedWeapons = catalog.ChoicesForKey("weapons:name=hand crossbow|light crossbow").ToList();
            CollectionAssert.AreEquivalent(new[] { "hand crossbow", "light crossbow" }, namedWeapons);

            // Skills query
            var skills = catalog.ChoicesForKey("skills").ToList();
            CollectionAssert.Contains(skills, "Jump");
            CollectionAssert.Contains(skills, "Listen");

            // Classes queries
            var classes = catalog.ChoicesForKey("classes").ToList();
            CollectionAssert.Contains(classes, "Fighter");
            CollectionAssert.DoesNotContain(classes, Character.DEFAULT_CLASS);

            var adeptClasses = catalog.ChoicesForKey("classes:tag=adept").ToList();
            CollectionAssert.Contains(adeptClasses, "Warblade");
            CollectionAssert.DoesNotContain(adeptClasses, "Fighter");

            var maneuverClasses = catalog.ChoicesForKey("classes:subsystem=martial_maneuvers").ToList();
            CollectionAssert.Contains(maneuverClasses, "Warblade");
            CollectionAssert.DoesNotContain(maneuverClasses, "Fighter");

            // Catalog-only subsystem queries
            var syntheticDef = new SubsystemDefinition("synthetic_aspects", "Synthetic Aspects") {
                ElementType = "aspect"
            };
            syntheticDef.Elements["Flame"] = new SubsystemElement { Name = "Flame", Type = "minor" };
            syntheticDef.Elements["Frost"] = new SubsystemElement { Name = "Frost", Type = "major" };

            var fake = new FakeRulesCatalog(inner: catalog);
            fake.RegisterSubsystem(syntheticDef);

            CollectionAssert.AreEqual(
                new[] { "Flame", "Frost" },
                fake.ChoicesForKey("subsystems:synthetic_aspects").ToList());
            CollectionAssert.AreEqual(
                new[] { "Flame" },
                fake.ChoicesForKey("subsystems:synthetic_aspects:type=minor").ToList());
            CollectionAssert.AreEqual(
                new[] { "Frost" },
                fake.ChoicesForKey("subsystems:synthetic_aspects:major").ToList());
            CollectionAssert.AreEqual(
                new[] { "Flame", "Frost" },
                fake.ChoicesForKey("synthetic_aspects").ToList());
        }

        [TestMethod]
        public void ClassAndModificationModels_StoreStructuredPrerequisiteSet_FailFastOnLegacyStrings_AndOmitWhenEmpty() {
            // 1. Default / absent prerequisites -> PrerequisiteSet.None, omitted on ToJson()
            var emptyClass = new CharacterClass("EmptyClass");
            Assert.AreSame(PrerequisiteSet.None, emptyClass.Prerequisites);
            Assert.IsNull(((JObject)emptyClass.ToJson())["prerequisites"], "Empty class prerequisites must be omitted from JSON.");

            var emptyVariant = new ClassVariant("empty_var", "Empty Variant", "Fighter");
            Assert.AreSame(PrerequisiteSet.None, emptyVariant.Prerequisites);
            Assert.IsNull(((JObject)emptyVariant.ToJson())["prerequisites"], "Empty variant prerequisites must be omitted from JSON.");

            var emptySub = new SubstitutionLevelSet("empty_sub", "Empty Sub", "Fighter");
            Assert.AreSame(PrerequisiteSet.None, emptySub.Prerequisites);
            Assert.IsNull(((JObject)emptySub.ToJson())["prerequisites"], "Empty substitution level prerequisites must be omitted from JSON.");

            var emptyMod = new FeatureModification("empty_mod", "Empty Mod");
            Assert.AreSame(PrerequisiteSet.None, emptyMod.Prerequisites);
            Assert.IsNull(((JObject)emptyMod.ToJson())["prerequisites"], "Empty feature modification prerequisites must be omitted from JSON.");

            // 2. Structured array round-trip
            var classJson = JObject.Parse(@"{
                ""name"": ""TestPrC"",
                ""prerequisites"": [ { ""type"": ""stat"", ""stat"": ""Base attack bonus"", ""min"": 6 } ],
                ""hit die"": 10,
                ""skill points"": 2,
                ""base attack bonus"": ""FAST"",
                ""base fort save"": ""FAST"",
                ""base ref save"": ""SLOW"",
                ""base will save"": ""SLOW""
            }");
            var parsedClass = new CharacterClass(classJson);
            Assert.AreEqual("Base attack bonus +6", parsedClass.Prerequisites.FormatDisplay());
            var rtClass = new CharacterClass((JObject)parsedClass.ToJson());
            Assert.AreEqual("Base attack bonus +6", rtClass.Prerequisites.FormatDisplay());

            var variantJson = JObject.Parse(@"{
                ""id"": ""test_var"",
                ""name"": ""Test Variant"",
                ""base_class"": ""Barbarian"",
                ""prerequisites"": [ { ""type"": ""alignment"", ""rule"": ""non-lawful"" } ]
            }");
            var parsedVariant = new ClassVariant(variantJson);
            Assert.AreEqual("Alignment: non-lawful", parsedVariant.Prerequisites.FormatDisplay());
            var rtVariant = new ClassVariant((JObject)parsedVariant.ToJson());
            Assert.AreEqual("Alignment: non-lawful", rtVariant.Prerequisites.FormatDisplay());

            // 3. Fail-fast on legacy string inputs (ADR-0008)
            var legacyClassJson = (JObject)classJson.DeepClone();
            legacyClassJson["prerequisites"] = "Base attack bonus +6";
            Assert.ThrowsException<ArgumentException>(() => new CharacterClass(legacyClassJson));

            var legacyVariantJson = (JObject)variantJson.DeepClone();
            legacyVariantJson["prerequisites"] = "Alignment: non-lawful";
            Assert.ThrowsException<ArgumentException>(() => new ClassVariant(legacyVariantJson));

            var legacySubJson = JObject.Parse(@"{ ""id"": ""s"", ""name"": ""S"", ""base_class"": ""Barbarian"", ""prerequisites"": ""Race: Goliath"" }");
            Assert.ThrowsException<ArgumentException>(() => new SubstitutionLevelSet(legacySubJson));

            var legacyModJson = JObject.Parse(@"{ ""id"": ""m"", ""name"": ""M"", ""prerequisites"": ""Subtype: Dragonblood"" }");
            Assert.ThrowsException<ArgumentException>(() => new FeatureModification(legacyModJson));
        }

        // Source: Races of Stone, pp. 150-151; Dragon Magic, p. 12
        [TestMethod]
        public void ClassAndModificationCatalogs_LoadStructuredPrerequisites_WithZeroLegacyStringRemnants() {
            var catalog = new GameRulesCatalog();

            // Verify raw JSON files contain zero string-typed "prerequisites" values
            var rawFiles = new Dictionary<string, byte[]> {
                ["classes.json"] = Properties.Resources.classes,
                ["class_variants.json"] = Properties.Resources.class_variants,
                ["substitution_levels.json"] = Properties.Resources.substitution_levels,
                ["feature_modifications.json"] = Properties.Resources.feature_modifications
            };
            foreach (var kvp in rawFiles) {
                var arr = JArray.Parse(System.Text.Encoding.UTF8.GetString(kvp.Value));
                foreach (JObject entry in arr.OfType<JObject>()) {
                    JToken? prereq = entry["prerequisites"];
                    if (prereq != null) {
                        Assert.AreEqual(JTokenType.Array, prereq.Type,
                            $"{kvp.Key} entry '{entry["name"] ?? entry["id"]}' must use a JSON array for 'prerequisites', not {prereq.Type}.");
                        Assert.IsTrue(((JArray)prereq).Count > 0,
                            $"{kvp.Key} entry '{entry["name"] ?? entry["id"]}' must omit empty 'prerequisites' arrays.");
                    }
                }
            }

            // Verify non-null PrerequisiteSet and deterministic FormatDisplay() across catalogs
            foreach (var cls in catalog.Classes.Values) {
                Assert.IsNotNull(cls.Prerequisites);
            }
            foreach (var variant in catalog.ClassVariants.Values) {
                Assert.IsNotNull(variant.Prerequisites);
            }
            foreach (var sub in catalog.SubstitutionLevels.Values) {
                Assert.IsNotNull(sub.Prerequisites);
            }
            foreach (var mod in catalog.FeatureModifications.Values) {
                Assert.IsNotNull(mod.Prerequisites);
            }

            Assert.AreEqual("Race: Goliath", catalog.GetSubstitutionLevel("goliath_barbarian").Prerequisites.FormatDisplay());
            Assert.AreEqual("Subtype: Dragonblood", catalog.GetFeatureModification("dragonscale_husk").Prerequisites.FormatDisplay());
        }

        [TestMethod]
        public void SubsystemElement_StoresStructuredPrerequisiteSet_FailFastOnLegacyStrings_AndOmitsWhenEmpty() {
            // 1. Default / absent prerequisites -> PrerequisiteSet.None, omitted on ToJson()
            var emptyElem = new SubsystemElement { Name = "Empty" };
            Assert.AreSame(PrerequisiteSet.None, emptyElem.Prerequisites);
            Assert.IsNull(((JObject)emptyElem.ToJson())["prerequisites"], "Empty element prerequisites must be omitted from JSON.");

            // Null assignment coerces to PrerequisiteSet.None
            emptyElem.Prerequisites = null!;
            Assert.AreSame(PrerequisiteSet.None, emptyElem.Prerequisites);

            // 2. Structured array round-trip
            var elemJson = JObject.Parse(@"{
                ""name"": ""Doom Charge"",
                ""discipline"": ""Devoted Spirit"",
                ""prerequisites"": [
                    { ""type"": ""subsystem_count"", ""subsystem"": ""martial_maneuvers"", ""property"": ""discipline"", ""value"": ""Devoted Spirit"", ""min"": 1, ""unit"": ""maneuver"" },
                    { ""type"": ""alignment"", ""rule"": ""evil"" }
                ]
            }");
            var parsed = new SubsystemElement(elemJson);
            Assert.AreEqual("1 Devoted Spirit maneuver, Alignment: evil", parsed.Prerequisites.FormatDisplay());
            Assert.IsFalse(parsed.Properties.ContainsKey("prerequisites"), "Structured prerequisites must not leak into untyped Properties.");

            var roundTripped = new SubsystemElement((JObject)parsed.ToJson());
            Assert.AreEqual("1 Devoted Spirit maneuver, Alignment: evil", roundTripped.Prerequisites.FormatDisplay());

            // 3. Fail-fast on legacy string prerequisites (ADR-0008)
            var legacyJson = JObject.Parse(@"{ ""name"": ""Power Attack"", ""prerequisites"": ""STR 13"" }");
            Assert.ThrowsException<ArgumentException>(() => new SubsystemElement(legacyJson));
        }

        // Source: Player's Handbook, pp. 89-102; Tome of Battle, pp. 31-32, 47-95; Tome of Magic, p. 73
        [TestMethod]
        public void FeatsAndManeuversCatalogs_LoadStructuredPrerequisites_WithZeroLegacyRemnants() {
            var catalog = new GameRulesCatalog();

            // Verify raw feats.json contains zero string-typed "prerequisites" or empty arrays
            var featsArr = JArray.Parse(System.Text.Encoding.UTF8.GetString(Properties.Resources.feats));
            foreach (JObject entry in featsArr.OfType<JObject>()) {
                JToken? prereq = entry["prerequisites"];
                if (prereq != null) {
                    Assert.AreEqual(JTokenType.Array, prereq.Type,
                        $"feats.json entry '{entry["name"]}' must use a JSON array for 'prerequisites', not {prereq.Type}.");
                    Assert.IsTrue(((JArray)prereq).Count > 0,
                        $"feats.json entry '{entry["name"]}' must omit empty 'prerequisites' arrays.");
                }
            }

            // Verify raw maneuvers.json contains zero string-typed "prerequisites", empty arrays, or legacy "prerequisiteCount"
            var maneuversRoot = JObject.Parse(System.Text.Encoding.UTF8.GetString(Properties.Resources.maneuvers));
            var maneuversArr = (JArray)maneuversRoot["elements"]!;
            foreach (JObject entry in maneuversArr.OfType<JObject>()) {
                Assert.IsNull(entry["prerequisiteCount"],
                    $"maneuvers.json entry '{entry["name"]}' must not contain retired 'prerequisiteCount'.");
                JToken? prereq = entry["prerequisites"];
                if (prereq != null) {
                    Assert.AreEqual(JTokenType.Array, prereq.Type,
                        $"maneuvers.json entry '{entry["name"]}' must use a JSON array for 'prerequisites', not {prereq.Type}.");
                    Assert.IsTrue(((JArray)prereq).Count > 0,
                        $"maneuvers.json entry '{entry["name"]}' must omit empty 'prerequisites' arrays.");
                }
            }

            // Verify non-null PrerequisiteSet across all loaded feats and maneuvers
            foreach (var feat in catalog.Feats.Values) {
                Assert.IsNotNull(feat.Prerequisites);
            }
            Assert.IsTrue(catalog.TryGetSubsystem("martial_maneuvers", out var maneuversSub));
            foreach (var maneuver in maneuversSub.Elements.Values) {
                Assert.IsNotNull(maneuver.Prerequisites);
            }

            // Spot-check deterministic FormatDisplay() on migrated feats and maneuvers
            Assert.AreEqual("STR 13", catalog.GetFeat("Power Attack").Prerequisites.FormatDisplay());
            Assert.AreEqual("Proficiency with selected weapon, Weapon Focus (selected), Fighter level 4th",
                catalog.GetFeat("Weapon Specialization").Prerequisites.FormatDisplay());
            Assert.AreEqual("Spell Focus (selected)",
                catalog.GetFeat("Greater Spell Focus").Prerequisites.FormatDisplay());
            Assert.AreEqual("Soul Binding, Intimidate 4 ranks",
                catalog.GetFeat("Improved Binding").Prerequisites.FormatDisplay());
            Assert.AreEqual("1 martial maneuver",
                catalog.GetFeat("Martial Stance").Prerequisites.FormatDisplay());
            Assert.AreEqual("Caster level 1st",
                catalog.GetFeat("Scribe Scroll").Prerequisites.FormatDisplay());

            Assert.AreEqual("1 Iron Heart maneuver",
                maneuversSub.Elements["Iron Heart Surge"].Prerequisites.FormatDisplay());
            Assert.AreEqual("1 Devoted Spirit maneuver, Alignment: evil",
                maneuversSub.Elements["Doom Charge"].Prerequisites.FormatDisplay());
            Assert.AreEqual("1 Devoted Spirit maneuver, Alignment: lawful",
                maneuversSub.Elements["Law Bearer"].Prerequisites.FormatDisplay());
            Assert.AreEqual("1 Devoted Spirit maneuver, Alignment: good",
                maneuversSub.Elements["Radiant Charge"].Prerequisites.FormatDisplay());
            Assert.AreEqual("1 Devoted Spirit maneuver, Alignment: chaotic",
                maneuversSub.Elements["Tide of Chaos"].Prerequisites.FormatDisplay());
        }
    }
}
