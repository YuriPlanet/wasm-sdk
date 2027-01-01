// Exercise the compiled guest through the same entry points as the game.
// The host models player overlay permissions and storage, without a simulation.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';

const wasm = new WebAssembly.Module(readFileSync(
  process.argv[2] ?? 'target/wasm32-unknown-unknown/release/autoplay_copilot.wasm'
));
const [delivery] = WebAssembly.Module.customSections(wasm, 'vera.delivery');
const offset = new DataView(delivery).getUint32(1, true);
const prop = { defeated: 87, enabled: 101, label: 151, visible: 156, dismissable: 157,
  viewer: 170, spectator: 171, automation: 227 };

function match(saved, allowed = true, actor = null) {
  const nodes = new Map();
  let decisions = 0;
  let frame = 1;
  const orders = [];
  const unit = 23n, type = (1n << 48n) | 5n;
  const text = (str, out, cap, length) => {
    if (!str) return 2;
    const encoded = new TextEncoder().encode(str);
    assert.ok(encoded.length <= cap);
    bytes(out, cap).set(encoded);
    memory().setInt32(length, encoded.length, true);
    return 0;
  };
  let spectator = false, defeated = false;
  const host = {
    client_log() {},
    client_action: () => 0,
    client_frame: () => frame,
    client_budget_left() { decisions++; return actor ? 500000 : 0; },
    client_send_order(ptr, size) {
      assert.ok(actor, 'Unexpected order during the overlay test');
      assert.equal(size, 32);
      assert.equal(memory().getBigInt64(ptr + 24, true), unit);
      orders.push([frame, memory().getInt32(ptr, true)]);
      return 0;
    },
    client_find(ptr, len, out, cap, res) {
      // Only the viewer's on-map objects query returns a result.
      if (!actor || memory().getInt32(ptr, true) !== 0 || memory().getBigInt64(ptr + 32, true) !== 1n) return 2;
      assert.ok(cap >= 1);
      memory().setBigInt64(out, unit, true);
      memory().setInt32(res, 1, true);
      memory().setBigInt64(res + 8, 0n, true);
      return 0;
    },
    client_name_of(kind, id, out, cap, length) {
      return text(id === 5 ? 'Vehicle' : null, out, cap, length);
    },
    client_rules_get(section, len, key, keyLen, out, cap, length) {
      const read = (ptr, size) => new TextDecoder().decode(bytes(ptr, size));
      const rules = { 'Vehicle.DeploysInto': 'Yard', 'Yard.ConstructionYard': 'yes' };
      return text(rules[read(section, len) + '.' + read(key, keyLen)], out, cap, length);
    },
    client_get(ref, key, out) {
      const values = {
        [prop.defeated]: BigInt(defeated), [prop.viewer]: 1n,
        [prop.spectator]: BigInt(spectator), [prop.automation]: BigInt(allowed),
      };
      if (ref === unit) {
        values[0] = type;
        values[31] = BigInt(actor.selected);
        values[186] = BigInt(actor.group);
        if (actor.health !== undefined) values[3] = BigInt(actor.health);
      }
      if (ref === type) {
        values[2] = actor.health === undefined ? 1n : 3n; // Vehicle or building
        values[4] = 100n; // Strength
      }
      if (ref === 1n) values[82] = 1000n; // Money
      if (!(key in values)) return 4;
      memory().setBigInt64(out, values[key], true);
      return 0;
    },
    client_node_create(kind, parent, ptr, count, out) {
      const node = { kind, parent };
      for (let i = 0; i < count; i++) {
        const key = memory().getInt32(ptr + 16 * i, true);
        // Player co-pilots cannot request dismissal on an outside click.
        if (key === prop.dismissable) return 3;
        node[key] = memory().getBigInt64(ptr + 16 * i + 8, true);
      }
      const id = BigInt(nodes.size + 1);
      nodes.set(id, node);
      memory().setBigInt64(out, id, true);
      return 0;
    },
    client_set(id, key, value) {
      nodes.get(id)[key] = value;
      return 0;
    },
    client_set_bytes(id, key, ptr, len) {
      nodes.get(id)[key] = new TextDecoder().decode(bytes(ptr, len));
      return 0;
    },
    client_storage_read(key, size, out, capacity, length) {
      if (!saved) return 2;
      assert.ok(saved.length <= capacity);
      bytes(out, capacity).set(saved);
      memory().setInt32(length, saved.length, true);
      return 0;
    },
    client_storage_write(key, size, ptr, len) {
      saved = bytes(ptr, len).slice();
      return 0;
    },
  };
  const guest = new WebAssembly.Instance(wasm, { 'vera:client@1.0': host }).exports;
  const memory = () => new DataView(guest.memory.buffer);
  const bytes = (ptr, len) => new Uint8Array(guest.memory.buffer, ptr, len);
  const visible = node => node[prop.visible] !== 0n && (!node.parent || visible(nodes.get(node.parent)));
  const buttons = () => [...nodes].filter(([, node]) => node.kind === 1 && visible(node));
  const render = () => guest.client_on_render(0, 0);
  guest.client_on_start();
  render();
  return {
    orders,
    advance(tick) { frame = tick; render(); },
    manualOrder(command = 0) {
      // One 32-byte SimEvent pointing at a 120-byte Commanded record.
      const data = offset + 32;
      bytes(offset, 152).fill(0);
      memory().setInt32(offset, 7, true);
      memory().setInt32(offset + 24, data, true);
      memory().setInt32(offset + 28, 120, true);
      memory().setInt32(data + 4, 1016, true);
      memory().setBigInt64(data + 24, unit, true);
      memory().setBigInt64(data + 40, 1n, true);
      memory().setBigInt64(data + 72, BigInt(command), true);
      guest.client_on_events(offset, 1);
    },
    labels: () => buttons().map(([, node]) => node[prop.label]),
    saved: () => saved,
    decisions: () => decisions,
    availability(state) {
      ({ allowed = true, spectator = false, defeated = false } = state);
      render();
    },
    click(label) {
      const button = buttons().find(([, node]) => node[prop.label] === label);
      assert.ok(button, 'Missing button ' + label);
      assert.notEqual(button[1][prop.enabled], 0n, 'Disabled button ' + label);
      bytes(offset, 32).fill(0); // Click event
      memory().setBigInt64(offset + 8, button[0], true);
      guest.client_on_events(offset, 1);
      render();
    },
  };
}

test('all task switches work, persist, and leave the next match under manual control', () => {
  const game = match();
  assert.deepEqual(game.labels(), ['Auto Commander: OFF', 'Settings']);
  game.click('Settings');
  for (const task of ['Build Base', 'Train Army', 'Fight & Attack', 'Superweapons']) {
    game.click(task + ': ON');
    assert.ok(game.labels().includes(task + ': OFF'));
  }
  game.click('Train Army: OFF');
  game.click('Close');
  assert.equal(game.decisions(), 0);
  game.click('Auto Commander: OFF');
  assert.equal(game.decisions(), 1);
  assert.deepEqual(game.labels(), ['Auto Commander: ON', 'Settings']);
  const next = match(game.saved());
  next.click('Settings');
  assert.deepEqual(next.labels(), ['Auto Commander: OFF', 'Close', 'Build Base: OFF',
    'Train Army: ON', 'Fight & Attack: OFF', 'Superweapons: OFF']);
  game.click('Auto Commander: ON');
  assert.equal(game.decisions(), 1);
  assert.deepEqual(game.labels(), ['Auto Commander: OFF', 'Settings']);
});

test('old saved master flags cannot start a match or override disabled automation', () => {
  for (const old of [[15], [2, 255, 1, 0], [3, 31]]) {
    assert.equal(match(old).labels()[0], 'Auto Commander: OFF');
    const locked = match(old, false);
    assert.deepEqual(locked.labels(), []);
    assert.equal(locked.decisions(), 0);
  }
});

test('permission loss, watching and defeat hide every control and stop new decisions', () => {
  for (const state of [{ allowed: false }, { spectator: true }, { defeated: true }]) {
    const game = match();
    game.click('Settings');
    game.click('Auto Commander: OFF');
    assert.equal(game.decisions(), 1);
    game.availability(state);
    assert.deepEqual(game.labels(), []);
    assert.equal(game.decisions(), 1);
    game.availability({});
    assert.deepEqual(game.labels(), ['Auto Commander: OFF', 'Settings']);
    assert.equal(game.decisions(), 1);
  }
});

test('the player keeps a selected, grouped or recently ordered MCV', () => {
  const mcv = { selected: true, group: -1 };
  const game = match(null, true, mcv);
  game.click('Auto Commander: OFF');
  assert.deepEqual(game.orders, []);
  mcv.selected = false;
  mcv.group = 0;
  game.advance(16);
  assert.deepEqual(game.orders, []);
  mcv.group = -1;
  game.manualOrder();
  game.advance(451);
  assert.deepEqual(game.orders, []);
  game.advance(466);
  assert.deepEqual(game.orders, [[466, 6]]); // DeployMcv
  game.click('Auto Commander: ON');
  game.advance(600);
  assert.equal(game.orders.length, 1);
});

test('damage during repairs cannot toggle the wrench off or undo a manual repair choice', () => {
  const building = { selected: true, group: -1, health: 50 };
  const game = match(null, true, building);
  game.click('Auto Commander: OFF');
  assert.deepEqual(game.orders, []);
  building.selected = false;
  game.advance(16);
  assert.deepEqual(game.orders, []);
  game.advance(31);
  assert.deepEqual(game.orders, [[31, 14]]); // ToggleRepair
  building.health = 35;
  game.advance(211);
  game.advance(421);
  assert.deepEqual(game.orders, [[31, 14]]);
  building.health = 100;
  game.advance(436);
  building.health = 40;
  game.advance(451);
  game.advance(466);
  assert.deepEqual(game.orders, [[31, 14], [466, 14]]);

  const manual = match(null, true, building);
  manual.manualOrder(14);
  manual.click('Auto Commander: OFF');
  manual.advance(601);
  manual.advance(616);
  assert.deepEqual(manual.orders, []);
});
