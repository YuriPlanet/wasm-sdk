using System;
using System.ComponentModel;

namespace Vera20k;

// Preserve parameter names, order and defaults for existing mods. Reordering integer
// parameters in place can silently change the meaning of a positional call.
public static partial class Sim
{
    /// <summary>Compatibility alias for <see cref="Actions.AddMoney"/>.</summary>
    [Obsolete("Use Actions.AddMoney(house, amount). This method will be removed in a future release.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static Status AddMoney(long house, int amount) => Actions.AddMoney(house, amount);

    /// <summary>Compatibility alias for <see cref="Actions.Heal"/>.</summary>
    [Obsolete("Use Actions.Heal(target, amount). This method will be removed in a future release.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static Status Heal(long target, int amount) => Actions.Heal(target, amount);

    /// <summary>Legacy order with a raw warhead ID. Use <c>Actions.Damage(target, amount, Refs.Type(NameKind.Warhead, warhead))</c>.</summary>
    [Obsolete("Use Actions.Damage(target, amount, Refs.Type(NameKind.Warhead, warhead)). This method will be removed in a future release.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static Status Damage(long target, int warhead, int amount)
        => Actions.Damage(target, amount, Refs.Type(NameKind.Warhead, warhead));
}

public sealed partial class TriggerAction
{
    /// <summary>Legacy amount-first order. Use <c>AddMoneyTo(house, amount)</c>.</summary>
    [Obsolete("Use TriggerAction.AddMoneyTo(house, amount). Pass Refs.None for the event's house. This method will be removed in a future release.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static TriggerAction AddMoney(int amount, long house = 0) => AddMoneyTo(house, amount);

    /// <summary>Legacy warhead-first order. Use <c>DealDamage(target, amount, warhead)</c>.</summary>
    [Obsolete("Use TriggerAction.DealDamage(target, amount, warhead). This method will be removed in a future release.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static TriggerAction Damage(Target target, long warhead, int amount) => DealDamage(target, amount, warhead);
}

public sealed partial class Order
{
    /// <summary>Copies the units. Use <c>AttackCopy(units, target)</c> to retain this behavior.</summary>
    [Obsolete("Use Order.AttackCopy(units, target) to keep copying the units. This overload will be removed in a future release.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static Order Attack(long target, params ReadOnlySpan<long> units) => AttackCopy(units, target);
}

/// <summary>Legacy value-first writes. Use <see cref="GlobalVar"/>, <see cref="HouseVar"/> or <see cref="ObjectVar"/> for new code.</summary>
[Obsolete("Use GlobalVar, HouseVar or ObjectVar for declared variables and Var.Local or Var.Global for stock variables. This type will be removed in a future release.")]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class Variable
{
    public readonly string Name;
    private int id;
    public Variable(string name) { Name = name; id = -1; }
    public Variable(int stockId) { Name = ""; id = stockId; }
    public static Variable Local(int number) => new(number);
    public static Variable Global(int number) => new(Var.GlobalOffset + number);
    public int Id => Var.Resolve(ref id, Name);
    public long Get(long scope = 0) => Sim.VarGet(scope, Id);
    /// <summary>Legacy value-first order. For a <see cref="Var"/>, use <c>Write(scope, value)</c>.</summary>
    public Status Set(long value, long scope = 0) => Sim.VarSet(scope, Id, value);
}
