using Conclusion.World;
using NUnit.Framework;

// When the mouse looks round and when it is a cursor.
public class Sight60Tests
{
    static bool Look(bool chosen=true,bool front=true,bool layer=false,bool placing=false,bool key=false,bool aims=false)=>Sight.Holds(chosen,front,layer,placing,key,aims);

    [Test] public void WalkingAndRidingNeedNoButton() { Assert.True(Look()); }
    [Test] public void WhateverAsksForAChoiceBringsTheCursor()
    {
        Assert.False(Look(layer:true)); Assert.False(Look(placing:true)); Assert.False(Look(key:true)); Assert.False(Look(layer:true,aims:true));
    }
    [Test] public void AnotherProgramGetsItsMouseBack() { Assert.False(Look(front:false)); Assert.False(Look(front:false,aims:true)); }
    [Test] public void TheOldWayStays() { Assert.False(Look(chosen:false)); Assert.True(Look(chosen:false,aims:true)); Assert.True(Look(key:true,aims:true)); }
}
