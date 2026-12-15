# AutoPlay Bot (`autoplay_bot.wasm`)

A clean-room, faction-agnostic WebAssembly bot module (`vera:sim@1.0`) for VERA20k's `Bots/` folder, inspired by community AutoPlay work (`@HaoJun0823`).

## What it does

- **Zero hardcoded unit names:** discovers every buildable building, refinery, harvester, barracks, war factory, radar, battle lab, defense, superweapon, infantry, vehicle, and aircraft dynamically through `Find::types` (`Buildable=1`) and `Rules::get`. Works across Allies, Soviet, Yuri, and mods.
- **Full macro loop:** MCV deploy (with blocked-site retry), power margin upkeep, refinery + harvester economy, idle harvester recovery, tech progression, valid `Placeable=1` building placement with refusal blacklisting, auto-repair on damaged buildings, base defenses, balanced army production, defense rally, attack waves, and superweapons.
- **Engine-side micro routines (RFC 0.6.5):** attaches `Retreat` on low-HP vehicles, `Kite` on ranged/fragile units, `AirSplit` on combat aircraft, and `SpyApproach` on spies/engineers.
- **Budget-safe (RFC 0.6.3):** checks `budget_left()` before each phase so it stays well inside the per-frame operation budget even in large late-game battles.

## Build & Install

```bash
cd examples/rust/autoplay-bot
cargo build --release
cp target/wasm32-unknown-unknown/release/autoplay_bot.wasm "<VERA settings dir>/Bots/autoplay_bot.wasm"
```

Then seat `autoplay_bot.wasm` on any computer slot in Skirmish!
