# Stormwrack: Voyages, Wind, Weather & Storms

## Daily Voyage Procedure
- **Source**: *Stormwrack*, p. 22
- Each day of a voyage, resolve four checks in order: weather, navigation, encounters, and the day's progress (plus Survival checks and supply tracking if provisions are short).

## Wind and Weather

### Random Weather, Wind, and Precipitation
- **Source**: *Stormwrack*, p. 22
- Roll d% on **Table 1–1** using the current climate column; rolled conditions persist without change for **1d6 days**. See [weather effects](weather.md#weather).

| Cold (1) | Temperate (2) | Warm (3) | Temperature | Wind | Precip. |
| :---: | :---: | :---: | :--- | :--- | :--- |
| — | — | 01–03 | Severe heat | Fair | Clear |
| — | — | 04–05 | Severe heat | Varies | Clear |
| — | 01–02 | 06–14 | Hot | Fair | Clear |
| — | 03 | 15–19 | Hot | Fair | Rain |
| — | 04–05 | 20–25 | Hot | Varies | Clear |
| 01–03 | 06–15 | 26–50 | Warm | Fair | Clear |
| 04 | 16–19 | 51–65 | Warm | Fair | Rain |
| 05–07 | 20–29 | 66–70 | Warm | Varies | Clear |
| 08 | 30–32 | 71–76 | Warm | Varies | Rain |
| 09 | 33–35 | 77–80 | Warm | Storm | Rain |
| 10–17 | 36–59 | 81–87 | Moderate | Fair | Clear |
| 18–21 | 60–63 | 88–89 | Moderate | Fair | Fog |
| 22–24 | 64–70 | 90–91 | Moderate | Fair | Rain |
| 25–30 | 71–80 | 92–96 | Moderate | Varies | Clear |
| 31–32 | 81–83 | 97–98 | Moderate | Varies | Rain |
| 33–34 | 84–85 | 99–100 | Moderate | Storm | Rain |
| 35–57 | 86–91 | — | Cold | Fair | Clear |
| 58–62 | 92–93 | — | Cold | Fair | Fog |
| 63–66 | 94 | — | Cold | Fair | Snow |
| 67–82 | 95–98 | — | Cold | Varies | Clear |
| 83–86 | 99 | — | Cold | Varies | Snow |
| 87–89 | 100 | — | Cold | Storm | Snow |
| 90–94 | — | — | Severe cold | Fair | Clear |
| 95–98 | — | — | Severe cold | Varies | Clear |
| 99–100 | — | — | Severe cold | Storm | Clear |

- *(1) Cold climate in summer uses Temperate column. (2) Temperate climate in winter uses Cold column; in summer uses Warm column. (3) Warm climate in winter uses Temperate column.*

### Wind Strength & Sailing Speed
- **Source**: *Stormwrack*, pp. 22–23
- Roll d% on **Table 1–2** using the Wind category from Table 1–1. Wind categories correspond to the [Wind Effects Table](weather.md#wind-effects-table).

| Fair | Varies | Storm | Strength | Sailing Speed |
| :---: | :---: | :---: | :--- | :---: |
| 01–10 | — | — | None | — |
| 11–65 | 01–20 | — | Light | ×1 |
| 66–90 | 21–65 | — | Moderate | ×2 |
| 91–99 | 66–85 | 01–10 | Strong | ×3 |
| 100 | 86–98 | 11–50 | Severe (heavy) | ×3 (1) |
| — | 99–100 | 51–90 | Windstorm (gale) | ×3 (2) |
| — | — | 91–99 | Hurricane | Driven |
| — | — | 100 | Dire gale | Driven |

- *(1) Requires DC 20 Profession (sailor) check to sail or row; otherwise, driven.*
- *(2) Requires DC 30 Profession (sailor) check to sail or row; otherwise, driven.*
- **Becalmed / Derelict**: In no wind, a sailing ship is becalmed and drifts at the [speed of the current](maritime-hazards.md#currents-and-streams). A ship that loses its sails becomes a derelict drifting with currents.
- **Driven**: A driven ship cannot sail or row and is pushed directly downwind at a speed in feet per round equal to **2 × wind speed in mph** (e.g., 90 mph = 180 ft./round or 18 mph).
- **Sailing into the Wind**: A sailing ship cannot sail directly into the wind. Sailing within one point of the wind (e.g., northeast into a north wind) halves the ship's speed for the current wind strength.

### Wind Direction
- **Source**: *Stormwrack*, p. 23
- Wind direction is the direction from which the wind blows (e.g., a north wind blows toward the south).

| d% | Wind Direction |
| :---: | :--- |
| 01–60 | Prevailing |
| 61–65 | North |
| 66–70 | Northeast |
| 71–75 | East |
| 76–80 | Southeast |
| 81–85 | South |
| 86–90 | Southwest |
| 91–95 | West |
| 96–100 | Northwest |

## Storms
- **Source**: *Stormwrack*, p. 23
- Check for foundering once per day in heavy weather (unless noted otherwise) using a Profession (sailor) check by the captain or master modified by the ship's seaworthiness modifier. On a failure, the ship founders.

| Wind Strength | Huge or Smaller | Gargantuan | Colossal | Foundering DC |
| :--- | :--- | :--- | :--- | :---: |
| Strong | Rolls or wash | None | None | 5 |
| Severe (heavy) | Rolls and wash | Rolls or wash | None | 10 |
| Windstorm (gale) | Rolls and wash (1) | Rolls and wash | Rolls or wash | 15 |
| Hurricane | Capsize and wash (1) | Rolls and wash (1) | Rolls and wash | 20 |
| Dire Gale | Capsize and wash (2) | Capsize and wash (1) | Rolls and wash (1) | 28 |

- *(1) Check for foundering once per hour instead of once per day. (2) Check for foundering once per minute.*
- **Rolls or Wash**: Takes [green water](maritime-terrain.md#ships-deck) over bow/stern if pointed straight into or away from the wind; otherwise takes [heavy rolls](maritime-terrain.md#ships-deck).
- **Rolls and Wash**: Takes both heavy rolls and green water regardless of heading.
- **Capsize and Wash**: Takes both heavy rolls and green water regardless of heading; if pointed in any direction other than straight into or away from the wind, must make a capsizing check (foundering check, DC 20, +1 per previous capsizing check) once per round.

## Navigation & Lost at Sea
- **Source**: *Stormwrack*, p. 24
- **Setting Out**: Make a secret [Knowledge (geography) course-setting check](maritime-skills.md#knowledge-geography--navigation) when starting a voyage with a destination.
- **Daily Piloting**: Make a [Knowledge (geography) piloting check](maritime-skills.md#knowledge-geography--navigation) each day. Failing once fails to establish position for the day; a ship becomes **lost** only after failing **3 consecutive days** of piloting checks.
- **Lost at Sea**: Works as [getting lost](wilderness-and-urban.md#1-getting-lost-p-86), checked once per day (once per hour in mazelike river deltas). Once lost, a ship moves randomly. Recognizing you are lost requires a daily Knowledge (geography) check (DC 20, –1 per day of random travel). Setting a new course after realizing you are lost requires a new course-setting check (apply unknown/guessed starting point modifiers if storm-driven or unable to gauge travel).

## Encounters
- **Source**: *Stormwrack*, p. 24
- Roll either per hour (short voyages) or per day (long voyages), not both:

| Terrain | Definition | Per Hour | Per Day |
| :--- | :--- | :---: | :---: |
| Coastal waters | Within 50 miles of shore | 4% | 28% |
| Open ocean | More than 50 miles from shore | 1% | 8% |
| Well-traveled waters | Within 20 miles of settled lands | 8% | 49% |

## The Day's Progress
- **Source**: *Stormwrack*, p. 24
- **Hourly Distance**: `Speed in ft./round ÷ 10` nautical miles per hour (e.g., 30 ft./round = 3 knots = 3 nautical miles/hour).
- **Daily Distance (Daytime Sailing)**: `Speed in ft./round` nautical miles per day (assumes stopping for the night).
- **Daily Distance (24-Hour Sailing)**: `2 × Speed in ft./round` nautical miles per day.
