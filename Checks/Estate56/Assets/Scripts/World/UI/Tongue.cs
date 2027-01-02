using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // Every word on the screen goes through here. The world and the server speak with marks like ‹E›: each player reads his own key there,
    // and reads it all in his own language.
    public static class Tongue
    {
        // Put before what a player has written himself: nobody translates it.
        public const char AsIs='\u2060';
        public static readonly (string code,string name)[] languages={("uk","Українська"),("en","English")};
        static int chosen=-1;
        public static int Language
        {
            get=>chosen<0?chosen=Mathf.Clamp(PlayerPrefs.GetInt("language",0),0,languages.Length-1):chosen;
            set=>PlayerPrefs.SetInt("language",chosen=Mathf.Clamp(value,0,languages.Length-1));
        }
        // The world writes and reads numbers in one way, whatever the telephone or the computer around it is used to.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Numbers()
        {
            var c=(System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone(); c.NumberFormat.NumberDecimalSeparator=",";
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture=System.Globalization.CultureInfo.CurrentCulture=c;
        }
        public static string Say(string s)
        {
            if(string.IsNullOrEmpty(s)) return s;
            if(s[0]==AsIs) return s[1..];
            if(Language>0) s=Words.Into(languages[Language].code,s);
            if(s.IndexOf('‹')<0) return Handy(s);
            var b=new StringBuilder(s.Length+8);
            for(int i=0;i<s.Length;i++)
            {
                int end=s[i]=='‹'?s.IndexOf('›',i+1):-1;
                if(end<0 || end-i>8) { b.Append(s[i]); continue; }
                string key=Key(s.Substring(i+1,end-i-1)); b.Append(Language>0?Words.Into(languages[Language].code,key):key); i=end;
            }
            return Handy(b.ToString());
        }
        // There is no mouse and no key on a phone.
        static readonly (string from,string to)[] handy={
            ("      Esc  готово",""),("      Esc  done",""),("клацніть","натисніть"),("Клацніть","Натисніть"),("кнопку миші","велику кнопку"),("клавіша 7","річ 7 на поясі"),("Shift+Наказ відхід","Відхід відводить людей"),
            ("Click","Tap"),("click","tap"),("mouse button","big button"),("key 7","thing 7 on the belt"),("Shift+Order fall back","Fall back leads the people away") };
        static string Handy(string s) { if(Pointing.Touch) foreach(var (from,to) in handy) if(s.Contains(from)) s=s.Replace(from,to); return s; }
        // On a phone the same hints name the round buttons.
        static string Key(string usual)=>Pointing.Touch?usual switch { "E"=>"Дія", "Q"=>"Руки", "Shift"=>"Біг", "G"=>"Наказ", _=>usual }:usual switch
        {
            "E"=>Preferences.Sign(KeyAct.Use), "Q"=>Preferences.Sign(KeyAct.Hand), "X"=>Preferences.Sign(KeyAct.Auto), "I"=>Preferences.Sign(KeyAct.Bag), "C"=>Preferences.Sign(KeyAct.Craft), "O"=>Preferences.Sign(KeyAct.Orders),
            "N"=>Preferences.Sign(KeyAct.Market), "J"=>Preferences.Sign(KeyAct.Quests), "B"=>Preferences.Sign(KeyAct.Build), "M"=>Preferences.Sign(KeyAct.Map), "K"=>Preferences.Sign(KeyAct.Realm), "L"=>Preferences.Sign(KeyAct.Estate),
            "G"=>Preferences.Sign(KeyAct.Order), "T"=>Preferences.Sign(KeyAct.Pace), "H"=>Preferences.Sign(KeyAct.Wait), "Shift"=>Preferences.Sign(KeyAct.Run), _=>usual
        };

        // What was said before translation, so that the whole screen can change its language at once.
        sealed class Said { public string text; }
        static readonly ConditionalWeakTable<TextElement,Said> said=new();
        internal static void Put(TextElement e,string s)
        {
            if(!said.TryGetValue(e,out var was)) said.Add(e,was=new Said()); else if(was.text==s) return;
            was.text=s; s=Say(s)??""; if(e.text!=s) e.text=s;
        }
        internal static void Again(VisualElement root) => root?.Query<TextElement>().ForEach(e=>{ if(said.TryGetValue(e,out var s)) e.text=Say(s.text)??""; });
    }
}
