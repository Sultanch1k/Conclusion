using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // Two small games over the belt: the rhythm of the pick and the line with a fish on it.
    public sealed partial class GameHud
    {
        VisualElement beat, beatTrack, beatZone, beatHeart, beatMark, angler, tense, tenseMark, reeled;
        Label beatText, anglerText, anglerNote;
        int beatHits, beatMisses, waters;
        Rhythm beatOf;
        float beatFlash, nextWater;
        bool byWater;
        Cast anglerStage;
        Angling anglerLine;

        void BuildSport(VisualElement centre)
        {
            beat=centre.Box("sport",true);
            beatText=beat.Text("","sport-text");
            var track=beatTrack=beat.Box("sport-track",true);
            beatZone=track.Box("sport-zone",true); beatHeart=beatZone.Box("sport-heart",true);
            beatMark=track.Box("sport-mark",true);
            angler=centre.Box("sport",true);
            anglerText=angler.Text("","sport-text");
            tense=angler.Box("sport-track tension",true);
            var right=tense.Box("sport-zone",true);
            right.style.left=Length.Percent(host.farm.angling.low*100); right.style.width=Length.Percent((host.farm.angling.high-host.farm.angling.low)*100);
            tense.Box("sport-tight",true).style.left=Length.Percent(host.farm.angling.high*100);
            tenseMark=tense.Box("sport-mark",true);
            reeled=angler.Bar("teal","bar sport-way");
            anglerNote=angler.Text("","sport-note");
        }

        void Sport()
        {
            Strikes();
            Water();
        }

        void Strikes()
        {
            if(MaceBeat()) { beatOf=null; return; }
            var b=host.Rhythm;
            beat.Show(b!=null && !Busy);
            if(b==null)
            {
                beatOf=null; bool invites=!Busy && !Placing && host.BenchNear; if(invites) { beat.Show(true); beatTrack.Show(false); beatText.Set(Pointing.Touch?"Вдарте, щоб працювати руками: піде до двох разів швидше":"Ліва кнопка: працювати руками, піде до двох разів швидше"); } return;
            }
            beatTrack.Show(true);
            if(beatOf!=b || b.Age<.1f) { beatOf=b; beatHits=b.Hits; beatMisses=b.Misses; }
            int way=Rhythm.Way(b.Age);
            float middle=b.Middle(way), half=b.Half;
            beatZone.style.left=Length.Percent((middle-half)*100);
            beatZone.style.width=Length.Percent(half*200);
            beatMark.style.left=Length.Percent(Rhythm.Place(b.Age)*100);
            if(b.Hits!=beatHits)
            {
                beatHits=b.Hits;
                beatFlash=Time.time+.22f;
                beat.EnableInClassList("good",true); beat.EnableInClassList("bad",false);
                Ring(b.Streak); host.Chips(b.Streak);
            }
            if(b.Misses!=beatMisses)
            {
                beatMisses=b.Misses;
                beatFlash=Time.time+.22f;
                beat.EnableInClassList("bad",true); beat.EnableInClassList("good",false);
            }
            if(Time.time>beatFlash) { beat.EnableInClassList("good",false); beat.EnableInClassList("bad",false); }
            // The way that has had its click is dimmed until the next one.
            beatZone.EnableInClassList("spent",b.last>=way);
            beatText.Set(b.Streak==0?"Клацайте, коли позначка в золотому":b.Streak==Rhythm.Best?$"Чистий удар за ударом  •  швидкість ×{b.Pace:0.0}":$"У лад {b.Streak}  •  швидкість ×{b.Pace:0.0}");
        }
        // The higher the better: a clean blow sings one step above the last one.
        void Ring(int step)
        {
            var set=kit.sounds.picks;
            if(set.Length==0) return;
            chant??=gameObject.AddComponent<AudioSource>();
            chant.playOnAwake=false; chant.spatialBlend=0;
            chant.pitch=1+.07f*step;
            chant.PlayOneShot(set[step%set.Length],.55f*Loudness.Get(Mix.Effects));
        }
        AudioSource chant;

        void Water()
        {
            var a=host.Line;
            if(a==null && host.InHand==Item.Rod && Time.time>=nextWater) { nextWater=Time.time+.25f; byWater=host.ByWater; }
            bool invites=a==null && host.InHand==Item.Rod && !host.Work && !host.Helpless;
            angler.Show((a!=null || invites) && !Busy && !Placing);
            if(a==null)
            {
                anglerLine=null;
                tense.Show(false); reeled.parent.Show(false);
                if(!invites) return;
                int bait=host.Bag[Item.Crumbs];
                anglerText.Set(byWater?bait==0?"Ліва кнопка: закинути. Крихт немає, візьме лише дрібнота":$"Ліва кнопка: закинути  •  R: підгодувати місце ({host.farm.angling.chum} крихт із {bait})":"З вудкою підійдіть до річки, озера чи ставка");
                anglerNote.Set(host.BestCatch==""?"":"Найбільша риба світу:  "+host.BestCatch);
                anglerNote.Show(host.BestCatch!="");
                return;
            }
            if(anglerLine!=a || anglerStage!=a.stage)
            {
                anglerLine=a; anglerStage=a.stage;
                if(a.stage==Cast.Caught) Sound(kit.sounds.done);
            }
            bool fights=a.stage==Cast.Reel;
            tense.Show(fights); reeled.parent.Show(fights);
            angler.EnableInClassList("bad",fights && a.tension>host.farm.angling.high || a.stage==Cast.Bite);
            angler.EnableInClassList("good",a.stage==Cast.Caught);
            if(fights)
            {
                tenseMark.style.left=Length.Percent(a.tension*100);
                reeled.Fill(1-a.left);
            }
            anglerText.Set(a.stage switch
            {
                Cast.Fly=>"Закидаєте...", Cast.Wait=>a.Touched?"Торкає...":"Чекайте, поки поплавець пірне", Cast.Bite=>"Клює! Підсікайте!",
                Cast.Reel=>a.tension>host.farm.angling.high?"Туго! Відпустіть кнопку":a.tension<host.farm.angling.low?"Слабко! Тягніть":"Тягніть і відпускайте, тримайте волосінь у золотому",
                _=>a.kind>=0?host.farm.angling.All[a.kind].name+"  •  "+AngleRules.Weight(a.kg):"Є!"
            });
            anglerNote.Show(false);
        }
    }
}
