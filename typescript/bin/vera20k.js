#!/usr/bin/env node
// `vera20k build` and `vera20k watch`: compile a TypeScript module to
// `rules.wasm` or `ui.wasm` with the pinned AssemblyScript, as RFC 0001
// section 5a asks of the SDK's build command:
//
// - top-level code becomes the `vera_init` / `client_init` export, never a
//   `start` section (`--exportStart`);
// - no `env.abort`, `env.trace` or `env.seed` import: `abort` logs the
//   runtime error through the world's own `log` and traps
//   (assembly/abort.ts), and the SDK calls neither `trace` nor `Math.random`;
// - only the Wasm features the engine accepts (AssemblyScript's defaults:
//   mutable globals, sign extension, non-trapping conversions, bulk memory);
// - the `vera.*` custom sections written after compiling: `vera.actions`
//   from the `namedAction("Name", fn)` literals, `vera.vars` and
//   `vera.notify` from `vera.json`, and `vera.delivery`.
//
// Usage: vera20k init <dir> [--ui]
//        vera20k build [project dir] [--out file] [--debug]
//        vera20k watch [project dir] [--out file] [--debug]
//        vera20k generate [project dir]   (src/generated/ only, for tsc)

import { readFileSync, writeFileSync, mkdirSync, mkdtempSync, existsSync, watch, symlinkSync, rmSync, cpSync, readdirSync, renameSync, realpathSync } from "node:fs";
import { dirname, join, resolve, relative } from "node:path";
import { fileURLToPath } from "node:url";
import { tmpdir } from "node:os";
import asc from "assemblyscript/asc";
import { WORLDS, checkConfig, compileWith, configOf, fail, generatedSources, generatedUpdate } from "./build-core.js";

// What needs no Node (vera.json, the generated files, the compiler run, the
// checks and the custom sections) is in build-core.js, which a build from
// files in memory uses too (its `compile`). This file reads and writes the
// disk around it.

const SDK = resolve(dirname(fileURLToPath(import.meta.url)), "..");

function readConfig(dir) {
  const path = join(dir, "vera.json");
  return configOf(existsSync(path) ? JSON.parse(readFileSync(path, "utf8")) : {});
}

/** `src/generated/vars.ts` (and `notify.ts`): one constant per declaration. */
function writeGenerated(dir, config) {
  const { folder, files } = generatedSources(config);
  const out = join(dir, folder);
  for (const [name, text] of Object.entries(files)) {
    const path = join(out, name);
    const change = generatedUpdate(existsSync(path) ? readFileSync(path, "utf8") : undefined, text, path);
    if (change === "write") {
      mkdirSync(out, { recursive: true });
      writeFileSync(path, text);
    } else if (change === "remove") rmSync(path);
  }
}

// ----------------------------------------------------------------- Build

/** A `node_modules` holding only this SDK, so a project resolves `@vera20k/sdk` to the SDK of this command. */
let sdkModules;
function sdkPath() {
  if (sdkModules) return sdkModules;
  const root = mkdtempSync(join(tmpdir(), "vera20k-sdk-"));
  process.on("exit", () => rmSync(root, { recursive: true, force: true }));
  const link = join(root, "node_modules", "@vera20k", "sdk");
  mkdirSync(dirname(link), { recursive: true });
  symlinkSync(SDK, link, process.platform === "win32" ? "junction" : "dir");
  sdkModules = join(root, "node_modules");
  return sdkModules;
}

/** Validates `vera.json` and writes `src/generated/` (what `tsc` needs before a first build). */
export function generate(dir) {
  dir = resolve(dir);
  const config = readConfig(dir);
  checkConfig(config);
  writeGenerated(dir, config);
  return config;
}

export async function build(dir, options = {}) {
  dir = resolve(dir);
  const config = generate(dir);

  const out = resolve(dir, options.out ?? config.out);
  mkdirSync(dirname(out), { recursive: true });
  const exportsFile = join(SDK, WORLDS[config.kind].exports);
  const { wasm: complete, actions } = await compileWith(asc, {
    config,
    entry: join(dir, config.entry),
    exportsFile,
    // The compiler normalizes the exports entry's path relative to the
    // working directory, `/`-separated.
    exportsPath: relative(process.cwd(), exportsFile).split("\\").join("/"),
    out,
    path: sdkPath(),
    debug: options.debug,
    io: {
      stdout: { write: (s) => process.stdout.write(s) },
      stderr: { write: (s) => process.stderr.write(s) },
    },
  });
  // A game or file watcher opening the output sees the previous complete module until the new one is.
  const staging = mkdtempSync(join(dirname(out), ".vera20k-build-"));
  try {
    const staged = join(staging, "module.wasm");
    writeFileSync(staged, complete);
    renameSync(staged, out);
  } finally {
    rmSync(staging, { recursive: true, force: true });
  }
  console.log(`${relative(process.cwd(), out) || out}: ${complete.length} bytes` +
    (actions.length ? `, actions ${actions.join(", ")}` : ""));
  return out;
}

// ----------------------------------------------------------------- Init

/** A new project in `dir` from the SDK's template; `ui` makes a client module. */
export function init(dir, ui) {
  dir = resolve(dir);
  if (existsSync(dir) && readdirSync(dir).length) fail(`${dir} is not empty`);
  cpSync(join(SDK, "template"), dir, { recursive: true });
  renameSync(join(dir, "gitignore"), join(dir, ".gitignore"));
  const pkg = JSON.parse(readFileSync(join(dir, "package.json"), "utf8"));
  pkg.name = dir.split(/[\\/]/).pop().toLowerCase().replace(/[^a-z0-9-]/g, "-");
  // An SDK run from a checkout rather than installed from a registry: depend
  // on that checkout.
  if (!SDK.split(/[\\/]/).includes("node_modules")) pkg.devDependencies["@vera20k/sdk"] = `file:${SDK}`;
  writeFileSync(join(dir, "package.json"), JSON.stringify(pkg, null, 2) + "\n");
  if (ui) {
    const config = JSON.parse(readFileSync(join(dir, "vera.json"), "utf8"));
    config.kind = "ui";
    delete config.vars;
    delete config.notify;
    writeFileSync(join(dir, "vera.json"), JSON.stringify(config, null, 2) + "\n");
    writeFileSync(join(dir, "src/index.ts"), 'import { Client, onStart } from "@vera20k/sdk/client";\n\n' +
      "// Runs once when the match interface is ready.\nonStart((): void => {\n  Client.log(\"Hello from my first client module!\");\n});\n");
  }
  console.log(`created ${dir}: npm install, then npm run build`);
}

// ------------------------------------------------------------------ CLI

async function main(argv) {
  const [command, ...rest] = argv;
  const options = {};
  let dir = ".";
  for (let i = 0; i < rest.length; i++) {
    if (rest[i] === "--out") options.out = rest[++i];
    else if (rest[i] === "--debug") options.debug = true;
    else dir = rest[i];
  }
  const run = async () => {
    try {
      await build(dir, options);
      return true;
    } catch (error) {
      if (!error.vera) throw error;
      console.error(`vera20k: ${error.message}`);
      return false;
    }
  };
  if (command === "init") {
    try {
      init(rest.find((a) => !a.startsWith("--")) ?? fail("usage: vera20k init <dir> [--ui]"), rest.includes("--ui"));
    } catch (error) {
      if (!error.vera) throw error;
      console.error(`vera20k: ${error.message}`);
      process.exitCode = 1;
    }
  } else if (command === "generate") {
    try {
      generate(dir);
    } catch (error) {
      if (!error.vera) throw error;
      console.error(`vera20k: ${error.message}`);
      process.exitCode = 1;
    }
  } else if (command === "build") {
    process.exitCode = (await run()) ? 0 : 1;
  } else if (command === "watch") {
    await run();
    const src = join(resolve(dir), dirname(readConfig(resolve(dir)).entry));
    let timer = null;
    console.log(`watching ${src}`);
    watch(src, { recursive: true }, (_event, file) => {
      if (file && file.startsWith("generated")) return;
      clearTimeout(timer);
      timer = setTimeout(run, 100);
    });
    watch(join(resolve(dir), "vera.json"), () => { clearTimeout(timer); timer = setTimeout(run, 100); });
  } else {
    console.log("usage: vera20k init <dir> [--ui]\n       vera20k build [dir] [--out file] [--debug]\n       vera20k watch [dir] [--out file] [--debug]\n       vera20k generate [dir]");
    process.exitCode = command ? 1 : 0;
  }
}

// Run as a command, also through npm's `node_modules/.bin` symlink.
if (process.argv[1] && realpathSync(process.argv[1]) === fileURLToPath(import.meta.url)) await main(process.argv.slice(2));
