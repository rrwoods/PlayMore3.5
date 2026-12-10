# 6-Field Maneuver Reference Schema

Martial maneuvers and stances in `docs/rules/content/maneuvers/` follow a dedicated 6-field reference entry:

```markdown
### <Name>
- **Source**: *Tome of Battle*, p. <Page>
- **Type**: <Strike | Boost | Counter | Stance | Other> [<Descriptor>]
- **Level**: <Class> <Level>
- **Initiation Action**: <Action>
- **Prerequisites**: <Prerequisites>
- **Mechanics**: <Range, target, duration, and mechanical gameplay rules text>
```

Field specifications:
- **Source**: Primary source citation (*Tome of Battle*, page number).
- **Type**: Maneuver type in parentheses, and optional descriptor in square brackets.
- **Level**: Initiator class or classes and level (e.g. `Crusader 1, Warblade 1`).
- **Initiation Action**: Action economy cost (e.g. `1 standard action`, `1 swift action`, `1 immediate action`).
- **Prerequisites**: Minimum maneuvers known or prerequisite conditions (e.g. `None`, `1 Desert Wind maneuver`).
- **Mechanics**: Range, target, duration, and mechanical gameplay rules text are integrated directly into `Mechanics`. Narrative flavor text is strictly excluded to keep entries concise and within file length caps.
