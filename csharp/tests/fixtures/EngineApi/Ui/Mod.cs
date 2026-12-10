using System;
using Vera20k;

public sealed class Mod : ClientModule
{
    private long node;
    public override void OnStart()
    {
        node = Ui.Create(NodeKind.Image, 0);
        Node.SetArt(node, "fixture.webp");
        Node.SetArtFrame(node, Node.ArtFrame(node) + 1);
        Node.SetArtSpeed(node, Node.ArtSpeed(node) / 2);
        Node.SetArtLoop(node, !Node.ArtLoop(node));
        if (Node.ArtFrames(node) == 4 && Client.OnMap(101) && !Client.OnMap(102))
            Client.Log("ui properties ok");
        if (Node.SetArtSpeed(node, -1) == Status.Refused)
            Client.Log("ui refused ok");
    }
    public override void OnEvents(ReadOnlySpan<ClientEventRecord> events)
    {
        foreach (var record in events)
            if (record.Kind == (int)ClientEvent.ArtEnded && record.Reference == node)
            {
                Node.SetArtFrame(node, 0);
                Client.Log("art ended ok");
            }
    }
}
