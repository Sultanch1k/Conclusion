using System;
using UnityEngine;

namespace Conclusion.World
{
    public static class Nerve59 { public static float nerve59(this HorseData h,HorseLine l)=>Mathf.Clamp01(l.nerve+.15f*h.drill+(h.armour>0?.05f:0)); }
    // What may be put on a horse. Every thing is seen by everybody. What helps is cheap, what shines is dear. All numbers are a [ТЕСТ].
    public readonly struct Gear59
    {
        public readonly string name, gives; public readonly int price; public readonly byte part; public readonly Func<HorseData,bool> has; public readonly Action<HorseData> put;
        public Gear59(byte part,string name,int price,string gives,Func<HorseData,bool> has,Action<HorseData> put) { this.part=part; this.name=name; this.price=price; this.gives=gives; this.has=has; this.put=put; }
        public static readonly string[] parts={"Для дороги","Для війни","Для очей","Грива","Герб на крупі"};
        public static readonly Gear59[] all=
        {
            new(0,"козацьке сідло",60,"подих +12%, швидкість +2%",h=>h.saddle>=1,h=>h.saddle=1),
            new(0,"черкеське сідло",220,"подих +24%, швидкість +4%",h=>h.saddle>=2,h=>h.saddle=2),
            new(0,"сакви",50,"везуть речі окремо від наплічника",h=>h.bags,h=>h.bags=true),
            new(2,"дзвіночки",35,"дзвенять на скаку",h=>h.bells,h=>h.bells=true),
            new(0,"набірна вуздечка",90,"повертає на 10% швидше",h=>h.bridle,h=>h.bridle=true),
            new(0,"широкі стремена",70,"вершникові дістається на 10% менше ран",h=>h.stirrup,h=>h.stirrup=true),
            new(1,"шкіряний обладунок",450,"рани коня −20%, швидкість −3%",h=>h.armour==1,h=>h.armour=1),
            new(1,"сталевий обладунок",2800,"рани коня −35%, швидкість −6%",h=>h.armour==2,h=>h.armour=2),
            new(2,"перо над чолом",80,"",h=>h.plume==1,h=>h.plume=1),
            new(2,"пишний султан",600,"",h=>h.plume==2,h=>h.plume=2),
            new(2,"позолочені бляхи",3000,"",h=>h.gilt,h=>h.gilt=true),
            new(2,"парадна попона",900,"",h=>h.cape,h=>h.cape=true),
            new(3,"коротка",40,"",h=>h.mane==1,h=>h.mane=1),
            new(3,"довга",60,"",h=>h.mane==2,h=>h.mane=2),
            new(3,"у косах із золотом",160,"",h=>h.mane==3,h=>h.mane=3),
            new(3,"як від природи",0,"",h=>h.mane==0,h=>h.mane=0),
            new(4,"Гетьманщина",200,"",h=>h.crest==1,h=>h.crest=1),
            new(4,"Річ Посполита",200,"",h=>h.crest==2,h=>h.crest=2),
            new(4,"Запорозька Січ",200,"",h=>h.crest==3,h=>h.crest=3),
            new(4,"Московське царство",200,"",h=>h.crest==4,h=>h.crest=4),
            new(4,"Кримське ханство",200,"",h=>h.crest==5,h=>h.crest=5),
            new(4,"без герба",0,"",h=>h.crest==0,h=>h.crest=0),
            new(1,"без обладунку",0,"",h=>h.armour==0,h=>h.armour=0),
            new(2,"без пера",0,"",h=>h.plume==0,h=>h.plume=0),
            new(2,"без парадної попони",0,"",h=>!h.cape,h=>h.cape=false),
        };
        // What one button of the salon says: the number of the horse and of the thing, counted from 1.
        public const int Step=32;
        public static string Worn(HorseData h)
        {
            var s=""; void Add(string t)=>s+=(s==""?".  ":", ")+t;
            if(h.saddle>0) Add(all[h.saddle-1].name); if(h.bags) Add("сакви"); if(h.bridle) Add("набірна вуздечка"); if(h.stirrup) Add("широкі стремена"); if(h.armour>0) Add(all[5+h.armour].name);
            if(h.plume>0) Add(all[7+h.plume].name); if(h.gilt) Add("позолота"); if(h.cape) Add("парадна попона"); if(h.bells) Add("дзвіночки"); return s;
        }
        // How much of it is for the eyes: it goes into the fame of the horse.
        public static int Shine(HorseData h)=>h.plume*3+(h.gilt?15:0)+(h.cape?6:0)+(h.mane==3?3:0)+(h.crest>0?2:0)+h.armour*4;
    }
}
