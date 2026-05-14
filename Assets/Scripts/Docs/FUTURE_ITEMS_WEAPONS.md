# Future Items & Weapons

Ideas for roguelike items, weapon upgrades, and passive bonuses to implement later.
Each entry notes the hook or stat it would plug into.

---

## Projectile Modifiers

### Bouncing Bolts
**Type:** Passive Item
**Description:** Blaster bolts chain to the next nearest enemy after each kill instead of disappearing.
**Implementation hook:** `PlayerProjectile.bounces` — grant +1 (or more) at item pickup. The re-targeting logic (`FindNextTarget()`) is already wired in; the bolt just needs a non-zero bounce count.
**Stacking:** Each copy of the item adds +1 bounce (e.g. 3 copies = 3 chains per shot).

---

## Weapon Ideas

*(add future weapon concepts here)*

---

## Passive Stat Items

*(add future stat-boosting items here — damage, speed, attack speed, health, etc.)*

---

## Active Items

*(add future active/triggered items here)*
