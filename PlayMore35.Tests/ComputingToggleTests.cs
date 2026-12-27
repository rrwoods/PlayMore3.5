using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Items;

namespace PlayMore35.Tests {
    [TestClass]
    public class ComputingToggleTests {
        private sealed class ThrowingAmount : IAmount {
            public int Get(EffectPool pool, Equipped items) => throw new InvalidOperationException("boom");
            public JToken ToJson() => new JObject(new JProperty("fixed", 0));
        }

        [TestMethod]
        public void ComputingToggle_DirectDownstream_ActivatesOnlyWhenTargetStatIsEvaluated() {
            var pool = new EffectPool(new Character());
            pool.AddStat(new Statistic("upstream"));
            pool.AddStat(new Statistic("downstream"));
            pool.AddStat(new Statistic("unrelated"));

            pool.AddEffect(new Effect("Base Upstream")
                .AddModifier("upstream", new Modifier(3, ModifierTypes.BASE)));
            pool.AddEffect(new Effect("Downstream Reader")
                .AddModifier("downstream", new Modifier("upstream", ModifierTypes.UNTYPED)));
            pool.AddEffect(new Effect("Unrelated Reader")
                .AddModifier("unrelated", new Modifier("upstream", ModifierTypes.UNTYPED)));

            var conditionalEffect = new Effect("Conditional Boost") {
                Toggle = new ComputingToggle("downstream")
            }.AddModifier("upstream", new Modifier(2, ModifierTypes.UNTYPED));
            pool.AddEffect(conditionalEffect);

            var items = new Equipped();
            Assert.AreEqual(3, pool.GetStatValue("upstream", items), "Direct upstream evaluation must not activate downstream-gated effect.");
            Assert.AreEqual(5, pool.GetStatValue("downstream", items), "Downstream evaluation must activate downstream-gated effect.");
            Assert.AreEqual(3, pool.GetStatValue("unrelated", items), "Unrelated evaluation must not activate downstream-gated effect.");
        }

        [TestMethod]
        public void ComputingToggle_TransitiveChain_ActivatesAcrossIntermediateStats() {
            var pool = new EffectPool(new Character());
            pool.AddStat(new Statistic("leaf"));
            pool.AddStat(new Statistic("middle"));
            pool.AddStat(new Statistic("root"));

            pool.AddEffect(new Effect("Leaf Base")
                .AddModifier("leaf", new Modifier(1, ModifierTypes.BASE)));
            pool.AddEffect(new Effect("Middle From Leaf")
                .AddModifier("middle", new Modifier("leaf", ModifierTypes.UNTYPED)));
            pool.AddEffect(new Effect("Root From Middle")
                .AddModifier("root", new Modifier("middle", ModifierTypes.UNTYPED)));

            pool.AddEffect(new Effect("Root-Only Leaf Bonus") {
                Toggle = new ComputingToggle("root")
            }.AddModifier("leaf", new Modifier(4, ModifierTypes.UNTYPED)));

            var items = new Equipped();
            Assert.AreEqual(1, pool.GetStatValue("leaf", items));
            Assert.AreEqual(1, pool.GetStatValue("middle", items));
            Assert.AreEqual(5, pool.GetStatValue("root", items));
        }

        [TestMethod]
        public void ComputingToggle_MatchesByTagCaseInsensitively() {
            var pool = new EffectPool(new Character());
            pool.AddStat(new Statistic("ability mod"));
            pool.AddStat(new Statistic("Will save").AddTag("saving throws"));
            pool.AddStat(new Statistic("Listen").AddTag("skill"));

            pool.AddEffect(new Effect("Base Mod")
                .AddModifier("ability mod", new Modifier(2, ModifierTypes.BASE)));
            pool.AddEffect(new Effect("Save Uses Mod")
                .AddModifier("Will save", new Modifier("ability mod", ModifierTypes.UNTYPED)));
            pool.AddEffect(new Effect("Skill Uses Mod")
                .AddModifier("Listen", new Modifier("ability mod", ModifierTypes.UNTYPED)));

            pool.AddEffect(new Effect("Save-Only Mod Boost") {
                Toggle = new ComputingToggle("SAVING THROWS")
            }.AddModifier("ability mod", new Modifier(3, ModifierTypes.UNTYPED)));

            var items = new Equipped();
            Assert.AreEqual(2, pool.GetStatValue("ability mod", items));
            Assert.AreEqual(5, pool.GetStatValue("Will save", items));
            Assert.AreEqual(2, pool.GetStatValue("Listen", items));
        }

        [TestMethod]
        public void ComputingToggle_InclusiveSelfMatch_SupportsNotCompositionOnTagMatchedModifier() {
            var pool = new EffectPool(new Character());
            pool.AddStat(new Statistic("Spot").AddTag("skill"));
            pool.AddStat(new Statistic("Concentration").AddTag("skill"));

            var effect = new Effect(JObject.Parse(@"{
                ""name"": ""All Skills Except Concentration"",
                ""modifiers"": [
                    {
                        ""affects"": ""skill"",
                        ""active"": { ""not"": { ""computing"": ""Concentration"" } },
                        ""mod"": {
                            ""type"": ""untyped"",
                            ""amounts"": [ { ""fixed"": 2 } ]
                        }
                    }
                ]
            }"));
            pool.AddEffect(effect);

            var items = new Equipped();
            Assert.AreEqual(2, pool.GetStatValue("Spot", items));
            Assert.AreEqual(0, pool.GetStatValue("Concentration", items));
        }

        [TestMethod]
        public void ComputingToggle_ApplyChoices_ExpandsChoicePlaceholder() {
            var pool = new EffectPool(new Character());
            pool.AddStat(new Statistic("base stat"));
            pool.AddStat(new Statistic("chosen target"));
            pool.AddStat(new Statistic("other target"));

            pool.AddEffect(new Effect("Base")
                .AddModifier("base stat", new Modifier(1, ModifierTypes.BASE)));
            pool.AddEffect(new Effect("Chosen Reader")
                .AddModifier("chosen target", new Modifier("base stat", ModifierTypes.UNTYPED)));
            pool.AddEffect(new Effect("Other Reader")
                .AddModifier("other target", new Modifier("base stat", ModifierTypes.UNTYPED)));

            var template = new Effect("Choice-Gated") {
                Toggle = new ComputingToggle("$1")
            }.AddModifier("base stat", new Modifier(5, ModifierTypes.UNTYPED));
            pool.AddEffect(template.ApplyChoices(new[] { "chosen target" }));

            var items = new Equipped();
            Assert.AreEqual(6, pool.GetStatValue("chosen target", items));
            Assert.AreEqual(1, pool.GetStatValue("other target", items));
        }

        [TestMethod]
        public void ComputingToggle_JsonRoundTrip_SerializesAndDeserializes() {
            var toggle = new ComputingToggle("maximum vestige level");
            var json = toggle.ToJson();
            Assert.AreEqual("maximum vestige level", (string)json["computing"]!);

            var restored = Toggle.FromJson(json);
            Assert.IsInstanceOfType(restored, typeof(ComputingToggle));
            Assert.AreEqual("maximum vestige level", (string)restored!.ToJson()["computing"]!);
        }

        [TestMethod]
        public void ComputingToggle_StatisticRelevant_EvaluatesWithStatOnStack() {
            var pool = new EffectPool(new Character());
            var stat = new Statistic("Target Skill").AddTag("skill");
            pool.AddStat(stat);

            pool.AddEffect(new Effect("Self-Gated Skill Bonus") {
                Toggle = new ComputingToggle("Target Skill")
            }.AddModifier("Target Skill", new Modifier(2, ModifierTypes.UNTYPED)));

            Assert.IsTrue(stat.Relevant(pool, new Equipped()));
        }

        [TestMethod]
        public void ComputingToggle_EvaluateTransientStat_ActivatesForTransientTargetWithoutMutatingPool() {
            var pool = new EffectPool(new Character());
            pool.AddStat(new Statistic("effective binder level"));
            pool.AddEffect(new Effect("Base EBL")
                .AddModifier("effective binder level", new Modifier(1, ModifierTypes.BASE)));
            pool.AddEffect(new Effect("Conditional EBL Bonus") {
                Toggle = new ComputingToggle("maximum vestige level")
            }.AddModifier("effective binder level", new Modifier(2, ModifierTypes.UNTYPED)));

            var lookupTable = new Dictionary<int, int> { { 1, 1 }, { 3, 2 } };
            var transientEffect = new Effect("maximum vestige level")
                .AddModifier("maximum vestige level", new Modifier(ModifierTypes.UNTYPED, new[] {
                    new LookupAmount(new VariableAmount("effective binder level"), lookupTable, -1, 1)
                }));

            int maxLevel = pool.EvaluateTransientStat("maximum vestige level", 0, new[] { transientEffect });

            Assert.AreEqual(2, maxLevel);
            Assert.AreEqual(1, pool.GetStatValue("effective binder level", new Equipped()), "Source pool EBL must remain unaffected.");
        }

        [TestMethod]
        public void ComputingToggle_ExceptionDuringEvaluation_UnwindsEvaluationStack() {
            var pool = new EffectPool(new Character());
            pool.AddStat(new Statistic("upstream"));
            pool.AddStat(new Statistic("faulty downstream"));

            pool.AddEffect(new Effect("Base Upstream")
                .AddModifier("upstream", new Modifier(3, ModifierTypes.BASE)));
            pool.AddEffect(new Effect("Faulty")
                .AddModifier("faulty downstream", new Modifier(ModifierTypes.UNTYPED, new IAmount[] { new ThrowingAmount() })));
            pool.AddEffect(new Effect("Faulty-Gated Boost") {
                Toggle = new ComputingToggle("faulty downstream")
            }.AddModifier("upstream", new Modifier(10, ModifierTypes.UNTYPED)));

            var items = new Equipped();
            Assert.ThrowsException<InvalidOperationException>(() => pool.GetStatValue("faulty downstream", items));
            Assert.AreEqual(3, pool.GetStatValue("upstream", items), "Evaluation stack must unwind after exception.");
        }
    }
}
