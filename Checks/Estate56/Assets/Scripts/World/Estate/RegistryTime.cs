using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Conclusion.World
{
    // Bills, two clocks of neglect, the hammer, and the papers of older worlds.
    public sealed partial class Registry
    {
        // ------------------------------------------------------------ bills
        // Only what the master of the title owes. What his lodger owes never touches the yard.
        public int Debt(Title56 t)=>t==null?0:(int)Math.Min(int.MaxValue,D.bills.Where(b=>b.title==t.id && b.who==t.who).Sum(b=>(long)b.left));
        public Bill56[] BillsOf(Household56 h)=>D.bills.Where(b=>b.who==h.id && b.left>0).OrderBy(b=>b.made).ThenBy(b=>b.period).ToArray();
        public Said Pay(Household56 h,string title,int sum)
        {
            var list=BillsOf(h).Where(b=>string.IsNullOrEmpty(title) || b.title==title).ToArray();
            if(list.Length==0) return "Платити нічого";
            long owed=list.Sum(b=>(long)b.left);
            if(sum<=0) return "Вкажіть суму";
            sum=(int)Math.Min(sum,owed);
            if(Means(h)<sum || !Take(h,sum)) return $"Потрібно монет: {sum}. У вас {Means(h)}";
            int left=sum;
            // The oldest first: a part of the sum does not make the old debt any younger.
            foreach(var b in list)
            {
                int n=Math.Min(left,b.left); if(n<=0) break;
                b.left-=n; left-=n;
                if(Home(b.to) is {} host) { Give(host,n); b.paidTo=host.id; }
                // The power over the land is asked now, not when the bill was written.
                else { b.paidTo=Title(b.title) is {} t && Of(t.address) is {} a?w.Ruler(a):b.to; ToState(b.paidTo,n); }
            }
            Log("оплата",h.id,title,"залишилося "+(owed-sum),sum); Touch();
            return new Said(true,owed==sum?$"Сплачено {sum}. Боргу немає":$"Сплачено {sum}. Залишилося {owed-sum}, строк рахується від найстарішого рахунку");
        }
        public Said Auto(Household56 h,bool on) { if(R.personal) return "Податки платять особисто, у касі"; h.auto=on; Touch(); return new Said(true,on?"Рахунки сплачуються самі, поки є гроші. Це не рахується за гру":"Автоматичну оплату вимкнено"); }
        void Write(Title56 t,Household56 who,string id,int period,int sum,string basis,double at,string to)
        {
            if(sum<=0 || Array.Exists(D.bills,b=>b.id==id)) return;
            Add(ref D.bills,new Bill56{id=id,title=t.id,who=who.id,basis=basis,period=period,sum=sum,left=sum,made=at,due=at+R.patience*Day,to=to});
            Log("рахунок",who.id,t.id,basis,sum);
            Notify(who,$"{basis}: {sum} монет. Сплатіть у касі біля заїзду протягом {R.patience:0.#} дн.",t.id);
        }
        // When the next bill of this right is written, on the clock of the server.
        public double NextBill(Title56 t)=>R.hourly?t.meter:t.since+(t.period+(t.hold==Hold.Own?1:0))*R.period*Day;
        double Hour=>Day/24;
        // One running bill for a right: every hour adds to it, every payment takes away.
        void Meter(Title56 t,Address a,Household56 h)
        {
            float rate=R.hour[(int)a.grade]; if(rate<=0) return;
            // A new master begins anew. The first week of a lease is paid with the deal.
            if(t.meterFor!=t.who) { t.meterFor=t.who; t.hours=0; t.meter=(t.hold==Hold.Own?D.clock:Math.Max(D.clock,t.since+R.period*Day))+Hour; }
            // What stands still owes nothing for that time.
            if(t.paused) { t.meter=Math.Max(t.meter,D.clock+Hour); return; }
            if(D.clock<t.meter) return;
            int was=(int)Math.Floor(t.hours*(double)rate); while(D.clock>=t.meter) { t.meter+=Hour; t.hours++; }
            int more=(int)Math.Floor(t.hours*(double)rate)-was; if(more<=0) return;
            string id=$"{t.id}/{t.who}/h"; var b=Array.Find(D.bills,x=>x.id==id);
            if(b==null) Add(ref D.bills,b=new Bill56{id=id,title=t.id,who=h.id,basis=a.deed==Deed56.Yard?"Податок на землю, "+a.name:"Оренда, "+a.name,made=D.clock});
            if(b.left==0) { b.sum=0; b.made=D.clock; }
            b.sum+=more; b.left+=more; b.period=t.hours; b.to=w.Ruler(a); b.due=Deadline(t); Revision++;
        }
        void Bills()
        {
            double week=R.period*Day;
            foreach(var t in D.titles)
            {
                if(R.hourly && t.review!="" && t.review!="room" && t.meter>0) t.meter=Math.Max(t.meter,D.clock+Hour);
                if(t.busy!="" || t.review!="" && t.review!="room") continue;
                var a=Of(t.address);
                if(R.hourly) { if(a!=null && Home(t.who) is {} payer) Meter(t,a,payer); }
                else if(a!=null && Home(t.who) is {} h && !t.paused && AuctionOn(t.id)==null)
                {
                    int lead=t.hold==Hold.Own?0:1;
                    while(D.clock>=t.since+(t.period+1-lead)*week)
                    {
                        t.period++; double at=t.since+(t.period-lead)*week;
                        Write(t,h,$"{t.id}/{t.version}/{t.period}",t.period,Due(a),a.deed==Deed56.Yard?"Податок на землю, "+a.name:"Оренда, "+a.name,at,w.Ruler(a));
                    }
                }
                var master=Home(t.who) ?? (t.id.StartsWith("R-")?Home(t.id[2..]):null);
                if(master!=null) foreach(var f in t.friends) if(f.rent>0 && Home(f.who) is {} g)
                    while(D.clock>=f.paid+(f.period+1)*week && (f.until<=0 || f.paid+(f.period+1)*week<=f.until))
                    { f.period++; Write(t,g,$"{t.id}/{f.who}/{f.paid:0}/{f.period}",f.period,f.rent,"Плата господареві "+master.name,f.paid+f.period*week,master.id); }
            }
            if(!R.personal) foreach(var h in D.homes) if(h.auto) { var l=BillsOf(h); if(l.Length>0) { int sum=(int)Math.Min(Means(h),l.Sum(b=>(long)b.left)); if(sum>0) Pay(h,"",sum); } }
            if(D.bills.Length>6000) D.bills=D.bills.Where(b=>b.left>0).Concat(D.bills.Where(b=>b.left==0).OrderByDescending(b=>b.made).Take(3000)).ToArray();
        }

        // ------------------------------------------------------------ useful work
        // Coming in, standing and walking in circles are not work, and the same work twice a day counts once.
        public void Act(string key,Effort what,string about,int worth=1)
        {
            var h=ByKey(key); if(h==null) return;
            int day=(int)(D.clock/Day);
            if(h.today!=day) { h.today=day; h.points=0; h.lately=Array.Empty<string>(); }
            string mark=(byte)what+":"+about; if(h.lately.Contains(mark)) return;
            h.lately=h.lately.Append(mark).TakeLast(24).ToArray(); h.points+=worth;
            if(h.points>=R.effort) { h.active=D.clock; Revision++; }
        }

        // ------------------------------------------------------------ neglect
        public double Idle(Title56 t)=>Home(t.who) is {} h?Math.Max(0,(D.clock-Math.Max(h.active,t.since))/Day):0;
        public double Late(Title56 t) { double d=double.MaxValue; foreach(var b in D.bills) if(b.title==t.id && b.who==t.who && b.left>0) d=Math.Min(d,b.due); return d==double.MaxValue?0:Math.Max(0,(D.clock-d)/Day); }
        public double Age(Title56 t)=>R.hourly?(Of(t.address) is {} a && Cap(a)>0?Debt(t)*R.Limit/Cap(a):0):R.personal?Late(t):R.both?Math.Min(Idle(t),Late(t)):Math.Max(Idle(t),Late(t));
        public Stage56 RungOf(Title56 t)
        {
            if(t.review!="") return Stage56.Review;
            if(AuctionOn(t.id)!=null) return Stage56.Auction;
            if(t.paused) return Stage56.Held;
            double age=Age(t);
            return age<R.Warn?Stage56.Held:age<R.Grace?Stage56.Warning:age<R.Limit?Stage56.Grace:Stage56.Auction;
        }
        // The hour that brings the debt to the limit if nobody pays.
        double Last(Title56 t)
        {
            var a=Of(t.address); float rate=a==null?0:R.hour[(int)a.grade]; if(rate<=0) return D.clock+R.Limit*Day;
            int left=Cap(a)-Debt(t); if(left<=0) return D.clock;
            bool begun=t.meterFor==t.who; int hours=begun?t.hours:0; double coins=Math.Floor(hours*(double)rate)+left; return Math.Max(D.clock,begun?t.meter:(t.hold==Hold.Own?D.clock:Math.Max(D.clock,t.since+R.period*Day))+Hour)+(Math.Ceiling(coins/rate)-hours-1)*Hour;
        }
        // When the right is lost if nothing changes, on the clock of the server.
        public double Deadline(Title56 t)=>R.hourly?Last(t):Math.Max(D.clock+(R.Limit-Age(t))*Day,t.told>=2?t.notified+(R.Limit-R.Grace)*Day:0);
        public string Cause(Title56 t)
        {
            if(R.hourly) return Of(t.address) is {} land && Age(t)>=R.Warn?$"борг {Debt(t)} монет із {Cap(land)}. Сплатіть у касі особисто":"";
            double i=Idle(t), l=Late(t); var why=new List<string>();
            if(!R.personal && i>=R.Warn) why.Add($"{i:0.#} дн. без справжньої роботи. Зберіть врожай, зробіть річ або виконайте замовлення");
            if(l>=R.Warn) why.Add($"рахунок прострочено на {l:0.#} дн. Сплатіть {Debt(t)} монет у касі особисто");
            return string.Join("; ",why);
        }
        void Neglect()
        {
            foreach(var t in D.titles.ToArray())
            {
                if(t.address=="" || t.busy!="" || t.paused || t.review!="" || AuctionOn(t.id)!=null || Home(t.who) is not {} h) continue;
                double age=Age(t); var a=Of(t.address); if(a==null) { Hold56(t,"адреси немає на карті"); continue; }
                byte rung=(byte)(age<R.Warn?0:age<R.Grace?1:2);
                if(rung<t.told) { t.told=rung; if(rung==0) Notify(h,a.name+": усе гаразд, право за вами",t.id); Touch(); }
                else if(rung>t.told)
                {
                    t.told=rung; t.notified=D.clock;
                    Notify(h,$"{a.name}: {(rung==1?"попередження":"останні дні")}. {Cause(t)}. До втрати права {Math.Max(0,(Deadline(t)-D.clock)/Day):0.#} дн.",t.id); Touch();
                }
                // A lease that nobody has prolonged ends by itself.
                if(t.until>0)
                {
                    if(D.clock>=t.until) { Notify(h,a.name+": строк оренди скінчився. Ваші речі в кімнаті заїзду або у сховищі",t.id); Start(new Operation56{kind="return",title=t.id,from=h.id,to=""}); continue; }
                    if(!t.ending && t.until-D.clock<2*Day) { t.ending=true; Notify(h,a.name+": оренда скінчиться за два дні. Продовжте її або заберіть речі",t.id); }
                }
                // The last three days always belong to the owner, even when the world has just learned about the fault.
                if(age>=R.Limit && t.told>=2 && (R.hourly || D.clock>=t.notified+(R.Limit-R.Grace)*Day)) Lose(t,h,a);
            }
        }
        void Hold56(Title56 t,string why) { t.review=why; Log("розгляд",t.who,t.id,why); Notify(Home(t.who),"Передачу зупинено до перевірки: "+why,t.id); Touch(); }
        void Lose(Title56 t,Household56 h,Address a)
        {
            if(!R.hourly && !R.personal && Idle(t)>=R.Limit && Late(t)<R.Limit && t.friends.Any(f=>((Leave56)f.rights&Leave56.Live)!=0 && Home(f.who) is {} g && (D.clock-g.active)/Day<R.Warn)) { Hold56(t,"у дворі живе активний співмешканець"); return; }
            string text=null; try { text=w.Describe(t); } catch(Exception e) { Log("архів",t.who,t.id,e.Message); }
            if(string.IsNullOrEmpty(text)) { Hold56(t,"архів майна не підтверджено"); return; }
            var copy=new Archive56{id=Id("A-"),title=t.id,who=t.who,text=text,hash=Hash(text),at=D.clock};
            Add(ref D.archives,copy);
            if(D.archives.Length>200) D.archives=D.archives[^150..];
            if(!Sound(copy)) { Hold56(t,"архів майна не підтверджено"); return; }
            D.offers=Array.FindAll(D.offers,o=>o.title!=t.id);
            // A flat and a field go back to the country without any hammer.
            if(a.deed!=Deed56.Yard) { Notify(h,$"{a.name}: право втрачено. Ваші речі в кімнаті заїзду або у сховищі",t.id); Start(new Operation56{kind="return",title=t.id,from=h.id,to=""}); return; }
            if(R.hourly) { Notify(h,$"{a.name}: борг дійшов до {Cap(a)} монет, двір повернувся громаді. Речі, родина й навички лишилися з вами, вони в заїзді",t.id); Start(new Operation56{kind="stock",title=t.id,from=h.id,to=""}); return; }
            int price=Price(a);
            var x=new Auction56{id=Id("X-"),title=t.id,version=D.next++,archive=copy.id,start=Math.Max(1,(int)(price*R.start)),step=Math.Max(1,(int)(price*R.step)),opened=D.clock,ends=D.clock+R.auction*Day,goods=w.Works(a)};
            Add(ref D.auctions,x); Log("торги",h.id,t.id,"Відкрито",x.start);
            Notify(h,$"{a.name}: двір виставлено на торги. Особисті речі, родина й навички лишаються з вами",t.id); Freed(a); Touch();
        }
        public static string Hash(string s) { using var m=SHA256.Create(); return Convert.ToBase64String(m.ComputeHash(Encoding.UTF8.GetBytes(s))); }
        public static bool Sound(Archive56 a)=>a!=null && a.text.Length>0 && Hash(a.text)==a.hash;

        // ------------------------------------------------------------ the hammer
        public static Bid56 Top(Auction56 a)=>a.bids.Where(b=>b.held>0).OrderByDescending(b=>b.sum).ThenBy(b=>b.number).FirstOrDefault();
        public static int Least(Auction56 a)=>Top(a) is {} t?t.sum+a.step:a.start;
        public Said Bid(Household56 h,string auction,int version,int sum)
        {
            var x=Array.Find(D.auctions,a=>a.id==auction);
            if(x==null || x.closed || D.clock>=x.ends) return "Торги вже завершено";
            if(x.version!=version) return "Умови торгів змінилися. Відкрийте картку ще раз";
            var t=Title(x.title); if(t==null || t.review!="") return "Торги зупинено до перевірки";
            if(t.who==h.id) return "На власний двір ставити не можна";
            if(WhyNotYard(h) is {} no) return no;
            // One yard for a household, so nobody may lead in two places.
            if(Array.Exists(D.auctions,a=>!a.closed && a!=x && Top(a)?.who==h.id)) return "Ви вже ведете на інших торгах";
            var top=Top(x); if(top?.who==h.id) return "Ваша ставка й так найвища";
            if(sum<Least(x) || sum>100000000) return $"Найменша ставка {Least(x)}";
            if(Means(h)<sum || !Take(h,sum)) return $"Потрібно монет: {sum}. Вільних у вас {Means(h)}";
            if(top!=null) { Give(Home(top.who),top.held); top.held=0; Notify(Home(top.who),$"{Of(t.address).name}: вашу ставку перебито. {top.sum} монет повернуто до вашої каси",t.id); }
            Add(ref x.bids,new Bid56{who=h.id,sum=sum,held=sum,number=D.next++,at=D.clock});
            Log("ставка",h.id,t.id,x.id,sum); Touch(); return new Said(true,$"Ставку {sum} прийнято. Гроші відкладено до кінця торгів");
        }
        void Hammer()
        {
            foreach(var x in D.auctions.Where(a=>!a.closed && D.clock>=a.ends).ToArray())
            {
                var t=Title(x.title); if(t!=null && t.busy!="") continue;
                if(t!=null && t.review!="") continue;
                var top=Top(x); x.closed=true;
                if(t==null) { Refund(x); x.end="право зникло"; Touch(); continue; }
                if(top==null) { x.end="без покупця"; Log("торги",t.who,t.id,x.end); Start(new Operation56{kind="stock",title=t.id,from=t.who,to=""}); continue; }
                var h=Home(top.who); string why=h==null?"переможця немає в реєстрі":top.held!=top.sum?"відкладених грошей не вистачає":WhyNotYard(h)!=null?"переможець уже має двір":string.IsNullOrEmpty(w.Ruler(Of(t.address)))?"влада над землею невідома":!Sound(Array.Find(D.archives,a=>a.id==x.archive))?"архів майна не підтверджено":null;
                if(why!=null) { Refund(x); x.end="на розгляд: "+why; Hold56(t,why); continue; }
                x.end="продано"; var o=new Operation56{kind="auction",title=t.id,from=t.who,to=h.id,sum=top.sum,held=top.held}; top.held=0;
                Log("торги",h.id,t.id,"Продано",o.sum); Start(o);
            }
            if(D.auctions.Length>400) D.auctions=D.auctions.Where(a=>!a.closed).Concat(D.auctions.Where(a=>a.closed).TakeLast(200)).ToArray();
        }
        void Refund(Auction56 x) { foreach(var b in x.bids) if(b.held>0) { Give(Home(b.who),b.held); Notify(Home(b.who),$"Торги зупинено. {b.held} монет повернуто до вашої каси",x.title); b.held=0; } }

        // ------------------------------------------------------------ the keeper of the world
        public Said Halt(string title,bool on,string why,string by)
        {
            var t=Title(title); if(t==null) return "Права не знайдено"; if(string.IsNullOrWhiteSpace(why)) return "Вкажіть причину";
            t.paused=on; if(!on && Home(t.who) is {} h) { h.active=Math.Max(h.active,D.clock-R.Warn*Day); t.told=0; }
            Log("адмін",by,t.id,(on?"пауза: ":"продовжено: ")+why); Touch(); return new Said(true,on?"Строки зупинено":"Строки йдуть далі");
        }
        // Ends a case: "back" leaves the right with its owner, "stock" gives it to the country.
        public Said Judge(string title,string verdict,string why,string by)
        {
            var t=Title(title); if(t==null || t.review is "" or "room") return "Справи немає"; if(string.IsNullOrWhiteSpace(why)) return "Вкажіть причину";
            if(verdict is not ("back" or "stock")) return "Невідоме рішення";
            if(AuctionOn(t.id) is {} x) { Refund(x); x.closed=true; x.end="зупинено: "+why; }
            Log("адмін",by,t.id,verdict+": "+why); t.review="";
            if(verdict=="stock") return Start(new Operation56{kind="stock",title=t.id,from=t.who,to=""});
            if(Home(t.who) is {} h) h.active=D.clock; t.told=0; foreach(var b in D.bills) if(b.title==t.id && b.who==t.who && b.left>0) { b.due=Math.Max(b.due,D.clock+R.patience*Day); if(R.hourly) b.left=0; }
            Touch(); return new Said(true,"Право лишилося за господарем");
        }
        // A shorter day for a trial. What has already passed is counted in days, so nobody loses or wins any.
        public void SetDay(double day,string by)
        {
            double k=day/Day; double Turn(double at)=>D.clock+(at-D.clock)*k;
            foreach(var h in D.homes) h.active=Turn(h.active);
            foreach(var t in D.titles) { t.since=Turn(t.since); if(t.until>0) t.until=Turn(t.until); t.notified=Turn(t.notified); if(t.meter>0) t.meter=Turn(t.meter); foreach(var f in t.friends) { f.paid=Turn(f.paid); if(f.until>0) f.until=Turn(f.until); } }
            foreach(var b in D.bills) { b.made=Turn(b.made); b.due=Turn(b.due); }
            foreach(var a in D.auctions) { a.opened=Turn(a.opened); a.ends=Turn(a.ends); }
            D.day=day; Log("адмін",by,"",$"доба обліку {day:0} с"); Touch();
        }
        // One step of the calendar. The world that is switched off does not count.
        double slow;
        public void Tick(double seconds)
        {
            if(!D.market || !(seconds>0)) return;
            D.clock+=seconds; slow+=seconds;
            double beat=Math.Min(1,Day/1000); if(slow<beat) return; slow=0;
            Bills(); Neglect(); Hammer();
            if(D.strips.Length>0 && Array.Exists(D.strips,s=>s.until<D.clock)) { D.strips=Array.FindAll(D.strips,s=>s.until>=D.clock); Touch(); }
        }

        // ------------------------------------------------------------ the common field
        public Said Strip(Household56 h,string id)
        {
            var s=Array.Find(D.strips,x=>x.id==id);
            if(s!=null && s.who!=h.id && s.until>D.clock) return "Цю смугу вже обробляє "+(Home(s.who)?.name ?? "інший");
            if(s==null)
            {
                if(D.strips.Count(x=>x.who==h.id && x.until>D.clock)>=2) return "Спершу закінчіть свої дві смуги";
                Add(ref D.strips,s=new Strip56{id=id});
            }
            s.until=s.who==h.id?Math.Max(s.until,D.clock+R.strip):D.clock+R.strip; s.who=h.id; Touch(); return new Said(true,"Смуга ваша, поки ви працюєте");
        }
        public void Reaped(Household56 h,string id) { D.strips=Array.FindAll(D.strips,x=>x.id!=id); h.tally++; Log("лан",h.id,"",id,1); Touch(); }

        // ------------------------------------------------------------ an older world
        public readonly struct Settler { public readonly int lot; public readonly string key, name; public readonly Side side; public readonly int[] fields; public Settler(int lot,string key,string name,Side side,int[] fields=null) { this.lot=lot; this.key=key; this.name=name; this.side=side; this.fields=fields ?? Array.Empty<int>(); } }
        // With dry set nothing is written: only the table of what would happen.
        public Moved56[] Adopt(IEnumerable<Settler> old,bool dry)
        {
            var list=new List<Moved56>(); var seen=new HashSet<int>(); var keys=new HashSet<string>();
            foreach(var s in old)
            {
                var a=Array.Find(All,x=>x.deed==Deed56.Yard && x.lot==s.lot); var m=new Moved56{lot=s.lot,owner=s.key,name=s.name,address=a?.id ?? "",fields=s.fields};
                var had=ByKey(s.key) is {} k?YardOf(k):null;
                m.state=a==null?"розгляд: такого двору немає":!seen.Add(s.lot)?"розгляд: двоє на одному дворі":!keys.Add(s.key)?"розгляд: один господар у двох дворах":had!=null?(had.address==a.id?"уже перенесено":"розгляд: право на інший двір"):TitleAt(a.id)!=null?"розгляд: двір уже має право":"перенесено";
                m.title=had?.id ?? "";
                if(m.state=="перенесено" && !dry)
                {
                    var h=Enrol(s.key,s.name,s.side); h.kit=h.known=true;
                    // The count of taxes and of neglect begins today. Nobody owes for the years before.
                    var t=new Title56{id=Id("T-"),address=a.id,who=h.id,hold=Hold.Own,version=D.next++,since=D.clock,rent=Due(a)}; Add(ref D.titles,t); h.active=D.clock; m.title=t.id;
                }
                list.Add(m);
            }
            if(!dry && list.Any(m=>m.state!="уже перенесено")) { D.moved=D.moved.Concat(list.Where(m=>m.state!="уже перенесено")).ToArray(); Log("перенесення","","",$"{list.Count(m=>m.state=="перенесено")} прав, на розгляд {list.Count(m=>m.state.StartsWith("розгляд"))}"); Touch(); }
            return list.ToArray();
        }
    }
}
