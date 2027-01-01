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
const prop = { x: 6, y: 7, defeated: 87, height: 93, enabled: 101, label: 151, width: 153,
  hold: 154, visible: 156, dismissable: 157, clickable: 158, viewer: 170, spectator: 171,
  captureMapClick: 172, automation: 227 };

function match(saved, allowed = true, actor = null) {
  const nodes = new Map();
  let decisions = 0;
  let frame = 1;
  let seconds = 0, lastFlush = -Infinity, disk = saved;
  const orders = [];
  const cursor = (6n << 48n) | 3n;
  const mapCaptureRequests = [];
  const unit = 23n, type = (1n << 48n) | 5n;
  const weapon = 31n, weaponType = (7n << 48n) | 6n, target = 49n, owner = 2n, cell = 450n;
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
      const command = memory().getInt32(ptr, true);
      if (command === 19) { // LaunchSuperWeapon
        assert.equal(size, 24);
        assert.equal(memory().getBigInt64(ptr + 8, true), cell);
        assert.equal(memory().getBigInt64(ptr + 16, true), weaponType);
      } else {
        assert.equal(size, 32);
        assert.equal(memory().getBigInt64(ptr + 24, true), unit);
      }
      orders.push([frame, command]);
      return 0;
    },
    client_find(ptr, len, out, cap, res) {
      if (!actor) return 2;
      const scope = memory().getInt32(ptr, true);
      const own = memory().getBigInt64(ptr + 32, true) === 1n;
      let found;
      if (scope === 0 && own) found = unit;
      else if (scope === 8 && own && actor.weapon) found = weapon;
      else if (scope === 0 && actor.weapon) {
        assert.equal(memory().getBigInt64(ptr + 40, true), 1n); // Viewer
        if (!actor.visible) return 2;
        const clauses = memory().getInt32(ptr + 56, true);
        for (let i = 0; i < clauses; i++) {
          const clause = ptr + 64 + i * 16;
          if (memory().getInt32(clause + 4, true) === 2
              && memory().getBigInt64(clause + 8, true) !== actor.category) return 2;
        }
        found = target;
      } else return 2;
      assert.ok(cap >= 1);
      memory().setBigInt64(out, found, true);
      memory().setInt32(res, 1, true);
      memory().setBigInt64(res + 8, 0n, true);
      return 0;
    },
    client_name_of(kind, id, out, cap, length) {
      return text(({ 5: 'Actor', 6: 'Special' })[id], out, cap, length);
    },
    client_rules_get(section, len, key, keyLen, out, cap, length) {
      const read = (ptr, size) => new TextDecoder().decode(bytes(ptr, size));
      const rules = { 'Actor.DeploysInto': 'Yard', 'Yard.ConstructionYard': 'yes',
        'Actor.SuperWeapon': actor.weapon && 'Special', 'Special.Type': actor.weapon };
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
      if (ref === weapon) values[0] = weaponType;
      if (ref === owner) values[32] = actor.relation;
      if (ref === target) {
        values[1] = owner;
        values[9] = cell;
      }
      if (!(key in values)) return 4;
      memory().setBigInt64(out, values[key], true);
      return 0;
    },
    client_node_create(kind, parent, ptr, byteLength, out) {
      const node = { kind, parent };
      // Each PropValue occupies 16 bytes. Only read this node's initial properties.
      const init = new DataView(guest.memory.buffer, ptr, byteLength);
      assert.equal(byteLength % 16, 0);
      for (let i = 0; i < byteLength; i += 16) {
        const key = init.getInt32(i, true);
        assert.equal(init.getInt32(i + 4, true), 0); // Reserved
        // Player co-pilots cannot request dismissal on an outside click.
        if (key === prop.dismissable) return 3;
        node[key] = init.getBigInt64(i + 8, true);
      }
      const id = BigInt(nodes.size + 1);
      nodes.set(id, node);
      memory().setBigInt64(out, id, true);
      return 0;
    },
    client_set(id, key, value) {
      if (id === cursor && key === prop.captureMapClick) {
        mapCaptureRequests.push(value);
        return 3; // Refused for player co-pilots
      }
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
      // 0.5.4 throttles writes to disk, including during rapid clicks.
      const next = bytes(ptr, len).slice();
      if (saved && saved.length === next.length && next.every((v, i) => v === saved[i])) return 0;
      saved = next;
      if (seconds - lastFlush >= 1) {
        disk = saved;
        lastFlush = seconds;
      }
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
    mapCaptureRequests,
    advance(tick) { frame = tick; render(); },
    manualOrder(command = 0) { this.event(1016, command); },
    event(kind, command, reason = 0) {
      // One 32-byte SimEvent pointing at a 120-byte simulation record.
      const data = offset + 32;
      bytes(offset, 152).fill(0);
      memory().setInt32(offset, 7, true);
      memory().setInt32(offset + 24, data, true);
      memory().setInt32(offset + 28, 120, true);
      memory().setInt32(data + 4, kind, true);
      memory().setBigInt64(data + 24, unit, true);
      memory().setBigInt64(data + 40, 1n, true);
      memory().setBigInt64(data + 72, BigInt(command), true);
      memory().setBigInt64(data + 80, BigInt(reason), true);
      guest.client_on_events(offset, 1);
    },
    labels: () => buttons().map(([, node]) => node[prop.label]),
    visibleNodes: () => [...nodes.values()].filter(visible),
    saved: () => disk,
    onExit: () => saved, // Normal match cleanup flushes pending writes.
    elapse(dt) {
      seconds += dt;
      guest.client_on_render(dt, 0);
    },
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

test('closing Settings leaves only the two small buttons above the lower-left command bar', () => {
  const game = match();
  const compact = () => {
    const controls = game.visibleNodes();
    assert.deepEqual(controls.map(node => node[prop.label]), ['Auto Commander: OFF', 'Settings']);
    for (const node of controls) {
      assert.equal(node[prop.hold], 6n); // Bottom left
      assert.equal(node[prop.clickable], 1n);
    }
    assert.deepEqual(controls.map(node => [
      node[prop.x], node[prop.y], node[prop.width], node[prop.height],
    ]), [[10n, 40n, 148n, 22n], [161n, 40n, 68n, 22n]]);
  };
  compact();
  game.click('Settings');
  assert.equal(game.visibleNodes().filter(node => node[prop.clickable]).length, 6);
  game.click('Close');
  compact();
  game.click('Auto Commander: OFF');
  game.availability({ allowed: false });
  assert.deepEqual(game.visibleNodes(), []);
  assert.deepEqual(game.mapCaptureRequests, []);
});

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
  game.elapse(0.65);
  game.elapse(0.65);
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

test('an empty task list stays off and the start button opens Settings', () => {
  const game = match();
  game.click('Auto Commander: OFF');
  game.click('Settings');
  for (const task of ['Build Base', 'Train Army', 'Fight & Attack', 'Superweapons']) {
    game.click(task + ': ON');
  }
  assert.equal(game.labels()[0], 'Auto Commander: OFF');
  const stopped = game.decisions();
  game.advance(1000);
  assert.equal(game.decisions(), stopped);
  game.click('Close');
  game.click('Auto Commander: OFF');
  assert.deepEqual(game.labels(), ['Auto Commander: OFF', 'Close', 'Build Base: OFF',
    'Train Army: OFF', 'Fight & Attack: OFF', 'Superweapons: OFF']);

  const next = match(game.onExit());
  next.click('Auto Commander: OFF');
  assert.deepEqual(next.labels(), game.labels());
  next.click('Build Base: OFF');
  assert.equal(next.decisions(), 0);
  next.click('Auto Commander: OFF');
  assert.equal(next.labels()[0], 'Auto Commander: ON');
  assert.equal(next.decisions(), 1);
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

test('a refused repair can retry after backoff without clearing a player decision', () => {
  for (const manual of [false, true]) {
    const game = match(null, true, { selected: false, group: -1, health: 50 });
    game.click('Auto Commander: OFF');
    game.advance(16);
    if (manual) game.manualOrder(14);
    game.event(1043, 14, 10); // OrderRefused, ToggleRepair, RateLimited
    game.advance(31);
    assert.deepEqual(game.orders, [[16, 14]]);
    game.advance(601);
    game.advance(616);
    assert.equal(game.orders.length, manual ? 1 : 2);
  }
});

test('strike targets depend on the weapon, sight and owner', () => {
  for (const [weapon, category] of [
    ['GeneticConverter', 0n], ['LightningStorm', 3n], ['MultiMissile', 3n], ['PsychicDominator', 3n],
  ]) {
    const actor = { selected: false, group: -1, health: 100, weapon,
      visible: true, relation: 2n, category: category === 0n ? 3n : 0n };
    const game = match(null, true, actor);
    game.click('Auto Commander: OFF');
    assert.deepEqual(game.orders, []); // Wrong type
    actor.category = category;
    actor.visible = false;
    game.advance(16);
    assert.deepEqual(game.orders, []);
    actor.visible = true;
    actor.relation = 1n; // Ally
    game.advance(31);
    assert.deepEqual(game.orders, []);
    actor.relation = 2n; // Enemy
    game.advance(46);
    assert.deepEqual(game.orders, [[46, 19]], weapon);
    if (weapon === 'LightningStorm') {
      game.advance(61);
      assert.equal(game.orders.length, 1);
    }
  }
});

test('rapid changes reach disk even while automation is off and the game is paused', () => {
  const game = match();
  game.click('Settings');
  game.click('Build Base: ON');
  game.elapse(0.1);
  game.click('Train Army: ON');
  game.click('Fight & Attack: ON');
  game.click('Close');
  const immediate = match(game.onExit());
  immediate.click('Settings');
  assert.deepEqual(immediate.labels(), ['Auto Commander: OFF', 'Close', 'Build Base: OFF',
    'Train Army: OFF', 'Fight & Attack: OFF', 'Superweapons: ON']);
  game.elapse(0.8);
  game.elapse(0.5);
  assert.equal(game.decisions(), 0);
  const next = match(game.saved());
  next.click('Settings');
  assert.deepEqual(next.labels(), immediate.labels());
});
