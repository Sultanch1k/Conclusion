using System;
using UnityEngine;

namespace Conclusion.World
{
    public enum Faint { No, Dark, Pass, Wake }

    // Everything a person led by a player needs to fight, to be hurt and to lose. The hero and every guest have one,
    // so the rules below never ask who sits at which computer.
    public sealed class Fighter
    {
        readonly HamletServer host;
        internal HamletServer Host=>host;
        internal readonly Visitor guest;
        internal Fighter(HamletServer host,Visitor guest=null) { this.host=host; this.guest=guest; Health=host.hunt?host.hunt.health:100; Satiety=host.farm?host.farm.comfort.hunger.start:80; }

        HuntConfig Rules=>host.hunt;
        bool Mine=>guest is null;
        // A guest may leave while his arrow is still in the air.
        internal bool Gone=>!Mine && !guest;
        internal string Key=>Mine?HamletServer.Owner:guest.Key;
        internal string Name=>Mine?Link.PlayerName:guest.Name;
        // Whose subject he is.
        public Side Side { get; internal set; }
        public CharacterController Body=>Mine?host.player:guest.Body;
        public Transform At=>Body.transform;
        public Vector3 Place=>At.position;
        internal Stock Bag=>Mine?host.Bag:guest.Bag;
        internal Worker Skills=>Mine?host.HeroSkills:guest.Skills;
        // When the bare hook was last spoken of.
        internal float Told;
        public Item InHand=>Mine?host.InHand:guest.InHand;
        // The buried silver he digs for and where he stood when he began.
        public Belongings Dig { get; internal set; }
        internal Vector3 digFrom;
        // The line he has in the water, and his hand at breaking stone.
        public Angling Line { get; internal set; }
        public Rhythm Rhythm { get; }=new();
        // The workshop where he lends his own hands, and where he stood when he began.
        // The mace of the fair while it is in his hands.
        internal MaceRun Mace;
        internal WorldSite Bench; internal Vector3 benchFrom;
        public bool Rides=>InHand==Item.Horse && !Helpless;
        // His horses, the one under the saddle first.
        public StableData Stable { get; internal set; }=new();
        internal void Dismount() { if(Mine) host.Dismount(); else guest.Grip=Item.Count; }
        public Plight Plight=>Mine?host.Self:guest.Plight;
        public bool Helpless=>Plight.State!=Life.Active;
        public bool Airborne=>Mine?host.Airborne:guest.Legs.Airborne;
        public WorldSite Work=>Mine?host.Work:guest.Work;
        // What he makes with his bare hands, or null.
        public Handwork Making { get; internal set; }

        public float Health { get; internal set; }
        public int Harmed { get; internal set; }
        internal float lastHarm=-100, graceUntil=-1, rash=-100;
        // Animals and robbers leave the fallen alone and give them time to walk away.
        internal bool Spared=>Helpless || Time.time<graceUntil;
        internal bool Rushing=>Body.velocity.sqrMagnitude>25;
        internal bool Sneaking=>Body.velocity.sqrMagnitude<.3f || Drawing;

        public bool Drawing { get; internal set; }
        internal float drawStart, nextShot, nextStrike, strikeEnd, strikeAt=float.PositiveInfinity;
        internal bool Gun=>InHand==Item.Musket;
        // In the saddle the reins are "in hand", the sabre and the bow hang at the side.
        internal bool Bows=>InHand==Item.Bow || Rides && Bag[Item.Bow]>0;
        internal Item Blade=>!Rides?InHand:Bag[Item.Sabre]>0?Item.Sabre:Item.Horse;
        // Where on this ride the robbers wait. See Horses/Road.
        // Metres a second of the horse under him.
        internal float pace;
        internal float waylay; internal int waylayKind, checkedDay=-1;
        public float DrawShare=>Drawing?Mathf.Clamp01((Time.time-drawStart)/(Gun?Rules.musketDraw:Rules.draw)):0;
        public Vector3 AimWay { get; internal set; }=Vector3.forward;
        public float AimRange=>Gun?Rules.musketRange:Rules.range;
        internal Vector3 Eye=>Place+Vector3.up*(Rides?2.3f:1.45f)+HamletServer.Flatten(AimWay)*.7f;
        // The musket is loaded only while it is in the hands.
        public float Load { get; internal set; }=1;
        internal bool Armed=>Bag[Item.Bullet]>0 && Bag[Item.Powder]>0;
        public bool Loading=>Gun && Load<1 && !Helpless && Armed;
        public int Shots { get; internal set; }
        public int Blasts { get; internal set; }
        public Item Swung { get; internal set; }=Item.Count;
        internal int Strikes;
        public bool Striking=>Time.time<strikeEnd;
        // Whoever strikes turns to the one he strikes.
        internal Prey foe;
        // What a guest does arrives a little late. The host forgives him that much and no more.
        internal float Spare=>Mine?0:.2f;

        internal bool wears;
        public bool Armoured=>wears && Bag[Item.Armour]>0;
        // From one, new, to zero, broken.
        public float ArmourLeft { get; internal set; }=1;

        // The same for his tools, in the order of Gear.Worn. The first of a kind is the one in use.
        readonly float[] tools={1,1,1,1};
        public float ToolLeft(Item i)=>Array.IndexOf(Gear.Worn,i) is >=0 and var at?tools[at]:1;
        internal void Hone(Item i,float left) { if(Array.IndexOf(Gear.Worn,i) is >=0 and var at) tools[at]=Mathf.Clamp(left,.001f,1); }
        internal float[] Tools
        {
            get => (float[])tools.Clone();
            set { for(int i=0;i<tools.Length;i++) tools[i]=value!=null && i<value.Length?Mathf.Clamp(value[i],.001f,1):1; }
        }

        // The bench he sits on or the bed he lies in of his own will, and what a good rest gives for a while.
        public WorldSite Seat { get; internal set; }
        internal float sat;
        internal bool dines;
        public bool Dining=>Seat && dines;
        // Real seconds that are left.
        public float Fresh { get; internal set; }
        public float FreshGain { get; internal set; }
        public float Full { get; internal set; }
        // From 0, starving, to 100.
        public float Satiety { get; internal set; }
        // As long as the axe is sharp.
        public float Keen { get; internal set; }

        internal Faint faint;
        internal float faintFor;
        internal WorldSite bed;
        // The one after whom nobody was left standing takes the whole group home.
        internal bool last;
        public bool Fainting=>faint!=Faint.No;
        // How black this player's screen is.
        public float Veil=>faint switch { Faint.Dark=>Mathf.Clamp01(faintFor/Rules.defeat.fade), Faint.Pass=>1, Faint.Wake=>Mathf.Clamp01(1-faintFor/Rules.defeat.fade), _=>0 };
        public Transform SickBed=>bed?bed.transform:null;
        internal void Next(Faint f) { faint=f; faintFor=0; }
    }
}
