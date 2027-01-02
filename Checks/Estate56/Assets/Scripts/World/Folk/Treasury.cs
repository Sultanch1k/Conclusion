using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // What the money of a state can buy for its people.
    public enum Outlay : byte { Watch, Bread, Crafts, Arms }
    [Serializable] public sealed class Outgo { public Outlay what; public string name="", note="", word=""; public int cost; }

    // The owner asked for it on 28.12.2026: whoever keeps the taxes sets any tax on every purchase in his state, up to the whole price,
    // and a part of the money leaves the world for good. Every number is a [ТЕСТ].
    [Serializable] public sealed class TaxRules
    {
        public int start=5, step=5, most=100;
        [Tooltip("The part of every tax that is used up on the way: this money is gone")] public float wear=.4f;
        [Tooltip("The part of the keeper, he gets it with his pay")] public float share=.05f;
        [Tooltip("What lies in the treasury above this melts every morning by this part")] public int calm=300;
        public float melt=.1f;
        [Tooltip("Days that one outlay lasts")] public int days=3;
        public Outgo[] list=
        {
            new(){what=Outlay.Watch,name="Посилена варта",note="розбійники на цій землі приходять слабшими ватагами",word="платить за посилену варту на шляхах",cost=150},
            new(){what=Outlay.Bread,name="Хліб із громадської комори",note="усі піддані голодніють удвічі повільніше",word="відчиняє громадську комору",cost=180},
            new(){what=Outlay.Crafts,name="Знаряддя для майстрів",note="будь-яка праця підданих іде на 10% швидше",word="купує знаряддя для майстрів",cost=220},
            new(){what=Outlay.Arms,name="Припас для війська",note="вояки цієї сторони витриваліші на п’яту частину",word="купує припас для війська",cost=260}
        };
        public int easier=2;
        public float bread=.5f, crafts=.1f, arms=1.2f;
        [Header("The man of the camp")] [Tooltip("Coins a homestead has on average: from each of these on he takes one step more")] public int[] rich={400,1000,2500};
        [Tooltip("He spends when so many times the price lies there")] public float reserve=1.4f;
    }

    // The side of the hetman is "Host", the town is "Crown", a community that rules itself goes by its own number.
    [Serializable] public sealed class StateData
    {
        public string id="";
        // Coins in the treasury, and what has left the world for good. A community keeps its coins in its own book.
        public int tax, coins, gone;
        // The day of the last change, and the first day without each outlay.
        public int day=-1;
        public int[] until={-1,-1,-1,-1};
        // The rest of a coin that has not been used up yet.
        public float rest;
        internal bool Good()=>!string.IsNullOrEmpty(id) && tax>=0 && tax<=100 && coins>=0 && gone>=0 && until!=null && until.Length==4 && rest>=0 && rest<=1;
    }

    public sealed partial class HamletServer
    {
        const string HostState="Host", CrownState="Crown", TsarState="Tsar", KhanState="Khan";
        TaxRules Fisc=>farm.taxes;
        readonly List<StateData> states=new();
        public IReadOnlyList<StateData> States=>states;

        void InitStates()
        {
            states.Clear();
            foreach(var id in new[]{HostState,CrownState,TsarState,KhanState}) states.Add(new StateData{id=id,tax=Fisc.start});
        }
        // ------------------------------------------------------------ whose land it is
        static string StateOf(Side s)=>s==Side.Crown?CrownState:s==Side.Tsar?TsarState:s==Side.Khan?KhanState:HostState;
        // Only a community with liberties taxes for itself, the others live under the ruler of the land.
        public string StateAt(int lot)=>RealmAt(lot) is {} r && r.stage!=Bond.Band?r.id:StateOf(SideOf(lot));
        public string StateAt(FolkHouse h)=>h.Rule.side==Side.Free?"":h.Rule.side!=Side.Host?StateOf(h.Rule.side):h.Rule.army?HostState:WellState;
        // The market and the village by the well.
        public string WellState=>Reeves is {} r?r.id:HostState;
        public string MyState=>MyRealm is {} r && r.stage!=Bond.Band?r.id:StateOf(MySide);
        string StateOf(Fighter f)=>f==Hero?MyState:RealmOf(f.Key) is {} d && d.stage!=Bond.Band?d.id:StateOf(f.Side);
        public string NameOfState(string id)=>id==HostState?Labels.Name(Side.Host):id==CrownState?Labels.Name(Side.Crown):id==TsarState?Labels.Name(Side.Tsar):id==KhanState?Labels.Name(Side.Khan):RealmNamed(id)?.name ?? "";
        // One's own first, then the two great ones and every community that taxes for itself.
        public List<string> Countries()
        {
            var list=new List<string>{MyState};
            foreach(var id in new[]{HostState,CrownState,TsarState,KhanState}) if(!list.Contains(id)) list.Add(id);
            foreach(var r in Realms) if(r.stage!=Bond.Band && !list.Contains(r.id)) list.Add(r.id);
            return list;
        }
        public StateData State(string id)
        {
            var s=states.Find(x=>x.id==id);
            // The first purchase or decree of a new community opens its book.
            if(s==null && !Visiting && realms.Exists(r=>r.id==id)) states.Add(s=new StateData{id=id});
            return s;
        }
        public int TaxAt(string state)=>State(state)?.tax ?? 0;
        public int CoinsOf(string state)=>Visiting || realms.Find(r=>r.id==state) is not {} d?State(state)?.coins ?? 0:d.coins;
        void Pay(StateData s,int coins) { if(realms.Find(r=>r.id==s.id) is {} d) { d.coins=Mathf.Max(0,d.coins+coins); realmRevision++; } else s.coins=Mathf.Max(0,s.coins+coins); }
        public bool Enjoys(string state,Outlay what)=>State(state) is {} s && s.until[(int)what]>FolkDays;
        // The soldiers of a side, or of any free community that has paid for it.
        internal bool Armed(Side side)=>side!=Side.Free?Enjoys(StateOf(side),Outlay.Arms):states.Exists(s=>KeeperOf(s.id)==null && s.until[(int)Outlay.Arms]>FolkDays);
        bool Enjoys(Fighter f,Outlay what)=>Enjoys(StateOf(f),what);

        // ------------------------------------------------------------ the tax
        public static int TaxOn(int coins,int tax)=>coins<=0 || tax<=0?0:(coins*tax+50)/100;
        public int TaxOn(int coins,string state)=>TaxOn(coins,TaxAt(state));
        // A part of it feeds those who gather it and is gone, a little goes to the keeper, the rest lies in the treasury.
        void Collect(string state,int coins)
        {
            if(coins<=0 || State(state) is not {} s) return;
            s.rest+=coins*Fisc.wear;
            int gone=Mathf.Min(coins,Mathf.FloorToInt(s.rest));
            s.rest=Mathf.Clamp01(s.rest-gone);
            s.gone+=gone;
            if(KeeperOf(state) is {} k && Now(k) is {} d && d.holder!="") d.till+=coins*Fisc.share;
            Pay(s,coins-gone);
            FolkRevision++;
        }

        // ------------------------------------------------------------ who keeps it
        // The helper of the quartermaster and the councillor of the town have it with their posts.
        public Rank KeeperOf(string state)=>state==HostState?Named("Steward"):state==CrownState?Named("Councillor"):null;
        bool Keeps(Fighter f,string state)=>KeeperOf(state) is {} k?Held(f) is {} d && d.id==k.id:May(realms.Find(r=>r.id==state),f.Key,Trustee.Treasurer);
        public bool Keeps(string state)=>KeeperOf(state) is {} k?MyRank==k:RealmNamed(state) is {mine:true,keeps:true};
        public string KeeperName(string state)=>KeeperOf(state) is {} k?(NewsOf(k) is {} n?$"{k.name} {n.name}":k.name):state==TsarState?"воєвода":state==KhanState?"митник":"засновник і скарбник громади";

        // One door for both wishes: a new tax, or an outlay.
        public bool Tax(string sender,string state,bool spend,int value)
        {
            if(!Active || sender!=Owner) return false;
            if(Visiting) { if(!Link.Current) return false; Link.Current.AskTax(state,spend,value); return true; }
            bool ok=Tax(Hero,state,spend,value,out var note);
            if(note!=null) Report(note);
            return ok;
        }
        internal string ServeTax(Visitor v,string state,bool spend,int value) { Tax(v.Fighter,state,spend,value,out var note); return note; }
        bool Tax(Fighter f,string state,bool spend,int value,out string note)
        {
            note=null;
            if(State(state) is not {} s) return false;
            if(!Keeps(f,state)) { note="Податками тут відає "+KeeperName(state); return false; }
            note=spend?Spend(s,value):Rate(s,value);
            if(note!=null) return false;
            note=spend?$"{Fisc.list[value].name}  •  на {Fisc.days} дні":$"Податок на купівлю тепер {s.tax}%";
            SaveSoon();
            return true;
        }
        string Rate(StateData s,int tax)
        {
            if(tax<0 || tax>Fisc.most) return "Податок буває від 0 до 100 відсотків";
            if(tax==s.tax) return "Такий податок уже встановлено";
            if(s.day==FolkDays) return "Податок міняють раз на день, на світанку можна знову";
            s.day=FolkDays;
            Change(s,tax);
            return null;
        }
        void Change(StateData s,int tax)
        {
            bool up=tax>s.tax;
            s.tax=tax;
            // Whoever stands at the counter has to see the new sum first.
            Market.Stir();
            FolkRevision++;
            VenueRevision++;
            Proclaim("",$"{NameOfState(s.id)}  •  податок на купівлю {(up?"піднято":"знижено")} до {tax}%");
        }
        string Spend(StateData s,int what)
        {
            if((uint)what>=(uint)Fisc.list.Length) return "Такої витрати немає";
            var o=Fisc.list[what];
            if(s.until[(int)o.what]>FolkDays) return "Це вже оплачено";
            if(CoinsOf(s.id)<o.cost) return $"У казні {CoinsOf(s.id)} монет, потрібно {o.cost}";
            Pay(s,-o.cost);
            s.gone+=o.cost;
            s.until[(int)o.what]=FolkDays+Fisc.days;
            if(realms.Find(r=>r.id==s.id) is {} d) Record(d,o.name,-o.cost);
            FolkRevision++;
            Proclaim("",$"{NameOfState(s.id)} {o.word}");
            return null;
        }

        // ------------------------------------------------------------ every morning
        void TaxDawn()
        {
            states.RemoveAll(s=>KeeperOf(s.id)==null && !realms.Exists(r=>r.id==s.id));
            foreach(var s in states)
            {
                int over=CoinsOf(s.id)-Fisc.calm;
                if(over>0) { int gone=Mathf.CeilToInt(over*Fisc.melt); Pay(s,-gone); s.gone+=gone; if(realms.Find(r=>r.id==s.id) is {} d) Record(d,"Утримання скарбниці",-gone); }
                if(KeeperOf(s.id) is not {} k || Now(k) is not {holder:""}) continue;
                // The man of the camp follows the money: the more of it people have, the more he takes, one step a day.
                int wish=Fisc.start+Fisc.step*Array.FindAll(Fisc.rich,n=>Wealth(s.id)>=n).Length;
                if(wish!=s.tax) Change(s,s.tax+Mathf.Clamp(wish-s.tax,-Fisc.step,Fisc.step));
                for(int i=0;i<Fisc.list.Length;i++)
                {
                    int at=(FolkDays+i)%Fisc.list.Length;
                    if(CoinsOf(s.id)>=Fisc.list[at].cost*Fisc.reserve && Spend(s,at)==null) break;
                }
            }
            FolkRevision++;
        }
        // Coins that one homestead of this state has on average, on the man himself and in his chest.
        int Wealth(string state)
        {
            int sum=0, n=0;
            foreach(var f in Fighters) if(!f.Gone && StateOf(f)==state) { n++; sum+=f.Bag[Item.Coin]+(StoreOf(LotOf(f))?[Item.Coin] ?? 0); }
            return n==0?0:sum/n;
        }

        // ------------------------------------------------------------ saving
        StateData[] CaptureStates()=>states.ToArray();
        // For a guest the coins of a community are written in as well.
        StateData[] StatesFor()=>states.ConvertAll(s=>new StateData{id=s.id,tax=s.tax,coins=CoinsOf(s.id),gone=s.gone,day=s.day,until=s.until}).ToArray();
        void RestoreStates(StateData[] list)
        {
            InitStates();
            Own(list);
        }
        void Own(StateData[] list)
        {
            if(!Fine(list)) return;
            foreach(var s in list) { states.RemoveAll(x=>x.id==s.id); states.Add(s); }
        }
        internal static bool Fine(StateData[] list)=>list!=null && Array.TrueForAll(list,s=>s!=null && s.Good());
    }
}
