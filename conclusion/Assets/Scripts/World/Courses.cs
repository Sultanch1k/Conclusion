using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // LOGIC 11.1. A course confirms basic competence. It gives the right to ask for an office, never the office itself.
    public enum Course { Tactics, Supply, Administration, Diplomacy, Trade, Finance }
    // What a pupil can ask of the clerk.
    public enum Lecture : byte { Enrol, Leave, Heard, Sit, Answer }
    // Block 43. The trial of a course: something done well once, not much of the same.
    public enum Feat { Bandit, Errand, Harvest, Embassy, House, Purse }
    [Serializable] public sealed class Trial
    {
        public Feat what;
        public int need;
        public string words;
        [Tooltip("Who may speak for the pupil")] public string[] vouchers={};
        public Trial(Feat what,int need,string words,params string[] vouchers) { this.what=what; this.need=need; this.words=words; this.vouchers=vouchers; }
    }

    [Serializable]
    public sealed class CourseRules
    {
        [Header("LOGIC 11.1")] public int price=100;
        public float hours=8;
        [Header("Ours [ТЕСТ]. How much of the way the lesson, the practice, the trial and the word of a respected house are")] public float lesson=.1f;
        [NonSerialized] public float practice=.4f, feat=.35f, word=.15f;
        [Tooltip("The regard with which a house speaks for a pupil")] [NonSerialized] public float voucher=35;
        [NonSerialized] public Trial[] trials={
            new(Feat.Bandit,4,"здолайте чотирьох розбійників чи вояків, жодного разу не впавши","Guard","Gunsmith","Haiduks","Garrison","Streltsy","Kosh","Hetman"),
            new(Feat.Errand,3,"виконайте три доручення дворів або громади","Quarter","Stores","Miller","Prikaz","Kurin","Hetman"),
            new(Feat.Harvest,3,"зберіть урожай трьох різних культур","Scribe","Reeve","Castle","Miller","Abbot","Prikaz"),
            new(Feat.Embassy,1,"завезіть посольство до чужого правителя","Scribe","Hetman","Castle","Voivode","OrBey","Kosh"),
            new(Feat.House,5,"продайте товар у п’ять різних дворів","Stall","Bazaar","Merchant","Carter","Beekeeper","Weaver"),
            new(Feat.Purse,800,"принесіть і покажіть писареві 800 монет, вони лишаться у вас","Quarter","Stores","Customs","Keeper","Stall")
        };
        [Tooltip("Game hours before the clerk sees a man again who has failed")] [NonSerialized] public float again=3;
        [Tooltip("Questions at the exam and right answers that are enough")] [NonSerialized] public int questions=5;
        [NonSerialized] public int enough=5;
        [Tooltip("Metres from the clerk. Going farther during the exam ends it")] public float room=5;
        [Tooltip("Trust of the village for a certificate")] public float trust=2;
        [Header("The deed of every course, in the order of the courses")] [NonSerialized] public int[] deeds={8,30,60,8,400,500};
        [Header("What a finished course gives")] public float damage=.1f;
        public int slots=4;
        public float kin=.1f, warmth=.5f;
        public int bargain=2;
        public float rewards=.15f;
        [Header("Books for the relatives: coins for one level, game hours, and the level where books end")] public int book=40;
        public float reading=8;
        public int most=3;
        [Tooltip("Practice from a book about what the reader already knows")] public float known=15;
    }

    [Serializable] public sealed class StudyData
    {
        // The end of the course in files older than the exams.
        public string now=""; public double until; public string[] passed={}, paid={};
        // Added later in version 1. From nothing to one, whether the lesson was heard, and how much of the deed is done.
        public float known;
        public bool heard;
        public int deeds;
        // The trial: how much of it, and which houses or crops have been counted already.
        public int feats, seen;
        // The exam on the table: which one, which question and how many were right. Zero is none.
        public int paper, at, right;
        // The days when the courses were passed, in the same order.
        public int[] days={};

        internal bool Good()
        {
            static bool Names(string[] list)=>list!=null && Array.TrueForAll(list,x=>x!=null);
            return now!=null && Names(passed) && Names(paid) && days!=null && !double.IsNaN(until) && !double.IsInfinity(until) &&
                known>=0 && known<=1 && deeds>=0 && feats>=0 && at>=0 && right>=0 && right<=at;
        }
        internal StudyData Copy()=>JsonUtility.FromJson<StudyData>(JsonUtility.ToJson(this));
    }

    // The questions of one exam. The same number gives the same paper on every computer.
    public static class ExamPaper
    {
        public static (Question asked,int[] order)[] Of(Course c,int number,int count)
        {
            var all=Lessons.Of(c).questions;
            var dice=new System.Random(number);
            var pick=Mixed(dice,all.Length);
            var list=new (Question,int[])[Mathf.Min(count,all.Length)];
            for(int i=0;i<list.Length;i++) list[i]=(all[pick[i]],Mixed(dice,all[pick[i]].answers.Length));
            return list;
        }
        // An answer names its question, so that a late one never counts for the next.
        public static int Reply(int at,int answer)=>at<<4|answer;
        static int[] Mixed(System.Random dice,int n)
        {
            var list=new int[n];
            for(int i=0;i<n;i++) list[i]=i;
            for(int i=n-1;i>0;i--) { int k=dice.Next(i+1); (list[i],list[k])=(list[k],list[i]); }
            return list;
        }
    }

    // Learning is the same for the hero, for a guest and on a dedicated server: a lesson at the clerk's, a deed out in the world, an exam.
    public sealed partial class HamletServer
    {
        public WorldSite office;
        StudyData study=new();
        CourseRules School=>farm.courses;
        public int StudyRevision { get; private set; }
        internal StudyData StudyOf(Fighter f)=>f.guest is null?study:f.guest.Study;
        // Of a household, whether its master is here or not.
        StudyData StudyOf(string household)
        {
            if(household==Owner) return study;
            foreach(var v in Visitors) if(v.Key==household) return v.Study;
            foreach(var g in absent) if(KeyOf(g.id)==household) return g.study;
            return null;
        }

        static Course? Now(StudyData s)=>Called(s.now,out var c)?c:null;
        static bool Called(string name,out Course c)=>Enum.TryParse(name,out c) && Enum.IsDefined(typeof(Course),c);
        static bool Has(StudyData s,Course c)=>s!=null && Array.IndexOf(s.passed,c.ToString())>=0;
        internal bool Knows(Fighter f,Course c)=>!f.Gone && Has(StudyOf(f),c);

        // ------------------------------------------------------------ for the window of the player at this computer
        public Course? Studying=>Now(study);
        public bool Passed(Course c)=>Has(study,c);
        // The fee is taken once. An interrupted course costs time and nothing more.
        public bool Paid(Course c)=>Array.IndexOf(study.paid,c.ToString())>=0;
        public float Learned=>study.known;
        public bool HeardLesson=>study.heard;
        public int Deeds=>study.deeds;
        public int DeedsOf(Course c)=>School.deeds[(int)c];
        public int Feats=>study.feats;
        public Trial TrialOf(Course c)=>School.trials[(int)c];
        // The house that speaks for him, or nothing.
        FolkHouse Voucher(Fighter f,Course c)
        {
            FolkHouse best=null; float most=School.voucher;
            var t=f.guest is null?ties:f.guest.Ties;
            foreach(var id in School.trials[(int)c].vouchers) if(t.regards.TryGetValue(id,out var r) && r.opinion>=most && HouseNamed(id) is {} h) { best=h; most=r.opinion; }
            return best;
        }
        public string VoucherOf(Course c)=>Voucher(Hero,c)?.Rule.name;
        public string Vouchers(Course c)=>string.Join(", ",Array.FindAll(Array.ConvertAll(School.trials[(int)c].vouchers,id=>HouseNamed(id)?.Rule.name),x=>x!=null));
        public double ExamAgain=>study.until;
        public bool ReadyForExam=>Studying!=null && study.known>=1 && study.heard;
        public (int number,int at,int right) Exam=>(study.paper,study.at,study.right);
        public int PassedOn(Course c) { int i=Array.IndexOf(study.passed,c.ToString()); return i>=0 && i<study.days.Length?study.days[i]:-1; }
        public bool AtOffice => office && office.isActiveAndEnabled && Vector3.Distance(player.transform.position,office.access.position)<interactionRange && Nearby()==office.transform;

        public bool Attend(string sender,Lecture act,int arg=0)
        {
            if(!Active || sender!=Owner) return false;
            if(Visiting)
            {
                if(!Link.Current) return false;
                Link.Current.AskLecture(act,arg);
                return true;
            }
            bool ok=Teach(Hero,study,act,arg,AtOffice || act==Lecture.Leave,out var note);
            if(note!=null) Report(note);
            return ok;
        }
        internal string ServeLecture(Visitor v,Lecture act,int arg)
        {
            if(!Enum.IsDefined(typeof(Lecture),act)) return null;
            Teach(v.Fighter,v.Study,act,arg,Beside(v,office,Late),out var note);
            return note;
        }

        // ------------------------------------------------------------ the clerk
        // True when it was done. The note is for the pupil.
        bool Teach(Fighter f,StudyData s,Lecture act,int arg,bool near,out string note)
        {
            note=null;
            var now=Now(s);
            if(act==Lecture.Leave)
            {
                if(now==null) return false;
                Forget(s);
                note="Науку залишено  •  платити вдруге не треба";
                return Done();
            }
            if(f.Helpless) { note="Ви поранені"; return false; }
            if(!near) { note="Підійдіть до писаря"; return false; }
            switch(act)
            {
                case Lecture.Enrol:
                    if(!Enum.IsDefined(typeof(Course),arg)) { note="Наука недоступна"; return false; }
                    var c=(Course)arg;
                    if(now!=null) { note="Спершу завершіть одну науку"; return false; }
                    if(Has(s,c)) { note="Цю науку вже пройдено"; return false; }
                    if(RaidOn(LotOf(f))) { note="Спершу відбийте напад"; return false; }
                    if(Array.IndexOf(s.paid,c.ToString())<0)
                    {
                        if(!f.Bag.Take(Item.Coin,School.price)) { note=$"Потрібно {School.price} монет"; return false; }
                        Append(ref s.paid,c.ToString());
                    }
                    Forget(s);
                    s.now=c.ToString();
                    return Done();
                case Lecture.Heard:
                    if(now==null || s.heard || s.paper!=0) return false;
                    s.heard=true;
                    Weigh(f,s);
                    note=s.known>=1?"Урок засвоєно. Можна складати іспит":"Урок засвоєно. Тепер справа";
                    return Done();
                case Lecture.Sit:
                    if(now==null || s.paper!=0) return false;
                    if(s.until>Seconds) { note="Писар прийме вас знову за "+Eta(s.until-Seconds); return false; }
                    Weigh(f,s);
                    if(s.known<1) { note="Ще рано. Спершу справа, випробування й порука, тоді іспит"; return false; }
                    if(!s.heard) { note="Спершу послухайте урок"; return false; }
                    s.paper=1+dice.Next(1000000);
                    s.at=s.right=0;
                    return Done();
                case Lecture.Answer:
                    if(now is not {} course || s.paper==0) return false;
                    var paper=ExamPaper.Of(course,s.paper,School.questions);
                    if((uint)s.at>=(uint)paper.Length) { Failed(s); return Done(); }
                    var order=paper[s.at].order;
                    if(arg>>4!=s.at || (arg&15)>=order.Length) return false;
                    bool right=order[arg&15]==0;
                    if(right) s.right++;
                    s.at++;
                    if(s.at<paper.Length) return Done();
                    if(s.right<Mathf.Min(School.enough,paper.Length)) { note=$"Іспит не складено: {s.right} з {paper.Length}. Перечитайте урок"; Failed(s); }
                    else { note=$"Іспит складено: {s.right} з {paper.Length}  •  {Labels.Name(course)}"+(Array.Exists(farm.ranks.list,k=>Array.IndexOf(k.courses,course)>=0)?"  •  можна проситися на посаду в таборі":""); Award(f,s,course); }
                    return Done();
            }
            return false;
            bool Done() { StudyRevision++; SaveSoon(); return true; }
        }
        readonly System.Random dice=new();

        // Time and half learned things are lost, the money is not.
        static void Forget(StudyData s) { s.now=""; s.until=s.known=0; s.heard=false; s.deeds=s.feats=s.seen=s.paper=s.at=s.right=0; }
        void Failed(StudyData s) { s.paper=s.at=s.right=0; s.heard=false; s.until=Seconds+School.again*3600; }
        void Award(Fighter f,StudyData s,Course c)
        {
            Forget(s);
            Append(ref s.passed,c.ToString());
            // Older certificates have no day.
            int known=s.days.Length;
            Array.Resize(ref s.days,s.passed.Length);
            for(int i=known;i<s.days.Length;i++) s.days[i]=-1;
            s.days[^1]=Days;
            (f.guest is null?mine:f.guest.Errands).Trust(School.trust);
            QuestRevision++;
            Apply(f);
        }
        // What does not ask every time: the backpack and the word of a trader.
        internal void Apply(Fighter f)
        {
            var s=StudyOf(f);
            int room=farm.bag+(Has(s,Course.Supply)?School.slots:0), word=Has(s,Course.Trade)?School.bargain:0;
            f.Bag.Grow(room-f.Bag.Capacity);
            if(f.guest is null) Market.Bargain=word; else f.guest.Trade[1]=word;
        }

        // ------------------------------------------------------------ learning goes on while the pupil lives
        void StudyTick(double elapsed)
        {
            if(Hosted) StudyTick(Hero,study);
            foreach(var v in Visitors) StudyTick(v.Fighter,v.Study);
        }
        void StudyTick(Fighter f,StudyData s)
        {
            if(Now(s)==null) return;
            if(s.paper!=0)
            {
                if(!f.Helpless && office && Vector3.Distance(f.Place,office.access.position)<=School.room) return;
                Failed(s);
                StudyRevision++;
                Say(f,"Ви пішли з іспиту. Перечитайте урок і складайте знову");
                SaveSoon();
                return;
            }
            if(School.trials[(int)Now(s).Value].what==Feat.Purse && s.feats==0 && f.Bag[Item.Coin]>=School.trials[(int)Now(s).Value].need && office && Vector3.Distance(f.Place,office.access.position)<=School.room)
                Did(f,Feat.Purse,School.trials[(int)Now(s).Value].need);
            Weigh(f,s);
        }
        // How far he is. Waiting alone brings nobody to the exam.
        void Weigh(Fighter f,StudyData s)
        {
            if(Now(s) is not {} c) return;
            var t=School.trials[(int)c];
            float before=s.known, know=(s.heard?School.lesson:0)+School.practice*Mathf.Min(1,(float)s.deeds/School.deeds[(int)c])+School.feat*Mathf.Min(1,(float)s.feats/t.need)+(Voucher(f,c)!=null?School.word:0);
            s.known=know>=.999f?1:know;
            if(s.known==before) return;
            StudyRevision++;
            if(s.known<1 || before>=1) return;
            Say(f,"Науку засвоєно  •  писар Лука чекає на іспит");
            SaveSoon();
        }

        // Something of the course was done in earnest. It counts until the deed is whole.
        internal void Deed(Fighter f,Course c,int n)
        {
            if(f==null || f.Gone || n<=0) return;
            var s=StudyOf(f);
            if(Now(s)!=c || s.known>=1) return;
            // A school of his own makes the practice worth more.
            n=Mathf.CeilToInt(n*Schooled(LotOf(f)));
            int whole=School.deeds[(int)c], by=Mathf.Min(n,whole-s.deeds);
            if(by<=0) return;
            s.deeds+=by;
            StudyRevision++;
            Weigh(f,s);
            // Long deeds are told by quarters.
            if(s.known<1 && (whole<=8 || s.deeds*4/whole!=(s.deeds-by)*4/whole)) Say(f,$"{Labels.Name(c)}  •  {Labels.Deed(c)}: {s.deeds} з {whole}");
        }
        // A trial counts from the first day, before or after the practice. A mark says which house or crop it was, so that the same one counts once.
        internal void Did(Fighter f,Feat what,int n=1,int mark=-1)
        {
            if(f==null || f.Gone || n<=0) return;
            var s=StudyOf(f);
            if(Now(s) is not {} c) return;
            var t=School.trials[(int)c];
            if(t.what!=what || s.feats>=t.need) return;
            if(mark>=0) { int bit=1<<mark%31; if((s.seen&bit)!=0) return; s.seen|=bit; }
            s.feats=Mathf.Min(t.need,s.feats+n);
            StudyRevision++;
            Say(f,s.feats>=t.need?$"{Labels.Name(c)}  •  випробування пройдено":$"{Labels.Name(c)}  •  випробування: {s.feats} з {t.need}");
            Weigh(f,s);
            SaveSoon();
        }
        // Whoever falls begins the trial of arms anew.
        internal void Broke(Fighter f)
        {
            var s=StudyOf(f);
            if(Now(s)!=Course.Tactics || s.feats==0 || s.feats>=School.trials[0].need) return;
            s.feats=0; StudyRevision++;
            Say(f,"Випробування тактики доведеться почати знову");
        }
        // The same for the master of a family, when he is here.
        void Deed(string household,Course c,int n) => Deed(household==Owner?Hosted?Hero:null:Fighters.Find(f=>f.guest && f.Key==household),c,n);

        // ------------------------------------------------------------ what the finished courses give
        internal float Trained(Fighter f)=>(Knows(f,Course.Tactics)?1+School.damage:1)*Blade(f);
        float KinPace(Relative r)=>!r?1:(Has(StudyOf(r.Household),Course.Administration)?1+School.kin:1)*(float)StageKin(r.Lot);
        float Warmth(Fighter f)=>Knows(f,Course.Diplomacy)?1+School.warmth:1;
        int RewardFor(bool counts,Quest q)=>counts?Mathf.RoundToInt(q.reward*(1+School.rewards)):q.reward;
        public int RewardFor(Quest q)=>RewardFor(Passed(Course.Finance),q);

        // ------------------------------------------------------------ saving and letters
        // A course from before the exams goes on from where it was.
        StudyData Revive(StudyData s)
        {
            s??=new StudyData();
            if(!s.Good()) return new StudyData();
            if(Now(s)==null) Forget(s);
            else s.until=Math.Min(s.until,Seconds+School.again*3600);
            return s;
        }
        // In whole hundredths, or a letter would go every moment.
        StudyData Rounded(StudyData s) { var d=s.Copy(); d.known=s.known>=1?1:Mathf.Floor(s.known*100)/100; if(s.until<=Seconds) d.until=0; return d; }
        internal void Own(StudyData s)
        {
            if(s==null || !s.Good()) return;
            if(JsonUtility.ToJson(s)==JsonUtility.ToJson(study)) return;
            study=s;
            StudyRevision++;
            Apply(Hero);
        }

        // Every deal with the merchant is practice.
        void Dealt(Fighter f,bool buy,int coins)
        {
            Deed(f,Course.Trade,coins);
            if(!buy) Deed(f,Course.Finance,coins);
        }

        static void Append(ref string[] list,string name)
        {
            Array.Resize(ref list,list.Length+1);
            list[^1]=name;
        }
    }
}
