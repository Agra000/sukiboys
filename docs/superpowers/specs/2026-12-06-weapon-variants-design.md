# Weapon Variants — Design (approved)

## Intent
Widen the weapon pool: special variants of each weapon category, using unused sprites from the Weapons Asset 16x16 pack. Bots can loot and use them too.

## Variants (approved)
| Variant | Base | Sprite | Special |
|---|---|---|---|
| Poison Sword | Sword | 018 (green tint in code) | none yet (poison effect comes later) |
| Double Striker | Sword | 005 | hits twice, 0.15 s apart, 16 dmg each |
| Guarding Sword | Sword | 078 | arrows from within 60° of facing, while not swinging, are knocked away; 24 dmg |
| Long Spear | Spear | 089 | reach 2.5 → 3.6, attacks 50% slower |
| Draupnir ★ | Spear | 074 | thrown (9 tiles, first enemy), reappears in hand 0.6 s after it lands; no arrows; bots use it like a bow |
| Dragon Fang | Spear | 070 | 50% chance to stun 1 s |
| Dark Blade ★ | Longsword | 012 | target takes storm damage for 1.5 s |
| Hunger Blade | Longsword | 015 | each hit drains 15 hunger |
| Blade of the Beast | Longsword | 080 | +50% swing rate per kill while holding it, up to 3 stacks; resets on death |
| Katniss Bow ★ | Bow | 114 | arrows curve toward the nearest enemy ahead |
| Burst Bow | Bow | 119 | 3 arrows in a fan for 1 arrow, 15 dmg each, reload 60% slower |
| Long Bow | Bow | 108 | arrows 2× faster, +40% damage, reload 50% slower |
| Shatter ★ | Mace | 058 | 40% chance to stun 1 s |

All maces: slam radius 1.6 → 2.0. ★ legendary (existing legendary odds, raised by Lady Luck).

**Stun:** 1 s, can't move or attack, "Stunned!" popup.
**Drops:** when a chest rolls a normal weapon that has variants, 35% of the time it's one of them.

## Approaches
- **Special abilities as settings on WeaponData, handled by CombatController/Projectile (picked).** Matches the existing shared-weapon pattern; per-holder state (kill stacks, thrown spear) lives on the holder.
- Subclass per weapon: rejected, weapons are shared ScriptableObject instances built by factories.

## Non-goals
Poison effect, new rarity tier/glow for variants, variant-specific animations.
