#!/usr/bin/env node
// `npm test`: builds every example, type-checks them with tsc, and checks
// each module against the engine's load rules that need no engine: one
// world's imports, no `start` section, the lifecycle exports, and a
// well-formed `vera.delivery`. Each example also builds from memory
// (build-core.js `compile`, as a browser builds) into the same module. The
// engine tests run the built modules (README "Tests").
import { readdirSync, existsSync, readFileSync, statSync, writeFileSync, mkdirSync, mkdtempSync, rmSync } from "node:fs";
import { join, dirname, resolve, relative } from "node:path";
import { fileURLToPath } from "node:url";
import { tmpdir } from "node:os";
import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import asc from "assemblyscript/asc";
import { build, generate } from "../bin/vera20k.js";
import { compile } from "../bin/build-core.js";
import { projects } from "../../../examples/typescript/scripts/projects.js";

const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");
// The examples sit outside the package, under the repository's `examples/`,
// which splits them by language: `examples/typescript/` here, `examples/rust/`.
const examples = resolve(root, "..", "..", "examples", "typescript");

function hasStartSection(bytes) {
  // Walk the sections: id 8 is `start`.
  let at = 8;
  while (at < bytes.length) {
    const id = bytes[at++];
    let size = 0, shift = 0, b;
    do { b = bytes[at++]; size |= (b & 0x7f) << shift; shift += 7; } while (b & 0x80);
    if (id === 8) return true;
    at += size;
  }
  return false;
}

let failed = 0;
const check = (ok, what) => { if (!ok) { failed++; console.error(`FAIL ${what}`); } };

for (const dir of projects(examples)) {
  const out = await build(dir);
  const bytes = readFileSync(out);
  const module = new WebAssembly.Module(bytes);
  const ui = out.endsWith("ui.wasm");
  const world = ui ? "vera:client@1.0" : "vera:sim@1.0";
  const name = dir.slice(examples.length + 1);
  for (const i of WebAssembly.Module.imports(module)) check(i.module === world, `${name}: imports ${i.module}.${i.name}`);
  check(!hasStartSection(bytes), `${name}: has a start section`);
  const exports = WebAssembly.Module.exports(module).map((e) => e.name);
  check(exports.includes(ui ? "client_init" : "vera_init"), `${name}: no init export`);
  check(exports.includes("memory"), `${name}: no memory export`);
  const delivery = WebAssembly.Module.customSections(module, "vera.delivery");
  check(delivery.length === 1 && delivery[0].byteLength === 9, `${name}: vera.delivery`);
}

// ------------------------------------------------- Builds from memory

/** The text files below `dir`, by path from `root`, as an editor holds them (no build output, no generated files). */
function sources(dir, root = dir, out = {}) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (name === "build" || name === "node_modules" || name === "generated") continue;
    if (statSync(path).isDirectory()) sources(path, root, out);
    else if (/\.(ts|json)$/.test(name)) out[relative(root, path).split("\\").join("/")] = readFileSync(path, "utf8");
  }
  return out;
}
const sdkFile = (path) => {
  const file = join(root, path);
  return existsSync(file) && statSync(file).isFile() ? readFileSync(file, "utf8") : null;
};
const sectionsOf = (module) => ["vera.delivery", "vera.actions", "vera.vars", "vera.notify"]
  .map((name) => WebAssembly.Module.customSections(module, name).map((s) => Buffer.from(s).toString("hex")));

// Each example from memory: the module `vera20k build` wrote (file names the
// compiler keeps for runtime errors may differ, so not byte for byte).
for (const dir of projects(examples)) {
  // A module beside others (`muster-field/rules`) may import from their folder (`../../data`).
  const parent = dirname(dir) === examples ? dir : dirname(dir);
  const name = dir.slice(examples.length + 1);
  const result = await compile(asc, { files: sources(parent), dir: relative(parent, dir) || ".", sdk: sdkFile });
  if (!result.ok) {
    check(false, `${name}: from memory: ${JSON.stringify(result.errors)}`);
    continue;
  }
  const disk = readFileSync(join(dir, result.config.out));
  const [a, b] = [new WebAssembly.Module(result.wasm), new WebAssembly.Module(disk)];
  check(result.wasm.length === disk.length, `${name}: from memory ${result.wasm.length} bytes, on disk ${disk.length}`);
  check(JSON.stringify(WebAssembly.Module.exports(a)) === JSON.stringify(WebAssembly.Module.exports(b)), `${name}: from memory: other exports`);
  check(JSON.stringify(WebAssembly.Module.imports(a)) === JSON.stringify(WebAssembly.Module.imports(b)), `${name}: from memory: other imports`);
  check(JSON.stringify(sectionsOf(a)) === JSON.stringify(sectionsOf(b)), `${name}: from memory: other vera.* sections`);
}

{
  // What a build from memory reports: the file, line and column of each
  // compiler error, vera.json's own errors, and the generated files.
  const bad = await compile(asc, {
    files: { "m/src/index.ts": 'import { log, onScenarioStart } from "@vera20k/sdk";\n\nonScenarioStart((): void => {\n  log(42);\n});\n' },
    dir: "m", sdk: sdkFile,
  });
  assert.equal(bad.ok, false);
  assert.deepEqual(bad.errors.map(({ file, line, column, endLine, endColumn }) => ({ file, line, column, endLine, endColumn })), [{ file: "m/src/index.ts", line: 4, column: 7, endLine: 4, endColumn: 9 }]);

  const named = await compile(asc, { files: { "src/index.ts": 'import { namedAction } from "@vera20k/sdk";\nconst n = "x";\nnamedAction(n, (): void => {});\n' }, sdk: sdkFile });
  assert.ok(named.errors.some((e) => e.file === "src/index.ts" && e.line === 3 && /string literal/.test(e.message)));

  const config = await compile(asc, { files: { "vera.json": JSON.stringify({ runtime: "full" }), "src/index.ts": "" }, sdk: sdkFile });
  assert.deepEqual(config.errors.map((e) => [e.file, /runtime must be one of/.test(e.message)]), [["vera.json", true]]);

  const vars = { name: "Gold", scope: "house" };
  const made = await compile(asc, {
    files: {
      "vera.json": JSON.stringify({ vars: [vars] }),
      "src/index.ts": 'import { Gold } from "./generated/vars"; import { onScenarioStart } from "@vera20k/sdk"; onScenarioStart((): void => { Gold.get(0); });',
      "src/generated/notify.ts": "// Generated by `vera20k build` from vera.json; do not edit.\n",
    },
    sdk: sdkFile,
  });
  assert.equal(made.ok, true, JSON.stringify(made.errors));
  assert.match(made.generated["src/generated/vars.ts"], /new HouseVar\("Gold"\)/);
  assert.equal(made.generated["src/generated/notify.ts"], null);
  const handWritten = await compile(asc, { files: { "vera.json": JSON.stringify({ vars: [vars] }), "src/index.ts": "", "src/generated/vars.ts": "export const gold = 1;\n" }, sdk: sdkFile });
  assert.match(handWritten.errors[0].message, /hand-written source/);

  // RFC 0.6.3-0.6.7 bindings compile with strictly single-world imports.
  const simRfc = await compile(asc, {
    files: {
      "vera.json": "{}",
      "src/index.ts": [
        'import { Action, Cell, Command, CommandIssuer, Every, Find, Global, House, Op, Order, Prop, RefuseReason, RoutineKind, RoutineParams, Techno, budgetLeft, onFrame } from "@vera20k/sdk";',
        "const UNITS = new StaticArray<Techno>(1);",
        "onFrame(new Every(15), (): void => {",
        "  if (budgetLeft() < 10000) return;",
        "  const sw = Find.superWeapons().ownedBy(House.fromIndex(0)).first();",
        "  const p = new RoutineParams();",
        "  p.healthFloor = 350;",
        "  p.standoffCells = 4;",
        "  if (sw != 0 && Global.automationAllowed()) {",
        "    Action.attachRoutine(sw, RoutineKind.Retreat, p);",
        "    Action.detachRoutine(sw, RoutineKind.Retreat);",
        "    unchecked(UNITS[0] = sw);",
        "    House.order(House.fromIndex(0), Order.harvest(UNITS, Cell.at(10, 10)));",
        "    House.order(House.fromIndex(0), Order.toggleRepair(UNITS));",
        "    const _c: i32 = <i32>Command.PlanWaypoint + <i32>CommandIssuer.SimModule + <i32>RefuseReason.CannotPlace + Prop.SeatHouse + Prop.OnBridge;",
        "    if (_c < 0) Find.objects().where(Prop.OnMap, Op.Eq, 1).first();",
        "  }",
        "});",
      ].join("\n"),
    },
    sdk: sdkFile,
  });
  assert.equal(simRfc.ok, true, JSON.stringify(simRfc.errors));
  const simImps = WebAssembly.Module.imports(new WebAssembly.Module(simRfc.wasm));
  assert.ok(simImps.every((i) => i.module === "vera:sim@1.0"), JSON.stringify(simImps));
  assert.ok(simImps.some((i) => i.name === "budget_left"), JSON.stringify(simImps));

  const clientRfc = await compile(asc, {
    files: {
      "vera.json": JSON.stringify({ kind: "ui" }),
      "src/index.ts": [
        'import { Cell, Client, ClientEvent, ClientEventRecord, Command, CommandIssuer, Find, GLOBAL_REF, Mission, Op, Order, Prop, RefuseReason, Relation, Techno, onClientEvent, onRender } from "@vera20k/sdk/client";',
        "const UNITS = new StaticArray<Techno>(1);",
        "onClientEvent(ClientEvent.ArtEnded, (e: ClientEventRecord): void => { const _n = e.node; if (_n == 0) Client.log(\"done\"); });",
        "onRender((dt: f32, alpha: f32): void => {",
        "  if (Client.budgetLeft() < 10000 || !Client.automationAllowed()) return;",
        '  const cost = Client.rulesGet("MTNK", "Cost");',
        "  const me = Client.viewer();",
        "  const unit = Client.findFirst(Find.objects().ownedBy(me).where(Prop.OnMap, Op.Eq, 1));",
        "  if (unit != 0 && cost.length > 0 && Client.get(unit, Prop.ControlGroup) < 0 && Client.get(GLOBAL_REF, Prop.Frame) > 0) {",
        "    unchecked(UNITS[0] = unit);",
        "    Client.order(Order.harvest(UNITS, Cell.at(12, 12)));",
        "    const _k: i32 = <i32>Command.PlanCommit + <i32>CommandIssuer.Player + <i32>RefuseReason.RateLimited + <i32>Mission.Guard + <i32>Relation.Enemy;",
        "    if (_k < 0) Client.log(cost);",
        "  }",
        "});",
      ].join("\n"),
    },
    sdk: sdkFile,
  });
  assert.equal(clientRfc.ok, true, JSON.stringify(clientRfc.errors));
  const clientImps = WebAssembly.Module.imports(new WebAssembly.Module(clientRfc.wasm));
  assert.ok(clientImps.every((i) => i.module === "vera:client@1.0"), JSON.stringify(clientImps));
  assert.ok(clientImps.some((i) => i.name === "client_budget_left"), JSON.stringify(clientImps));
  assert.ok(clientImps.some((i) => i.name === "client_rules_get"), JSON.stringify(clientImps));

  const bot = await compile(asc, {
    files: {
      "vera.json": JSON.stringify({ kind: "bot" }),
      "src/index.ts": [
        'import { Every, budgetLeft, onFrame, onRules, onScenarioStart } from "@vera20k/sdk";',
        "onScenarioStart((): void => {});",
        "onRules((): void => {});",
        "onFrame(new Every(15), (): void => { if (budgetLeft() < 1000) return; });",
      ].join("\n"),
    },
    sdk: sdkFile,
  });
  assert.equal(bot.ok, true, JSON.stringify(bot.errors));
  const botModule = new WebAssembly.Module(bot.wasm);
  const botExports = WebAssembly.Module.exports(botModule).map((e) => e.name);
  assert.ok(botExports.includes("vera_init"), JSON.stringify(botExports));
  assert.ok(botExports.includes("on_frame"), JSON.stringify(botExports));
  assert.ok(!botExports.includes("on_rules"), JSON.stringify(botExports));
  const botImps = WebAssembly.Module.imports(botModule);
  assert.ok(botImps.every((i) => i.module === "vera:sim@1.0"), JSON.stringify(botImps));
  const botRules = await compile(asc, {
    files: {
      "vera.json": JSON.stringify({ kind: "bot" }),
      "src/index.ts": "export function on_rules(): void {}",
    },
    sdk: sdkFile,
  });
  assert.equal(botRules.ok, false);
  assert.match(botRules.errors[0].message, /bot modules cannot export on_rules/);
  for (const kind of [["bot"], "constructor"]) {
    const invalid = await compile(asc, { files: { "vera.json": JSON.stringify({ kind }) }, sdk: sdkFile });
    assert.equal(invalid.ok, false);
    assert.match(invalid.errors[0].message, /kind must be/);
  }
  const botVars = await compile(asc, {
    files: {
      "vera.json": JSON.stringify({ kind: "bot", vars: [{ name: "Forbidden", scope: "global" }] }),
      "src/index.ts": "",
    },
    sdk: sdkFile,
  });
  assert.equal(botVars.ok, false);
  assert.match(botVars.errors[0].message, /bot modules cannot declare vars/);
}

// A compiler run can succeed before the SDK rejects its metadata. A game or
// file watcher opening the output must still see the previous complete module.
const project = mkdtempSync(join(tmpdir(), "vera20k-sdk-output-test-"));
try {
  mkdirSync(join(project, "src"));
  writeFileSync(join(project, "src/index.ts"), 'import { onScenarioStart } from "@vera20k/sdk"; onScenarioStart((): void => {});');
  const output = await build(project);
  const previous = readFileSync(output);
  writeFileSync(join(project, "vera.json"), JSON.stringify({
    vars: [{ name: "Gold", scope: "house", visibility: "unknown" }],
  }));
  await assert.rejects(build(project), /visibility must be/);
  assert.deepEqual(readFileSync(output), previous);

  // Removing a declaration cleans up SDK output. A file supplied by the
  // module's author is left alone, including on re-generation.
  const vars = join(project, "src/generated/vars.ts");
  const handWritten = "export const gold = 200;\n";
  writeFileSync(vars, handWritten);
  writeFileSync(join(project, "vera.json"), "{}");
  generate(project);
  assert.equal(readFileSync(vars, "utf8"), handWritten);
  writeFileSync(join(project, "vera.json"), JSON.stringify({ vars: [{ name: "Gold", scope: "house" }] }));
  assert.throws(() => generate(project), /hand-written source/);
  assert.equal(readFileSync(vars, "utf8"), handWritten);

  // vera.json `runtime` picks the compiler's runtime: the collecting frame
  // export builds with each one, and a name it does not know is refused.
  writeFileSync(join(project, "src/index.ts"), 'import { onFrame, Every, memoryBytes } from "@vera20k/sdk"; let held: i64 = 0; onFrame(new Every(1), (): void => { held = memoryBytes(); });');
  for (const runtime of ["incremental", "minimal", "stub"]) {
    writeFileSync(join(project, "vera.json"), JSON.stringify({ runtime }));
    const module = new WebAssembly.Module(readFileSync(await build(project)));
    check(WebAssembly.Module.exports(module).some((e) => e.name === "on_frame"), `runtime ${runtime}: no on_frame export`);
  }
  writeFileSync(join(project, "vera.json"), JSON.stringify({ runtime: "full" }));
  await assert.rejects(build(project), /runtime must be one of/);
} finally {
  rmSync(project, { recursive: true, force: true });
}

try {
  // Test the SDK checkout even when the examples have a different SDK installed.
  execFileSync(process.execPath, [join(root, "node_modules/typescript/bin/tsc"), "-p", join(examples, "tsconfig.sdk.json")], { stdio: "inherit" });
} catch {
  failed++;
  console.error("FAIL tsc -p examples");
}

if (failed) {
  console.error(`${failed} check(s) failed`);
  process.exit(1);
}
console.log("all examples build, type-check and pass the load rules");
