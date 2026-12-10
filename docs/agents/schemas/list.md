# Element List Reference Schema

Spell lists (`docs/rules/content/spell-lists/`), power lists (`docs/rules/content/power-lists/`), soulmeld lists (`docs/rules/content/soulmeld-lists/`), and invocation lists (`docs/rules/content/invocation-lists/`) follow this structured reference format:

```markdown
# <Class / Discipline / List Name>

- **Source**: *<Sourcebook>*, p. <Page>

## <Level / Grade / Tier>
- [<Element Name>](../<catalog-dir>/<volume>.md#<anchor>) — <1-line mechanical summary if printed on the source list>
```

Keep list entries strictly limited to membership and level/tier assignment; full mechanics belong in the target element's catalog entry (`spells/`, `powers/`, `soulmelds/`).
