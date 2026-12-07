using System;
using Vera20k;

namespace Examples.HouseControl.Ui;

public sealed class Mod : ClientModule
{
    private static readonly string[] labels = ["瞬间建造", "科技全开", "建造加速 x4", "全局 BuildSpeed=0.05", "本方解锁基洛夫"];
    private static readonly long[] bits = [1, 2, 4, 0, 8];
    private static readonly long[] panel = new long[5];
    private static readonly long[] entries = new long[6];
    private static readonly long[] types = new long[6];
    private static readonly ClientVar state = new("HouseControl.State");
    private static readonly ClientVar fastWorld = new("HouseControl.FastWorld");
    private static long place;
    private static long progress;
    private static long info;
    private static uint frames;

    private static long Button(int y)
    {
        long node = Vera20k.Ui.CreateWith(NodeKind.Button, 0, new NodeProperties().At(16, y).Size(220, 22));
        if (node != 0) Node.SetClickable(node, true);
        return node;
    }

    public override void OnStart()
    {
        for (int i = 0; i < panel.Length; i++) panel[i] = Button(96 + 26 * i);
        info = Vera20k.Ui.CreateWith(NodeKind.Text, 0, new NodeProperties().At(16, 240).Size(220, 20));
        progress = Vera20k.Ui.CreateWith(NodeKind.Bar, 0, new NodeProperties().At(16, 262).Size(220, 8));
        for (int i = 0; i < entries.Length; i++) entries[i] = Button(276 + 26 * i);
        place = Button(276 + 26 * entries.Length);
        Node.SetLabel(place, "放置建筑");
    }

    private static long ReadyBuilding(long house)
    {
        if (Client.Get(house, Prop.Factory_Building_Ready) == 1) return Client.Get(house, Prop.Factory_Building_Type);
        if (Client.Get(house, Prop.Factory_Defense_Ready) == 1) return Client.Get(house, Prop.Factory_Defense_Type);
        return 0;
    }

    public override void OnRender(float elapsed, float interpolation)
    {
        long me = Client.Viewer();
        bool visible = me != 0;
        foreach (long node in panel) Node.SetVisible(node, visible);
        foreach (long node in entries) Node.SetVisible(node, visible);
        Node.SetVisible(place, visible);
        Node.SetVisible(progress, visible);
        Node.SetVisible(info, visible);
        if (!visible) return;
        long current = state.Get(me);
        bool fast = fastWorld.Get() != 0;
        for (int i = 0; i < panel.Length; i++) Node.SetLabel(panel[i], labels[i] + ((bits[i] == 0 ? fast : (current & bits[i]) != 0) ? ": 开" : ": 关"));
        frames++;
        if (frames % 15 == 1)
        {
            Array.Clear(types);
            Query query = Query.Types(Types.Any(NameKind.TechnoType)).SeenBy(me).Where(Prop.Buildable, Op.Eq, 1);
            Client.Find(query, types);
        }
        for (int i = 0; i < entries.Length; i++)
        {
            if (types[i] == 0) { Node.SetVisible(entries[i], false); continue; }
            string name = Client.GetText(types[i], Prop.Name);
            long queued = Client.Get(types[i], Prop.ProductionQueued);
            Node.SetLabel(entries[i], name + (queued > 0 ? " x" + queued : ""));
        }
        long building = Client.Get(me, Prop.Factory_Building_Progress);
        Node.SetFill(progress, (int)building);
        Node.SetLabel(info, "建筑 " + building + "% 步兵 " + Client.Get(me, Prop.Factory_Infantry_Progress) + "% 车辆 " + Client.Get(me, Prop.Factory_Vehicle_Progress) + "%");
        Node.SetEnabled(place, ReadyBuilding(me) != 0);
    }

    public override void OnEvents(ReadOnlySpan<ClientEventRecord> events)
    {
        foreach (var record in events)
        {
            if (record.Kind == (int)ClientEvent.PlacementEnded)
            {
                Local.ShowMessage(record.Value == 1 ? "已放置" : "已取消放置", 0);
                continue;
            }
            if (record.Kind != (int)ClientEvent.Click) continue;
            for (int i = 0; i < panel.Length; i++)
                if (record.Reference == panel[i] && Client.SendMessage([(byte)(i + 1)]) != Status.Ok) Client.Log("house-control: the message was refused");
            for (int i = 0; i < entries.Length; i++)
                if (record.Reference == entries[i] && types[i] != 0 && Client.SendOrder(Vera20k.Order.QueueProduction(types[i])) != Status.Ok) Client.Log("house-control: the build was refused");
            if (record.Reference == place)
            {
                long type = ReadyBuilding(Client.Viewer());
                if (type != 0 && Local.BeginPlacement(Types.Id(type)) != Status.Ok) Client.Log("house-control: no building to place");
            }
        }
    }
}
