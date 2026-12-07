using System;
namespace Vera20k;

public sealed class Notification
{
    private int id = -1;
    public Notification(string name) { Name = name; }
    public string Name { get; }
    public int Id { get { if (id == -1) id = Notifications.Named(Name); return id; } }
    public Status Send(long house, ReadOnlySpan<byte> bytes = default)
    {
        int notificationId = Id;
        return notificationId == -1 ? Sim.Check((int)Status.NotFound) : Notifications.Send(house, notificationId, bytes);
    }

    public Status SendObservers(ReadOnlySpan<byte> bytes = default) => Send(Refs.None, bytes);
}
