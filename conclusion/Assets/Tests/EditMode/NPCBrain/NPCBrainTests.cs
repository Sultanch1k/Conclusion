using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Conclusion.AI;

public class NPCBrainTests : INPCWorld
{
    class Target : IOrderTarget
    {
        public Act Action { get; set; }
        public int MinimumAge { get; set; } = 6;
        public float Distance { get; set; }
        public bool Interruptible => true;
        public bool Open = true, Space = true;
        public int Starts, Stops, Checks;
        public Progress Path = Progress.Done, Result = Progress.Running;
        public bool Available(out string reason) { Checks++; reason = "closed"; return Open; }
        public bool Reserve(out string reason) { reason = "full"; return Space; }
        public Progress Approach(out string reason) { reason = "path"; return Path; }
        public bool Begin(out string reason) { Starts++; reason = null; return true; }
        public Progress Poll(out string reason) { reason = "failed"; return Result; }
        public void Complete() { }
        public void Interrupt() => Stops++;
    }

    public bool IsServer { get; set; }
    bool near;
    readonly Dictionary<Act,Target> targets = new Dictionary<Act,Target>();
    public IOrderTarget Resolve(string c, string id, Kind k) =>
        System.Enum.TryParse(id, out Act a) && targets.TryGetValue(a, out var t) ? t : null;
    public bool CanOrder(string p, string c, Kind k, IOrderTarget t, out string reason)
    { reason = "distance"; return near; }
    public IOrderTarget Find(NPCDecisionContext c, Act a) => targets.TryGetValue(a, out var t) ? t : null;
    Target Add(Act a) => targets[a] = new Target { Action = a };
    NPCBrainConfig cfg;
    NPCNeedsConfig balance;
    NPCDecisionContext ctx;
    NPCBrain brain;
    NPCNeedsService needs;
    NPCOrderQueue Q => brain.Orders;
    NPCNeedsState S => ctx.State;
    bool Give(Kind k = Kind.Forced, Act a = Act.Work, string id = "1", string p = "owner") =>
        Q.RequestGiveOrder(p, id, k, a.ToString(), Q.Revision, 0);

    [SetUp] public void Setup()
    {
        targets.Clear();
        near = IsServer = true;
        cfg = ScriptableObject.CreateInstance<NPCBrainConfig>();
        balance = ScriptableObject.CreateInstance<NPCNeedsConfig>();
        needs = new NPCNeedsService(balance);
        Reset();
        Add(Act.Work);
    }

    void Reset(float food = 100, float energy = 100, float social = 100)
    {
        brain?.Dispose();
        ctx = new NPCDecisionContext(new NPCNeedsState("npc", food, energy, 100, social), "owner", 20);
        brain = new NPCBrain(this, ctx, needs, cfg, 42);
    }

    [TearDown] public void Cleanup()
    {
        brain.Dispose();
        Object.DestroyImmediate(cfg);
        Object.DestroyImmediate(balance);
    }

    [Test] public void ForcedPreemptsJobAndExpires()
    {
        Give(Kind.Permanent);
        brain.Decide(0);
        var job = Q.Get(Kind.Permanent);
        Give(id:"2");
        var forced = Q.Get(Kind.Forced);
        brain.Decide(1);
        Assert.AreEqual(Status.Active, forced.Status);
        Assert.AreEqual(Status.Paused, job.Status);
        brain.Decide(14400);
        Assert.AreEqual(Status.Expired, forced.Status);
        Assert.AreEqual(Status.Active, job.Status);
    }

    [Test] public void CompletedForcedIsRemoved()
    {
        targets[Act.Work].Result = Progress.Done;
        Give();
        brain.Decide(0);
        Assert.IsNull(Q.Get(Kind.Forced));
    }

    [Test] public void EscortEndsWithEvent()
    {
        Add(Act.Escort);
        Give(Kind.Situational, Act.Escort);
        brain.Decide(0);
        var o = Q.Get(Kind.Situational);
        Q.EndEvent("1");
        Assert.AreEqual(Status.Completed, o.Status);
        Assert.AreEqual(Act.None, brain.Current);
    }

    [Test] public void PausesWalksEatsAndResumes()
    {
        Reset(14);
        Give();
        brain.Decide(0);
        var food = Add(Act.Eat);
        food.Path = Progress.Running;
        food.Result = Progress.Done;
        needs.AdvanceTime(S, 1);
        Assert.True(brain.Dirty);
        brain.Decide(3600);
        Assert.AreEqual(Status.Paused, Q.Get(Kind.Forced).Status);
        Assert.AreEqual(0, food.Starts);
        Assert.AreEqual(9, S.Satiety);
        food.Path = Progress.Done;
        brain.Decide(3601);
        Assert.AreEqual(49, S.Satiety);
        brain.Decide(3602);
        Assert.AreEqual(89, S.Satiety);
        brain.Decide(3603);
        Assert.AreEqual(Status.Active, Q.Get(Kind.Forced).Status);
    }

    [Test] public void NoBedCapacityNoSleep()
    {
        Reset(80, 5);
        var bed = Add(Act.Sleep);
        bed.Space = false;
        brain.Decide(0);
        Assert.AreEqual(0, bed.Starts);
        bed.Space = true;
        brain.Decide(12);
        Assert.AreEqual(NPCActivityMode.Sleeping, S.ActivityMode);
        needs.AdvanceTime(S, 9);
        brain.Decide(32412);
        Assert.AreEqual(NPCActivityMode.Resting, S.ActivityMode);
    }

    [Test] public void FoodBeforeSleep()
    {
        Reset(5, 5);
        Add(Act.Eat);
        Add(Act.Sleep);
        brain.Decide(0);
        Assert.AreEqual(Act.Eat, brain.Current);
    }

    [Test] public void DefensePrioritySwitch()
    {
        Reset(5);
        Add(Act.Defend);
        Add(Act.Eat);
        ctx.Threat = true;
        brain.Decide(0);
        Assert.AreEqual(Act.Eat, brain.Current);
        cfg.DefenseBeforeCritical = true;
        brain.Decide(1);
        Assert.AreEqual(Act.Defend, brain.Current);
        cfg.DefenseBeforeCritical = false;
        ctx.LifeThreat = true;
        brain.Decide(2);
        Assert.AreEqual(Act.Defend, brain.Current);
    }

    [Test] public void TheWoundedComeBeforeWorkAndHungerButAfterDanger()
    {
        Reset(5);
        Add(Act.Defend);
        Add(Act.Eat);
        Add(Act.Protect);
        Give();
        ctx.Help = true;
        brain.Decide(0);
        Assert.AreEqual(Act.Protect, brain.Current);
        ctx.LifeThreat = true;
        brain.Decide(1);
        Assert.AreEqual(Act.Defend, brain.Current);
        ctx.LifeThreat = false;
        ctx.Help = false;
        brain.Decide(2);
        Assert.AreEqual(Act.Eat, brain.Current);
    }

    [Test] public void CombatIgnoresNeedsAndJobs()
    {
        Reset(5, 5);
        Add(Act.Fight);
        Add(Act.Eat);
        Add(Act.Protect);
        Add(Act.Defend);
        Give();
        brain.SetMode(Mode.Combat);
        brain.Decide(0);
        needs.AdvanceTime(S, 100);
        Assert.AreEqual(5, S.Satiety);
        Assert.AreEqual(Act.Fight, brain.Current);
        Give(Kind.Situational, Act.Protect, "2");
        brain.Decide(1);
        Assert.AreEqual(Act.Protect, brain.Current);
        ctx.Threat = true;
        brain.Decide(2);
        Assert.AreEqual(Act.Defend, brain.Current);
    }

    [Test] public void BlockedUntilRecheck()
    {
        int alerts = 0;
        brain.NotifyOwner += (owner,id,reason) => alerts++;
        var t = targets[Act.Work];
        Give();
        t.Open = false;
        var o = Q.Get(Kind.Forced);
        for (int i=0; i<100; i++) brain.Decide(i);
        Assert.AreEqual(3, o.RetryCount);
        Assert.AreEqual(1, alerts);
        Assert.AreEqual(Status.Blocked, o.Status);
        Assert.AreEqual(0, t.Starts);
        t.Open = true;
        Q.ConditionsChanged();
        brain.Decide(100);
        Assert.AreEqual(1, t.Starts);
    }

    [TestCase(11, Act.Flee)]
    [TestCase(15, Act.Retreat)]
    public void AgeRestrictions(int age, Act response)
    {
        ctx.Age = age;
        targets[Act.Work].MinimumAge = 16;
        Assert.False(Give());
        Add(Act.Fight);
        Assert.False(Give(Kind.Situational, Act.Fight));
        Add(response);
        brain.SetMode(Mode.Combat);
        brain.Decide(0);
        Assert.AreEqual(response, brain.Current);
    }

    [Test] public void ServerValidation()
    {
        Assert.False(Give(p:"stranger"));
        near = false;
        Assert.False(Give());
        near = true;
        targets[Act.Work].Open = false;
        Assert.False(Give());
        targets[Act.Work].Open = true;
        Assert.True(Give());
        Assert.False(Give());
        Assert.False(Give(id:"2", p:"stranger"));
        Assert.False(Q.RequestGiveOrder("owner","2",Kind.Forced,"Work",0,1));
        Assert.AreEqual("1", Q.Get(Kind.Forced).OrderId);
        IsServer = false;
        Assert.False(Give(id:"3"));
        brain.Decide(1);
        Assert.AreEqual(Act.None, brain.Current);
    }

    [Test] public void FreeActionsAreBounded()
    {
        Add(Act.Socialize).Distance = 11;
        Add(Act.Inspect).Open = false;
        var w = Add(Act.Wander);
        brain.Decide(0);
        brain.Decide(1);
        Assert.AreEqual(1, w.Starts);
        brain.Decide(cfg.MaxFreeSeconds);
        Assert.AreEqual(Act.None, brain.Current);
        Assert.AreEqual(1, w.Stops);
    }

    [Test] public void SeedAndSocialBonus()
    {
        cfg.MaxFreeSeconds = 1;
        cfg.CooldownSeconds = 0;
        Add(Act.Socialize);
        Add(Act.Wander);
        string Sequence(int social)
        {
            Reset(social:social);
            var result = new System.Text.StringBuilder();
            for (int i=0;i<500;i++)
            {
                brain.Decide(i);
                result.Append(brain.Current == Act.Socialize ? 's' : 'w');
            }
            return result.ToString();
        }
        var normal = Sequence(30);
        Assert.AreEqual(normal, Sequence(30));
        Assert.Greater(Sequence(29).Split('s').Length, normal.Split('s').Length);
    }

    [Test] public void LostPathReleasesAndRetriesAfterCooldown()
    {
        Reset(5);
        var food = Add(Act.Eat);
        food.Path = Progress.Failed;
        brain.Decide(0);
        Assert.AreEqual(1, food.Stops);
        food.Path = Progress.Done;
        food.Result = Progress.Done;
        brain.Decide(1);
        Assert.AreEqual(5, S.Satiety);
        brain.Decide(cfg.CooldownSeconds);
        Assert.AreEqual(45, S.Satiety);
        Assert.AreEqual(1, food.Starts);
    }

    [Test] public void AssetLoads()
    {
        var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<NPCBrainConfig>("Assets/Configs/NPC/NPCBrainConfig.asset");
        Assert.AreEqual(40, asset.Wander);
        Assert.AreEqual(1, asset.ActiveSeconds);
    }

    [Test] public void CancelAndReplaceReleaseRunningJob()
    {
        Give(Kind.Permanent);
        brain.Decide(0);
        var old = Q.Get(Kind.Permanent);
        Give(Kind.Permanent, id:"new");
        Assert.AreEqual(Status.Cancelled, old.Status);
        Assert.AreEqual(1, targets[Act.Work].Stops);
        brain.Decide(1);
        Assert.False(Q.Cancel("other", Kind.Permanent, "new"));
        Assert.True(Q.Cancel("owner", Kind.Permanent, "new"));
        Assert.AreEqual(2, targets[Act.Work].Stops);
    }

    [Test] public void ExpiredWhileEatingCannotResume()
    {
        Reset(5);
        Add(Act.Eat);
        Give();
        brain.Decide(0);
        brain.Decide(14401);
        Assert.IsNull(Q.Get(Kind.Forced));
        Assert.AreEqual(0, targets[Act.Work].Starts);
    }

    [Test] public void BatchesAndDetail()
    {
        var scheduler = new NPCBehaviorScheduler(cfg);
        var brains = new List<NPCBrain>();
        for (int i=0;i<100;i++)
        {
            var c = new NPCDecisionContext(new NPCNeedsState(i.ToString(),100,100,100,100),"a",20);
            var b = new NPCBrain(this,c,needs,cfg,i);
            brains.Add(b);
            scheduler.Register(b, i==99 ? Detail.Inactive : Detail.Reduced);
        }
        Assert.AreEqual(32, scheduler.Pump(0));
        scheduler.HeadlessSimMode(0, 9);
        Assert.AreEqual(99, brains.FindAll(b => !b.Dirty).Count);
        Assert.AreEqual(0, scheduler.Pump(9));
        Assert.AreEqual(32, scheduler.Pump(10));
        foreach (var b in brains) b.Dispose();
    }
}
