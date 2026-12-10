# Dragonlance Aerial Combat Mechanics

- **Source**: *Dragonlance Campaign Setting*, pp. 242–249

## Scale & Initiative (p. 242)
- **Normal Scale** (5-ft. squares): Used indoors or when fly speeds are <= 60 ft.
- **Chase Scale** (30-ft. squares): Used in open areas for fast fliers. Most fliers occupy 1 square; multiple fliers can share a square (considered 10 ft. apart for range), except at most one Colossal creature per square. Chase scale speed = `floor(fly speed / 30)` squares.
- **Initiative**: Mounted riders and passengers roll initiative normally; the mount acts on the rider's initiative. Mounting mid-combat (move action) causes the mount to delay until the rider's next turn.

## Takeoff, Landing, Heading & Blind Spot (pp. 242–243)
- **Takeoff**: Move action (free action with perfect maneuverability) to gain altitude equal to creature's space (altitude band 1 in chase scale). Optional Jump check (no running start penalty; uses better of land or fly speed) adds `+5 ft.` per 20 DC above 0 (DC 20 = space, DC 40 = space + 5 ft., etc.).
- **Landing**: Free action if altitude <= space. If higher, must slow to stall speed (move action) and use a second move action to land safely, or crash-land taking falling damage from starting height.
- **Blind Spot**: Airborne fliers (except perfect/good maneuverability or all-round vision) have a blind spot directly behind them equal to their space (1 square opposite heading in chase scale): no line of sight, no melee threat/attacks (except tail attacks), and no line breath weapons (cone breath weapons can affect it). Riders do not have a blind spot.

## Speed Status & Maneuvers (Tables 8-1 & 8-2, pp. 243–246)
At the start of its turn, declare speed status:
- **Freefall** (<= 5 ft.): Drops 600 ft. (3 altitude bands in chase scale); any standard or full-round action allowed.
- **Hover** (<= 1/4 fly speed, max 30 ft.): Requires good/perfect maneuverability or Hover feat; move action to maintain, standard action allowed (no wing attacks); grants perfect maneuverability while hovering. Shifting to/from hover is a move action.
- **Stall** (< 1/2 fly speed; good/perfect become slow instead): Single move action + standard action; drops 150 ft. (1 altitude band) at end of turn and enters freefall next turn unless landing safely.
- **Slow** (1/2 to 1× fly speed): Single move action + standard action.
- **Fast** (1× to 2× fly speed): Two move actions, Charge, or Dive Attack.
- **All-out** (> 2× to 4× fly speed): Run action only; no other actions.

### Maneuver Limits (Normal Scale: max maneuvers / turn increment)
- **Perfect**: Unlimited (all-out: 2 / 60 ft.).
- **Good**: Stall 4/10 ft., Slow 8/5 ft., Fast 4/10 ft., All-out 1/60 ft.
- **Average**: Stall 2/10 ft., Slow 6/5 ft., Fast 3/10 ft., All-out 1/60 ft.
- **Poor**: Stall 2/10 ft., Slow 6/10 ft., Fast 3/20 ft., All-out 0.
- **Clumsy**: Stall 1/10 ft., Slow 4/10 ft., Fast 2/20 ft., All-out 0.

### Simple & Advanced Maneuvers (pp. 245–246)
- **Simple** (free actions during movement, no check): 45-Degree Turn (1 square cost), Sideslip (1 forward + 1 side, 3 squares cost), Climb (+1 sq altitude, 2 squares cost, ignores turn increment), Dive (1–2 forward, –1 sq altitude, 1 square cost, ignores turn increment).
- **Advanced** (costs 2 maneuvers; requires Flying check = `Dex check` or `rider's Ride check`, modified by Perfect +4, Good +2, Poor –2, Clumsy –4; Fast –2, All-out –4, Stall –4; failing prevents further advanced maneuvers except Recover):
  - *Airbrake* (DC 15): Move < 1/2 fly speed while keeping slow status for 1 round.
  - *Dive Attack* (DC 10): Move up to 2× fly speed, drop >= 20 ft. (1 band), claw attack for double damage.
  - *Flyby Attack* (DC 20): Interrupt move for standard action (auto-succeeds with Flyby Attack feat).
  - *Hard Turn* (DC 15): 90-degree turn (2 squares cost; 45-degree turn on fail).
  - *Overturn* (DC 10/20/30): Reduce turn increment by 5/10/15 ft. (1 band in chase) at +1/+2/+3 squares cost.
  - *Ram* (DC 15, chase scale): Enter target's square to collide.
  - *Recover* (DC 5): Exit freefall/stall at start of turn.
  - *Swoop Attack* (DC 20): Combines Dive Attack + Flyby Attack.
  - *Wingover* (DC 10/15/20 for 90°/135°/180°): Lose 20 ft. (1 band), pay 2 squares (auto-succeeds with Wingover feat; stalls on fail).

## Altitude, Combat & Collisions (pp. 247–249)
- **Slant Range**: `longer distance + 1/2 shorter distance` (horizontal vs. vertical). Chase scale bands 0–6: band diff 0–1 (+0 ft.), 2 (+100 ft.), 3 (+200 ft.), 4 (+400 ft.), 5 (+800 ft.).
- **Climbing/Diving**: Descending 5 ft. halves cost of next 2 squares; climbing 5 ft. doubles cost of next square (except perfect).
- **Aerial Hide/Bluff**: Hide in difficult terrain (+8 size bonus from terrain); Bluff vs. Sense Motive imposes –5 on pursuer's Flying check.
- **Mounted Combat**: Riding is a move action (no full-round actions for riders). Small/Medium riders on Huge+ mounts do not threaten adjacent squares without reach weapons. Riders have total cover from foes directly beneath the mount (and vice versa).
- **Collisions**: Target gets DC 15 Reflex save for half. Base dice by smallest size (Tiny 1, Small 2, Medium 4, Large 8, Huge 12, Gargantuan 16, Colossal 20) × die type by highest speed (0–60 ft. d2, 60–120 d4, 120–240 d8, 240–480 d12). Multiplier: stationary ×1, head-on/45° ×2, perpendicular ×1, rear/45° ×1/2. Riders/passengers take 1/2 mount's collision damage (Ref DC 15 half).
