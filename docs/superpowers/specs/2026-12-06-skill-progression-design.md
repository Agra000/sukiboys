# Skill Progression — Design (short)

## Intent
Matches pay out skill points; points buy permanent player stat upgrades. First piece of the progression update the title screen was built toward. Very simple.

## Decided (approved by the user)
- **Points per match:** 1 per kill, plus a placement bonus: win 3, top 3 → 2, top half → 1.
- **Spending:** 6 skills, levels 1–5, 1 point per level (30 points to max).
  - Saturation: hunger drains 8% slower per level.
  - Max Health: +10 per level.
  - Lady Luck: forest chest weapon chance +5%/lv (30% base), legendary weapon chance +2%/lv (8% base), forest food rolls shift toward apples and meat.
  - Utility Belt: +1 inventory slot per level (5 → 10; keys 6–9 and 0 select the new slots).
  - Swift Feet: +4% move speed per level.
  - Brawler: +5% melee damage per level.
- Upgrades apply to the player only; bots stay at base stats.
- Saved between launches (PlayerPrefs).
- **Window:** over the title shaft's machinery wall tiling. One row per skill: icon, name, line of text, five pips, "+" button. Unspent points at the top. Open with **U** on the title screen or the Game Over screen; U or Esc closes it. Keys 1–6 also buy. Game Over shows the points just earned.
- **Icons:** OwlishMedia "RPG UI Icons" (CC0), unmodified: mouth, Heal, charm, pouch, boots, knuckle-duster.

## Approaches
- **Window over the current scene (picked):** an overlay canvas, like the title screen. No scene changes.
- Separate menu scene: deferred until there is a real main menu.

## Non-goals
Respec/refunds, skill prerequisites, bot upgrades, showing the placement number.

## My calls
- Upgrades bought on the title screen apply at once (the match hasn't started); bought on Game Over, they apply from the next match.
- In EditMode (tests, editor tools) progression reads as a blank profile and never touches PlayerPrefs, so a saved profile can't change existing tests.
