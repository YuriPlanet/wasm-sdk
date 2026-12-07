namespace Vera20k;

public partial struct EventRecord
{
    public readonly string ArgsText => Sim.Text(Args);
    public readonly string EntryName => ArgsText;
    public readonly string IniValue => ArgsText;
    public readonly bool IsGeneral => Subject == Refs.Global;
    public readonly string SectionName => IsGeneral ? RulesSections.General : Sim.NameOf(Types.Kind(Subject), Types.Id(Subject));
}

public static unsafe partial class Sim
{
    public static void Fail(string reason)
    {
        Log(reason);
        throw new System.InvalidOperationException(reason);
    }
}
