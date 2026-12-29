// Execute finalized modules using independent host callbacks and wire IDs.
import assert from "node:assert/strict";
import { readFileSync, existsSync, statSync } from "node:fs";
import asc from "assemblyscript/asc";
import { compile } from "../bin/build-core.js";

async function build(kind, source, extra = {}) {
  const result = await compile(asc, {
    files: { "vera.json": JSON.stringify({ kind, ...extra }), "src/index.ts": source },
    sdk(path) {
      const f = new URL("../" + path, import.meta.url);
      return existsSync(f) && statSync(f).isFile() ? readFileSync(f, "utf8") : null;
    },
  });
  assert.ok(result.ok, JSON.stringify(result.errors));
  return new WebAssembly.Module(result.wasm);
}

function memoryLimit(memory, pages) {
  memory.grow(pages - memory.buffer.byteLength / 65536);
  assert.throws(() => memory.grow(1), RangeError);
}

const decoder = `
import { Decoder } from "@vera20k/sdk/decoder";
let opens = 0;
Decoder.register((header: Uint8Array): i32 => {
  const session = new Uint8Array(1);
  if (Decoder.sessionBlob(session) != 3 || session[0] != 7 || header[0] != 9) return -1;
  return ++opens;
}, (handle: i32, index: i64, input: Uint8Array, output: Uint8Array): i32 => {
  if (handle != 2 || index != 4294967300) return -1;
  output.set(input);
  return input.length;
}, (handle: i32): void => { Decoder.log("closed"); });
`;
for (const runtime of ["incremental", "minimal", "stub"]) {
  const module = await build("decoder", decoder, { runtime });
  assert.deepEqual(WebAssembly.Module.exports(module).map(x => x.name).sort(),
    ["buffer", "close", "decrypt_block", "memory", "open"]);
  assert.equal(WebAssembly.Module.customSections(module, "vera.delivery").length, 0);
  let log;
  const d = new WebAssembly.Instance(module, { "vera:decoder@1.0": {
    session_blob(p, n) { assert.equal(n, 1); new Uint8Array(d.memory.buffer)[p] = 7; return 3; },
    log(p, n) { log = new TextDecoder().decode(new Uint8Array(d.memory.buffer, p, n)); },
  } }).exports;
  for (const handle of [1, 2]) {
    const p = d.buffer(1);
    new Uint8Array(d.memory.buffer)[p] = 9;
    assert.equal(d.open(p, 1), handle);
  }
  const p = d.buffer(8);
  new Uint8Array(d.memory.buffer, p, 4).set([1, 2, 3, 4]);
  assert.equal(d.decrypt_block(2, 4294967300n, p, 4, p + 4), 4);
  assert.deepEqual([...new Uint8Array(d.memory.buffer, p + 4, 4)], [1, 2, 3, 4]);
  assert.equal(d.decrypt_block(2, 4294967300n, p, 4, p + 2), -1);
  d.close(2);
  assert.equal(log, "closed");
  memoryLimit(d.memory, 1024);
  console.log("PASS decoder initialization, exports, session, buffers and 64 MiB limit", runtime);
}

const copilot = `
import { Factory, FactoryKind, Order, Prop, Status, lastStatus, frame, log, onFrame, Every } from "@vera20k/sdk";
import { Copilot, SeatSnapshot, CopilotIntents, CopilotBeacon, OrderAdmission, ReceiptState } from "@vera20k/sdk/copilot";
onFrame(new Every(1), (): void => {
  if (new Factory(6, FactoryKind.Aircraft).waiting != 3 || Factory.native(6).queued != 4) return;
  const bytes = new Uint8Array(224);
  if (Copilot.snapshotCapture(bytes.subarray(0, 8)) != 224 || lastStatus() != Status.Refused) return;
  const n = Copilot.snapshotCapture(bytes);
  if (lastStatus() != Status.Ok || n != 224) return;
  const snap = new SeatSnapshot(bytes);
  if (!snap.valid || snap.frame != 33 || snap.reference(0) != 91 || snap.house(Prop.Money) != 999 ||
      snap.object(0, Prop.VisibleBombAttachment) != 0 || lastStatus() != Status.Refused ||
      new SeatSnapshot(bytes.subarray(0, 223)).valid) return;
  const len = Copilot.intents(bytes);
  if (lastStatus() != Status.Ok) return;
  const intents = new CopilotIntents(bytes.subarray(0, len));
  const beacon = new CopilotBeacon();
  if (!intents.valid || intents.actor(0) != 91 || intents.generation != 17 ||
      !intents.beacon(0, beacon) || beacon.target != 2 || beacon.payload != 77) return;
  const units: StaticArray<i64> = [91];
  const order = Order.enter(units, 77);
  if (Copilot.orderAt(frame(), 2, order) != OrderAdmission.Queued) return;
  const ticket = Copilot.asyncSubmit(order);
  if (ticket == 4294967300 && Copilot.asyncReceipt(ticket, true) == ReceiptState.Applied) log("ok");
});
`;
{
  const module = await build("copilot", copilot);
  let log;
  const data = () => new DataView(c.memory.buffer);
  const put = (p, x) => data().setInt32(p, x, true);
  const long = (p, x) => data().setBigInt64(p, BigInt(x), true);
  function order(p, n) {
    assert.equal(n, 32);
    assert.equal(data().getInt32(p, true), 25);
    assert.equal(data().getBigInt64(p + 24, true), 91n);
  }
  const c = new WebAssembly.Instance(module, {
    "vera:sim@1.0": {
      frame: () => 33,
      log(p, n) { log = new TextDecoder().decode(new Uint8Array(c.memory.buffer, p, n)); },
      get(ref, prop, out) {
        assert.equal(ref, 6n);
        long(out, ({ 293: 3, 302: 4 })[prop]);
        return 0;
      },
    },
    "vera:copilot@1.0": {
      snapshot_capture(p, cap, out) {
        put(out, 224);
        if (cap < 224) return 3;
        put(p, 1); put(p + 4, 33); put(p + 16, 1); long(p + 24, 999); long(p + 84, 91); put(p + 220, 3);
        return 0;
      },
      copilot_intents(p, cap, out) {
        put(out, 72); put(p, 1); long(p + 8, 17); put(p + 20, 1); put(p + 24, 1);
        put(p + 48, 2); long(p + 56, 77); long(p + 64, 91); return 0;
      },
      order_at(f, i, p, n, out) { assert.deepEqual([f, i], [33, 2]); order(p, n); long(out, 1); return 0; },
      async_submit(p, n, out) { order(p, n); long(out, 4294967300); return 0; },
      async_receipt(ticket, ack, out) {
        assert.deepEqual([ticket, ack], [4294967300n, 1]); long(out, 4); return 0;
      },
    },
  }).exports;
  assert.equal(c.on_rules, undefined);
  c.vera_init(); c.on_frame();
  assert.equal(log, "ok");
  memoryLimit(c.memory, 512);
  console.log("PASS copilot imports, factory reads, snapshots, intents, orders, receipts and 32 MiB limit");
}

const rules = `
import {
  Action, ActionDef, ActionKind, Command, Event, Find, House, LaunchDecision, Op, Order, TargetChangedDecision,
  PathKind, ProjectileSpec, Prop, SearchState, Status, Trigger, lastStatus, params,
} from "@vera20k/sdk";
export function run(): i32 {
  const u: StaticArray<i64> = [55];
  const orders = [
    Order.undeployBuilding(u), Order.suspendProduction(77), Order.unloadPassengers(u), Order.plantC4(u, 88),
    Order.forceAttackCell(u, 99), Order.sellWallAtCell(99), Order.scatter(u), Order.togglePrimaryFactory(u),
    Order.enter(u, 88), Order.planWaypoint(u, Command.Attack, 88), Order.planConnect(u, 99), Order.planCommit(),
  ];
  for (let i = 0; i < orders.length; ++i) if (House.order(1, orders[i]) != Status.Ok) return 1;
  if (House.order(1, Order.stop(new StaticArray<i64>(1024))) != Status.Ok ||
      House.order(1, Order.stop(new StaticArray<i64>(1025))) != Status.Refused) return 2;
  if (Action.runRaw(ActionKind.CreateProjectile, 55, params()) || lastStatus() != Status.Refused) return 3;
  const spec = ProjectileSpec.scratch();
  spec.projectileType = 7; spec.target = 99; spec.data0 = 123; spec.originZ = -17;
  if (Action.createProjectile(55, spec, 15, 8) != 700) return 4;
  Action.detonateProjectile(700);
  Action.removeProjectile(701);
  Action.superWeaponSetRecharge(5, 4, 66);
  Action.setDefensiveTargetCell(5, 99);
  Action.setGroup(55, 8);
  if (Trigger.every(1).done() || lastStatus() != Status.Refused ||
      Trigger.every(1).immediate(ActionDef.log("界".repeat(342))).done()) return 5;
  const t = Trigger.every(1);
  for (let i = 0; i < 16; i++) {
    if (i) t.and(Event.Timer);
    t.where(Prop.Owner, Op.Eq, 1);
    t.immediate(ActionDef.log("one")).immediate(ActionDef.log("two"));
  }
  if (t.done() != 44 || t.immediate(ActionDef.log("overflow")).done() != 0) return 6;
  const q = Find.projectiles();
  const search = q.searchFirst();
  q.where(Prop.Owner, Op.Eq, 1);
  if (search.advance() != SearchState.Pending || search.after != 77 ||
      search.advance() != SearchState.Found || search.result != 91 || search.advance() != SearchState.Found) return 7;
  return 0;
}
export function target(ptr: usize): void {
  const d = changetype<TargetChangedDecision>(ptr);
  if (d.object == 55 && d.native == 77) d.setResult(88);
}
export function path(ptr: usize): bool {
  const d = changetype<LaunchDecision>(ptr);
  return !d.setPath(PathKind.Waypoints, 1, 0, 0, []) &&
    !d.setPath(PathKind.Waypoints, 1, 0, 0, [1, 2, 3, 4]) &&
    !d.setPath(PathKind.Waypoints, 1, 0, 0, new StaticArray<i64>(51)) &&
    d.setPath(PathKind.Waypoints, 1, 0, 0, [11, 12, 13]);
}
`;
{
  const module = await build("rules", rules);
  const data = () => new DataView(r.memory.buffer);
  const i32 = p => data().getInt32(p, true);
  const i64 = p => data().getBigInt64(p, true);
  const long = (p, x) => data().setBigInt64(p, x, true);
  const orders = [], actions = [];
  let queries = 0, triggers = 0;
  const r = new WebAssembly.Instance(module, { "vera:sim@1.0": {
    log() {},
    order(h, p, n) {
      const cmd = i32(p), count = i32(p + 4);
      assert.equal(h, 1n);
      orders.push(cmd);
      assert.equal(count, cmd === 2 ? 1024 : [10, 22, 30].includes(cmd) ? 0 : 1);
      assert.equal(n, 24 + 8 * count);
      assert.equal(i64(p + 8), [18, 25, 28].includes(cmd) ? 88n : [21, 22, 29].includes(cmd) ? 99n : 0n);
      assert.equal(i64(p + 16), cmd === 10 ? 77n : cmd === 28 ? 3n : 0n);
      if (count === 1) assert.equal(i64(p + 24), 55n);
      return 0;
    },
    action(kind, target, p, n, out) {
      actions.push(kind);
      assert.equal(n, 72);
      if (kind === 1027) {
        assert.deepEqual([target, i64(p + 16), i64(p + 48), i32(p + 68)], [55n, 15n, 8n, 48]);
        const spec = i32(p + 64);
        assert.deepEqual([i32(spec), i32(spec + 4), i64(spec + 8), i64(spec + 16), i32(spec + 44)], [7, -1, 99n, 123n, -17]);
        long(out, 700n);
      } else if (kind === 132) assert.deepEqual([target, i32(p), i64(p + 16)], [5n, 4, 66n]);
      else if (kind === 140) assert.equal(i64(p + 32), 99n);
      else if (kind === 149) assert.equal(i64(p + 16), 8n);
      return 0;
    },
    trigger_create(p, n, out) {
      triggers++;
      assert.equal(n, 32 + 16 * 48 + 32 * 80);
      assert.equal(i32(p + 32), 1023);
      long(out, 44n); return 0;
    },
    trigger_bind() { assert.fail("unexpected bind"); },
    find(p, n, out, cap, result) {
      assert.deepEqual([i32(p), n, cap, i64(p + 48)], [9, 64, 1, queries ? 77n : 0n]);
      data().setInt32(result, queries, true);
      long(result + 8, queries ? 0n : 77n);
      if (queries++) long(out, 91n);
      return 0;
    },
  } }).exports;
  r.vera_init();
  assert.equal(r.run(), 0);
  assert.deepEqual(orders, [7, 10, 16, 18, 21, 22, 23, 24, 25, 28, 29, 30, 2]);
  assert.deepEqual(actions, [1027, 1028, 1029, 132, 140, 149]);
  assert.deepEqual([queries, triggers], [2, 1]);
  long(8 + 24, 55n); long(8 + 120, 77n);
  r.target(8);
  assert.deepEqual([i32(8 + 144), i64(8 + 136)], [1, 88n]);
  data().setInt32(8 + 144, 0, true);
  data().setInt32(8 + 148, 168, true); data().setInt32(8 + 152, 512, true);
  assert.equal(r.path(8), 1);
  assert.deepEqual([i32(8 + 144), i64(8 + 136), i64(168 + 48)], [1, 56n, 13n]);
  console.log("PASS orders, projectiles, actions, trigger limits, query continuation and path bounds");
}

const ui = `
import { ArtFit, Client, ClientEvent, DragEvent, DragEndedEvent, Find, Local, Node,
  SearchState, Status, onClientEvent, onStart } from "@vera20k/sdk/client";
onStart((): void => {
  Node.setDraggable(77, true);
  Node.setArtFit(77, ArtFit.Cut);
  if (Local.select(new StaticArray<i64>(1024), true) != Status.Ok ||
      Local.select(new StaticArray<i64>(1025), true) != Status.Refused) unreachable();
  const search = Client.searchFirst(Find.objects());
  if (search.advance() != SearchState.NotFound) unreachable();
});
onClientEvent(ClientEvent.DragStarted, (e: DragEvent): void => { if (e.x == -4 && e.y == 8) Client.log("start"); });
onClientEvent(ClientEvent.DragMoved, (e: DragEvent): void => { if (e.x == 5 && e.y == 9) Client.log("move"); });
onClientEvent(ClientEvent.DragEnded, (e: DragEndedEvent): void => { if (e.released) Client.log("end"); });
`;
{
  const module = await build("ui", ui);
  const writes = [], logs = [];
  const data = () => new DataView(c.memory.buffer);
  const c = new WebAssembly.Instance(module, { "vera:client@1.0": {
    client_log(p, n) { logs.push(new TextDecoder().decode(new Uint8Array(c.memory.buffer, p, n))); },
    client_set(node, prop, value) { writes.push([node, prop, value]); return 0; },
    client_action(kind, target, p) { assert.deepEqual([kind, data().getInt32(p + 68, true)], [5, 8192]); return 0; },
    client_find(p, n, out, cap, result) { new Uint8Array(c.memory.buffer, result, 16).fill(0); return 0; },
  } }).exports;
  c.client_init(); c.client_on_start();
  assert.deepEqual(writes, [[77n, 250, 1n], [77n, 251, 2n]]);
  for (const [p, kind, x, y] of [[8, 10, -4, 8], [40, 11, 5, 9], [72, 12, 0, 1]]) {
    data().setInt32(p, kind, true);
    data().setInt32(p + 16, x, true);
    data().setInt32(p + 20, y, true);
  }
  c.client_on_events(8, 3);
  assert.deepEqual(logs, ["start", "move", "end"]);
  console.log("PASS client selection, image fit, drag events and search");
}

await assert.rejects(build("bot", copilot), /may import only.*vera:copilot/);
await assert.rejects(build("decoder", decoder + '\nimport { log } from "@vera20k/sdk"; log("bad");'), /may import only.*vera:sim/);
await assert.rejects(build("copilot", "export function on_rules(): void {}"), /cannot export on_rules/);
await assert.rejects(build("copilot", "", { vars: [{ name: "X" }] }), /cannot declare vars/);
await assert.rejects(build("decoder", "", { notify: ["X"] }), /cannot declare notifications/);
console.log("PASS specialized module restrictions");
