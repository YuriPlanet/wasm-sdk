using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
namespace Vera20k;

public sealed class NodeProperties
{
    private readonly List<PropValue> properties = new();
    internal PropValue[] Values => properties.ToArray();
    internal bool Refused => properties.Count > 16;
    public NodeProperties With(Prop prop, long value) { properties.Add(new PropValue { Prop = prop, Value = value }); return this; }
    public NodeProperties At(int x, int y) => With(Prop.X, x).With(Prop.Y, y);
    public NodeProperties Size(int width, int height) => With(Prop.Width, width).With(Prop.Height, height);
}

public static class Ui
{
    public static long Find(string name) => Client.FindNode(name);
    public static long Create(NodeKind kind, long parent) => Client.CreateNode(kind, parent);
    public static long CreateWith(NodeKind kind, long parent, NodeProperties properties)
    {
        if (properties.Refused) { Client.Check((int)Status.Refused); return Refs.None; }
        return Client.CreateNode(kind, parent, properties.Values);
    }
    public static long CreateNamed(NodeKind kind, long parent, string name)
    {
        long node = Create(kind, parent);
        if (node == Refs.None) return node;
        Status status = Node.SetName(node, name);
        if (status == Status.Ok) return node;
        Client.RemoveNode(node);
        Client.Check((int)status);
        return Refs.None;
    }
    public static Status Remove(long node) => Client.RemoveNode(node);
}

public static class Node
{
    public static bool IsNode(long node) => (node & (31L << 48)) == (5L << 48);
    public static long Get(long node, Prop property) => Client.Get(node, property);
    public static Status Set(long node, Prop property, long value) => Client.Set(node, property, value);
    public static Status SetName(long node, string name) => Client.SetText(node, Prop.Name, name);
    public static Status SetLabel(long node, string label) => Client.SetText(node, Prop.Label, label);
    public static Status SetArt(long node, string art) => Client.SetText(node, Prop.Art, art);
    /// <summary>The currently displayed picture frame (zero based).</summary>
    public static int ArtFrame(long node) => (int)Client.Get(node, Prop.ArtFrame);
    /// <summary>Seeks to a picture frame. The host refuses a frame outside the loaded picture.</summary>
    public static Status SetArtFrame(long node, int frame) => Client.Set(node, Prop.ArtFrame, frame);
    /// <summary>Picture frame count; zero until the engine finds the picture on drawing it.</summary>
    public static int ArtFrames(long node) => (int)Client.Get(node, Prop.ArtFrames);
    /// <summary>Animation speed as a percentage of the file's speed; default 100.</summary>
    public static int ArtSpeed(long node) => (int)Client.Get(node, Prop.ArtSpeed);
    /// <summary>Sets animation speed, 0 (paused) through 1000 percent.</summary>
    public static Status SetArtSpeed(long node, int percent) => Client.Set(node, Prop.ArtSpeed, percent);
    public static bool ArtLoop(long node) => Client.Get(node, Prop.ArtLoop) != 0;
    /// <summary>When false, holds the last frame and delivers ClientEvent.ArtEnded once per play.</summary>
    public static Status SetArtLoop(long node, bool loop) => Client.Set(node, Prop.ArtLoop, loop ? 1 : 0);
    public static bool Draggable(long node) => Client.Get(node, Prop.Draggable) != 0;
    public static Status SetDraggable(long node, bool value) => Client.Set(node, Prop.Draggable, value ? 1 : 0);
    public static ArtFit ArtFit(long node) => (ArtFit)Client.Get(node, Prop.ArtFit);
    public static Status SetArtFit(long node, ArtFit fit) => Client.Set(node, Prop.ArtFit, (int)fit);
    public static bool Visible(long node) => Client.Get(node, Prop.Visible) != 0;
    public static Status SetVisible(long node, bool value) => Client.Set(node, Prop.Visible, value ? 1 : 0);
    public static Status SetEnabled(long node, bool value) => Client.Set(node, Prop.Enabled, value ? 1 : 0);
    public static Status SetClickable(long node, bool value) => Client.Set(node, Prop.Clickable, value ? 1 : 0);
    public static Status SetHoverable(long node, bool value) => Client.Set(node, Prop.Hoverable, value ? 1 : 0);
    public static Status SetDismissable(long node, bool value) => Client.Set(node, Prop.Dismissable, value ? 1 : 0);
    public static Status SetBackdrop(long node, bool value) => Client.Set(node, Prop.Backdrop, value ? 1 : 0);
    public static Status SetPosition(long node, int x, int y) { var status = Client.Set(node, Prop.X, x); return status == Status.Ok ? Client.Set(node, Prop.Y, y) : status; }
    public static Status SetSize(long node, int width, int height) { var status = Client.Set(node, Prop.Width, width); return status == Status.Ok ? Client.Set(node, Prop.Height, height) : status; }
    public static Status SetFill(long node, int percent) => Client.Set(node, Prop.Fill, percent);
    public static Status SetItems(long node, IEnumerable<string> items)
    {
        string text = string.Join("\n", items);
        return Encoding.UTF8.GetByteCount(text) > 1024
            ? Client.Check((int)Status.Refused)
            : Client.SetText(node, Prop.Items, text);
    }
    public static Status Remove(long node) => Client.RemoveNode(node);
}

public static class Camera
{
    public const long REF = Refs.Camera;
    public static long Cell() => Client.Get(REF, Prop.Cell);
    public static Status JumpTo(long cell) => Client.Action(ClientActionKind.JumpCamera, cell);
    public static Status CenterOn(long cell, long speed) => Client.Action(ClientActionKind.CenterCamera, cell, new ActionParams { Value = speed });
}
public static class Cursor
{
    public const long REF = Refs.Cursor;
    public static long X() => Client.Get(REF, Prop.X);
    public static long Y() => Client.Get(REF, Prop.Y);
    public static long Cell() => Client.Get(REF, Prop.Cell);
    public static Status CaptureMapClicks(bool capture) => Client.Set(REF, Prop.CaptureMapClick, capture ? 1 : 0);
}
public static class Local
{
    public static Status PlaySound(int id, long cell) => Client.Action(ClientActionKind.PlaySound, cell, new ActionParams { Id = id });
    public static Status PlaySpeech(string name) => Client.Action(ClientActionKind.PlaySpeech, 0, default, name);
    public static Status HomeCamera() => Client.Action(ClientActionKind.HomeCamera);
    public static Status Select(ReadOnlySpan<long> units, bool append)
    {
        return Client.Action(ClientActionKind.Select, 0, new ActionParams { Value = append ? 1 : 0 }, "", MemoryMarshal.AsBytes(units));
    }
    public static Status Flash(long target, long frames) => Client.Action(ClientActionKind.FlashObject, target, new ActionParams { Value = frames });
    public static Status ShowMessage(string text, long color) => Client.Action(ClientActionKind.ShowMessage, 0, new ActionParams { Value = color }, text);
    public static Status RegisterHotkey(string name, string chord)
    {
        int byteCount = Encoding.UTF8.GetByteCount(chord);
        Span<byte> chordBytes = byteCount <= 256 ? stackalloc byte[byteCount] : GC.AllocateUninitializedArray<byte>(byteCount);
        Encoding.UTF8.GetBytes(chord, chordBytes);
        return Client.Action(ClientActionKind.RegisterHotkey, 0, default, name, chordBytes);
    }
    public static Status BeginPlacement(int kind) => Client.Action(ClientActionKind.BeginPlacement, 0, new ActionParams { Id = kind });
}
public static class Hotkey
{
    public static int Id(string name) => Client.Lookup(NameKind.Hotkey, name);
}
public sealed class ClientVar
{
    private int id = -1;
    public ClientVar(string name) { Name = name; }
    public string Name { get; }
    public int Id { get { if (id < 0) id = Client.Lookup(NameKind.Variable, Name); return id; } }
    public long Get(long scope = 0) => Client.VarGet(scope, Id);
}
public sealed class NotifyName
{
    private int id = -1;
    public NotifyName(string name) { Name = name; }
    public string Name { get; }
    public int Id { get { if (id == -1) id = Client.Lookup(NameKind.Notify, Name); return id; } }
    public bool Is(ClientEventRecord record) => record.Kind == ClientEvent.Notify && Id != -1 && Id == record.Id;
}
public static class Storage
{
    public static int Read(string key, Span<byte> output) => Client.StorageRead(key, output);
    public static byte[] Read(string key) => Client.StorageRead(key);
    public static string ReadString(string key) => Encoding.UTF8.GetString(Read(key));
    public static Status Write(string key, ReadOnlySpan<byte> bytes) => bytes.IsEmpty ? Client.Check((int)Status.Refused) : Client.StorageWrite(key, bytes);
    public static Status WriteString(string key, string text)
    {
        int byteCount = Encoding.UTF8.GetByteCount(text);
        Span<byte> bytes = byteCount <= 1024 ? stackalloc byte[byteCount] : GC.AllocateUninitializedArray<byte>(byteCount);
        Encoding.UTF8.GetBytes(text, bytes);
        return Write(key, bytes);
    }
    public static Status Remove(string key) => Client.StorageWrite(key, ReadOnlySpan<byte>.Empty);
}
public static class StatusTemplates
{
    public static Status Set(string template) => Client.SetStatus(template);
    public static Status Remove(string name) => Set("Name=" + name);
}
public static partial class Client
{
    public static long Viewer() => Get(Refs.Settings, Prop.Viewer);
    public static bool IsSpectator() => Get(Refs.Settings, Prop.IsSpectator) != 0 && LastStatus == Status.Ok;
    /// <summary>Search one page only. Zero with Ok means exhausted; zero with Refused can mean
    /// an empty incomplete page or a host refusal. Use SearchFirst to distinguish progress
    /// from failure and continue searches across render callbacks.</summary>
    public static long FindFirst(Query query)
    {
        Span<long> output = stackalloc long[1];
        FindResult result = Find(query, output);
        if (LastStatus != Status.Ok) return 0;
        if (result.Count > 0) return output[0];
        if (result.Next != 0) Check((int)Status.Refused);
        return 0;
    }
    /// <summary>Snapshot a query for one-page advances across render callbacks.</summary>
    public static ClientQuerySearch SearchFirst(Query query) => new(query);
    public static FindResult FindPage(Query query, Span<long> output, long after = 0) => Find(query, output, after);
}
