# Tesseracts (Dungeon Geometry Mechanics)

- **Source**: *Dragon Compendium*, pp. 162–166

## Structure & Topology

- **Rooms**: A 4-dimensional hypercube dungeon consists of 8 cubical rooms: Central (C), East (E), South (S), West (W), North (N), Frame (F), Upper (U), and Lower (L).
- **Adjacency**:
  - Central (C) borders E, S, W, N, U, and L.
  - E, S, W, N each border C, their two adjacent cardinal rooms, U (ceiling), L (floor), and F (outer wall).
  - Frame (F) borders E, N, W, S, U, and L.
- **Floors & Doors**: Each cube has 6 faces, yielding 48 distinct floor surfaces (8 × 6) and 288 door-and-orientation possibilities (48 doors × 6 orientations).

## Activation & Gravity

- **Activation**: Entering room C does not activate the tesseract while any door remains open. Once all four cardinal doors are closed simultaneously, all doors thereafter lead into the connected tesseract rooms.
- **Personal Gravity**: Gravity is a property of each creature and its possessions. "Down" is the direction a creature's feet point upon entering; passing through a door preserves that gravity vector into the next room.
- **Mixed Orientations**:
  - Two creatures in the same cubical room can have different "floors" (e.g., one standing on the floor, another on a wall or ceiling).
  - Objects and possessions retain their own gravity orientation until brought out of the tesseract or approached by a creature sharing that orientation. A weapon or item picked up from a different gravity orientation is pulled sideways relative to the new holder.
  - Objects from an opposing ceiling orientation can be pulled down if lighter than the creature holding them, acting as upward-pulling counterweights.

## Escape

- Exiting requires *knock*, *teleport*, *wish*, divine intervention, or a designated key item (such as a ring, bracelet, or helm) used when exiting a specific door in a specific orientation.
