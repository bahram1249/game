# Items

Items are data-driven with stats, passive/active, price and build components.
See `content/schemas/item.schema.json` and `content/examples/item_*.json`.

## Example items

- `item_warblade` — attack: +35 attack, +0.15 attack speed (1300 gold)
- `item_aegis` — defense: +350 health, +40 armor (1800 gold)
- `item_speed_boots` — movement: +0.8 move speed (900 gold)
- `item_ember_staff` — magic: +80 ability power, +5 mana regen (2200 gold)

## Client handling (Phase 3)

`MatchController` owns the economy: gold, inventory (max 6), `buy_item` (checks
price), `sell_item` (refunds `sellPrice`). On inventory change the hero's stats are
recomputed from base + all owned item `stats`. Shop UI is opened with **B**.
