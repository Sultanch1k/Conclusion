using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // Block 69: the sheet at the anvil and the two cards of the book of legends.
    public sealed partial class GameHud
    {
        VisualElement maceBox; int maceSign;
        const string MaceTale="Кажуть, Ілля з Мурома тридцять літ сидів на печі, а тоді підвівся й узяв булаву, якої ніхто не міг зрушити. Чи це вона, ніхто не присягне. Але на Ярмарку її ще ніхто не виніс під пахвою.";
        string MaceHint()=>host.Hero.Mace!=null?"Відпустити булаву":"Булава Іллі Муромця";
        void UseMace() { if(host.Hero.Mace!=null) { host.MaceAct(HamletServer.MaceDrop); if(host.Visiting) host.Hero.Mace=null; Sound(kit.sounds.click); } else OpenMace(); }
        void OpenMace() { Show(Panel.None); maceBox?.RemoveFromHierarchy(); maceBox=chrome.Box("section door56 desk56"); maceBox.name="mace69"; var s=maceBox.style; s.position=Position.Absolute; s.left=new Length(50,LengthUnit.Percent); s.top=new Length(42,LengthUnit.Percent); s.maxWidth=620; DrawMace(); Sound(kit.sounds.open); }
        void CloseMace() { maceBox?.RemoveFromHierarchy(); maceBox=null; }
        int MaceSign() { int k=System.HashCode.Combine(host.Hero.Stable.mace,host.Hero.Stable.dare,host.FolkRevision); foreach(var r in host.Rivals69) k=k*31+r.slot; return k; }
        void WatchMace() { if(maceBox==null) return; if(Shown!=Panel.None || host.Helpless || !host.ByMace || host.Hero.Mace!=null) { CloseMace(); return; } if(MaceSign()!=maceSign) DrawMace(); }
        void DrawMace()
        {
            maceSign=MaceSign(); maceBox.Clear(); var me=host.Hero.Stable; maceBox.Text("Булава Іллі Муромця","subtitle"); Say60(maceBox,MaceTale);
            Say60(maceBox,Pointing.Touch?"Торкайтеся, коли позначка в золотому: ноги, спина, плечі, рівновага, удар. Схибили, то пробуйте знову. Відійдіть, щоб покласти":"Клацайте лівою, коли позначка в золотому: ноги, спина, плечі, рівновага, удар. Схибили, то пробуйте знову. Відійдіть, щоб покласти");
            if(me.dare!="") { var call=maceBox.Text($"{me.dare} кличе помірятися силою","name"); call.style.marginTop=8; var yes=Push(Wrapped(maceBox),"action strong",()=>{ bool ok=host.MaceAct(HamletServer.MaceAgree); Sound(ok?kit.sounds.done:kit.sounds.error); if(ok) Lift(); },"Прийняти виклик"); yes.name="agree"; }
            Feats(maceBox); var acts=Wrapped(maceBox); var take=Push(acts,"action"+(me.dare==""?" strong":""),Lift,"Взяти булаву"); take.name="lift"; Push(acts,"action",CloseMace,"Закрити");
            var near=host.Rivals69.Take(4).ToArray(); if(near.Length==0) return; maceBox.Text("Покликати на змагання. Відмови ніхто не почує","note").style.marginTop=8; var who=Wrapped(maceBox); foreach(var (name,slot) in near) { int n=slot; Push(who,"chip",()=>Sound(host.MaceAct(HamletServer.MaceDare,n)?kit.sounds.done:kit.sounds.error),name); }
        }
        void Lift() { CloseMace(); Sound(host.MaceAct(HamletServer.MaceTake)?kit.sounds.item:kit.sounds.error); }
        void Feats(VisualElement into)
        {
            var me=host.Hero.Stable; if(me.mace>0) { var mine=into.Text($"Ваш найкращий удар: {me.mace} зі 100","name"); mine.style.marginTop=8; }
            var top=host.MaceBoard.OrderByDescending(x=>x.score).Take(5).ToArray(); if(top.Length>0) Say60(into,Tongue.Say("Найсильніші удари")+": "+string.Join("  •  ",top.Select(x=>$"{x.name} {x.score}")));
        }
        // The mark over the belt while it is in his hands.
        bool MaceBeat()
        {
            var m=host.Hero.Mace; if(m==null) { if(maceHeld) { maceHeld=false; beat.EnableInClassList("good",false); beat.EnableInClassList("bad",false); } return false; }
            if(!maceHeld) { maceHeld=true; beatHits=m.step; beatMisses=m.taps; } beat.Show(!Busy); bool rest=m.Age<0; beatTrack.Show(!rest);
            if(m.taps!=beatMisses) { bool good=m.step>beatHits || m.step==0 && m.score>=MaceRun.Rings && beatHits==MaceRun.Blow; if(good && m.step>0) Ring(m.step); beatMisses=m.taps; beatHits=m.step; beatFlash=Time.time+.25f; beat.EnableInClassList("good",good); beat.EnableInClassList("bad",!good); }
            if(Time.time>beatFlash) { beat.EnableInClassList("good",false); beat.EnableInClassList("bad",false); }
            if(rest) { beatText.Set(m.score<0?"Візьміться міцно":m.score>=MaceRun.Rings?$"{m.score} зі 100! Площа чує":$"Сила удару {m.score} зі 100"); return true; }
            int way=m.Way; float mid=m.Middle(way), half=m.Half; beatZone.style.left=Length.Percent((mid-half)*100); beatZone.style.width=Length.Percent(half*200); beatMark.style.left=Length.Percent(m.Place*100); beatZone.EnableInClassList("spent",m.last>=way); beatText.Set(MaceRun.steps[m.step].say); return true;
        }
        bool maceHeld;

        // ------------------------------------------------------------ the horse of the developers
        string WonderHint()=>"Буцефал: сісти в сідло";
        void UseWonder() { bool ok=host.WonderAct(HamletServer.WonderRide); saddleUp=ok; Sound(ok?kit.sounds.done:kit.sounds.error); }
        (string text,string note)? WonderRideText()
        {
            if(!host.RidesWonder(host.Hero)) return null; int left=Mathf.CeilToInt(host.Hero.Stable.trialLeft); if(!host.Hero.Rides) return ("Буцефал","7 — сісти в сідло"); if(host.Hero.Stable.sun) return ("Буцефал вас слухає",$"Ще {left} с. 7 — злізти");
            float off=host.OffLight(host.player.transform); if(off>=135) saw69=Time.time; bool saw=Time.time-saw69<60; return saw?("Він побачив свою тінь",off>90?"Тепер розверніть його до світла":$"Ще трохи до світла: {Mathf.RoundToInt(off)}°"):("Він боїться власної тіні","Станьте до світла спиною, хай гляне на неї");
        }
        float saw69=-100;
        void DrawLegends69(VisualElement into)
        {
            if(host.Wonder.here)
            {
                var w=host.Wonder; var card=into.Box("section",true); card.Text("Диво світу: Буцефал","subtitle"); Say60(card,$"{w.date}, Ярмарок. Алхімік підніс філософський камінь, і кінь Александра Македонського знову відкинув тінь. Він належить світові: його не купити й не повести з двору.");
                Say60(card,w.first==""?"Ще ніхто не розвернув його до світла":$"Перший вершник: {w.first}. Усього впоралися: {w.riders}"); if(w.rider!="") Say60(card,"Зараз у сідлі: "+w.rider); CaseWay(Wrapped(card),host.YardGate,"Двір Буцефала");
            }
            if(!host.Mace) return; var feat=into.Box("section",true); feat.Text("Булава Іллі Муромця","subtitle"); Say60(feat,"Стоїть на Ярмарку коло Микити. Хто підніме її й чисто вдарить по ковадлу, того почує площа. Такому дають пояс силача"); Feats(feat); if(!host.ByMace) CaseWay(Wrapped(feat),host.Mace.Before,"Булава Іллі Муромця");
        }
    }
}
