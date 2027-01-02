using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The clerk's window: the list of courses, the lesson page by page, the exam and the certificate.
    public sealed partial class GameHud
    {
        enum Leaf { List, Lesson, Exam, Paper }
        Leaf leaf;
        int pageAt;
        Course paperOf;
        // The question that has just been answered stays for a moment with its right answer.
        int askedNumber, askedAt=-1, chosenAnswer=-1;
        float answeredAt;

        static string CourseIcon(Course c)=>c switch
        {
            Course.Tactics=>"a_Guard", Course.Supply=>"a_Bag", Course.Administration=>"a_Orders", Course.Diplomacy=>"a_Talk", Course.Trade=>"a_Market", _=>"Coin"
        };
        Texture2D CourseLook(Course c)=>c==Course.Finance?kit.Of(Item.Coin):kit.Of(CourseIcon(c));

        void OpenStudy() { leaf=host.Exam.number!=0?Leaf.Exam:Leaf.List; pageAt=0; askedAt=chosenAnswer=-1; Show(Panel.Study); }

        void DrawStudy()
        {
            // The host decides, so the window goes where the pupil really is.
            if(host.Exam.number!=0) leaf=Leaf.Exam;
            else if(leaf==Leaf.Exam && chosenAnswer<0) leaf=askedAt>=0 && host.Passed(paperOf)?Leaf.Paper:Leaf.List;
            if(leaf==Leaf.Lesson && host.Studying==null) leaf=Leaf.List;
            switch(leaf)
            {
                case Leaf.Lesson: DrawLesson(host.Studying.Value); break;
                case Leaf.Exam: DrawExam(); break;
                case Leaf.Paper: DrawPaper(paperOf); break;
                default: DrawCourses(); break;
            }
        }

        // ------------------------------------------------------------ all courses
        void DrawCourses()
        {
            var rules=host.farm.courses;
            var top=page.Box("row market-top",true);
            top.Icon(kit.Of("p_Luka"),"portrait");
            var who=top.Box("grow study-head",true);
            who.Text("Писар Лука навчає врядуванню","name");
            who.Text("Урок, справа, випробування, порука й іспит. Саме лише чекання нікого не навчить.","note");
            Purse(top);
            var scroll=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll study-scroll");
            var grid=scroll.Box("courses",true);
            var now=host.Studying;
            // What is being learned now stands first.
            foreach(var c in ((Course[])Enum.GetValues(typeof(Course))).OrderBy(x=>x==now?0:1))
            {
                bool passed=host.Passed(c), here=now==c;
                var card=grid.Box("section row course"+(here?" learning":passed?" taken":""),true);
                card.Icon(CourseLook(c),"icon-l");
                var body=card.Box("grow course-body",true);
                body.Text(Labels.Name(c),"subtitle");
                body.Text(Labels.Note(c),"note");
                body.Text(Labels.Gain(c,rules),passed?"name gain":"note gain");
                if(passed) { Push(card,"action",()=>{ paperOf=c; leaf=Leaf.Paper; Again(); },"Свідоцтво"); continue; }
                if(!here)
                {
                    var go=Push(card,"action strong",()=>
                    {
                        bool ok=host.Attend(Me,Lecture.Enrol,(int)c);
                        Sound(ok?host.Paid(c)?kit.sounds.done:kit.sounds.coins:kit.sounds.error);
                        if(ok) { leaf=Leaf.Lesson; pageAt=0; }
                    },host.Paid(c)?"Продовжити":$"Вчитися  {rules.price}");
                    live.Add(()=>go.SetEnabled(now==null && host.AtOffice && (host.Paid(c) || host.Bag[Item.Coin]>=rules.price)));
                    continue;
                }
                Progress(body,c);
                var side=card.Box("folk-side",true);
                bool ready=host.ReadyForExam;
                if(ready) Push(side,"action strong",()=>{ if(!host.Attend(Me,Lecture.Sit)) Sound(kit.sounds.error); },"Складати іспит").SetEnabled(host.AtOffice);
                Push(side,ready || host.HeardLesson?"action":"action strong",()=>{ leaf=Leaf.Lesson; pageAt=0; Again(); },host.HeardLesson?"Перечитати урок":"Слухати урок");
                Push(side,"action sell",()=>host.Attend(Me,Lecture.Leave),"Залишити");
            }
            page.Text("Свідоцтво дає право подаватися на посаду. Саму посаду воно не гарантує.","note spaced");
        }
        void Again()=>drawn=0;

        // How much is known, and what is left to do.
        void Progress(VisualElement into,Course c)
        {
            var bar=into.Bar("teal");
            live.Add(()=>bar.Fill(host.Learned));
            void Rung(bool done,string text)=>into.Text((done?"✓  ":"○  ")+text,done?"note":"name deed").style.whiteSpace=WhiteSpace.Normal;
            int whole=host.DeedsOf(c);
            var trial=host.TrialOf(c);
            Rung(host.HeardLesson,"Урок писаря Луки");
            Rung(host.Deeds>=whole,$"Справа: {Labels.Deed(c)}, {Mathf.Min(host.Deeds,whole)} з {whole}");
            Rung(host.Feats>=trial.need,$"Випробування: {trial.words}"+(trial.what==Feat.Purse?"":$", {host.Feats} з {trial.need}"));
            var by=host.VoucherOf(c);
            Rung(by!=null,by!=null?"Порука: за вас ручаються "+by.ToLower():$"Порука: приязнь {host.farm.courses.voucher:0} в одного з дворів: {host.Vouchers(c)}");
            if(host.ExamAgain>host.Seconds) { var wait=into.Text("","note"); live.Add(()=>wait.Set("Писар прийме вас знову за "+host.Eta(host.ExamAgain-host.Seconds))); }
        }

        // ------------------------------------------------------------ the lesson
        void DrawLesson(Course c)
        {
            var pages=Lessons.Of(c).pages;
            pageAt=Mathf.Clamp(pageAt,0,pages.Length-1);
            var top=page.Box("row market-top",true);
            top.Icon(CourseLook(c),"icon-l");
            var head=top.Box("grow",true);
            head.Text(Labels.Name(c),"title");
            head.Text($"Сторінка {pageAt+1} з {pages.Length}. На іспиті питатимуть саме про це.","note");
            top.Icon(kit.Of("p_Luka"),"portrait");
            var sheet=page.Box("section sheet",true);
            sheet.Icon(CourseLook(c),"sheet-icon");
            sheet.Text(pages[pageAt],"sheet-text lesson-text");
            var dots=page.Box("row dots",true);
            for(int i=0;i<pages.Length;i++) dots.Box(i==pageAt?"dot on":"dot",true);
            var acts=page.Box("row lesson-acts",true);
            Push(acts,"action",()=>{ if(pageAt==0) leaf=Leaf.List; else pageAt--; Again(); },pageAt==0?"До наук":"Назад");
            acts.Box("gap",true);
            bool last=pageAt==pages.Length-1;
            Push(acts,"action strong",()=>
            {
                if(!last) { pageAt++; Again(); return; }
                if(!host.HeardLesson && host.AtOffice && host.Attend(Me,Lecture.Heard)) Sound(kit.sounds.done);
                leaf=Leaf.List;
                Again();
            },last?host.HeardLesson?"До наук":"Зрозуміло":"Далі");
        }

        // ------------------------------------------------------------ the exam
        void DrawExam()
        {
            var c=host.Studying ?? paperOf;
            paperOf=c;
            var rules=host.farm.courses;
            var (number,at,right)=host.Exam;
            // Until the answer has been looked at, the old question stays on the table.
            // A guest also waits for the word of the host, or his next press would answer a question he has not seen.
            bool Looking()=>chosenAnswer>=0 && Time.unscaledTime-answeredAt is var t && (t<1.6f || t<6 && host.Exam.number==askedNumber && host.Exam.at==askedAt);
            bool looking=Looking();
            if(looking) live.Add(()=>{ if(!Looking()) { chosenAnswer=-1; Again(); } });
            else { chosenAnswer=-1; askedNumber=number; askedAt=at; }
            var paper=ExamPaper.Of(c,askedNumber,rules.questions);
            if((uint)askedAt>=(uint)paper.Length) { leaf=Leaf.List; Again(); return; }
            var (asked,order)=paper[askedAt];

            var top=page.Box("row market-top",true);
            top.Icon(kit.Of("p_Luka"),"portrait portrait-big");
            var head=top.Box("grow",true);
            head.Text("Іспит  •  "+Labels.Name(c),"title");
            head.Text($"Питання {askedAt+1} з {paper.Length}. Досить {rules.enough} правильних відповідей.","note");
            page.Box("section sheet ask",true).Text(asked.ask,"sheet-text");
            var list=page.Box("answers",true);
            for(int i=0;i<order.Length;i++)
            {
                int k=i;
                bool good=order[i]==0;
                string mark=!looking?"":good?" right":chosenAnswer==i?" wrong":" off";
                var b=Push(list,"answer"+mark,()=>
                {
                    if(chosenAnswer>=0) return;
                    chosenAnswer=k;
                    answeredAt=Time.unscaledTime;
                    if(host.Attend(Me,Lecture.Answer,ExamPaper.Reply(askedAt,k))) Sound(good?kit.sounds.done:kit.sounds.error);
                    else chosenAnswer=-1;
                    Again();
                },asked.answers[order[i]]);
                b.SetEnabled(!looking || good || chosenAnswer==i);
            }
            page.Text("Підете від писаря, і доведеться складати знову.","note spaced");
        }

        // ------------------------------------------------------------ the certificate
        void DrawPaper(Course c)
        {
            var sheet=page.Box("section certificate",true);
            sheet.Text("Свідоцтво","certificate-head");
            sheet.Text("Цим листом свідчу перед громадою, що","certificate-text");
            sheet.Text(Link.PlayerName,"certificate-name");
            sheet.Text("вивчив науку і склав іспит","certificate-text");
            sheet.Text(Labels.Name(c),"certificate-course");
            int day=host.PassedOn(c);
            sheet.Text((day>=0?$"День {day+1}. ":"")+"Писар Лука","certificate-text");
            var seal=sheet.Box("seal",true);
            seal.Icon(CourseLook(c),"icon-m");
            page.Text(Labels.Gain(c,host.farm.courses),"name spaced centred");
            var acts=page.Box("row lesson-acts",true);
            Push(acts,"action",()=>{ leaf=Leaf.List; Again(); },"До наук");
        }

        int StudySign()
        {
            var sign=new HashCode();
            sign.Add(leaf); sign.Add(pageAt); sign.Add(host.Exam); sign.Add(chosenAnswer); sign.Add(askedAt); sign.Add(host.ReadyForExam); sign.Add(host.HeardLesson); sign.Add(host.Deeds);
            return sign.ToHashCode();
        }
    }
}
