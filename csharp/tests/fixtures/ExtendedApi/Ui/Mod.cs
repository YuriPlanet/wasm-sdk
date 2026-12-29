using System;
using Vera20k;

public sealed class Mod : ClientModule
{
    public override void OnStart()
    {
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
