using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;

namespace PlayMore35.Tests
{
    [TestClass]
    public class RulesLibraryStructureTests
    {
        public const int MaxLinesPerRulesFile = 300;

        [TestMethod]
        public void RulesLibraryFiles_DoNotExceedMaxLineThreshold()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string rulesDir = Path.Combine(repoRoot, "docs", "rules");
            Assert.IsTrue(Directory.Exists(rulesDir), $"Expected rules library directory at '{rulesDir}'.");

            string[] markdownFiles = Directory.GetFiles(rulesDir, "*.md", SearchOption.AllDirectories);
            Assert.IsTrue(markdownFiles.Length > 0, "Expected at least one markdown file under docs/rules/.");

            var oversizedFiles = new List<string>();
            foreach (string filePath in markdownFiles)
            {
                int lineCount = File.ReadLines(filePath).Count();
                if (lineCount > MaxLinesPerRulesFile)
                {
                    string relativePath = filePath.Substring(repoRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    oversizedFiles.Add($"{relativePath} ({lineCount} lines > {MaxLinesPerRulesFile})");
                }
            }

            Assert.AreEqual(
                0,
                oversizedFiles.Count,
                "The following docs/rules/ files exceed the 300-line progressive disclosure limit. " +
                "Run a /grilling session with the maintainer to choose subgroupings and split <stem>.md into <stem>/: " +
                string.Join(", ", oversizedFiles));
        }

        [TestMethod]
        public void ContentResourceJsonFiles_HaveMatchingCitationFileOrDirectory()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string resourcesDir = Path.Combine(repoRoot, "PlayMore35", "Resources");
            string contentRulesDir = Path.Combine(repoRoot, "docs", "rules", "content");

            Assert.IsTrue(Directory.Exists(resourcesDir), $"Expected Resources directory at '{resourcesDir}'.");
            Assert.IsTrue(Directory.Exists(contentRulesDir), $"Expected content rules directory at '{contentRulesDir}'.");

            string[] jsonFiles = Directory.GetFiles(resourcesDir, "*.json", SearchOption.TopDirectoryOnly);
            var missingTargets = new List<string>();

            // Content JSONs that are cited in docs/rules/ rather than docs/rules/content/, or structural catalog definitions
            var excludedStems = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "rules",
                "subsystems",
                "armor",
                "armorProperties",
                "shields",
                "weapons",
                "weaponProperties",
                "external"
            };

            foreach (string jsonPath in jsonFiles)
            {
                string stem = Path.GetFileNameWithoutExtension(jsonPath);
                if (excludedStems.Contains(stem))
                {
                    continue;
                }

                string singleFileTarget = Path.Combine(contentRulesDir, stem + ".md");
                string splitDirTarget = Path.Combine(contentRulesDir, stem);

                bool hasSingleFile = File.Exists(singleFileTarget);
                bool hasSplitDir = Directory.Exists(splitDirTarget) &&
                                   Directory.GetFiles(splitDirTarget, "*.md", SearchOption.AllDirectories).Length > 0;

                if (!hasSingleFile && !hasSplitDir)
                {
                    missingTargets.Add($"Resources/{stem}.json -> expected docs/rules/content/{stem}.md or docs/rules/content/{stem}/*.md");
                }
            }

            Assert.AreEqual(
                0,
                missingTargets.Count,
                "Every content JSON file in PlayMore35/Resources/ must have a matching citation file or split directory in docs/rules/content/: " +
                string.Join("; ", missingTargets));
        }

        [TestMethod]
        public void ContentRootDirectory_ContainsNoMarkdownFiles()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string contentRulesDir = Path.Combine(repoRoot, "docs", "rules", "content");
            Assert.IsTrue(Directory.Exists(contentRulesDir), $"Expected content rules directory at '{contentRulesDir}'.");

            var restrictedRoots = new[]
            {
                contentRulesDir,
                Path.Combine(contentRulesDir, "items"),
                Path.Combine(contentRulesDir, "items", "magic-items")
            };

            var rootMarkdownFiles = restrictedRoots
                .Where(Directory.Exists)
                .SelectMany(dir => Directory.GetFiles(dir, "*.md", SearchOption.TopDirectoryOnly))
                .Select(path => path.Substring(repoRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                .ToList();

            Assert.AreEqual(
                0,
                rootMarkdownFiles.Count,
                "docs/rules/content/, items/, and items/magic-items/ must not contain loose .md files at their root: " +
                string.Join(", ", rootMarkdownFiles));
        }

        [TestMethod]
        public void RulesLibraryFiles_HaveNoStraySoftHyphensOrCorruptedLigatures()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string rulesDir = Path.Combine(repoRoot, "docs", "rules");
            Assert.IsTrue(Directory.Exists(rulesDir), $"Expected rules library directory at '{rulesDir}'.");

            string[] markdownFiles = Directory.GetFiles(rulesDir, "*.md", SearchOption.AllDirectories);
            Assert.IsTrue(markdownFiles.Length > 0, "Expected at least one markdown file under docs/rules/.");

            // Match stray soft-hyphen tokens split by whitespace (e.g. "war- blade", "stan- dard", "crea- tures")
            var softHyphenRegex = new System.Text.RegularExpressions.Regex(@"\b[A-Za-z]+-\s+[A-Za-z]+\b", System.Text.RegularExpressions.RegexOptions.Compiled);

            // Raw typographic ligatures or unicode replacement characters
            char[] corruptedChars = new char[] { '\uFB00', '\uFB01', '\uFB02', '\uFB03', '\uFB04', '\uFFFD' };

            var violations = new List<string>();

            foreach (string filePath in markdownFiles)
            {
                string relativePath = filePath.Substring(repoRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string content = File.ReadAllText(filePath);

                var hyphenMatches = softHyphenRegex.Matches(content);
                foreach (System.Text.RegularExpressions.Match m in hyphenMatches)
                {
                    violations.Add($"{relativePath}: stray soft hyphen '{m.Value}'");
                }

                foreach (char c in corruptedChars)
                {
                    if (content.IndexOf(c) >= 0)
                    {
                        violations.Add($"{relativePath}: corrupted ligature or replacement char '\\u{(int)c:X4}'");
                    }
                }
            }

            Assert.AreEqual(
                0,
                violations.Count,
                "Markdown files in docs/rules/ must not contain unresolved soft hyphens or raw typographic ligatures:\n" +
                string.Join("\n", violations));
        }

        [TestMethod]
        public void RulesLibraryFiles_HaveNoChecklistSyntax()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string rulesDir = Path.Combine(repoRoot, "docs", "rules");
            Assert.IsTrue(Directory.Exists(rulesDir), $"Expected rules library directory at '{rulesDir}'.");

            var checklistRegex = new Regex(@"^\s*-\s*\[[ xX]\]", RegexOptions.Multiline);
            var violations = new List<string>();

            foreach (string file in Directory.GetFiles(rulesDir, "*.md", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                if (checklistRegex.IsMatch(text))
                {
                    string relativePath = file.Substring(repoRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    violations.Add(relativePath);
                }
            }

            Assert.AreEqual(
                0,
                violations.Count,
                "docs/rules/ files must use structured reference schemas instead of task-list checklist syntax (- [ ] or - [x]):\n" +
                string.Join("\n", violations));
        }

        [TestMethod]
        public void SubsystemsDirectory_FollowsCanonicalLayout()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string subsystemsDir = Path.Combine(repoRoot, "docs", "rules", "subsystems");
            Assert.IsTrue(Directory.Exists(subsystemsDir), $"Expected subsystems directory at '{subsystemsDir}'.");

            var violations = new List<string>();
            foreach (string subDir in Directory.GetDirectories(subsystemsDir, "*", SearchOption.TopDirectoryOnly))
            {
                string name = Path.GetFileName(subDir);
                if (Directory.Exists(Path.Combine(subDir, "mechanics")))
                {
                    violations.Add($"subsystems/{name}/mechanics/: mechanics/ subfolders are forbidden under subsystems/.");
                }

                string[] files = Directory.GetFiles(subDir, "*.md", SearchOption.AllDirectories);
                if (files.Length <= 1)
                {
                    violations.Add($"subsystems/{name}/: single-file subsystems must be flat subsystems/{name}.md rather than a subdirectory.");
                }
            }

            Assert.AreEqual(
                0,
                violations.Count,
                "docs/rules/subsystems/ must follow the canonical layout:\n" +
                string.Join("\n", violations));
        }

        [TestMethod]
        public void MechanicsDirectory_HasNoNumberedSplitFiles()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string mechanicsDir = Path.Combine(repoRoot, "docs", "rules", "mechanics");
            Assert.IsTrue(Directory.Exists(mechanicsDir), $"Expected mechanics directory at '{mechanicsDir}'.");

            var numberedSplitRegex = new Regex(@"-\d+\.md$", RegexOptions.Compiled);
            var violations = Directory.GetFiles(mechanicsDir, "*.md", SearchOption.AllDirectories)
                .Where(f => numberedSplitRegex.IsMatch(Path.GetFileName(f)))
                .Select(f => f.Substring(repoRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                .ToList();

            Assert.AreEqual(
                0,
                violations.Count,
                "docs/rules/mechanics/ files must be named by subtopic rather than numbered -1/-2 splits:\n" +
                string.Join("\n", violations));
        }

        [TestMethod]
        public void MechanicsDirectory_PlacesSettingMechanicsInSettingsSubdirectory()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string mechanicsDir = Path.Combine(repoRoot, "docs", "rules", "mechanics");
            string settingsDir = Path.Combine(mechanicsDir, "settings");
            Assert.IsTrue(Directory.Exists(settingsDir), $"Expected settings directory at '{settingsDir}'.");

            string[] forbiddenRootPrefixes =
            {
                "dragonlance-",
                "eberron-",
                "faerun-",
                "forgotten-realms-",
                "ghostwalk-",
                "oriental-",
                "rokugan-",
            };

            var violations = new List<string>();

            foreach (string file in Directory.GetFiles(mechanicsDir, "*.md", SearchOption.TopDirectoryOnly))
            {
                string fileName = Path.GetFileName(file);
                if (forbiddenRootPrefixes.Any(prefix => fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                {
                    violations.Add($"mechanics/{fileName}: setting-prefixed mechanics must live under mechanics/settings/<setting>/.");
                }
            }

            foreach (string looseFile in Directory.GetFiles(settingsDir, "*.md", SearchOption.TopDirectoryOnly))
            {
                violations.Add($"mechanics/settings/{Path.GetFileName(looseFile)}: loose files are forbidden under settings/; place inside settings/<setting>/.");
            }

            string[] settingDirs = Directory.GetDirectories(settingsDir, "*", SearchOption.TopDirectoryOnly);
            Assert.IsTrue(settingDirs.Length > 0, "Expected at least one setting subdirectory under docs/rules/mechanics/settings/.");

            foreach (string subDir in settingDirs)
            {
                string settingName = Path.GetFileName(subDir);
                string[] files = Directory.GetFiles(subDir, "*.md", SearchOption.AllDirectories);
                if (files.Length == 0)
                {
                    violations.Add($"mechanics/settings/{settingName}/: setting directory must contain at least one markdown file.");
                }
            }

            Assert.AreEqual(
                0,
                violations.Count,
                "docs/rules/mechanics/settings/ layout violations:\n" +
                string.Join("\n", violations));
        }

        [TestMethod]
        public void FeatsDirectory_HasBalancedFilesCoveringAllResourceFeats()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string contentRulesDir = Path.Combine(repoRoot, "docs", "rules", "content");
            string singleFeatsFile = Path.Combine(contentRulesDir, "feats.md");
            string featsDir = Path.Combine(contentRulesDir, "feats");

            Assert.IsFalse(File.Exists(singleFeatsFile), "docs/rules/content/feats.md should be replaced by docs/rules/content/feats/ directory.");
            Assert.IsTrue(Directory.Exists(featsDir), "Expected directory docs/rules/content/feats/ to exist.");

            string[] featFiles = Directory.GetFiles(featsDir, "*.md", SearchOption.TopDirectoryOnly);
            Assert.IsTrue(featFiles.Length > 0, "Expected at least one markdown file under docs/rules/content/feats/.");

            var allDocumentedFeats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string featFile in featFiles)
            {
                int lines = File.ReadLines(featFile).Count();
                Assert.IsTrue(lines <= MaxLinesPerRulesFile, $"{Path.GetFileName(featFile)} ({lines} lines) exceeds {MaxLinesPerRulesFile} lines.");
                foreach (string heading in ExtractSectionHeadings(featFile))
                {
                    allDocumentedFeats.Add(heading);
                }
            }

            string featsJsonPath = Path.Combine(repoRoot, "PlayMore35", "Resources", "feats.json");
            string jsonText = File.ReadAllText(featsJsonPath);
            var parsedFeats = JArray.Parse(jsonText);
            var missingFeats = new List<string>();

            foreach (var item in parsedFeats)
            {
                string featName = (string)item["name"];
                if (!string.IsNullOrEmpty(featName) && !allDocumentedFeats.Contains(featName))
                {
                    missingFeats.Add(featName);
                }
            }

            Assert.AreEqual(0, missingFeats.Count, "The following feats from feats.json are missing from docs/rules/content/feats/: " + string.Join(", ", missingFeats));
        }

        [TestMethod]
        public void ContentResourceJsonEntries_HaveValidSourceTags()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string resourcesDir = Path.Combine(repoRoot, "PlayMore35", "Resources");
            Assert.IsTrue(Directory.Exists(resourcesDir), $"Expected Resources directory at '{resourcesDir}'.");

            var excludedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "rules", "external", "subsystems" };
            string[] jsonFiles = Directory.GetFiles(resourcesDir, "*.json", SearchOption.TopDirectoryOnly);
            var violations = new List<string>();

            foreach (string jsonPath in jsonFiles)
            {
                string stem = Path.GetFileNameWithoutExtension(jsonPath);
                if (excludedFiles.Contains(stem))
                {
                    continue;
                }

                JToken root = JToken.Parse(File.ReadAllText(jsonPath));
                JArray entries = root is JArray arr
                    ? arr
                    : root["elements"] as JArray;

                if (entries == null)
                {
                    violations.Add($"{stem}.json: expected top-level array or object with 'elements' array.");
                    continue;
                }

                for (int i = 0; i < entries.Count; i++)
                {
                    JToken entry = entries[i];
                    string label = (string)entry["name"]
                        ?? (string)entry["benefit"]?["name"]
                        ?? (string)entry["effect"]?["name"]
                        ?? $"index {i}";

                    var source = entry["source"] as JObject;
                    if (source == null)
                    {
                        violations.Add($"{stem}.json [{label}]: missing 'source' object.");
                        continue;
                    }

                    JToken bookToken = source["book"];
                    if (bookToken == null || bookToken.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)bookToken))
                    {
                        violations.Add($"{stem}.json [{label}]: 'source.book' must be a non-empty string.");
                    }

                    JToken pageToken = source["page"];
                    if (pageToken == null || pageToken.Type != JTokenType.Integer || (int)pageToken < 1)
                    {
                        violations.Add($"{stem}.json [{label}]: 'source.page' must be a positive integer.");
                    }
                }
            }

            Assert.AreEqual(
                0,
                violations.Count,
                "Every content entry in PlayMore35/Resources/*.json (excluding rules.json and external.json) must have a valid source tag:\n" +
                string.Join("\n", violations));
        }

        [TestMethod]
        public void RulesLibraryFiles_RelativeMarkdownLinksResolveToExistingFiles()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string rulesDir = Path.Combine(repoRoot, "docs", "rules");
            Assert.IsTrue(Directory.Exists(rulesDir), $"Expected rules library directory at '{rulesDir}'.");

            string[] markdownFiles = Directory.GetFiles(rulesDir, "*.md", SearchOption.AllDirectories);
            var linkRegex = new Regex(@"\[[^\]]+\]\(([^)\s]+)\)", RegexOptions.Compiled);
            var anchorCache = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            var brokenLinks = new List<string>();

            foreach (string filePath in markdownFiles)
            {
                string fileDir = Path.GetDirectoryName(filePath);
                string relativeSource = filePath.Substring(repoRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string content = File.ReadAllText(filePath);

                foreach (Match match in linkRegex.Matches(content))
                {
                    string rawTarget = match.Groups[1].Value;
                    if (rawTarget.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        rawTarget.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                        rawTarget.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string resolvedPath;
                    string fragment = null;

                    if (rawTarget.StartsWith("#", StringComparison.Ordinal))
                    {
                        resolvedPath = Path.GetFullPath(filePath);
                        fragment = rawTarget.Substring(1);
                    }
                    else
                    {
                        int hashIndex = rawTarget.IndexOf('#');
                        string targetPathPart = hashIndex >= 0 ? rawTarget.Substring(0, hashIndex) : rawTarget;
                        if (hashIndex >= 0)
                        {
                            fragment = rawTarget.Substring(hashIndex + 1);
                        }

                        if (!targetPathPart.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        resolvedPath = Path.GetFullPath(Path.Combine(fileDir, targetPathPart));
                        if (!File.Exists(resolvedPath))
                        {
                            brokenLinks.Add($"{relativeSource} -> {rawTarget} (missing file)");
                            continue;
                        }
                    }

                    if (!string.IsNullOrEmpty(fragment))
                    {
                        if (!anchorCache.TryGetValue(resolvedPath, out HashSet<string> anchors))
                        {
                            anchors = ExtractGitHubAnchors(resolvedPath);
                            anchorCache[resolvedPath] = anchors;
                        }

                        if (!anchors.Contains(fragment))
                        {
                            brokenLinks.Add($"{relativeSource} -> {rawTarget} (missing anchor #{fragment})");
                        }
                    }
                }
            }

            Assert.AreEqual(
                0,
                brokenLinks.Count,
                "All relative markdown links and #section-anchors in docs/rules/ must resolve to existing files and headings:\n" +
                string.Join("\n", brokenLinks));
        }

        private static HashSet<string> ExtractGitHubAnchors(string filePath)
        {
            var anchors = new HashSet<string>(StringComparer.Ordinal);
            var slugCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var headingRegex = new Regex(@"^#{1,6}\s+(.+?)\s*#*$", RegexOptions.Compiled);
            bool inCodeFence = false;

            foreach (string rawLine in File.ReadLines(filePath))
            {
                string trimmed = rawLine.TrimStart();
                if (trimmed.StartsWith("```", StringComparison.Ordinal) || trimmed.StartsWith("~~~", StringComparison.Ordinal))
                {
                    inCodeFence = !inCodeFence;
                    continue;
                }

                if (inCodeFence)
                {
                    continue;
                }

                Match match = headingRegex.Match(rawLine);
                if (!match.Success)
                {
                    continue;
                }

                string slug = SlugifyGitHubHeading(match.Groups[1].Value);
                if (string.IsNullOrEmpty(slug))
                {
                    continue;
                }

                if (slugCounts.TryGetValue(slug, out int count))
                {
                    slugCounts[slug] = count + 1;
                    anchors.Add($"{slug}-{count}");
                }
                else
                {
                    slugCounts[slug] = 1;
                    anchors.Add(slug);
                }
            }

            return anchors;
        }

        private static string SlugifyGitHubHeading(string headingText)
        {
            // Strip markdown links [label](url) -> label, and inline code/emphasis markers
            string cleaned = Regex.Replace(headingText, @"\[([^\]]+)\]\([^)]+\)", "$1");
            cleaned = cleaned.Replace("`", string.Empty);
            cleaned = cleaned.ToLowerInvariant();

            var sb = new System.Text.StringBuilder(cleaned.Length);
            foreach (char c in cleaned)
            {
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_')
                {
                    sb.Append(c);
                }
                else if (c == ' ')
                {
                    sb.Append('-');
                }
            }

            return sb.ToString();
        }

        [TestMethod]
        public void MonsterFiles_AreSelfContainedWithoutVariantDeferrals()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string monstersDir = Path.Combine(repoRoot, "docs", "rules", "content", "monsters");
            Assert.IsTrue(Directory.Exists(monstersDir), $"Expected monsters directory at '{monstersDir}'.");

            string[] monsterFiles = Directory.GetFiles(monstersDir, "*.md", SearchOption.AllDirectories);
            Assert.IsTrue(monsterFiles.Length > 0, "Expected at least one monster file.");

            var deferralRegex = new Regex(
                @"^(?:- \*\*Shared\b[^*\n]*\b(?:Traits|Qualities)\*\*:|###\s+.*\bShared\s+Traits\b|- \*\*Variant of\*\*:|.*\):\s*Same as\b)",
                RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Multiline);

            var violations = new List<string>();
            foreach (string filePath in monsterFiles)
            {
                string relativePath = filePath.Substring(repoRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string content = File.ReadAllText(filePath);
                foreach (Match match in deferralRegex.Matches(content))
                {
                    violations.Add($"{relativePath}: '{match.Value.Trim()}'");
                }
            }

            Assert.AreEqual(
                0,
                violations.Count,
                "Monster entries must be self-contained rather than deferring to Shared Qualities/Traits, Variant of, or Same as <base>:\n" +
                string.Join("\n", violations));
        }

        [TestMethod]
        public void AlphabeticalVolumes_HaveUnambiguousRangeFilenames()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string rulesDir = Path.Combine(repoRoot, "docs", "rules");
            Assert.IsTrue(Directory.Exists(rulesDir), $"Expected rules directory at '{rulesDir}'.");

            var volumeDirectories = new (string RelativeDir, string Prefix)[]
            {
                (Path.Combine("content", "affiliations"), "affiliations"),
                (Path.Combine("content", "affiliations", "domain-affiliations"), "domain-affiliations"),
                (Path.Combine("content", "alternate-class-features"), "acfs"),
                (Path.Combine("content", "armor"), "armor"),
                (Path.Combine("content", "deities"), "deities"),
                (Path.Combine("content", "domains"), "domains"),
                (Path.Combine("content", "class-variants"), "class-variants"),
                (Path.Combine("content", "drugs"), "drugs"),
                (Path.Combine("content", "feats"), "feats"),
                (Path.Combine("content", "invocations"), "invocations"),
                (Path.Combine("content", "items", "magic-items", "armor-and-shields", "properties"), "properties"),
                (Path.Combine("content", "items", "magic-items", "armor-and-shields", "specific-armors"), "specific-armors"),
                (Path.Combine("content", "items", "magic-items", "artifacts", "major"), "major"),
                (Path.Combine("content", "items", "magic-items", "artifacts", "minor"), "minor"),
                (Path.Combine("content", "items", "magic-items", "cursed-items"), "cursed-items"),
                (Path.Combine("content", "items", "magic-items", "grafts"), "grafts"),
                (Path.Combine("content", "items", "magic-items", "legacy-items"), "legacy-items"),
                (Path.Combine("content", "items", "magic-items", "rings"), "rings"),
                (Path.Combine("content", "items", "magic-items", "rods"), "rods"),
                (Path.Combine("content", "items", "magic-items", "staffs"), "staffs"),
                (Path.Combine("content", "items", "magic-items", "weapons", "properties"), "properties"),
                (Path.Combine("content", "items", "magic-items", "weapons", "specific"), "specific"),
                (Path.Combine("content", "items", "magic-items", "wondrous-items"), "wondrous-items"),
                (Path.Combine("content", "items", "mundane"), "items"),
                (Path.Combine("content", "items", "optional-material-components"), "optional-material-components"),
                (Path.Combine("content", "locations"), "locations"),
                (Path.Combine("content", "monster-classes"), "monster-classes"),
                (Path.Combine("content", "monsters"), "monsters"),
                (Path.Combine("content", "mysteries"), "mysteries"),
                (Path.Combine("content", "organizations"), "organizations"),
                (Path.Combine("content", "planar-touchstones"), "planar-touchstones"),
                (Path.Combine("content", "poisons"), "poisons"),
                (Path.Combine("content", "powers"), "powers"),
                (Path.Combine("content", "races"), "races"),
                (Path.Combine("content", "salient-divine-abilities"), "salient-divine-abilities"),
                (Path.Combine("content", "skill-tricks"), "skill-tricks"),
                (Path.Combine("content", "soulmelds"), "soulmelds"),
                (Path.Combine("content", "special-materials"), "special-materials"),
                (Path.Combine("content", "spells"), "spells"),
                (Path.Combine("content", "spells", "epic"), "epic"),
                (Path.Combine("content", "templates"), "templates"),
                (Path.Combine("content", "traps"), "traps"),
                (Path.Combine("content", "utterances"), "utterances"),
                (Path.Combine("content", "vehicles-and-strongholds"), "vehicles-and-strongholds"),
                (Path.Combine("content", "vestiges"), "vestiges"),
                (Path.Combine("content", "weapons"), "weapons"),
                (Path.Combine("mechanics", "skills"), "skills"),
            };

            var violations = new List<string>();

            foreach (var (relativeDir, prefix) in volumeDirectories)
            {
                string dirPath = Path.Combine(rulesDir, relativeDir);
                Assert.IsTrue(Directory.Exists(dirPath), $"Expected Alphabetical Volume directory '{dirPath}'.");

                var volumeRegex = new Regex(
                    $@"^{Regex.Escape(prefix)}-(?:([a-z0-9]+)-)?([a-z0-9]+)\.md$",
                    RegexOptions.Compiled);

                var volumes = new List<(string FileName, string Start, string End, bool IsSingleEntry, string FirstNorm, string LastNorm)>();
                foreach (string filePath in Directory.GetFiles(dirPath, "*.md", SearchOption.TopDirectoryOnly))
                {
                    string fileName = Path.GetFileName(filePath);
                    Match match = volumeRegex.Match(fileName);
                    if (!match.Success)
                    {
                        continue;
                    }

                    bool isSingleEntry = !match.Groups[1].Success;
                    string start = isSingleEntry ? match.Groups[2].Value : match.Groups[1].Value;
                    string end = match.Groups[2].Value;

                    List<string> headings = ExtractSectionHeadings(filePath);
                    List<string> norms = headings.Select(NormalizeHeadingForVolume).ToList();
                    for (int j = 0; j < norms.Count - 1; j++)
                    {
                        if (string.CompareOrdinal(norms[j], norms[j + 1]) > 0)
                        {
                            violations.Add(
                                $"{relativeDir}/{fileName}: heading '{headings[j]}' ({norms[j]}) sorts after '{headings[j + 1]}' ({norms[j + 1]}).");
                        }
                    }

                    string firstNorm = norms.Count > 0 ? norms[0] : string.Empty;
                    string lastNorm = norms.Count > 0 ? norms[norms.Count - 1] : string.Empty;

                    volumes.Add((fileName, start, end, isSingleEntry, firstNorm, lastNorm));

                    if (!isSingleEntry && string.CompareOrdinal(start, end) >= 0)
                    {
                        violations.Add($"{relativeDir}/{fileName}: multi-entry volume must satisfy start < end ('{start}' >= '{end}').");
                    }
                    else if (!isSingleEntry &&
                             end.StartsWith(start, StringComparison.Ordinal) &&
                             !string.Equals(start, firstNorm, StringComparison.Ordinal))
                    {
                        violations.Add(
                            $"{relativeDir}/{fileName}: start token '{start}' is a strict prefix of end token '{end}' " +
                            $"even though '{firstNorm}' has more characters.");
                    }

                    if (!string.IsNullOrEmpty(firstNorm) && !firstNorm.StartsWith(start, StringComparison.Ordinal))
                    {
                        violations.Add($"{relativeDir}/{fileName}: start token '{start}' is not a prefix of first heading '{firstNorm}'.");
                    }

                    if (!string.IsNullOrEmpty(lastNorm) && !lastNorm.StartsWith(end, StringComparison.Ordinal))
                    {
                        violations.Add($"{relativeDir}/{fileName}: end token '{end}' is not a prefix of last heading '{lastNorm}'.");
                    }
                }

                volumes.Sort((a, b) =>
                {
                    int cmp = string.CompareOrdinal(a.Start, b.Start);
                    return cmp != 0 ? cmp : string.CompareOrdinal(a.End, b.End);
                });

                for (int i = 0; i < volumes.Count - 1; i++)
                {
                    var current = volumes[i];
                    var next = volumes[i + 1];
                    if (string.CompareOrdinal(current.End, next.Start) >= 0)
                    {
                        violations.Add(
                            $"{relativeDir}/{current.FileName} and {next.FileName}: " +
                            $"adjacent end and start tokens must satisfy end < next.start ('{current.End}' >= '{next.Start}').");
                    }
                    else if (next.Start.StartsWith(current.End, StringComparison.Ordinal) &&
                             !string.Equals(current.End, current.LastNorm, StringComparison.Ordinal))
                    {
                        violations.Add(
                            $"{relativeDir}/{current.FileName} and {next.FileName}: " +
                            $"end token '{current.End}' is a prefix of next start token '{next.Start}' even though '{current.LastNorm}' has more characters.");
                    }

                    if (!string.IsNullOrEmpty(current.LastNorm) && !string.IsNullOrEmpty(next.FirstNorm) &&
                        string.CompareOrdinal(current.LastNorm, next.FirstNorm) > 0)
                    {
                        violations.Add(
                            $"{relativeDir}/{current.FileName} and {next.FileName}: " +
                            $"last heading '{current.LastNorm}' sorts after next volume's first heading '{next.FirstNorm}'.");
                    }
                }
            }

            Assert.AreEqual(
                0,
                violations.Count,
                "Alphabetical Volumes must have unambiguous start/end filename tokens and strict alphanumeric sort order:\n" +
                string.Join("\n", violations));
        }

        private static string NormalizeHeadingForVolume(string heading)
        {
            string s = heading.Trim();
            while (true)
            {
                string stripped = Regex.Replace(s, @"\s*(?:\([^)]*\)|\[[^\]]*\])\s*$", string.Empty);
                if (string.Equals(stripped, s, StringComparison.Ordinal))
                {
                    break;
                }
                s = stripped;
            }

            if (s.StartsWith("The ", StringComparison.OrdinalIgnoreCase))
            {
                s = s.Substring(4);
            }

            s = ConvertTrailingRomanNumeral(s);

            s = s.Replace("æ", "ae").Replace("Æ", "AE")
                 .Replace("œ", "oe").Replace("Œ", "OE")
                 .Replace("ß", "ss")
                 .Replace("ø", "o").Replace("Ø", "O")
                 .Replace("ł", "l").Replace("Ł", "L");

            string decomposed = s.Normalize(NormalizationForm.FormD);
            var ascii = new StringBuilder(decomposed.Length);
            foreach (char ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                {
                    ascii.Append(ch);
                }
            }

            return Regex.Replace(ascii.ToString().ToLowerInvariant(), @"[^a-z0-9]", string.Empty);
        }

        private static string ConvertTrailingRomanNumeral(string value)
        {
            Match match = Regex.Match(value, @"\s+(IX|IV|VI{0,3}|I{1,3})$", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                return value;
            }

            int arabic;
            switch (match.Groups[1].Value.ToUpperInvariant())
            {
                case "I": arabic = 1; break;
                case "II": arabic = 2; break;
                case "III": arabic = 3; break;
                case "IV": arabic = 4; break;
                case "V": arabic = 5; break;
                case "VI": arabic = 6; break;
                case "VII": arabic = 7; break;
                case "VIII": arabic = 8; break;
                case "IX": arabic = 9; break;
                default: return value;
            }

            return value.Substring(0, match.Index) + arabic;
        }

        private static List<string> ExtractSectionHeadings(string filePath)
        {
            var headingRegex = new Regex(@"^###\s+(.+)$", RegexOptions.Multiline);
            return headingRegex.Matches(File.ReadAllText(filePath))
                .Cast<Match>()
                .Select(m => m.Groups[1].Value.Trim())
                .ToList();
        }

        [TestMethod]
        public void RulesLibraryFiles_HaveNoUtf8BomOrMojibake()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string rulesDir = Path.Combine(repoRoot, "docs", "rules");
            string[] markdownFiles = Directory.GetFiles(rulesDir, "*.md", SearchOption.AllDirectories);

            var mojibakeRegex = new Regex(@"â€[™œ”˜“]|â€”|â€“|Ã[©¨ª«¬­®¯°±²³´µ¶·¸¹º»¼½¾¿]");
            var issues = new List<string>();

            foreach (string filePath in markdownFiles)
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                string rel = filePath.Substring(repoRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

                if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                {
                    issues.Add($"{rel} (UTF-8 BOM)");
                }

                string text = Encoding.UTF8.GetString(bytes);
                if (mojibakeRegex.IsMatch(text))
                {
                    issues.Add($"{rel} (mojibake)");
                }
            }

            Assert.AreEqual(
                0,
                issues.Count,
                "Found UTF-8 BOM or mojibake in docs/rules/: " + string.Join("; ", issues));
        }

        [TestMethod]
        public void RulesLibraryFiles_HaveNoEmptySectionHeadings()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string rulesDir = Path.Combine(repoRoot, "docs", "rules");
            string[] markdownFiles = Directory.GetFiles(rulesDir, "*.md", SearchOption.AllDirectories);

            var headingRegex = new Regex(@"^#{1,3}\s");
            var emptySections = new List<string>();

            foreach (string filePath in markdownFiles)
            {
                string[] lines = File.ReadAllLines(filePath);
                bool inCodeBlock = false;

                for (int i = 0; i < lines.Length; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.StartsWith("```", StringComparison.Ordinal))
                    {
                        inCodeBlock = !inCodeBlock;
                        continue;
                    }
                    if (inCodeBlock || !trimmed.StartsWith("### ", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string nextNonEmpty = null;
                    for (int j = i + 1; j < lines.Length; j++)
                    {
                        string candidate = lines[j].Trim();
                        if (!string.IsNullOrEmpty(candidate))
                        {
                            nextNonEmpty = candidate;
                            break;
                        }
                    }

                    if (nextNonEmpty == null || headingRegex.IsMatch(nextNonEmpty))
                    {
                        string rel = filePath.Substring(repoRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                        emptySections.Add($"{rel}:{i + 1} ({trimmed})");
                    }
                }
            }

            Assert.AreEqual(
                0,
                emptySections.Count,
                "Found empty ### section headings in docs/rules/: " + string.Join("; ", emptySections));
        }

        [TestMethod]
        public void SpellListsAndDescriptions_AreBidirectionallySynchronized()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string spellsDir = Path.Combine(repoRoot, "docs", "rules", "content", "spells");
            string listsDir = Path.Combine(repoRoot, "docs", "rules", "content", "spell-lists");

            var nonClassLists = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "corrupt.md", "sanctified.md", "oneiromancy.md", "epic.md"
            };

            var fileToClass = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["adept"] = "Adept",
                ["apostle-of-peace"] = "Apostle of Peace",
                ["artificer"] = "Artificer",
                ["assassin"] = "Assassin",
                ["bard"] = "Bard",
                ["beguiler"] = "Beguiler",
                ["beloved-of-valarian"] = "Beloved of Valarian",
                ["blackguard"] = "Blackguard",
                ["blighter"] = "Blighter",
                ["bone-collector"] = "Bone Collector",
                ["celebrant-of-sharess"] = "Celebrant of Sharess",
                ["champion-of-gwynharwyf"] = "Champion of Gwynharwyf",
                ["cleric"] = "Cleric",
                ["consecrated-harrier"] = "Consecrated Harrier",
                ["corrupt-avenger"] = "Corrupt Avenger",
                ["court-herald"] = "Court Herald",
                ["death-delver"] = "Death Delver",
                ["death-master"] = "Death Master",
                ["demonologist"] = "Demonologist",
                ["dread-necromancer"] = "Dread Necromancer",
                ["druid"] = "Druid",
                ["durthan"] = "Durthan",
                ["duskblade"] = "Duskblade",
                ["ebonmar-infiltrator"] = "Ebonmar Infiltrator",
                ["emissary-of-barachiel"] = "Emissary of Barachiel",
                ["exalted-arcanist"] = "Exalted Arcanist",
                ["fatemaker"] = "Fatemaker",
                ["fiend-of-blasphemy"] = "Fiend of Blasphemy",
                ["healer"] = "Healer",
                ["hexblade"] = "Hexblade",
                ["hoardstealer"] = "Hoardstealer",
                ["holy-liberator"] = "Holy Liberator",
                ["hunter-of-the-dead"] = "Hunter of the Dead",
                ["jester"] = "Jester",
                ["justice-of-weald-and-woe"] = "Justice of Weald and Woe",
                ["knight-of-the-chalice"] = "Knight of the Chalice",
                ["knight-of-the-middle-circle"] = "Knight of the Middle Circle",
                ["knight-of-the-weave"] = "Knight of the Weave",
                ["magewright"] = "Magewright",
                ["maho-tsukai"] = "Maho-Tsukai",
                ["merchant-prince"] = "Merchant Prince",
                ["mortal-hunter"] = "Mortal Hunter",
                ["nar-demonbinder"] = "Nar Demonbinder",
                ["nentyar-hunter"] = "Nentyar Hunter",
                ["paladin"] = "Paladin",
                ["prime-underdark-guide"] = "Prime Underdark Guide",
                ["ranger"] = "Ranger",
                ["runescarred-berserker"] = "Runescarred Berserker",
                ["savant"] = "Savant",
                ["shade-hunter"] = "Shade Hunter",
                ["shaman"] = "Shaman",
                ["shugenja"] = "Shugenja",
                ["slayer-of-domiel"] = "Slayer of Domiel",
                ["sohei"] = "Sohei",
                ["sorcerer-wizard-0-4"] = "Sorcerer/Wizard",
                ["sorcerer-wizard-5-9"] = "Sorcerer/Wizard",
                ["telflammar-shadowlord"] = "Telflammar Shadowlord",
                ["templar"] = "Templar",
                ["temple-raider-of-olidammara"] = "Temple Raider of Olidammara",
                ["thayan-slaver"] = "Thayan Slaver",
                ["trapsmith"] = "Trapsmith",
                ["urban-druid"] = "Urban Druid",
                ["vassal-of-bahamut"] = "Vassal of Bahamut",
                ["vigilante"] = "Vigilante",
                ["warmage"] = "Warmage",
                ["windrider"] = "Windrider",
                ["witch"] = "Witch",
                ["wu-jen"] = "Wu Jen",
            };

            var canonicalClasses = new HashSet<string>(fileToClass.Values, StringComparer.OrdinalIgnoreCase)
            {
                "Sorcerer",
                "Wizard"
            };

            var prefixRegex = new Regex(@"^(?:Lesser|Greater|Mass|Swift)\s+", RegexOptions.IgnoreCase | RegexOptions.Compiled);
            var levelEntryRegex = new Regex(@"^(.+?)\s+(\d+)(?:\s*\([^)]*\))?$", RegexOptions.Compiled);

            var spellClassLevels = new Dictionary<string, HashSet<(string ClassName, int Level)>>(StringComparer.OrdinalIgnoreCase);
            var violations = new List<string>();

            foreach (string filePath in Directory.GetFiles(spellsDir, "*.md", SearchOption.TopDirectoryOnly))
            {
                string[] lines = File.ReadAllLines(filePath);
                string currentSpell = null;
                bool inLevelList = false;
                foreach (string line in lines)
                {
                    if (line.StartsWith("### ", StringComparison.Ordinal))
                    {
                        inLevelList = false;
                        currentSpell = line.Substring(4).Trim();
                        if (prefixRegex.IsMatch(currentSpell))
                        {
                            violations.Add($"Spell heading '{currentSpell}' in {Path.GetFileName(filePath)} must use comma-inverted form.");
                        }
                        if (!spellClassLevels.ContainsKey(currentSpell))
                        {
                            spellClassLevels[currentSpell] = new HashSet<(string, int)>();
                        }
                    }
                    else if (currentSpell != null && line.StartsWith("- **Level**:", StringComparison.Ordinal))
                    {
                        string levelSpec = line.Substring("- **Level**:".Length).Trim();
                        inLevelList = string.IsNullOrEmpty(levelSpec);
                        ParseLevelSpec(levelSpec);
                    }
                    else if (currentSpell != null && inLevelList && line.StartsWith("  - ", StringComparison.Ordinal))
                    {
                        ParseLevelSpec(line.Substring(4).Trim());
                    }
                    else
                    {
                        inLevelList = false;
                    }

                    void ParseLevelSpec(string levelSpec)
                    {
                        foreach (string rawPart in levelSpec.Split(','))
                        {
                            string part = rawPart.Trim();
                            if (string.IsNullOrEmpty(part))
                            {
                                continue;
                            }

                            Match m = levelEntryRegex.Match(part);
                            if (m.Success)
                            {
                                string className = m.Groups[1].Value.Trim();
                                int level = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                                if (canonicalClasses.Contains(className))
                                {
                                    spellClassLevels[currentSpell].Add((className, level));
                                }
                            }
                        }
                    }
                }
            }

            var listClassLevels = new Dictionary<string, HashSet<(string ClassName, int Level)>>(StringComparer.OrdinalIgnoreCase);
            var levelHeadingRegex = new Regex(@"^#{2,3}\s+(\d+)(?:st|nd|rd|th)?-Level\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
            var linkedItemRegex = new Regex(@"\[\*([^*]+)\*\]\(\.\./spells/[^)]+\)(?:\s*\\?\[([^\]\\]+)\\?\])?", RegexOptions.Compiled);
            var unlinkedItemRegex = new Regex(@"(?<!\[)\*([^*]+)\*(?:\s*\\?\[([^\]\\]+)\\?\])?", RegexOptions.Compiled);
            var wuJenPrefixRegex = new Regex(@"^(?:All|Air|Earth|Fire|Water|Metal|Wood)\s+—\s+", RegexOptions.Compiled);

            foreach (string filePath in Directory.GetFiles(listsDir, "*.md", SearchOption.TopDirectoryOnly))
            {
                string fileName = Path.GetFileName(filePath);
                if (nonClassLists.Contains(fileName))
                {
                    continue;
                }

                string stem = Path.GetFileNameWithoutExtension(fileName);
                Assert.IsTrue(fileToClass.TryGetValue(stem, out string baseClass), $"Unmapped spell list file: {fileName}");

                string[] lines = File.ReadAllLines(filePath);
                int? currentLevel = null;
                bool inShugenjaOrders = false;

                foreach (string rawLine in lines)
                {
                    string s = rawLine.Trim();
                    if (s == "## Shugenja Order Spells")
                    {
                        inShugenjaOrders = true;
                        currentLevel = null;
                        continue;
                    }
                    if (inShugenjaOrders)
                    {
                        continue;
                    }

                    Match mh = levelHeadingRegex.Match(s);
                    if (mh.Success)
                    {
                        currentLevel = int.Parse(mh.Groups[1].Value, CultureInfo.InvariantCulture);
                        continue;
                    }

                    if (currentLevel == null || !s.StartsWith("- ", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string body = Regex.Replace(s.Substring(2).Trim(), @"^\*\*[^*]+\*\*:\s*", string.Empty);

                    string strippedForUnlinked = linkedItemRegex.Replace(body, match =>
                    {
                        ProcessListEntry(match.Groups[1].Value, match.Groups[2].Value, isLinked: true);
                        return string.Empty;
                    });

                    foreach (Match um in unlinkedItemRegex.Matches(strippedForUnlinked))
                    {
                        ProcessListEntry(um.Groups[1].Value, um.Groups[2].Value, isLinked: false);
                    }

                    void ProcessListEntry(string rawName, string tag, bool isLinked)
                    {
                        string name = rawName.Trim();
                        if (baseClass == "Wu Jen")
                        {
                            name = wuJenPrefixRegex.Replace(name, string.Empty).Trim();
                        }

                        if (prefixRegex.IsMatch(name))
                        {
                            violations.Add($"{fileName} ({currentLevel}): '{name}' must use comma-inverted form.");
                        }

                        string targetClass = baseClass;
                        string tagLower = (tag ?? string.Empty).Trim().ToLowerInvariant();
                        if (baseClass == "Sorcerer/Wizard" && tagLower == "sorcerer only")
                        {
                            targetClass = "Sorcerer";
                        }
                        else if (baseClass == "Sorcerer/Wizard" && tagLower == "wizard only")
                        {
                            targetClass = "Wizard";
                        }

                        if (!listClassLevels.TryGetValue(name, out var set))
                        {
                            set = new HashSet<(string, int)>();
                            listClassLevels[name] = set;
                        }
                        set.Add((targetClass, currentLevel.Value));

                        bool existsInSpells = spellClassLevels.TryGetValue(name, out var descSet);
                        if (existsInSpells && !isLinked)
                        {
                            violations.Add($"{fileName} ({currentLevel}): '{name}' exists in spells/ and must be linked.");
                        }
                        if (existsInSpells && !descSet.Contains((targetClass, currentLevel.Value)))
                        {
                            violations.Add($"{fileName} ({currentLevel}): '{name}' missing '{targetClass} {currentLevel.Value}' in spell description.");
                        }
                    }
                }
            }

            foreach (var kvp in spellClassLevels)
            {
                string spellName = kvp.Key;
                listClassLevels.TryGetValue(spellName, out var listSet);
                foreach (var entry in kvp.Value)
                {
                    if (listSet == null || !listSet.Contains(entry))
                    {
                        violations.Add($"spells/ '{spellName}': '{entry.ClassName} {entry.Level}' missing from class spell list.");
                    }
                }
            }

            Assert.AreEqual(
                0,
                violations.Count,
                "Spell lists and spell descriptions must be bidirectionally synchronized:\n" +
                string.Join("\n", violations.Take(50)));
        }

        [TestMethod]
        public void RulesLibraryFiles_DoNotContainUnescapedLiteralBrackets()
        {
            string repoRoot = TestEnvironment.FindRepoRoot();
            string rulesDir = Path.Combine(repoRoot, "docs", "rules");
            Assert.IsTrue(Directory.Exists(rulesDir), $"Expected rules directory at '{rulesDir}'.");

            var inlineCodeRegex = new Regex(@"`[^`]+`", RegexOptions.Compiled);
            var markdownLinkRegex = new Regex(@"!?\[(?:\\.|[^\]\\])*\]\([^)]+\)", RegexOptions.Compiled);
            var alertRegex = new Regex(@"^>\s*\[!(?:NOTE|TIP|IMPORTANT|WARNING|CAUTION)\]", RegexOptions.Compiled);
            var unescapedBracketRegex = new Regex(@"(?<!\\)[\[\]]", RegexOptions.Compiled);

            var violations = new List<string>();
            foreach (string filePath in Directory.GetFiles(rulesDir, "*.md", SearchOption.AllDirectories))
            {
                string rel = filePath.Substring(repoRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string[] lines = File.ReadAllLines(filePath);
                bool inFence = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    string trimmed = line.TrimStart();
                    if (trimmed.StartsWith("```", StringComparison.Ordinal))
                    {
                        inFence = !inFence;
                        continue;
                    }
                    if (inFence)
                    {
                        continue;
                    }

                    string stripped = inlineCodeRegex.Replace(line, string.Empty);
                    stripped = markdownLinkRegex.Replace(stripped, string.Empty);
                    stripped = alertRegex.Replace(stripped, string.Empty);

                    if (unescapedBracketRegex.IsMatch(stripped))
                    {
                        violations.Add($"{rel}:{i + 1}: {line}");
                    }
                }
            }

            Assert.AreEqual(
                0,
                violations.Count,
                "Literal square brackets in docs/rules/ must be escaped as \\[...\\] outside code spans and links:\n" +
                string.Join("\n", violations.Take(50)));
        }
    }
}
