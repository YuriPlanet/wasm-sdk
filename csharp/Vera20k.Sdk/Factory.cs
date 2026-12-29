namespace Vera20k;

/// <summary>Production queue reads for standard seats. Check Sim.LastStatus after each read.
/// Waiting is specific to a building. Native reads use the building's own factory.</summary>
public readonly struct Factory
{
    private readonly long holder;
    private readonly int kind;

    public Factory(long houseOrBuilding, FactoryKind kind)
    {
        holder = houseOrBuilding;
        this.kind = (uint)kind <= (uint)FactoryKind.Aircraft ? (int)kind : -2;
    }

    private Factory(long building) { holder = building; kind = -1; }
    public static Factory Native(long building) => new(building);

    // ABI has distinct contiguous blocks for the original four fields, the six
    // new fields per factory kind and the native building queue.
    private long Read(Prop buildingField, Prop nativeField)
    {
        if (kind == -2 || (kind == -1 && nativeField == (Prop)(-1)))
        {
            Sim.Check((int)Status.Unsupported);
            return 0;
        }
        if (kind == -1) return Sim.Get(holder, nativeField);
        int stride = buildingField >= Prop.Factory_Building_Exists ? 6 : 4;
        return Sim.Get(holder, buildingField + kind * stride);
    }

    public bool Exists => Read(Prop.Factory_Building_Exists, Prop.NativeFactory_Exists) != 0;
    public long Generation => Read(Prop.Factory_Building_Generation, Prop.NativeFactory_Generation);
    public long BalanceOwed => Read(Prop.Factory_Building_BalanceOwed, Prop.NativeFactory_BalanceOwed);
    public bool Suspended => Read(Prop.Factory_Building_Suspended, Prop.NativeFactory_Suspended) != 0;
    public bool OnHold => Read(Prop.Factory_Building_OnHold, Prop.NativeFactory_OnHold) != 0;
    public long Waiting => Read(Prop.Factory_Building_Waiting, (Prop)(-1));
    public long Type => Read(Prop.Factory_Building_Type, Prop.NativeFactory_Type);
    public long Progress => Read(Prop.Factory_Building_Progress, Prop.NativeFactory_Progress);
    public bool Ready => Read(Prop.Factory_Building_Ready, Prop.NativeFactory_Ready) != 0;
    public long Queued => Read(Prop.Factory_Building_Queued, Prop.NativeFactory_Queued);
}
