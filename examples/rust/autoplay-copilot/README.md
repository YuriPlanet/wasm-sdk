# Auto Commander (AutoPlay Co-pilot)

Auto Commander helps you play your own side in offline Skirmish. It is a
player co-pilot inspired by the community AutoPlay work of @HaoJun0823.
The separate [AutoPlay Bot](../autoplay-bot) plays a computer seat.

## Using the co-pilot

1. In **Options → Mods → Get Mods**, download **Auto Commander**.
2. If the game asks whether to use it, **Yes** selects it and enables
   **Allow Automation**. You can change both in **Options → Extensions**.
   On 0.5.4, select it and enable **Allow Automation** in **Skirmish → Co-pilot**.
   This permission lets other client modules in the match give orders too.
3. In Skirmish, click **Auto Commander** above the lower-left command bar
   to start or stop. Use **Settings** to pick individual tasks and **Close**
   to put those switches away.

Each match starts with Auto Commander off. The individual task choices carry
over when storage is available. Turning off the last task stops Auto
Commander. With no tasks enabled, clicking **Auto Commander** opens
**Settings**. Choose a task, then click **Auto Commander** to start.

Stopping prevents new orders. The game can still finish orders already given.

| Task | What it does |
| --- | --- |
| Build Base | Deploys the MCV, expands the base, manages miners, and repairs damaged buildings. |
| Train Army | Trains infantry and builds vehicles and aircraft. |
| Fight & Attack | Sends idle units to defend or attack visible enemies. |
| Superweapons | Targets visible enemy buildings, or visible enemy infantry with the Genetic Mutator. |

Selected units and units in a control group stay under your control. Deselect
your MCV if you want the co-pilot to deploy it. A manual order also
reserves the unit for 450 simulation frames. If you stop repairing a
building, Auto Commander leaves the wrench alone until the building reaches
full health. It uses ordinary player orders and only the information the
game makes available to you.

## Building and checking the example

From the SDK root, with Rust and Node.js installed, run

```sh
rustup target add wasm32-unknown-unknown
cd examples/rust/autoplay-copilot
cargo build --locked --release
node test-controls.mjs
```

The test runs the compiled module with a small host that checks the overlay,
task preferences, player control of selected units, repair retries and targeting.
To check gameplay, copy
`target/wasm32-unknown-unknown/release/autoplay_copilot.wasm` into
`Copilots/` beside `VERA.INI`, select it, and play Skirmish.

To test stopping, switch off Auto Commander while a building is under
construction. When it finishes, it should stay ready for you to place.
Switching back on with **Build Base** enabled lets the co-pilot place it.
