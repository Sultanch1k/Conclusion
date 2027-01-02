using System;
using UnityEngine;

namespace Conclusion.World
{
    // Bread is for the one who plays as well. The time is his own and real: nobody gets hungry because somebody else has hurried the calendar.
    [Serializable] public sealed class HungerRules
    {
        [Tooltip("Real minutes from a full belly to an empty one, and how much sooner it goes with work and running")] public float minutes=25, toil=1.4f;
        [Tooltip("What a loaf in the hand and a dinner at a table give, of 100")] public float bread=25, dinner=60;
        [Tooltip("With what a new settler and somebody who was carried home begin")] public float start=80, rescued=40;
        [Tooltip("Below this he works slower. With nothing at all he hardly works")] public float hungry=30, slow=.8f, faint=.55f;
        [Tooltip("Wounds of the well fed close faster")] public float sated=70, mend=1.6f;
        [Tooltip("Health that goes every second with an empty belly, down to this. Hunger alone kills nobody")] public float drain=.35f, floor=25;
    }

    public sealed partial class HamletServer
    {
        HungerRules Hunger=>Rest.hunger;
        public bool Hungry=>Hero.Satiety<Hunger.hungry;
        // How well the hands obey.
        double Strength(Fighter f)=>f.Satiety<=0?Hunger.faint:f.Satiety<Hunger.hungry?Hunger.slow:1;
        double Mending(Fighter f)=>f.Satiety<=0?0:f.Satiety<Hunger.hungry?.5:f.Satiety>Hunger.sated?Hunger.mend:1;

        // The same on both sides of the wire. A guest only counts, the host decides.
        void Digest(Fighter f,float dt)
        {
            float spent=100/(Hunger.minutes*60)*dt*(f.Work || f.Rushing?Hunger.toil:1)*(Enjoys(f,Outlay.Bread)?Fisc.bread:1);
            f.Satiety=Mathf.Clamp(f.Satiety-spent,0,100);
        }
        void HungerTick(Fighter f,float dt)
        {
            if(f.Gone || f.Helpless || f.Fainting) return;
            float before=f.Satiety;
            Digest(f,dt);
            if(before>=Hunger.hungry && f.Satiety<Hunger.hungry) Say(f,"Ви зголодніли  •  праця йде повільніше, візьміть хліб у руки (3) й клацніть");
            if(f.Satiety>0) return;
            if(before>0) Say(f,"Ви знесилені з голоду  •  з’їжте щось");
            if(f.Health>Hunger.floor) f.Health=Mathf.Max(Hunger.floor,f.Health-Hunger.drain*dt);
        }
        internal static void Feed(Fighter f,float food)=>f.Satiety=Mathf.Clamp(f.Satiety+food,0,100);
    }
}
