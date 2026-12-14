# AutoPlay Co-pilot (`autoplay_copilot.wasm`)

A clean-room, faction-agnostic player co-pilot client module (`vera:client@1.0`, RFC 0001 0.6.7) for VERA20k, inspired by community AutoPlay work (`@HaoJun0823`).

Unlike a bot (`Bots/*.wasm`), a player co-pilot runs locally on the player's own machine in the isolated `Source::Player` UI slot (`Copilots/*.wasm`) and assists a human player through standard player orders (`client_send_order`) whenever the match enables **Allow automation** (`AutomationAllowed`).

## What it does

- **Compact overlay HUD & hotkey:** Adds a small top-left toggle strip (`AutoPlay: ON / OFF / LOCKED`, plus independent `Eco`, `Def`, and `Army` switches) and registers `Ctrl+Shift+A` to toggle the co-pilot on or off. Preferences persist across matches in the co-pilot's isolated `Storage`.
- **Room-switch aware:** Checks global `AutomationAllowed` every cycle. When a match or online room leaves automation off, the HUD displays `AutoPlay: LOCKED` and issues zero orders.
- **Hands off manual control (RFC 0.6.4):**
  - Any unit assigned to a player control group (`Prop::ControlGroup >= 0`) is strictly reserved for the player.
  - Any unit that receives a manual `Commanded` event (`CommandIssuer::Player`) is left alone for 30 seconds before the co-pilot will touch it again.
- **Dynamic rules discovery (RFC 0.6.6):** Inspects buildable types via `client::find_page` (`Buildable=1`) and `client::rules_get`, adapting automatically to Allies, Soviet, Yuri, and custom mods without hardcoded unit names.
- **Budget & rate-limit friendly (RFC 0.6.3):** Caps automated orders per cycle, throttles work via `client::budget_left()`, blacklists refused building cells from `OrderRefused` (`CannotPlace`), and backs off cleanly on `RateLimited`.

## Build

```sh
rustup target add wasm32-unknown-unknown
cd examples/rust/autoplay-copilot
cargo build --release
```

Copy `target/wasm32-unknown-unknown/release/autoplay_copilot.wasm` into your `<VERA settings dir>/Copilots/` directory (beside `VERA.INI` and `Bots/`), pick it under **Options → Extensions → Co-pilot**, and enable **Allow automation** in Skirmish Game Options, Options → Gameplay / Extensions, or a consenting Multiplayer room's Game Options.
