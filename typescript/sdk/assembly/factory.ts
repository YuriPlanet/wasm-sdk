import { Prop, Ref, Status, Techno, check, get } from "./core";

export enum FactoryKind { Building, Defense, Infantry, Vehicle, Naval, Aircraft }

/** A standard seat's house or building queue. Check lastStatus() after each read. */
export class Factory {
  private kind: i32;
  constructor(private holder: Ref, kind: FactoryKind) {
    this.kind = <u32>kind <= <u32>FactoryKind.Aircraft ? kind : -2;
  }
  static native(building: Techno): Factory {
    const queue = new Factory(building, FactoryKind.Building);
    queue.kind = -1;
    return queue;
  }

  private read(field: Prop, nativeField: Prop): i64 {
    if (this.kind == -2 || (this.kind == -1 && nativeField < 0)) {
      check(Status.Unsupported);
      return 0;
    }
    if (this.kind == -1) return get(this.holder, nativeField);
    // The original fields and the new seat properties occupy separate blocks.
    const stride = field >= Prop.Factory_Building_Exists ? 6 : 4;
    return get(this.holder, field + this.kind * stride);
  }
  get exists(): bool { return this.read(Prop.Factory_Building_Exists, Prop.NativeFactory_Exists) != 0; }
  get generation(): i64 { return this.read(Prop.Factory_Building_Generation, Prop.NativeFactory_Generation); }
  get balanceOwed(): i64 { return this.read(Prop.Factory_Building_BalanceOwed, Prop.NativeFactory_BalanceOwed); }
  get suspended(): bool { return this.read(Prop.Factory_Building_Suspended, Prop.NativeFactory_Suspended) != 0; }
  get onHold(): bool { return this.read(Prop.Factory_Building_OnHold, Prop.NativeFactory_OnHold) != 0; }
  get waiting(): i64 { return this.read(Prop.Factory_Building_Waiting, -1); }
  get type(): i64 { return this.read(Prop.Factory_Building_Type, Prop.NativeFactory_Type); }
  get progress(): i64 { return this.read(Prop.Factory_Building_Progress, Prop.NativeFactory_Progress); }
  get ready(): bool { return this.read(Prop.Factory_Building_Ready, Prop.NativeFactory_Ready) != 0; }
  get queued(): i64 { return this.read(Prop.Factory_Building_Queued, Prop.NativeFactory_Queued); }
}
