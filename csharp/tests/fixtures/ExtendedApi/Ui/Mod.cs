using System;
using Vera20k;

public sealed class Mod : ClientModule
{
    public override void OnStart()
    {
        if (Client.ActiveWeapon(77) != 12 || Client.OccupiedReach(77) != 4) return;
        Client.Find(Query.Objects().SuperAffected(Refs.Type(NameKind.SuperWeapon, 4)), stackalloc long[1]);
        if (Client.LastStatus != Status.Refused) return;
        Node.SetDraggable(77, true);
        Node.SetArtFit(77, ArtFit.Cut);
    }

    public override void OnEvents(ReadOnlySpan<ClientEventRecord> events)
    {
        if (events.Length == 3 && events[0].Kind == ClientEvent.DragStarted &&
            events[0].TryGetDragPosition(out int x, out int y) && x == -3 && y == 12 &&
            events[1].Kind == ClientEvent.DragMoved && events[1].TryGetDragPosition(out x, out y) &&
            x == 10 && y == 21 && events[2].DragReleased) Client.Log("drag ok");
    }
}
