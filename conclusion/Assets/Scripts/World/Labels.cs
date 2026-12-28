namespace Conclusion.World
{
    public static class Labels
    {
        static readonly string[] items={"Їжа","Деревина","Камінь","Руда","Вугілля","Насіння","Зерно","Дошка",
            "Заготовка","Сокира","Лук","Стріли","Шкура","Шкіра","Броня","Кулі","Порох","Селітра","Сірка","Монети","Шабля","Мушкет"};
        public static string Name(Item i)=>(uint)i<items.Length ? items[(int)i] : "";
        static readonly string[] notes={"Готова їжа для родини. У руках лікує рани","Для дощок, стріл і торгівлі","Будівельний камінь","Плавиться із вугіллям у заготовку","Паливо для плавлення й пороху",
            "П’ять насінин засівають поле","Дві мірки зерна дають хліб","Для сокир і луків","Метал для інструментів, стріл і куль","Деревина рубається вдвічі швидше. У руках захищає від звірів","Візьміть у руки, тримайте ліву кнопку й відпустіть","Боєприпас для лука","З вовка або сильця. Стає шкірою","Для обладунків","Зменшує шкоду на п’яту частину. Одягніть її з наплічника",
            "Боєприпас для мушкета","Суміш вугілля, селітри й сірки","Складник пороху","Складник пороху","Гроші для ринку",
            "Швидша й гостріша за сокиру в бою","Б’є дуже сильно й лякає звірів. На постріл іде куля й порох, потім довго заряджається"};
        public static string Note(Item i)=>(uint)i<notes.Length ? notes[(int)i] : "";
        static readonly string[] skills={"Землеробство","Видобуток","Виживання","Ремесло","Ближній бій","Стрільба"};
        public static string Name(Skill s)=>skills[(int)s];
        public static string Name(Side s)=>s==Side.Crown?"Річ Посполита":"Військо Запорозьке";
        static readonly string[] week={"понеділок","вівторок","середа","четвер","п’ятниця","субота","неділя"};
        public static string Weekday(int n)=>week[(n%7+7)%7];
        public static string Name(Course c)=>c switch
        {
            Course.Tactics=>"Тактика", Course.Supply=>"Постачання", Course.Administration=>"Адміністрація", Course.Diplomacy=>"Дипломатія", Course.Trade=>"Торгівля", _=>"Фінанси"
        };
        public static string Note(Course c)=>c switch
        {
            Course.Tactics=>"Як ставити людей у бою й коли відступати", Course.Supply=>"Харч, зброя та вози для загону", Course.Administration=>"Люди, повинності та скарги громади",
            Course.Diplomacy=>"Листи, перемовини й угоди", Course.Trade=>"Ціни, запаси та домовленості з купцями", _=>"Скарбниця, збори та видатки"
        };
        // The deed of a course, as in "3 of 8".
        public static string Deed(Course c)=>c switch
        {
            Course.Tactics=>"здолані звірі й розбійники", Course.Supply=>"припаси, привезені людям", Course.Administration=>"здобуток вашої родини",
            Course.Diplomacy=>"розмови з родинами Криничного", Course.Trade=>"торг із Микитою, монет", _=>"зароблені монети"
        };
        public static string Gain(Course c,CourseRules r)=>c switch
        {
            Course.Tactics=>$"Ваші удари й постріли на {Percent(r.damage)}% сильніші", Course.Supply=>$"Ще {r.slots} місця в наплічнику", Course.Administration=>$"Родина працює на {Percent(r.kin)}% швидше",
            Course.Diplomacy=>$"Приязнь сусідів росте на {Percent(r.warmth)}% швидше", Course.Trade=>"Кращі ціни в крамниці Микити", _=>$"Доручення платять на {Percent(r.rewards)}% більше"
        };
        static int Percent(float share)=>UnityEngine.Mathf.RoundToInt(share*100);
        public static string Trait(string t,bool f)=>t switch
        {
            "Hardworking"=>f?"Працьовита":"Працьовитий", "Lazy"=>f?"Лінива":"Лінивий", "Frugal"=>f?"Ощадлива":"Ощадливий", "Glutton"=>"Ненажера",
            "Smart"=>f?"Кмітлива":"Кмітливий", "Brave"=>f?"Смілива":"Сміливий", "Timid"=>f?"Боязка":"Боязкий", "Strong"=>f?"Дужа":"Дужий",
            "Frail"=>f?"Квола":"Кволий", "Sociable"=>f?"Товариська":"Товариський", _=>f?"Відлюдна":"Відлюдний"
        };
        public static string TraitNote(string t)=>t switch
        {
            "Hardworking"=>"Менше втомлюється за роботою", "Lazy"=>"Швидше втомлюється за роботою", "Frugal"=>"Довше лишається в ситості", "Glutton"=>"Швидше хоче їсти",
            "Smart"=>"Швидше опановує всі навички", "Brave"=>"Кидається на поміч здалеку", "Timid"=>"Допомагає в бою, лише коли зовсім поруч", "Strong"=>"Б’є сильніше",
            "Frail"=>"Б’є слабше", "Sociable"=>"Ставлення до вас змінюється швидше", _=>"Ставлення до вас змінюється повільніше"
        };
        public static string Memory(Memory m)=>m.what.StartsWith("gift:")?"ваш подарунок, "+(System.Enum.TryParse<Item>(m.what.Substring(5),out var i)?Name(i).ToLower():"річ"):
            m.what switch { "wolf"=>"як разом здолали вовка", "boar"=>"як разом здолали кабана", "bear"=>"як разом здолали ведмедя", "bandit"=>"як разом відбилися від розбійників", "lifted"=>"як ви підняли з землі після поранення", "woken"=>"як ви підняли з ліжка без сил", _=>"спільну пригоду" };
        public static string Resource(WorldSite s)=>s.kind switch { SiteKind.Berries=>"Ягоди", SiteKind.Snare=>"Сильця", _=>Name(s.Product) };
        public static string PhaseName(Phase p)=>p switch
        {
            Phase.Empty=>"Під посів", Phase.Sowing=>"Посів", Phase.Growing=>"Росте", Phase.Ready=>"Достигло", _=>"Жнива"
        };
    }
}
