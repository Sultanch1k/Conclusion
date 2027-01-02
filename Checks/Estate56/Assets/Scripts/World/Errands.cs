using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    enum Errand : byte { Take, Finish, Drop }

    // What one household has promised to the village and how far the village trusts it.
    public sealed class Errands
    {
        public float reputation;
        public int done;
        public readonly List<Quest> taken=new();
        // Those from the board by the stall.
        public int Promised { get { int n=0; foreach(var q in taken) if(q.Board) n++; return n; } }
        internal void Trust(float change)=>reputation=Mathf.Clamp(reputation+change,0,100);
    }

    [Serializable] public sealed class Promise { public string name; public Quest quest; }
    // The board as one guest sees it.
    [Serializable] public sealed class BoardLetter
    {
        public float reputation;
        public int done;
        public Quest[] quests={};
        public Promise[] others={};
    }

    // Tasks of every household. There is one board by the stall, and whoever comes first takes the task.
    public sealed partial class HamletServer
    {
        const string Gone="Доручення вже недоступне";
        public const string Part="Здано";
        readonly Errands mine=new();
        readonly List<Quest> quests=new();
        readonly List<Promise> promises=new();
        // For the player at this computer: his own tasks first, then the board.
        public IReadOnlyList<Quest> Quests=>quests;
        // What the others have taken upon themselves.
        public IReadOnlyList<Promise> Promises=>promises;
        public float Reputation=>mine.reputation;
        public int QuestsDone=>mine.done;
        // The tier of the hardest task the village would trust this household with, and the trust a task needs.
        public int MostTier=>MostFor(mine);
        int MostFor(Errands e)=>1+Mathf.FloorToInt(e.reputation/Village.trustStep);
        public float TrustNeeded(Quest q)=>(q.tier-1)*Village.trustStep;
        // Nobody else looks at the board, so a task nobody wants can be taken down.
        public bool AloneAtBoard=>!Visiting && Hosted && Visitors.Count==0;

        // Households whose masters are here now.
        IEnumerable<(Visitor who,Errands of)> Parties()
        {
            if(Hosted) yield return (null,mine);
            foreach(var v in Visitors) yield return (v,v.Errands);
        }
        bool Held(string key)
        {
            foreach(var (_,e) in Parties()) if(e.taken.Exists(q=>q.Key==key)) return true;
            return false;
        }

        void Repost()
        {
            quests.Clear();
            quests.AddRange(mine.taken);
            quests.AddRange(board);
            if(!Visiting)
            {
                promises.Clear();
                foreach(var v in Visitors) foreach(var q in v.Errands.taken) promises.Add(new Promise{name=v.Name,quest=q});
            }
            QuestRevision++;
        }

        // ------------------------------------------------------------ causes far from the hamlet
        // Packs on the far roads and boars at the fields of the settlers. Each has its place on the map.
        void Afar(List<Quest> options,int most)
        {
            var seen=new HashSet<int>();
            foreach(var p in wild)
            {
                if(p.herd<=0 || !p.Alive || p is Bandit || p.deer || !seen.Add(p.herd)) continue;
                int alive=0;
                foreach(var x in wild) if(x.herd==p.herd && x.Alive) alive++;
                var at=p.transform.position;
                if(p.bear) { if(most>=3) options.Add(new Quest{kind=QuestKind.Hunt,target="Bear",need=1,tier=3,herd=p.herd,at=at}); }
                else if(p.wolf) options.Add(new Quest{kind=QuestKind.Hunt,target="Wolf",need=Mathf.Min(alive,most),tier=Mathf.Min(alive,most),herd=p.herd,at=at});
                else if(Spoiled(at)) options.Add(new Quest{kind=QuestKind.Hunt,target="Boar",need=Mathf.Min(alive,most),tier=Mathf.Min(alive,most),herd=p.herd,at=at});
            }
        }
        bool Spoiled(Vector3 at)
        {
            foreach(var f in Croplands()) if(f.Plot.Stage is Phase.Growing or Phase.Ready && Vector3.Distance(f.transform.position,at)<Village.spoil) return true;
            return false;
        }

        // Boars go from glade to glade, the mark on the map goes after them.
        bool Track()
        {
            bool moved=false;
            foreach(var (_,e) in Parties()) foreach(var q in e.taken) moved|=Track(q);
            foreach(var q in board) moved|=Track(q);
            return moved;
        }
        bool Track(Quest q)
        {
            if(q.kind==QuestKind.Letter)
            {
                // The one it is for goes about his day.
                if(q.have>=q.need || Addressee(q.target,out _) is not {} to || !to || (to.position-q.at).sqrMagnitude<100) return false;
                q.at=to.position;
                return true;
            }
            if(!q.Far || q.target!="Boar") return false;
            var p=Array.Find(wild,x=>x.herd==q.herd && x.Alive && x.gameObject.activeSelf);
            if(!p || (p.transform.position-q.at).sqrMagnitude<900) return false;
            q.at=p.transform.position;
            return true;
        }

        // ------------------------------------------------------------ the same rules for everybody
        string Take(Errands e,bool near,string id)
        {
            var q=board.Find(x=>x.id==id);
            if(q==null) return Gone;
            if(!near) return "Підійдіть до Микити";
            if(q.tier>MostFor(e)) return $"Для цього потрібна репутація {TrustNeeded(q):0}";
            if(e.Promised>=Village.hold) return "Спершу завершіть те, за що вже взялися";
            board.Remove(q);
            q.taken=true;
            q.until=Seconds+DaysFor(q)*86400;
            e.taken.Add(q);
            Repost();
            SaveSoon();
            return null;
        }

        // Goods may come in parts, because a backpack is small. The coins are paid for the last one.
        // Whoever has asked wants to hear the answer himself.
        string Finish(Fighter f,Errands e,FolkHouse asker,bool near,Stock bag,Stock store,string id,out int coins)
        {
            coins=0;
            var q=e.taken.Find(x=>x.id==id);
            if(q==null) return Gone;
            if((q.by ?? "")!=(asker==null?"":asker.Rule.id)) return "Доповідайте тому, хто доручив";
            if(!near) return "Підійдіть до Микити";
            // Both inventories change only after every step has succeeded.
            var purse=bag.Copy();
            var pantry=store?.Copy();
            var item=Item.Count;
            int brought=0;
            if(q.kind==QuestKind.Goods)
            {
                if(!Known(q.target,out item)) return Gone;
                int own=Math.Min(purse[item],q.need-q.have), rest=Math.Min(pantry?[item] ?? 0,q.need-q.have-own);
                if(own>0 && !purse.Take(item,own) || rest>0 && !pantry.Take(item,rest)) return "Ще не все готово";
                brought=own+rest;
            }
            bool whole=q.have+brought>=q.need;
            if(!whole && brought==0) return "Ще не все готово";
            int pay=RewardFor(Knows(f,Course.Finance),q);
            if(whole && !purse.Add(Item.Coin,pay)) return "Немає місця для монет";
            bag.Commit(purse);
            store?.Commit(pantry);
            if(brought>0)
            {
                if(asker==null) Market.Receive(item,brought); else Stow(asker,item,brought);
                Deed(f,Course.Supply,brought);
            }
            if(!whole)
            {
                q.have+=brought;
                Repost();
                SaveSoon();
                return $"{Part} {q.have} із {q.need}. Решту можна принести потім";
            }
            coins=pay;
            Deed(f,Course.Finance,pay);
            Did(f,Feat.Errand); Toiled(f,Effort.Errand,"order"+FolkDays+" "+Mathf.FloorToInt((float)Seconds),2);
            e.taken.Remove(q);
            if(asker==null) e.Trust(TrustFor(q));
            else
            {
                var r=RegardOf(TiesOf(e),asker.Rule.id);
                Warm(r,TrustOf(q)*Warmth(f));
                r.done++;
                FolkRevision++;
                Serviced(f,asker,q);
            }
            e.done++;
            Repost();
            SaveSoon();
            return null;
        }

        bool Drop(Errands e,string id,out string price)
        {
            price=null;
            if(e.taken.Find(x=>x.id==id) is {} q) { e.taken.Remove(q); price=Disappoint(e,q); }
            else if(!AloneAtBoard || board.RemoveAll(x=>x.id==id)==0) return false;
            Repost();
            SaveSoon();
            return true;
        }

        // Counts for every household that had a hand in it, whoever struck last.
        internal void Felled(Prey p)
        {
            SharedVictory(p);
            Mourn(p);
            bool changed=false;
            foreach(var (who,e) in Parties())
            {
                if(p.Hands.Count>0 && !p.Hands.Contains(who?who.Key:Owner)) continue;
                if(p.Hands.Count>0) { Deed(who?who.Fighter:Hero,Course.Tactics,1); if(p is Bandit or Trooper) { Did(who?who.Fighter:Hero,Feat.Bandit); Toiled(who?who.Fighter:Hero,Effort.Defence,"foe"+Mathf.FloorToInt((float)Seconds)); } }
                // A band is counted at its hideout, see Thinned.
                bool Fits(Quest x)=>x.kind==QuestKind.Hunt && !x.Band && x.target==p.Breed && x.have<x.need;
                var q=e.taken.Find(x=>x.Far && x.herd==p.herd && Fits(x)) ?? e.taken.Find(x=>!x.Far && Fits(x));
                if(q==null) continue;
                q.have++;
                changed=true;
            }
            if(changed) Repost();
        }

        // ------------------------------------------------------------ guests
        internal string ServeErrand(Visitor v,Errand what,string id)
        {
            if(v.Fighter.Helpless) return "Ви поранені";
            bool near=Beside(v,trader,Late);
            switch(what)
            {
                case Errand.Take: return Take(v.Errands,near,id) ?? "Доручення прийнято";
                // His chest is far away, so he brings everything in the backpack, as for a sale.
                case Errand.Finish: return Finish(v.Fighter,v.Errands,null,near,v.Bag,null,id,out int coins) ?? $"Дякуємо!  +{coins} монет";
                case Errand.Drop: return Drop(v.Errands,id,out var price)?"Ви відмовилися"+(price==null?"":"  •  "+price):Gone;
                default: return Gone;
            }
        }
        internal BoardLetter BoardFor(Visitor v)
        {
            var list=new List<Quest>(v.Errands.taken);
            list.AddRange(board);
            var others=new List<Promise>();
            foreach(var (who,e) in Parties()) if(who!=v) foreach(var q in e.taken) others.Add(new Promise{name=who?who.Name:Link.PlayerName,quest=q});
            return new BoardLetter{reputation=v.Errands.reputation,done=v.Errands.done,quests=list.ToArray(),others=others.ToArray()};
        }
        void PackErrands(Visitor v,GuestData d)
        {
            d.reputation=v.Errands.reputation;
            d.questsDone=v.Errands.done;
            d.quests=v.Errands.taken.ConvertAll(q=>q.Shift(-Seconds)).ToArray();
        }
        void UnpackErrands(GuestData d,Visitor v)
        {
            v.Errands.reputation=d==null || d.reputation<0?Village.reputation:d.reputation;
            if(d==null) return;
            v.Errands.done=d.questsDone;
            foreach(var q in d.quests) if(Somebodys(q)) v.Errands.taken.Add(q.Shift(Seconds));
        }

        // ------------------------------------------------------------ on the guest's computer
        string AskErrand(string sender,string id,Errand what)
        {
            if(sender!=Owner || !Link.Current || !quests.Exists(q=>q.id==id)) return Gone;
            Link.Current.AskErrand(id,what);
            return null;
        }
        internal void Own(BoardLetter l)
        {
            mine.reputation=l.reputation;
            mine.done=l.done;
            mine.taken.Clear();
            board.Clear();
            foreach(var q in l.quests) if(q!=null && q.Good()) (q.taken?mine.taken:board).Add(q);
            promises.Clear();
            foreach(var p in l.others) if(p?.quest!=null && p.quest.Good()) promises.Add(p);
            Repost();
        }
    }
}
