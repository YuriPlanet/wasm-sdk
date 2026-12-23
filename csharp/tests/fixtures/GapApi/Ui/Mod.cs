using Vera20k;
public sealed class Mod : ClientModule
{
    public override void OnInit() => Checks.Register();
    public override void OnStart() => Checks.Start();
    public override void OnRender(float elapsed, float interpolation) => Checks.Advance();
}
