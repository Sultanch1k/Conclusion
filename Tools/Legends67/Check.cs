using System;
using System.Text.Json;
using Conclusion.World;

int checks = 0;
void Test(bool pass, string label)
{
    if (!pass) throw new Exception(label);
    checks++;
}
var world = new LegendWorld(new LegendWorld.Record {
    champion = "host", tournament = 3, qualified = new[] { "host" }
});
if (args.Length != 1) throw new ArgumentException("Expected locked or active");
Test(LegendWorld.Released == (args[0] == "active"), "build gate");
if (!LegendWorld.Released)
{
    Test(!world.AtStable && world.Champion == null, "hidden");
    Test(!world.TryMount("host", true, true), "forged trial");
    Test(!world.TryMount("host", true, false), "forged champion");
    Test(!world.Settle(4, "host") && !world.CanOrderHarness("host"), "no activation");
    Test(!world.Observe("host", 0, 0), "no shadow");
}
else
{
    world = new LegendWorld();
    Test(!world.TryMount("a", false, true), "remote");
    Test(!world.TryMount("a", true, false), "no title");
    Test(world.TryMount("a", true, true), "trial");
    for (int i = 0; i < 199; i++) Test(!world.TryMount("other"+i, true, true), "occupied");
    Test(!world.CanLeaveYard("a") && !world.Return("b"), "yard");
    Test(!world.Observe("b", 180, 0) && !world.Observe("a", 0, 0), "foreign shadow");
    Test(!world.Observe("a", 180, 0) && world.Return("a"), "disconnect");
    Test(world.TryMount("b", true, true) && !world.Observe("b", 0, 0), "reset");
    Test(!world.Observe("b", 180, 0) && !world.Observe("b", double.NaN, 0), "invalid");
    Test(world.Observe("b", 355, 5) && !world.Observe("b", 355, 5), "single credit");
    Test(!world.Settle(1, "a") && world.Settle(1, "b") && !world.Settle(1, "b"), "settlement");
    Test(world.TryMount("b", true, true) && !world.CanLeaveYard("b") && world.Return("b"), "practice");
    Test(world.TryMount("b", true, false) && world.CanLeaveYard("b"), "title");
    var config = new JsonSerializerOptions { IncludeFields = true };
    var json = JsonSerializer.Serialize(world.Snapshot(), config);
    world = new LegendWorld(JsonSerializer.Deserialize<LegendWorld.Record>(json, config));
    Test(world.AtStable && world.Champion == "b" && world.CanOrderHarness("b"), "reload");
    Test(world.Snapshot().firstRider == "b" && !world.Settle(1, "b"), "chronicle");
}
Console.WriteLine($"{args[0]}: {checks} checks passed");
