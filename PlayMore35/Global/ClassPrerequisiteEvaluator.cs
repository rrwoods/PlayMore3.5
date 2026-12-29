using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PlayMore35.CharacterChoices;
using PlayMore35.Rules;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Global {
    /// <summary>
    /// Evaluates class prerequisite strings against a PhysicalState and DynamicState pair.
    /// </summary>
    internal static class ClassPrerequisiteEvaluator {
        private static readonly Dictionary<string, (string StatName, string Abbr)> AbilityScoreMap =
            new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase) {
                ["STR"] = (STR_SCORE, "STR"),
                ["Strength"] = (STR_SCORE, "STR"),
                ["DEX"] = (DEX_SCORE, "DEX"),
                ["Dexterity"] = (DEX_SCORE, "DEX"),
                ["CON"] = (CON_SCORE, "CON"),
                ["Constitution"] = (CON_SCORE, "CON"),
                ["INT"] = (INT_SCORE, "INT"),
                ["Intelligence"] = (INT_SCORE, "INT"),
                ["WIS"] = (WIS_SCORE, "WIS"),
                ["Wisdom"] = (WIS_SCORE, "WIS"),
                ["CHA"] = (CHA_SCORE, "CHA"),
                ["Charisma"] = (CHA_SCORE, "CHA")
            };

        public static IReadOnlyList<ValidationWarning> Evaluate(
            PhysicalState physical,
            DynamicState dynamic,
            IRulesCatalog catalog,
            string className) {
            if (physical == null) throw new ArgumentNullException(nameof(physical));
            if (dynamic == null) throw new ArgumentNullException(nameof(dynamic));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            if (!catalog.TryGetClass(className, out var classDef)) {
                return new List<ValidationWarning> {
                    new ValidationWarning($"Class '{className}' is not recognized.", ValidationCategory.Invalid)
                }.AsReadOnly();
            }

            if (string.IsNullOrWhiteSpace(classDef.Prerequisites)) {
                return Array.Empty<ValidationWarning>();
            }

            return EvaluatePrerequisites(physical, dynamic, classDef.Prerequisites);
        }

        public static IReadOnlyList<ValidationWarning> EvaluateModification(
            PhysicalState physical,
            DynamicState dynamic,
            IRulesCatalog catalog,
            string modificationId) {
            if (physical == null) throw new ArgumentNullException(nameof(physical));
            if (dynamic == null) throw new ArgumentNullException(nameof(dynamic));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            if (string.IsNullOrWhiteSpace(modificationId)) {
                return Array.Empty<ValidationWarning>();
            }

            if (catalog.TryGetSubstitutionLevel(modificationId, out var subSet)) {
                return EvaluatePrerequisites(physical, dynamic, subSet.Prerequisites);
            }

            if (catalog.TryGetFeatureModification(modificationId, out var featMod)) {
                return EvaluatePrerequisites(physical, dynamic, featMod.Prerequisites);
            }

            return Array.Empty<ValidationWarning>();
        }

        public static IReadOnlyList<ValidationWarning> EvaluatePrerequisites(
            PhysicalState physical,
            DynamicState dynamic,
            string? prerequisites) {
            if (string.IsNullOrWhiteSpace(prerequisites)) {
                return Array.Empty<ValidationWarning>();
            }

            Character character = physical.Character;
            var warnings = new List<ValidationWarning>();
            var clauses = prerequisites!.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var rawClause in clauses) {
                string clause = rawClause.Trim();
                if (string.IsNullOrEmpty(clause)) continue;

                var raceMatch = Regex.Match(clause, @"^race\s*:?\s*(.+)$", RegexOptions.IgnoreCase);
                if (raceMatch.Success) {
                    string requiredRace = raceMatch.Groups[1].Value.Trim();
                    string actualRace = (character.race ?? "").Trim();
                    if (!string.Equals(actualRace, requiredRace, StringComparison.OrdinalIgnoreCase)) {
                        warnings.Add(new ValidationWarning($"Requires race: {requiredRace}.", ValidationCategory.Prerequisite));
                    }
                    continue;
                }

                var subtypeMatch = Regex.Match(clause, @"^subtype\s*:?\s*(.+)$", RegexOptions.IgnoreCase);
                if (subtypeMatch.Success) {
                    string requiredSubtype = subtypeMatch.Groups[1].Value.Trim();
                    bool hasSubtype = dynamic.Effects.SubTypes.Any(s =>
                        string.Equals(s, requiredSubtype, StringComparison.OrdinalIgnoreCase));
                    if (!hasSubtype) {
                        warnings.Add(new ValidationWarning($"Requires subtype: {requiredSubtype}.", ValidationCategory.Prerequisite));
                    }
                    continue;
                }

                var babMatch = Regex.Match(clause, @"^(?:base attack bonus|bab)\s*\+?(\d+)$", RegexOptions.IgnoreCase);
                if (babMatch.Success) {
                    int requiredBab = int.Parse(babMatch.Groups[1].Value);
                    int actualBab = dynamic.Effects.GetStatistic(BASE_ATTACK_BONUS, dynamic.EquippedItems)?.Value ?? 0;
                    if (actualBab < requiredBab) {
                        warnings.Add(new ValidationWarning($"Requires Base attack bonus +{requiredBab}.", ValidationCategory.Prerequisite));
                    }
                    continue;
                }

                var abilityMatch = Regex.Match(clause, @"^([A-Za-z]+)\s+(\d+)$", RegexOptions.IgnoreCase);
                if (abilityMatch.Success && AbilityScoreMap.TryGetValue(abilityMatch.Groups[1].Value, out var abilityInfo)) {
                    int requiredScore = int.Parse(abilityMatch.Groups[2].Value);
                    int actualScore = dynamic.Effects.GetStatistic(abilityInfo.StatName, dynamic.EquippedItems)?.Value ?? 0;
                    if (actualScore < requiredScore) {
                        warnings.Add(new ValidationWarning($"Requires {abilityInfo.Abbr} {requiredScore}.", ValidationCategory.Prerequisite));
                    }
                    continue;
                }

                var skillMatch = Regex.Match(clause, @"^(.+?)\s+(\d+)\s+ranks?$", RegexOptions.IgnoreCase);
                if (skillMatch.Success) {
                    string skillName = skillMatch.Groups[1].Value.Trim();
                    int requiredRanks = int.Parse(skillMatch.Groups[2].Value);
                    int actualRanks = character.skillRanks.TryGetValue(skillName, out var ranks) ? ranks.Sum() : 0;
                    if (actualRanks < requiredRanks) {
                        warnings.Add(new ValidationWarning($"Requires {skillName} {requiredRanks} ranks.", ValidationCategory.Prerequisite));
                    }
                    continue;
                }

                bool hasFeat = character.feats.Any(f => string.Equals(f.Feat, clause, StringComparison.OrdinalIgnoreCase));
                if (!hasFeat) {
                    warnings.Add(new ValidationWarning($"Requires {clause} feat.", ValidationCategory.Prerequisite));
                }
            }

            return warnings.AsReadOnly();
        }
    }
}
