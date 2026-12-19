# create-vera20k

Create a TypeScript (AssemblyScript) project for a VERA20K simulation, client or independent bot module.

Use Node.js 20.5.0 or later and npm 10 or later. Run the generator in the directory where you want to create your project.

```sh
npm create vera20k@latest
```

Enter a project name or press Enter to use `vera20k-project`. Use ↑/↓ to choose a template and press Enter to confirm. Press Ctrl+C at either prompt to cancel before any files are written.

Each template includes `@vera20k/sdk` and a TypeScript configuration. Install the dependencies and build the module in your new project.

```sh
cd vera20k-project  # Replace this with the name you entered.
npm install
npm run check
npm run build
```

The generator includes three templates.

- `rules` creates `build/rules.wasm` for a mod or map simulation module.
- `ui` creates `build/ui.wasm` for a client module.
- `bot` creates `build/bot.wasm` for an independent computer-seat bot.

Bot projects use the simulation SDK, cannot declare `vars` or run the `on_rules` phase, and are subject to the engine's independent-bot memory limit.

Provide a project name or template to skip that prompt. For example, `npm create vera20k@latest my-module` asks only for the template. In a non-interactive terminal, omitted values default to `vera20k-project` and `rules`. The generator never overwrites a non-empty directory.

To skip both prompts, pass the name and `--kind`.

```sh
npm create vera20k@latest my-rules -- --kind rules
npm create vera20k@latest my-ui -- --kind ui
npm create vera20k@latest my-bot -- --kind bot
```

The aliases `--ui` and `--bot` also work without a project name.

```sh
npm create vera20k@latest -- --ui
npm create vera20k@latest -- --bot
```

Run `npm run watch` in the generated project to rebuild on save.
