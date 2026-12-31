using System;
using System.Buffers.Binary;
namespace Vera20k;

public static unsafe partial class Decision
{
    private static Span<byte> Area(ref DecideRecord record, int offset, int size)
    {
        Span<byte> bytes = Data(ref record);
        if (offset < 0 || size < 0 || offset > bytes.Length - size) return Span<byte>.Empty;
        return bytes.Slice(offset, size);
    }
    private static int PreviousCount(in DecideRecord record, int size)
        => (int)Math.Min(Math.Max(record.Previous, 0), PreviousData(in record).Length / size);
    public static int ProjectileCount(in DecideRecord record) => PreviousCount(in record, ProjectilePlanEntry.ByteSize);
    public static int ProjectileCapacity(in DecideRecord record) => Math.Max(record.AreaCapacity, 0) / ProjectilePlanEntry.ByteSize;
    public static ProjectilePlanEntry Projectile(ref DecideRecord record, int index)
        => new(index >= 0 && index < ProjectileCapacity(in record) ? Area(ref record, index * ProjectilePlanEntry.ByteSize, ProjectilePlanEntry.ByteSize) : Span<byte>.Empty);
    public static ProjectilePlanEntry PreviousProjectile(ref DecideRecord record, int index)
        => index >= 0 && index < ProjectileCount(in record) ? Projectile(ref record, index) : default;
    public static bool SetProjectileCount(ref DecideRecord record, int count)
    {
        if (count < 0 || count > ProjectileCapacity(in record)) return false;
        Set(ref record, count);
        return true;
    }
    public static long WithFlags(ref DecideRecord record, long bits, bool enabled)
        => enabled ? record.Previous | bits : record.Previous & ~bits;
    public static void SetCell(ref DecideRecord record, long cell) => Set(ref record, cell);
    public static int CellCount(in DecideRecord record) => PreviousCount(in record, PathCell.ByteSize);
    public static bool SetCells(ref DecideRecord record, ReadOnlySpan<int> cells)
    {
        if (cells.Length % 2 != 0 || cells.Length / 2 > 24) return false;
        Span<byte> bytes = Area(ref record, 0, cells.Length * sizeof(int));
        if (bytes.Length != cells.Length * sizeof(int)) return false;
        for (int i = 0; i < cells.Length; i++) BinaryPrimitives.WriteInt32LittleEndian(bytes.Slice(i * sizeof(int)), cells[i]);
        Set(ref record, cells.Length / 2);
        return true;
    }
    public static void NoRoute(ref DecideRecord record) => Set(ref record, 0);
    public static bool StepBy(ref DecideRecord record, int dx, int dy)
    {
        MoveStep step = NewMoveStep(ref record);
        if (!step.IsValid) return false;
        step.Flags = MoveFrameDecision.MOVE;
        step.Dx = dx;
        step.Dy = dy;
        return true;
    }
    public static bool SetDestination(ref DecideRecord record, long destination)
    {
        if (!Write(ref record, 8, in destination)) return false;
        Set(ref record, 0);
        return true;
    }
    public static bool SetPath(ref DecideRecord record, PathKind kind, long speed, long param0, long param1, ReadOnlySpan<long> points)
    {
        if (points.IsEmpty || points.Length % 3 != 0 || points.Length / 3 > 16) return false;
        int length = 32 + points.Length * sizeof(long);
        Span<byte> bytes = Area(ref record, 0, length);
        if (bytes.Length != length) return false;
        BinaryPrimitives.WriteInt32LittleEndian(bytes, (int)kind);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.Slice(4), points.Length / 3);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.Slice(8), speed);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.Slice(16), param0);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.Slice(24), param1);
        for (int i = 0; i < points.Length; i++) BinaryPrimitives.WriteInt64LittleEndian(bytes.Slice(32 + i * sizeof(long)), points[i]);
        Set(ref record, length);
        return true;
    }
    public static bool SetPathTo(ref DecideRecord record, PathKind kind, long speed, long param0, long param1, long x, long y, long z)
        => SetPath(ref record, kind, speed, param0, param1, [x, y, z]);
    public static ProjectileStep PreviousProjectileStep(ref DecideRecord record)
        => new(record.PreviousLength >= ProjectileStep.ByteSize ? Area(ref record, 0, ProjectileStep.ByteSize) : Span<byte>.Empty);
    public static ProjectileStep NewProjectileStep(ref DecideRecord record)
    {
        var step = new ProjectileStep(Area(ref record, 0, ProjectileStep.ByteSize));
        if (step.IsValid) { step.Clear(); Set(ref record, 0); }
        return step;
    }
    public static MoveStep PreviousMoveStep(ref DecideRecord record)
        => new(record.PreviousLength >= MoveStep.ByteSize ? Area(ref record, 0, MoveStep.ByteSize) : Span<byte>.Empty);
    public static MoveStep NewMoveStep(ref DecideRecord record)
    {
        var step = new MoveStep(Area(ref record, 0, MoveStep.ByteSize));
        if (step.IsValid) { step.Clear(); Set(ref record, 0); }
        return step;
    }
    /// <summary>The current mission outcome, including the native outcome before any override.</summary>
    public static MissionStepResult MissionOutcome(ref DecideRecord record)
        => new(Area(ref record, 0, MissionStepResult.ByteSize));
    /// <summary>Starts a handled step with no target, destination or queued mission.</summary>
    public static MissionStepResult NewMissionStep(ref DecideRecord record)
    {
        var step = new MissionStepResult(Area(ref record, 0, MissionStepResult.ByteSize));
        if (step.IsValid) { step.Clear(); step.Mission = MissionStepResult.NoMission; Set(ref record, 0); }
        return step;
    }
}

public static class FatalDamageDecision
{
    public const int EXPLODE = 1;
    public const int DEATH_WEAPON = 2;
    public const int DEBRIS = 4;
    public const int SURVIVORS = 8;
    public const int CREW = 16;
    public const int ANNOUNCE = 32;
    public const int TIBERIUM_REMAINS = 64;
}
public static class MoveFrameDecision
{
    public const int MOVE = 1;
    public const int FACING = 2;
    public const int STOP = 4;
}
