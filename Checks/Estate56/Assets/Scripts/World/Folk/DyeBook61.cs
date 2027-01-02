using System;
using System.Linq;

namespace Conclusion.World
{
    // What the dyer works with. The properties are invented for the game and say nothing of real stuffs [ПРОПОЗИЦІЯ]. All numbers are a [ТЕСТ].
    public static class DyeBook61
    {
        public const int Red=0, Amber=1, Blue=2, Gold=3, Ink=4, Clear=5, Kinds=6, Slots=3, Portions=3;
        public static readonly Item[] stuffs={Item.Beet,Item.Onion,Item.Cabbage,Item.Hemp,Item.Seeds,Item.Sulfur,Item.Coal,Item.Hops};
        public static readonly string[] traits={"відтінок: багряний","відтінок: бурштиновий","відтінок: синій","стійкість: тримає колір під дощем","в’язкість: лягає рівно й не тече","блиск: сяє на сонці","глибина: темнішає до чорного","прозорість: підіймає стерте"};
        // In the game we trust the eye first: a stuff looks like what it gives.
        public static readonly string[] looks={"сік на пальцях лишається до вечора","лушпиння світиться проти вікна","листя синіє, коли його терти","волокно не рветься й не мокне","з насіння тече густа олія","жовтий пил виблискує на долоні","чорний слід не здмухнути","настій прозорий, але щипає очі"};
        public static readonly string[] names={"Багрець","Бурштин","Синь","Святкова позолота","Чорнило для гербів","Проявник"};
        public static readonly string[] uses={"Фарбує вивіску назавжди","Фарбує вивіску назавжди","Фарбує вивіску назавжди","Золота рама довкола вивіски. Тьмяніє за сім днів, фарба під нею лишається","Малює на вивісці герб свята. Герб лишається назавжди","Підіймає стертий напис на знайденій речі"};
        public static readonly string[] grades={"простий","рівний","чистий","глибокий"};
        public static readonly string[] crests={"Сонце","Колос","Зірка","Хвиля"};
        public static readonly string[] crestArt={"Crest_Sun","Crest_Ear","Crest_Star","Crest_Wave"};
        // Three jars of a recipe, in the order of their numbers.
        static readonly int[][] recipes={new[]{0,0,3},new[]{1,1,3},new[]{2,2,3},new[]{1,4,5},new[]{4,6,6},new[]{4,7,7}};
        public static int[] Recipe(int kind)=>recipes[kind];
        public static int Brew(params int[] jars) { if(jars.Length!=Slots) return -1; var a=jars.OrderBy(x=>x).ToArray(); return Array.FindIndex(recipes,r=>r.SequenceEqual(a)); }
        // Why it will not do: said before anything is spent.
        public static string Why(int[] jars)
        {
            if(jars.Length<Slots) return "Покладіть три складники"; var tints=jars.Where(j=>j<3).Distinct().Count(); bool holds=jars.Contains(3);
            if(tints>1) return "Різні відтінки зіллються в буре. Лишіть один"; if(jars.Count(j=>j<3)==3) return "Колір гарний, та перший дощ його змиє. Бракує стійкості";
            if(tints==1 && !holds && !jars.Contains(5)) return "Колір гарний, та перший дощ його змиє. Бракує стійкості"; if(jars.Count(j=>j<3)==1 && holds) return "Колір заблідий. Потрібно вдвічі більше відтінку";
            if(jars.Contains(5)) return "Блиск осиплеться. Йому треба теплий відтінок і в’язкість"; if(jars.Contains(6)) return "Темне, але ще не чорнило. Більше глибини й крапля в’язкості"; if(jars.Contains(7)) return "Майже прозоре. Більше прозорості й крапля в’язкості";
            return "Каламуть. Вона нічого не фарбує";
        }
        // Three stirs: the needle runs to and fro, and the green part is in another place every time. One and the same on both sides of the wire.
        public const float Window=.24f, Pace=.62f;
        public static float Green(int seed,int turn)=>.16f+.68f*(new Random(unchecked(seed*7919+turn*104729)).Next(1000)/1000f);
        public static float Needle(double time) { double t=time*Pace%2; return (float)(t<1?t:2-t); }

        // What nobody has read on a thing until it is cleared. By the number of the case.
        public static readonly string[] hidden={"Зейнеп, не плач. Віз був повний дітей","Якщо вона дійде сама, нагодуйте її першою","Наймолодший нехай сяде ближче до вікна","Сім мішків людям, восьмий коням","Хлопцеві вісім років. Дорогу знає краще за мене","Мальви білі коло хати, червоні коло криниці","Моя половина легша. Твою зробили зі срібла",
            "Дві монети за бинт. Більше не маю","Хто програв навмисне, той виграв вечір","Казан на сорок душ. Сестрі скажу сам","Тридцять дев’ять повернулися. Рахуйте й мене","Іван хотів коня. Степан хотів удома вечеряти","Заячий комір, бо дме з річки","Коней звати Сірко, Муха й Барин. Не продавайте їх","Небо починай згори, воно стікає вниз"};
    }
}
