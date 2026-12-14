namespace Vera20k;

/// <summary>A search is Pending until a match, the end of the cursor, or a host failure.</summary>
public enum SearchState { Pending, Found, NotFound, Failed }

// Pure state shared by the two worlds. Keep host calls in separate concrete types so
// a simulation module never imports client_find, or a client module sim find.
internal sealed class SearchCursor
{
    internal readonly Query Query;
    internal readonly long[] Output = new long[1];
    internal SearchState State;
    internal Status Status;
    internal long After, Result;
    internal SearchCursor(Query query) { Query = query.Snapshot(); }
    internal SearchState Accept(FindResult page, Status status)
    {
        Status = status;
        if (status != Vera20k.Status.Ok) return State = SearchState.Failed;
        After = page.Next;
        if (page.Count > 0) { Result = Output[0]; return State = SearchState.Found; }
        return State = After == 0 ? SearchState.NotFound : SearchState.Pending;
    }
}

/// <summary>A simulation query snapshot and cursor. Advance makes at most one host call;
/// call once per frame and budget other searches separately. Results reflect a changing
/// world, not a snapshot of the game. Create a new search to start again.</summary>
public sealed class QuerySearch
{
    private readonly SearchCursor cursor;
    internal QuerySearch(Query query) { cursor = new(query); }
    public SearchState State => cursor.State;
    public Status LastStatus => cursor.Status;
    public long After => cursor.After;
    /// <summary>The found reference, or zero until State is Found.</summary>
    public long Result => cursor.Result;
    /// <summary>Process one page, retaining an empty page's continuation. Terminal calls
    /// are idempotent and make no host call. Call again on a later simulation frame.</summary>
    public SearchState Advance()
    {
        if (State != SearchState.Pending) return State;
        FindResult page = Sim.Find(cursor.Query, cursor.Output, cursor.After);
        return cursor.Accept(page, Sim.LastStatus);
    }
}

/// <summary>A client query snapshot and cursor. Advance makes at most one host call;
/// call once per render callback and budget other searches separately. Create a new search
/// to start again. The snapshot preserves the query, not the changing game state.</summary>
public sealed class ClientQuerySearch
{
    private readonly SearchCursor cursor;
    internal ClientQuerySearch(Query query) { cursor = new(query); }
    public SearchState State => cursor.State;
    public Status LastStatus => cursor.Status;
    public long After => cursor.After;
    /// <summary>The found reference, or zero until State is Found.</summary>
    public long Result => cursor.Result;
    /// <summary>Process one page, retaining an empty page's continuation. Terminal calls
    /// are idempotent and make no host call. Call again on a later render callback.</summary>
    public SearchState Advance()
    {
        if (State != SearchState.Pending) return State;
        FindResult page = Client.Find(cursor.Query, cursor.Output, cursor.After);
        return cursor.Accept(page, Client.LastStatus);
    }
}
