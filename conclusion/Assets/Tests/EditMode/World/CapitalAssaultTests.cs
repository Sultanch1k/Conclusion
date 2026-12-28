using NUnit.Framework;
using Conclusion.World;

public class CapitalAssaultTests
{
    CapitalAssault battle;
    [SetUp] public void Start() => battle = new CapitalAssault(9, "leader");

    [Test] public void BannerAloneCannotWin()
    {
        Assert.IsFalse(battle.Challenge(9,"leader"));
        Assert.IsTrue(battle.TakeBanner(9));
        Assert.IsTrue(battle.GateOpen);
        Assert.IsFalse(battle.TakeBanner(9));
        Assert.IsFalse(battle.RecordHit(9,"leader"));
        Assert.IsFalse(battle.KingYields(9));
        Assert.IsFalse(battle.TryFinish(9,out _));
    }

    [Test] public void OnlyLeaderDuelsAndOutcomeIsConsumedOnce()
    {
        battle.TakeBanner(9);
        Assert.IsFalse(battle.Challenge(9,"other"));
        Assert.IsTrue(battle.Challenge(9,"leader"));
        Assert.IsFalse(battle.RecordHit(9,"other"));
        Assert.IsFalse(battle.KingYields(9));
        Assert.IsTrue(battle.RecordHit(9,"leader"));
        Assert.IsTrue(battle.KingYields(9));
        Assert.IsFalse(battle.Repel(9));
        Assert.IsTrue(battle.TryFinish(9,out bool won));
        Assert.IsTrue(won);
        Assert.IsFalse(battle.TryFinish(9,out _));
    }

    [TestCase(true)] [TestCase(false)]
    public void LostOrDeclinedDuelRequiresFreshCombat(bool challenged)
    {
        battle.TakeBanner(9);
        if(challenged) { battle.Challenge(9,"leader"); battle.RecordHit(9,"leader"); }
        Assert.IsTrue(battle.Counterattack(9));
        Assert.IsFalse(battle.KingYields(9));
        Assert.IsFalse(battle.Challenge(9,"leader"));
        Assert.IsTrue(battle.RecordHit(9,"other"));
        Assert.IsTrue(battle.KingYields(9));
    }

    [Test] public void BackgroundRepelledBeforeGate()
    {
        Assert.IsTrue(battle.Repel(9));
        Assert.IsFalse(battle.GateOpen);
        Assert.IsFalse(battle.TakeBanner(9));
        Assert.IsTrue(battle.TryFinish(9,out bool won));
        Assert.IsFalse(won);
    }

    [Test] public void StaleEventsCannotStealResult()
    {
        Assert.IsFalse(battle.TakeBanner(8));
        battle.TakeBanner(9);
        Assert.IsFalse(battle.Repel(8));
        battle.Repel(9);
        Assert.IsFalse(battle.TryFinish(8,out _));
        Assert.IsTrue(battle.TryFinish(9,out bool won));
        Assert.IsFalse(won);
    }

    [Test] public void NoCaptainMeansNoDuel()
    {
        battle = new CapitalAssault(9,"");
        battle.TakeBanner(9);
        Assert.IsFalse(battle.Challenge(9,""));
        Assert.IsTrue(battle.Counterattack(9));
    }

    [Test] public void DuelSeparatesBothCombatantsFromBystanders()
    {
        battle.TakeBanner(9);
        Assert.IsFalse(battle.AllowsPair(9,"leader",false,null,true));
        battle.Challenge(9,"leader");
        Assert.IsTrue(battle.AllowsPair(9,"leader",false,null,true));
        Assert.IsTrue(battle.AllowsPair(9,null,true,"leader",false));
        Assert.IsFalse(battle.AllowsPair(9,"other",false,null,true));
        Assert.IsFalse(battle.AllowsPair(9,null,true,"other",false));
        Assert.IsFalse(battle.AllowsPair(9,null,false,"leader",false));
        Assert.IsFalse(battle.AllowsPair(9,"leader",false,null,false));
        Assert.IsTrue(battle.AllowsPair(9,"other",false,null,false));
        battle.Counterattack(9);
        Assert.IsTrue(battle.AllowsPair(9,"other",false,null,true));
        Assert.IsFalse(battle.AllowsPair(8,"other",false,null,true));
        battle.Repel(9);
        Assert.IsFalse(battle.AllowsPair(9,"leader",false,null,true));
    }
}
