using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    public sealed partial class GameHud
    {
        // The second page of the family window. The hero is the last tab and has only skills.
        bool nature;
        static readonly Skill[] shown={Skill.Farming,Skill.Mining,Skill.Survival,Skill.Melee,Skill.Shooting,Skill.Crafting,Skill.Trade};

        static string SkillIcon(Skill s)=>s switch
        {
            Skill.Farming=>"Grain", Skill.Mining=>"Stone", Skill.Survival=>"a_Berries", Skill.Melee=>"Axe", Skill.Shooting=>"Bow", Skill.Trade=>"a_Market", _=>"a_Work"
        };
        internal static string OpinionWord(float v)=>v<-40?"Ображається на вас":v<-10?"Тримається осторонь":v<10?"Ставиться спокійно":v<35?"Приязно":v<65?"Довіряє вам":"Готові одне за одного горою";
        internal static string MoodWord(float v)=>v<10?"У розпачі":v<20?"Дуже зле на душі":v<40?"Сумно":v<65?"Спокійно":v<85?"Добрий настрій":"Радість";

        void DrawNature(Relative r)
        {
            if(r)
            {
                var c=r.Nature;
                var top=page.Box("row columns nature-top",true);
                var left=top.Box("section grow",true);
                left.Text("Риси","subtitle");
                foreach(var t in c.Traits)
                {
                    var one=left.Box("trait",true);
                    one.Text(Labels.Trait(t,r.feminine),"name");
                    one.Text(Labels.TraitNote(t),"note");
                }
                var right=top.Box("section grow",true);
                right.Text("Душа","subtitle");
                void Line(Func<string> word,string tone,Func<float> share)
                {
                    var text=right.Text("","name");
                    var bar=right.Bar(tone);
                    live.Add(()=>{ text.Set(word()); bar.Fill(share()); });
                }
                Line(()=>MoodWord(c.Mood)+"  "+Mathf.RoundToInt(c.Mood),"gold",()=>c.Mood/100);
                Line(()=>OpinionWord(c.Opinion)+"  "+Mathf.RoundToInt(c.Opinion).ToString("+0;-0;0"),"green",()=>(c.Opinion+100)/200);
                Line(()=>"Бойовий дух  "+Mathf.RoundToInt(r.Spirit.Value),"red",()=>r.Spirit.Value/100);
                right.Text(c.Memories.Count==0?"Спільних спогадів ще небагато":"Пам’ятає:  "+Labels.Memory(c.Memories[c.Memories.Count-1]),"note remembers");
            }
            var heading=page.Box("row spaced skills-head",true);
            heading.Text(r?"Навички":"Ваші навички","subtitle");
            if(r) heading.Text("Книжку читають удома, на вільній лаві. Тоді повертаються до своєї роботи.","note");
            var grid=page.Box("skills",true);
            foreach(var skill in shown)
            {
                var s=skill;
                if(!r && s==Skill.Trade) continue; // his own practice is with the merchant, the row below
                if(r && s==Skill.Crafting) continue; // relatives do not work at the bench yet
                Row(kit.Of(SkillIcon(s))??kit.Of(Enum.TryParse<Item>(SkillIcon(s),out var i)?i:Item.Count),Labels.Name(s),r?host.TalentOf(r,s):1,()=>host.PracticeOf(r,s),s);
            }
            if(!r) Row(kit.Of("a_Market"),"Торгівля",1,()=>host.Market.Experience,Skill.Crafting);

            void Row(Texture2D icon,string name,float talent,Func<double> xp,Skill s)
            {
                var e=grid.Box("section row skill",true);
                e.Icon(icon,"icon-m");
                var t=e.Box("grow",true);
                var line=t.Box("row skill-head",true);
                line.Text(name,"name");
                var level=line.Text("","number");
                var bar=t.Bar("teal");
                if(talent!=1) t.Text(talent>1?"Має хист":"Дається важко","note");
                if(r) Shelf(e,t,s);
                live.Add(()=>
                {
                    double have=xp();
                    var steps=host.farm.levels;
                    int n=host.farm.Level(have);
                    level.Set(n+" / "+steps.Length);
                    double from=n==0?0:steps[n-1];
                    bar.Fill(n==steps.Length?1:(float)((have-from)/(steps[n]-from)));
                });
            }

            // A book for one level more, or how far he has read it.
            void Shelf(VisualElement card,VisualElement text,Skill s)
            {
                if(r.Learns==s)
                {
                    var how=text.Text("","note gain");
                    live.Add(()=>how.Set($"Книжку прочитано на {Mathf.FloorToInt(host.ReadShare(r)*100)}%"));
                    return;
                }
                if(host.LevelOf(r,s)>=host.farm.courses.most) { text.Text("Далі вчить лише праця","note"); return; }
                var give=Push(card,"action book",()=>
                {
                    var no=host.GiveBook(Me,r,s);
                    Sound(no==null?kit.sounds.coins:kit.sounds.error);
                    host.Report(no ?? r.Name+(r.feminine?" взяла книжку":" узяв книжку")+"  •  "+Labels.Name(s));
                });
                give.Icon(kit.Of("a_Book"),"icon-s");
                var price=give.Text("","number");
                live.Add(()=>{ price.Set(host.BookPrice(r,s).ToString()); give.SetEnabled(host.NoBook(r,s)==null); });
            }
        }
    }
}
