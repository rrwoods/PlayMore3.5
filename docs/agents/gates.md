# Planning and Pre-commit Gates

Checklists and verification gates enforced before planning, committing code, or marking pull requests ready.

## Gates

Before committing or marking a PR ready:

### 1. Rules provenance gate

Verify rules provenance for any changes touching game mechanics per the Rules Arbitration Invariant (`AGENTS.md` and `docs/agents/rules-template.md`).
- Every modified game rule or `PlayMore35/Resources/*.json` entry must have an authoritative citation in `docs/rules/`.
- Every unit test verifying a game rule must cite the primary source in a comment directly above the test method (`// Source: <Sourcebook Name>, p. <Number>`).

### 2. Scope gate

Audit the diff against the originating issue's **Out of Scope** and **Anti-goals** and `CODING_STANDARDS.md`. Flag any JSON fallback, adapter shim, compatibility layer, or deprecated forwarding constructor as a hard violation.

### 3. Documentation gate

When authoring an `implementation_plan.md` (include under `Proposed Changes`) or before running `git commit`, inspect changes and update repository documentation as appropriate:
- **`docs/rules/`**: When a game rule or content item is arbitrated, replace its Rules Skeleton or add the citation in `docs/rules/mechanics/`, `docs/rules/subsystems/`, or `docs/rules/content/`. Follow the strict non-expressive distillation standard in `docs/agents/rules-template.md` and [ADR-0029](../adr/0029-fair-use-and-non-expressive-rules-distillation.md) (no multi-sentence sourcebook prose; short term-of-art quotes only where exact wording resolves ambiguity). When new mechanics or content entries are added without immediate citation, add an unarbitrated Rules Skeleton per `docs/agents/rules-template.md` and `docs/agents/schemas/` to the matching file. Whenever `docs/rules/` is modified, run `scripts/check-rules-library.ps1` and `scripts/check-lf.ps1`, and verify the diff contains no multi-sentence sourcebook prose during `/code-review`.
- **`README.md`**: When user-facing features, dashboard workflows, status matrix, or setup instructions change.
- **`ROADMAP.md`**: Check `ROADMAP.md` both during planning (to identify affected items early) and before **every** `git commit` (against the diff):
  - Delete completed items and completed sub-bullets (and remove any `###` heading once all its sub-bullets are done) rather than marking them as completed in the text.
  - Narrow or rewrite partially completed items, prerequisites, or priority/scope notes to reflect what remains or what changed.
  - Ask the user only if it is genuinely ambiguous whether a roadmap item is satisfied.
  - Stage and commit `ROADMAP.md` in the **same commit** as the corresponding change.
- **`GLOSSARY.md`**: When project/engine domain language or architectural concepts are introduced, modified, or retired (keep specific 3.5e rules and game content in `docs/rules/`, never `GLOSSARY.md`).
- **`VISION.md`**: When product destination, architectural invariants, capabilities, or anti-goals shift.

### 4. Prototype promotion gate

When promoting code from a prototype, specify exclusively the chosen design in tickets and specifications. Upstream descriptions and context pointers present only the selected variant so the agent works against a single definitive architecture.
- **Preserve the accepted prototype reference**: Attach a rendered screenshot of the accepted prototype (or preserve the `prototype/<name>` branch/commit pointer for the chosen variant) in the parent spec issue before deleting the prototype from the working tree, so implementers and reviewers can verify visual layout, spacing, and hierarchy directly.

### 5. Dead code audit gate

When completing tickets that refactor, deprecate, or wire up features, run `dotnet run --project tools/DeadCodeScanner` to inspect reachability (see `docs/agents/dead-code.md`).
- **Audit for accidental orphans**: Verify the diff did not inadvertently strand production helpers or introduce new disconnected zombie islands.
- **Surface findings for human review**: Present any newly discovered unreachable code as an advisory finding for human arbitration, keeping discovery separate from code modification.
