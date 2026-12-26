---
status: accepted
---

# Refresh Available Actions at End Turn and Start Combat

In D&D 3.5e ([action-types.md](../rules/mechanics/action-types.md)), an immediate action used off-turn consumes the character's swift action for their *next* turn (preventing another immediate or swift action until after that turn), and combat begins off-turn with the character flat-footed until the start of their first turn.

We refresh the character's available action allowances (`standard`, `move`, `swift`) at **Start Combat** and **End Turn**—and **not** at **Begin Turn**—while restricting off-turn usage (via advisory highlighting/graying, without hard locks) to immediate actions (when not flat-footed) and not-an-action items. Because `Begin Turn` advances the round and ticks down durations without resetting actions, any off-turn immediate action taken between turns automatically spends the upcoming turn's swift action without needing separate cross-turn debt flags (`ImmediateUsedOffTurn` / `SwiftOwedNextTurn`), and using a swift action on-turn still leaves `End Turn` free to refresh `swift` for the *following* round's off-turn immediate window.
