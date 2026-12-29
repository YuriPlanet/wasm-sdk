// Provisional standard-player imports. Only the host can grant this role.
import * as sys from "./sys";
import { Order, ORDER_BUF, OUT, Prop, Status, check } from "./core";

export enum OrderAdmission { None = 0, Queued = 1, Duplicate, Backpressure, StaleFrame, SequenceGap, Conflict }
export enum AsyncSubmission { Busy = -1, Backpressure = -2, Stale = -3, Revoked = -4 }
export enum ReceiptState { None = 0, Queued = 1, Sealed, Executing, Applied, Refused, Cancelled, Indeterminate }
export enum CopilotPermissions { None = 0, Production = 1, Placement = 2, Forces = 4, Abilities = 8, All = 15 }
export enum BeaconTarget { Unavailable, Entity, Cell, Region }

export namespace Copilot {
  /** Returns the full length. On short buffers lastStatus() is Refused and no bytes are copied. */
  export function snapshotCapture(out: Uint8Array): i32 {
    check(sys.snapshot_capture(out.dataStart, out.length, OUT));
    return load<i32>(OUT);
  }
  export function intents(out: Uint8Array): i32 {
    check(sys.copilot_intents(out.dataStart, out.length, OUT));
    return load<i32>(OUT);
  }
  /** Current frame and zero-based ordinal. Admission does not guarantee execution. */
  export function orderAt(frame: i32, ordinal: i32, order: Order): OrderAdmission {
    const len = order.write();
    if (ordinal < 0 || len < 0) { check(Status.Refused); return 0; }
    if (check(sys.order_at(frame, ordinal, ORDER_BUF, len, OUT)) != Status.Ok) return 0;
    return <OrderAdmission>load<i64>(OUT);
  }
  /** Worker only. Positive values are tickets, negative values are AsyncSubmission codes. */
  export function asyncSubmit(order: Order): i64 {
    const len = order.write();
    if (len < 0) { check(Status.Refused); return 0; }
    if (check(sys.async_submit(ORDER_BUF, len, OUT)) != Status.Ok) return 0;
    return load<i64>(OUT);
  }
  export function asyncReceipt(ticket: i64, acknowledge: bool = false): ReceiptState {
    if (check(sys.async_receipt(ticket, acknowledge ? 1 : 0, OUT)) != Status.Ok) return 0;
    return <ReceiptState>load<i64>(OUT);
  }
}

const HOUSE_FIELDS: StaticArray<i32> = [
  Prop.Money, Prop.PowerOutput, Prop.PowerDrain, Prop.LowPower, Prop.IsDefeated,
];
const OBJECT_FIELDS: StaticArray<i32> = [
  Prop.Owner, Prop.Type, Prop.Cell, Prop.OnMap, Prop.Visible, Prop.Relation,
  Prop.HealthPercent, Prop.Mission, Prop.Storage, Prop.Kills, Prop.VisibleBombAttachment,
];

/** A view into the returned slice. Keep it unchanged while using this view. */
export class SeatSnapshot {
  static readonly MAX_ROWS: i32 = 32768;
  static readonly MAX_BYTES: i32 = 84 + 140 * SeatSnapshot.MAX_ROWS;
  constructor(private bytes: Uint8Array) {}
  private get ptr(): usize { return this.bytes.dataStart; }
  get valid(): bool {
    return this.bytes.length >= 84 && load<i32>(this.ptr) == 1 &&
      <u32>this.count <= <u32>SeatSnapshot.MAX_ROWS && this.bytes.length == 84 + this.count * 140;
  }
  get frame(): u32 { return this.bytes.length >= 8 ? load<u32>(this.ptr, 4) : 0; }
  get seat(): i64 { return this.bytes.length >= 16 ? load<i64>(this.ptr, 8) : 0; }
  get count(): i32 { return this.bytes.length >= 20 ? load<i32>(this.ptr, 16) : 0; }
  reference(row: i32): i64 {
    return this.valid && <u32>row < <u32>this.count ? load<i64>(this.ptr + <usize>(84 + row * 140)) : 0;
  }
  private read(offset: i32, field: i32): i64 {
    if (field < 0) { check(Status.Unsupported); return 0; }
    const p = this.ptr + <usize>(offset + field * 12);
    return check(load<i32>(p, 8)) == Status.Ok ? load<i64>(p) : 0;
  }
  house(prop: Prop): i64 {
    if (!this.valid) { check(Status.Refused); return 0; }
    return this.read(24, HOUSE_FIELDS.indexOf(prop));
  }
  object(row: i32, prop: Prop): i64 {
    if (!this.valid) { check(Status.Refused); return 0; }
    if (<u32>row >= <u32>this.count) { check(Status.NotFound); return 0; }
    return this.read(92 + row * 140, OBJECT_FIELDS.indexOf(prop));
  }
}

export class CopilotBeacon {
  id: u64 = 0;
  kind: i32 = 0;
  priority: i32 = 0;
  target: BeaconTarget = BeaconTarget.Unavailable;
  /** Entity or cell reference, or four packed u16 fields (x, y, width, height). */
  payload: i64 = 0;
}

export class CopilotIntents {
  static readonly MAX_BEACONS: i32 = 64;
  static readonly MAX_BYTES: i32 = 32 + 32 * CopilotIntents.MAX_BEACONS + 8 * SeatSnapshot.MAX_ROWS;
  constructor(private bytes: Uint8Array) {}
  private get ptr(): usize { return this.bytes.dataStart; }
  get valid(): bool {
    return this.bytes.length >= 32 && load<i32>(this.ptr) == 1 &&
      <u32>this.beaconCount <= <u32>CopilotIntents.MAX_BEACONS && <u32>this.actorCount <= <u32>SeatSnapshot.MAX_ROWS &&
      this.bytes.length == 32 + 32 * this.beaconCount + 8 * this.actorCount;
  }
  get frame(): u32 { return this.bytes.length >= 8 ? load<u32>(this.ptr, 4) : 0; }
  get generation(): u64 { return this.bytes.length >= 16 ? load<u64>(this.ptr, 8) : 0; }
  get active(): CopilotPermissions { return this.bytes.length >= 20 ? load<i32>(this.ptr, 16) : 0; }
  get beaconCount(): i32 { return this.bytes.length >= 24 ? load<i32>(this.ptr, 20) : 0; }
  get actorCount(): i32 { return this.bytes.length >= 28 ? load<i32>(this.ptr, 24) : 0; }
  actor(index: i32): i64 {
    if (!this.valid || <u32>index >= <u32>this.actorCount) return 0;
    return load<i64>(this.ptr + <usize>(32 + 32 * this.beaconCount + index * 8));
  }
  beacon(index: i32, out: CopilotBeacon): bool {
    if (!this.valid || <u32>index >= <u32>this.beaconCount) return false;
    const p = this.ptr + <usize>(32 + index * 32);
    out.id = load<u64>(p);
    out.kind = load<i32>(p, 8);
    out.priority = load<i32>(p, 12);
    out.target = load<i32>(p, 16);
    out.payload = load<i64>(p, 24);
    return true;
  }
}
