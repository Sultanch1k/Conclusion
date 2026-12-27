using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    public sealed partial class GameHud
    {
        static string CourseIcon(Course c)=>c switch
        {
            Course.Tactics=>"a_Guard", Course.Supply=>"a_Bag", Course.Administration=>"a_Orders", Course.Diplomacy=>"a_Talk", Course.Trade=>"a_Market", _=>"Coin"
        };
        Texture2D CourseLook(Course c)=>c==Course.Finance?kit.Of(Item.Coin):kit.Of(CourseIcon(c));

        void DrawStudy()
        {
            var rules=host.farm.courses;
            var top=page.Box("row market-top",true);
            top.Icon(kit.Of("p_Luka"),"portrait");
            Purse(top);
            var who=top.Box("grow",true);
            who.Text("Писар Лука навчає врядуванню","name");
            who.Text($"Кожна наука коштує {rules.price} монет і триває {rules.hours:0} ігрових годин. Відійдете від писаря, і доведеться почати спочатку, але без нової плати.","note");
            var grid=page.Box("courses",true);
            var now=host.Studying;
            foreach(Course course in Enum.GetValues(typeof(Course)))
            {
                var c=course;
                bool passed=host.Passed(c), here=now==c;
                var card=grid.Box("section row course"+(here || passed?" taken":""),true);
                card.Icon(CourseLook(c),"icon-l");
                var body=card.Box("grow course-body",true);
                body.Text(Labels.Name(c),"subtitle");
                body.Text(Labels.Note(c),"note");
                if(passed) { body.Text("Пройдено","name"); continue; }
                if(here)
                {
                    var bar=body.Bar("teal");
                    var left=body.Text("","note");
                    live.Add(()=>{ bar.Fill(host.StudyShare); left.Set("лишилося "+host.Eta(host.StudyLeft)); });
                    Push(card,"action sell",()=>host.LeaveCourse(Me),"Перервати");
                    continue;
                }
                var go=Push(card,"action strong",()=>
                {
                    var no=host.Enrol(Me,c);
                    Sound(no!=null?kit.sounds.error:kit.sounds.coins);
                    if(no!=null) host.Report(no); else Show(Panel.None);
                },host.Paid(c)?"Продовжити":$"Вчитися  {rules.price}");
                live.Add(()=>go.SetEnabled(now==null && host.AtOffice && (host.Paid(c) || host.Bag[Item.Coin]>=rules.price)));
            }
            page.Text("Пройдена наука дає право подаватися на посаду. Саму посаду вона не гарантує.","note spaced");
        }
    }
}
