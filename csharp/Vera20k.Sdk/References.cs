namespace Vera20k;

public enum Status { Ok = 0, Gone = 1, NotFound = 2, Refused = 3, Unsupported = 4 }
public enum FilterSubject { Subject = 0, Other = 1, House = 2, Var = 3 }
public enum Target { Subject = 0, Other = 1, TagHolder = 2, Projectile = 3, House = 4, Cell = 5 }

public static class Refs
{
    public const long None = 0;
    public const long FixedOne = 65536;
    public const long Global = 4L << 48;
    public const long Camera = (6L << 48) | 1;
    public const long Settings = (6L << 48) | 2;
    public const long Cursor = (6L << 48) | 3;

    public static long Type(NameKind kind, int id) => (1L << 48) | ((long)kind << 32) | (uint)id;
    public static int TypeId(long reference) => (int)reference;
    public static NameKind TypeKind(long reference) => (NameKind)((reference >> 32) & 0xffff);
    public static long Cell(int x, int y) => (2L << 48) | ((long)(x & 0xffff) << 16) | (uint)(y & 0xffff);
    public static int CellX(long cell) => (int)((cell >> 16) & 0xffff);
    public static int CellY(long cell) => (int)(cell & 0xffff);
    public static long Waypoint(int number) => (3L << 48) | (uint)number;
    public static long House(int index) => (1L << 47) | (uint)index;
    public static long Fixed(double value) => (long)(value * FixedOne);
    public static long Fixed(int numerator, int denominator) => (long)numerator * FixedOne / denominator;
}
