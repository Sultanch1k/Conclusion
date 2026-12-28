using UnityEngine.UIElements;

namespace Conclusion.World
{
    public sealed partial class GameHud
    {
        static string address="";
        string refusal;
        Label guestNote;
        // Letters typed into a field are not commands.
        bool Typing => root.panel?.focusController?.focusedElement is TextField or TextElement;

        void DrawTogether()
        {
            TextField Line(string name,string value,int most)
            {
                var row=page.Box("row setting",true);
                row.Text(name,"name setting-name");
                var f=row.Add(new TextField{value=value,maxLength=most},"entry");
                return f;
            }
            void Do(string text,System.Action act,string tone="action strong big") => Push(page,tone,act,text);
            var link=Link.Current;
            switch(Link.State)
            {
                case Link.Stage.Off:
                    if(host.Choosing) Do("Назад до вибору країни",()=>Show(Panel.Begin),"action big");
                    page.Text("Ваше ім’я бачитимуть інші гравці.","note");
                    var name=Line("Ім’я",Link.PlayerName,20);
                    name.RegisterValueChangedCallback(e=>Link.PlayerName=e.newValue);
                    if(!host.Choosing)
                    {
                    page.Text("Запросити друзів до себе","subtitle spaced");
                    page.Text("До вашої садиби зможуть завітати ще троє. Гра рахується на вашому комп’ютері, тож друзі грають, доки граєте ви.","note");
                    Do("Відкрити гру",()=>{ refusal=Link.Open(host); drawn=0; });
                    }
                    page.Text("Завітати до друга","subtitle spaced");
                    page.Text("Адресу друг бачить у цьому самому вікні, коли відкриє гру. Так само заходять на окремий сервер. Ваша садиба збережеться й чекатиме.","note");
                    var mine=page.Box("row setting",true);
                    mine.Text("Ваша країна","name setting-name");
                    foreach(var s in new[]{Side.Host,Side.Crown}) Push(mine,"chip"+(Link.PlayerSide==s?" on":""),()=>{ Link.PlayerSide=s; drawn=0; },Labels.Name(s));
                    page.Text("Країна діє, коли ви приходите в той світ уперше. Там ви оселитеся на її землі.","note");
                    var where=Line("Адреса",address,24);
                    where.RegisterValueChangedCallback(e=>address=e.newValue);
                    Do("Приєднатися",()=>{ refusal=Link.Join(host,address); drawn=0; });
                    break;
                case Link.Stage.Hosting:
                    page.Text("Гру відкрито","subtitle");
                    page.Text($"Гравців: {link.People} з {Link.Most}","name");
                    page.Text("Адреса для друзів у вашій мережі","note spaced");
                    foreach(var a in Link.Addresses()) page.Text(a,"title");
                    if(Link.Addresses().Length>1) page.Text("Спершу спробуйте верхню. Друг має бути в тій самій мережі, домашній або VPN.","note");
                    Do("Закрити гру для інших",Link.Close,"action sell big");
                    break;
                case Link.Stage.Joining:
                    page.Text("З’єднуюся…","subtitle");
                    Do("Скасувати",Link.Close,"action sell big");
                    break;
                default:
                    page.Text(link.Whereabouts,"subtitle");
                    page.Text($"Гравців: {link.People} з {link.Room}","name");
                    page.Text(host.Settled?"Ваша земля:  "+host.land.lots[host.MyLot].name+". Садиба, скриня й речі лишаються в цьому світі й чекають на вас.":"Знайдіть на карті вільну ділянку у своїй країні й оселіться: там ви матимете свою скриню, будівлі й поле. Старий двір належить "+(link.OnServer?"громаді":"господарю")+". Ваші речі лишаються в цьому світі.","note");
                    Do("Повернутися додому",Link.Close,"action sell big");
                    break;
            }
            if(refusal!=null) page.Text(refusal,"note alert spaced");
        }
    }
}
