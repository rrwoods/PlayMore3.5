# Implied Rules Formalization & Authoring

An **Implied Rule** (see `GLOSSARY.md` and ADR-0020) is a systemic 3.5e game principle or constraint not explicitly codified in a single operative passage of the core rulebooks, but whose existence is logically presupposed by explicit rules, exceptions, or consequences.

## 1. Evidentiary standard & boundaries
- **Presuppositional Proof**: Candidate implied rules must be supported by primary source text whose printed rules only make sense if the unwritten rule is true.
  - *Standard threshold*: At least two distinct primary source citations (or one primary citation plus an official errata/FAQ gloss) demonstrating consequences of the rule.
  - *Acceptable temporary state*: A single primary source rule explicitly carving out an exception from an unwritten general rule ("Unlike normal, you can...").
- **Table Fiat Boundary**: Unwritten rules lacking textual presupposition in primary sources are classified as **Table Fiat** or **House Rules** per ADR-0001, not Implied Rules.

## 2. Inlining format & siting
- **Deepen before splitting**: Per ADR-0020, inline implied rules directly into the relevant domain mechanics file (`docs/rules/mechanics/` or `docs/rules/subsystems/`) alongside related written rules, avoiding siloed directories or registries.
- **Natural formatting**: Format implied rules to look **just like any other rule**, maintaining the paragraph or bullet style of the surrounding section, with a parenthetical citation to supporting sources:
  `- A character cannot wield a two-handed weapon in one hand without a specialized ability or feature (implied by *Player's Handbook*, p. 113, and *Complete Warrior*, p. 158).`

## 3. Creation & arbitration workflow
1. **Discovery**: Identify an unwritten premise or talked-around consequence during planning, issue drafting, rules extraction, or rules distillation.
2. **Evidence Supply (Human Arbiter)**: The human maintainer supplies the supporting primary source citations and quotes demonstrating where the sourcebooks presuppose the rule.
3. **Draft Formulation (Agent)**: Draft the inlined rule formulation in tabletop language, matching the section's format and attaching the parenthetical citations.
4. **Arbitration Gate (Human Arbiter)**: The human maintainer reviews and approves or refines the formulation. Once approved and written to `docs/rules/`, it functions as an **Environmental Fact**.
5. **Write-Back & Implementation**: Commit the approved text to `docs/rules/`, then implement code and tests test-first.

## 4. Code and test citation syntax
Unit tests verifying an implied rule cite the rule title/topic and the rules library section anchor:
```csharp
// Source: Implied Rule: Two-Handed Weapons in One Hand (see docs/rules/mechanics/combat.md#wielding-weapons)
```

## 5. Reversal accounting & evolution
Because unwritten rules rely on human interpretation of scattered consequences, maintainer understanding may evolve:
- **In-place updates**: Directly update or remove the inlined rule in `docs/rules/`, and refactor affected tests/code in the same commit.
- **Reversal Accounting**: Document what was flawed in the prior reasoning in the git commit and PR description.
- **Table Fiat Transition**: If an implied rule is determined not to be an implied core rule but the maintainer wishes to retain it as a table preference, recategorize it as Table Fiat / House Rule per ADR-0001.

## 6. Engine modeling
Model implied rules as standard core mechanics in the C# engine without special runtime tags or speculative toggle plumbing.
