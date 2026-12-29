// Optional comparison against a local engine checkout. The SDK build needs no engine.
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const root = fileURLToPath(new URL("../", import.meta.url));
const engine = process.argv[2] ? resolve(process.argv[2]) : resolve(root, "../../../vera20k");
const read = file => readFileSync(file, "utf8").replace(/\/\/[^\n]*/g, "");
const rust = path => read(join(engine, "crates/wasm-ext", path + ".rs"));
const sdk = path => read(join(root, "assembly", path + ".ts"));
const lib = rust("abi/src/lib"), client = rust("abi/src/client");
const signatures = new Map();
function signature(args, result) {
  const types = args.trim() ? args.split(",").filter(x => x.trim()).map(arg => {
    const type = arg.split(":")[1].trim();
    return type === "usize" ? "i32" : type;
  }) : [];
  return [types, result === "()" ? "void" : result];
}
const sys = sdk("sys");
for (const [, module, name, args, result] of sys.matchAll(
  /@external\("([^"]+)",\s*"(\w+)"\)\s*export declare function \w+\(([^)]*)\): (\w+);/g
)) {
  signatures.set(module + "/" + name, signature(args, result));
}
assert.equal(signatures.size, sys.match(/@external\(/g).length, "duplicate or unparsed SDK binding");
const expected = new Map();
for (const [world, file, constants] of [
  ["SIM", "host", lib], ["CLIENT", "client_host", client],
  ["COPILOT", "copilot_host", lib], ["DECODER", "decoder_host", rust("abi/src/decoder")],
]) {
  const module = constants.match(new RegExp('pub const ' + world + '_IMPORT_MODULE:\\s*&str\\s*=\\s*"([^"]+)"'))?.[1];
  assert.ok(module, world);
  const host = rust("src/" + file);
  const calls = [...host.matchAll(/\$wrap!\(\s*(?:\w+,\s*)?"(\w+)",\s*\w+\(([^)]*)\)\s*->\s*(i32|i64|\(\))\s*\);/g)];
  assert.ok(calls.length && calls.length === host.match(/\$wrap!/g).length, file);
  for (const [, name, args, result] of calls) {
    const key = module + "/" + name;
    assert.ok(!expected.has(key), key);
    expected.set(key, signature(args, result));
    assert.deepEqual(signatures.get(key), expected.get(key), key);
  }
}
assert.equal(signatures.size, expected.size);
console.log("PASS", signatures.size, "host import signatures");

function table(src, name, start = 0) {
  const body = src.match(new RegExp("pub const " + name + ":[^=]+=\\s*&?\\[([\\s\\S]*?)\\];"))?.[1];
  assert.ok(body, name);
  return [...body.matchAll(/"([\w.]+)"|\bNone\b/g)]
    .map((m, i) => [start + i, m[1]]).filter(([, value]) => value);
}

const normalize = name => name.replace(/[._]/g, "").toLowerCase();
function compare(type, file, entries) {
  const body = sdk(file).match(new RegExp("(?:namespace|enum) " + type + "\\s*\\{([^}]+)"))?.[1];
  assert.ok(body, type);
  const actual = new Map();
  for (const [, name, id] of body.matchAll(/(\w+)(?:: Prop)?\s*=\s*(\d+)[,;]/g)) {
    assert.ok(!actual.has(+id), type + "." + name);
    actual.set(+id, normalize(name));
  }
  const expected = new Map(entries.map(([id, name]) => [id, normalize(name)]));
  assert.ok(expected.size, type);
  assert.deepEqual(actual, expected, type);
  console.log("PASS", actual.size, type);
}
compare("Prop", "generated/props", table(lib, "PROPERTIES"));
const actions = rust("abi/src/action_kinds");
compare("ActionKind", "generated/actions", [
  ...table(actions, "STOCK_ACTIONS"), ...table(actions, "ATOMIC_ACTIONS", 1000),
]);
const events = rust("abi/src/event_kinds");
const allEvents = new Map([...table(events, "STOCK_EVENTS"), ...table(events, "DELIVERED_EVENTS", 1000)]);
for (const [, name, id] of rust("abi/src/decide").matchAll(/pub const EVENT_(\w+): i32 = (\d+);/g)) {
  if (!allEvents.has(+id)) allEvents.set(+id, name);
}
compare("Event", "generated/events", [...allEvents]);
for (const [type, block] of [["ClientEvent", "client_event"], ["NodeKind", "node_kind"], ["ClientActionKind", "client_action"]]) {
  const body = client.match(new RegExp("pub mod " + block + "\\s*\\{([^}]+)"))[1];
  compare(type, "generated/client_tables", [...body.matchAll(/pub const (\w+): i32 = (\d+);/g)]
    .map(([, name, id]) => [+id, name]));
}
// The three gaps in the engine's scope numbers are reserved in the SDK.
compare("QueryScope", "enums", [
  [4, "Teams"], [5, "Triggers"], [6, "Tags"],
  ...[...lib.matchAll(/pub const SCOPE_(\w+): i32 = (\d+);/g)].map(([, name, id]) => [+id, name]),
]);
const limit = lib.match(/pub const MAX_UNITS: usize = (\d+);/)[1];
assert.equal(sdk("core").match(/ORDER_UNITS: i32 = (\d+);/)[1], limit);
console.log("PASS order limit", limit);
