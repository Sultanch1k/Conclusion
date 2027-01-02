using Conclusion.World;
using NUnit.Framework;

// A guest who walks ahead of the host's answer.
public class WalkTests
{
    [Test] public void AShortDifferenceIsLeftToSmallSteps()
    {
        var d=new Drift();
        for(int i=0;i<200;i++) Assert.False(d.Stuck(i%10<8?1.2f:.3f,.45f,i*.05f),"It keeps coming back by itself");
    }
    [Test] public void ADifferenceThatStaysMovesHimToTheHost()
    {
        var d=new Drift();
        float moved=-1;
        for(int i=0;i<60 && moved<0;i++) if(d.Stuck(1.5f,.45f,i*.05f)) moved=i*.05f;
        Assert.That(moved,Is.InRange(.8f,1.1f));
        Assert.False(d.Stuck(1.5f,.45f,moved+.05f),"The next time is counted from the beginning");
    }
    [Test] public void StandingStillASmallDifferenceIsEnough()
    {
        var d=new Drift();
        Assert.False(d.Stuck(.3f,.04f,10));
        Assert.True(d.Stuck(.3f,.04f,11));
        Assert.False(d.Stuck(.1f,.04f,12));
        Assert.False(d.Stuck(.1f,.04f,20));
    }
}
