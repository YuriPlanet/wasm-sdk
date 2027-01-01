# Auto Commander (AutoPlay Co-pilot)

Auto Commander helps you play your own side in offline Skirmish. It is a
player co-pilot inspired by the community AutoPlay work of @HaoJun0823.
The separate [AutoPlay Bot](../autoplay-bot) plays a computer seat.

## Using the co-pilot

1. In **Options → Mods → Get Mods**, download **Auto Commander** when available.
2. Pick the co-pilot and enable **Allow Automation**. In 0.5.4 both settings
   are in Skirmish. On newer builds you can also use **Options → Extensions**.
   This permission allows other client modules in the match to issue orders too.
3. Start Skirmish. Click **Settings** above the lower-left command bar to choose tasks, then
   **Close** to hide the panel. Click **Auto Commander** to start or stop.

Each match starts with Auto Commander off. The individual task choices carry
over when storage is available. Turning it off stops new orders. The game
can still finish orders already given.

| Task | What it does |
| --- | --- |
| Build Base | Deploys the MCV, expands the base, manages miners, and repairs damaged buildings. |
| Train Army | Trains infantry and builds vehicles and aircraft. |
| Fight & Attack | Sends idle units to defend or attack visible enemies. |
| Superweapons | Fires ready offensive superweapons at visible enemy structures. |

Selected units and units in a control group stay under your control. Deselect
your MCV if you want the co-pilot to deploy it. A manual order also
reserves the unit for 450 simulation frames. The co-pilot uses ordinary
player orders and only the information the game makes available to you.

## Building and checking the example

From the SDK root, with Rust and Node.js installed, run

```sh
rustup target add wasm32-unknown-unknown
cd examples/rust/autoplay-copilot
cargo build --locked --release
node test-controls.mjs
```

The test runs the compiled module with a small host that checks the overlay,
task preferences and automation switch. To check gameplay, copy
`target/wasm32-unknown-unknown/release/autoplay_copilot.wasm` into
`Copilots/` beside `VERA.INI`, select it, and play Skirmish.

To test stopping, switch off Auto Commander while a building is under
construction. When it finishes, it should stay ready for you to place.
Switching back on with **Build Base** enabled lets the co-pilot place it.
