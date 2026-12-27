using UnityEngine;
using Conclusion.AI;

namespace Conclusion.World
{
    public enum Topic { Greet, News, Praise }

    public sealed partial class HamletServer
    {
        public const float TalkRange=5;

        // The owner holds a relative's attention while choosing what to say.
        public void Attend(string sender,Relative r,bool on)
        {
            if(!IsServer || sender!=Owner || !r || r.Listening==on) return;
            if(on && (Helpless || r.State.ActivityMode is NPCActivityMode.Sleeping or NPCActivityMode.Downed ||
                Vector3.Distance(r.transform.position,player.transform.position)>TalkRange)) return;
            r.Listening=on;
            if(on) r.Agent.velocity=Vector3.zero;
            ApplyPace();
        }

        public bool Talk(string sender,Relative r,Topic topic=Topic.Greet)
        {
            if(!IsServer || sender!=Owner || !r || System.Array.IndexOf(family,r)<0) return false;
            if(Helpless || r.State.ActivityMode is NPCActivityMode.Sleeping or NPCActivityMode.Downed || Seconds-r.LastTalk<talkPause ||
                Vector3.Distance(r.transform.position,player.transform.position)>TalkRange) return false;
            Needs.ApplyConversation(r.State);
            r.LastTalk=Seconds;
            Chatted(r,topic);
            return true;
        }

        // Fixed lines chosen from the actual state, so an answer never contradicts the needs bars.
        public string Answer(Relative r,Topic topic)
        {
            var s=r.State;
            bool f=r.feminine;
            r.SpeakUntil=Time.time+3.2f;
            float opinion=r.Nature.Opinion, mood=r.Nature.Mood;
            if(topic==Topic.Greet && opinion<-10) return "Чого треба?";
            if(topic==Topic.Greet && opinion>35) return f?"Рада тебе бачити!":"Радий тебе бачити!";
            if(topic==Topic.Greet) return (Seconds/3600+8)%24 is >=5 and <11 ? "Доброго ранку!" : (Seconds/3600+8)%24 is >=11 and <18 ? "День добрий!" : "Добрий вечір!";
            if(topic==Topic.Praise && opinion<-10) return "Краще б подбали про нас.";
            if(topic==Topic.Praise) return r.Collected>0 ? $"Дякую! Вже {(f?"принесла":"приніс")} до комори: {r.Collected}." : f?"Дякую. Ось побачиш, що ще зроблю.":"Дякую. Стараюся для родини.";
            if(s.Satiety<needsConfig.Thresholds.SatietyUrgent+10) return "Живіт бурчить. Треба йти їсти.";
            if(s.Energy<needsConfig.Thresholds.EnergyUrgent+10) return f?"Втомилася. Хочу прилягти.":"Втомився. Хочу прилягти.";
            if(mood<farm.kin.slowBelow) return "Важко на душі. Руки опускаються.";
            if(s.SocialNeed<30) return "Давно ми не говорили по-людськи.";
            if(!string.IsNullOrEmpty(r.Problem)) return "Не можу працювати. "+r.Problem+".";
            return r.job switch
            {
                SiteKind.Berries=>"Ягід цього року рясно.", SiteKind.Timber=>"Ліс добрий, рубається легко.",
                SiteKind.Stone=>"Камінь твердий, та помалу йде.", SiteKind.Ore=>"Є руда. Буде нам залізо.",
                SiteKind.Hunt=>r.Quarry?"Тихо! Кабан десь поруч.":"Був би лук і стріли, буде й м’ясо.",
                SiteKind.Snare=>"Перевіряю сильця. Може, щось трапиться.", _=>"Усе гаразд удома."
            };
        }

        public string MerchantTip()
        {
            int best=-1;
            float top=0;
            for(int i=0;i<marketConfig.goods.Length;i++)
            {
                var g=marketConfig.goods[i];
                int price=Market.Quote(i,false,1);
                if(Store[g.item]+Bag[g.item]==0 || price<=0 || price/(float)g.price<=top) continue;
                top=price/(float)g.price;
                best=i;
            }
            return best<0 ? "Приходьте з товаром, домовимося." : $"Найкраще візьму у вас: {Labels.Name(marketConfig.goods[best].item).ToLower()}.";
        }
    }
}
