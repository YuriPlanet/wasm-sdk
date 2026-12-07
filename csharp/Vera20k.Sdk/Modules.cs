using System;
namespace Vera20k;

/// <summary>Simulation lifecycle. Override the hooks the module uses.</summary>
public abstract class RulesModule
{
    public virtual void OnInit() { }
    public virtual void OnScenarioStart() { }
    public virtual void OnRules() { }
    public virtual void OnFrame() { }

    /// <summary>Records are valid for the duration of this callback.</summary>
    public virtual void OnEvents(ReadOnlySpan<EventRecord> events) => Dispatch.Events(events);

    /// <summary>Update records by reference to return decisions to the engine.</summary>
    public virtual void OnDecide(Span<DecideRecord> decisions) => Dispatch.Decisions(decisions);

    /// <summary>Message bytes are valid for the duration of this callback.</summary>
    public virtual void OnMessage(long from, ReadOnlySpan<byte> data) { }

    // Engine ABI adapters also support existing raw callback overrides.
    public virtual unsafe void OnEvents(int pointer, int count)
        => OnEvents(new ReadOnlySpan<EventRecord>((void*)pointer, count));

    public virtual unsafe void OnDecide(int pointer, int count)
        => OnDecide(new Span<DecideRecord>((void*)pointer, count));

    public virtual unsafe void OnMessage(long from, int pointer, int length)
        => OnMessage(from, new ReadOnlySpan<byte>((void*)pointer, length));
}

/// <summary>Player-local lifecycle. Override the hooks the module uses.</summary>
public abstract class ClientModule
{
    public virtual void OnInit() { }
    public virtual void OnStart() { }
    public virtual void OnRender(float elapsed, float interpolation) { }

    /// <summary>Records and their payloads are valid for the duration of this callback.</summary>
    public virtual void OnEvents(ReadOnlySpan<ClientEventRecord> events) { }

    public virtual unsafe void OnEvents(int pointer, int count)
        => OnEvents(new ReadOnlySpan<ClientEventRecord>((void*)pointer, count));
}
