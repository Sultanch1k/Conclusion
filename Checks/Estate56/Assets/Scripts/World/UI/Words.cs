using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // Another language for everything on the screen. The world, the server and the saves keep speaking Ukrainian,
    // so people with different languages play together: each game reads the same words in its own way.
    // A list in Resources/Words holds whole phrases, phrases with holes "{0}" and single words.
    static class Words
    {
        sealed class Frame { public string longest, source, into; public Regex form; public string[] holes; public int weight; public bool weak; }
        static readonly Dictionary<string,string> whole=new(StringComparer.Ordinal), known=new(StringComparer.Ordinal);
        static readonly List<Frame> frames=new();
        static readonly HashSet<string> missed=new();
        static readonly Regex hole=new(@"\{(\d+|[a-z]+|#\d+)\}"), either=new(@"\{([^{}|]*)\|([^{}|]*)\}"), number=new(@"\d+(?:[.,:]\d+)*"), mark=new("[\uE000-\uE0FF]");
        static readonly string[] seams={"\n","  •  "," • ",".  ",":  ","  ",". ","! ","? ",": "," · ",", "," («"," ("," «","» "};
        const string Edge=" •·:,.()!?«»\"+−-–—×%…*[]/0123456789\n";
        static string loaded;
        // Words nobody has translated yet: the tests look here.
        internal static IReadOnlyCollection<string> Missed=>missed;
        internal static void Forget() => missed.Clear();

        static bool Ours(char c) => c is >='\u0400' and <='\u04FF';
        static bool Ours(string s) { foreach(char c in s) if(Ours(c)) return true; return false; }

        static void Load(string language)
        {
            loaded=language; whole.Clear(); known.Clear(); frames.Clear(); missed.Clear();
            var list=Resources.Load<TextAsset>("Words/"+language);
            if(!list) return;
            foreach(var line in list.text.Split('\n'))
            {
                int tab=line.IndexOf('\t'); if(tab<1) continue;
                string from=line[..tab].Replace("\\n","\n"), to=line[(tab+1)..].TrimEnd('\r').Replace("\\n","\n");
                if(either.IsMatch(from)) { Add(either.Replace(from,"$1"),to); Add(either.Replace(from,"$2"),to); } else Add(from,to);
            }
            frames.Sort((a,b)=>b.weight.CompareTo(a.weight));
        }
        static void Add(string from,string to)
        {
            if(!hole.IsMatch(from)) whole[from]=to;
            // A number written in the phrase itself is a hole too: numbers are put aside before anybody looks for the phrase.
            string bare=hole.Replace(from,""); var own=number.Matches(bare);
            for(int i=0;i<own.Count;i++)
            {
                var exact=new Regex(@"(?<![\d{#])"+Regex.Escape(own[i].Value)+@"(?![\d}])"); string name="{#"+i+"}";
                from=exact.Replace(from,name,1); to=exact.Replace(to,name,1);
            }
            if(!hole.IsMatch(from)) return;
            var f=new Frame{source=from,into=to,longest=""}; var form=new StringBuilder("^"); var names=new List<string>(); int at=0;
            void Plain(string s) { form.Append(Regex.Escape(s)); if(s.Length>f.longest.Length) f.longest=s; foreach(char c in s) if(Ours(c)) f.weight++; }
            foreach(Match m in hole.Matches(from)) { Plain(from[at..m.Index]); form.Append("(.*?)"); names.Add(m.Value); at=m.Index+m.Length; }
            Plain(from[at..]); form.Append('$'); f.weak=f.weight<5; f.holes=names.ToArray(); f.source=form.ToString(); frames.Add(f);
        }

        // Translates whatever it is given. Numbers are put aside first: a clock that ticks is the same phrase every time.
        public static string Into(string language,string s)
        {
            if(string.IsNullOrEmpty(s) || !Ours(s)) return s;
            if(s.IndexOf('\u00A0')>=0) s=s.Replace('\u00A0',' ');
            if(loaded!=language) Load(language);
            if(whole.Count==0) return s;
            if(whole.TryGetValue(s,out var done)) return done;
            List<string> numbers=null;
            string bare=number.Replace(s,m=>{ (numbers??=new()).Add(m.Value); return numbers.Count>200?m.Value:((char)(0xE000+numbers.Count-1)).ToString(); });
            if(!known.TryGetValue(bare,out done))
            {
                if(known.Count>6000) known.Clear();
                string raw=numbers!=null && Exact(s.Trim(Edge.ToCharArray()),out _)?Phrase(s,0):null;
                if(raw!=null) return raw;
                known[bare]=done=Phrase(bare,0);
            }
            return numbers==null?done:mark.Replace(done,m=>m.Value[0]-0xE000<numbers.Count?numbers[m.Value[0]-0xE000].Replace(',','.'):m.Value);
        }

        static bool Exact(string s,out string to)
        {
            if(whole.TryGetValue(s,out to)) return true;
            if(s.Length<2) return false;
            // The same phrase at the beginning of a sentence or inside it.
            char c=char.IsUpper(s[0])?char.ToLowerInvariant(s[0]):char.ToUpperInvariant(s[0]);
            if(c==s[0] || !whole.TryGetValue(c+s[1..],out to)) return false;
            if(to.Length>0) to=(char.IsUpper(s[0])?char.ToUpperInvariant(to[0]):to.Length>1 && char.IsUpper(to[1]) || to.StartsWith("I ")?to[0]:char.ToLowerInvariant(to[0]))+to[1..];
            return true;
        }

        static string Phrase(string s,int deep)
        {
            if(!Ours(s)) return s;
            if(Exact(s,out var to)) return to;
            if(deep<9)
            {
                if(Framed(s,deep) is {} framed) return framed;
                // Without the marks around it, one after another: a bracket may belong to the phrase.
                int a=0;
                while(a<s.Length && !char.IsLetter(s[a]) && s[a] is not('‹' or '«' or '(') && (s[a]<'\uE000' || s[a]>'\uE0FF')) a++;
                for(int b=s.Length;b>a+1;b--)
                {
                    if(b<s.Length || a>0)
                    {
                        string core=s[a..b];
                        if(Exact(core,out to)) return s[..a]+to+s[b..];
                        if(Framed(core,deep) is {} inner) return s[..a]+inner+s[b..];
                    }
                    if(Edge.IndexOf(s[b-1])<0) break;
                }
                foreach(var seam in seams)
                {
                    int i=s.IndexOf(seam,StringComparison.Ordinal);
                    if(i<0 || i==0 || i+seam.Length>=s.Length) continue;
                    var parts=s.Split(seam); for(int k=0;k<parts.Length;k++) parts[k]=Phrase(parts[k],deep+1);
                    return string.Join(seam,parts);
                }
            }
            return Pieces(s);
        }

        static string Framed(string s,int deep)
        {
            foreach(var f in frames)
            {
                if(s.IndexOf(f.longest,StringComparison.Ordinal)<0) continue;
                f.form??=new Regex(f.source,RegexOptions.Singleline|RegexOptions.CultureInvariant);
                var m=f.form.Match(s); if(!m.Success) continue;
                bool fits=true;
                for(int i=1;i<m.Groups.Count && fits;i++)
                {
                    string v=m.Groups[i].Value;
                    // A short frame such as "{0} of {1}" holds numbers and names, not half a sentence; and a hole never spans two notes.
                    fits=v.IndexOf('•')<0 && v.IndexOf('\n')<0 && (!f.weak || v.Length<2 || !v.Contains(' ') || Exact(v,out _));
                }
                if(!fits) continue;
                return hole.Replace(f.into,h=>{ int i=Array.IndexOf(f.holes,h.Value); return i<0?"":Phrase(m.Groups[i+1].Value,deep+1); });
            }
            return null;
        }

        // The last resort: the longest known pieces one after another, and names letter by letter.
        static string Pieces(string s)
        {
            var b=new StringBuilder(s.Length+8); int i=0;
            while(i<s.Length)
            {
                if(!Ours(s[i])) { b.Append(s[i++]); continue; }
                int stop=Math.Min(s.Length,i+120); string to=null; int end=i;
                for(int j=stop;j>i;j--) if((j==s.Length || !Letter(s[j])) && Letter(s[j-1]) && Exact(s[i..j],out to)) { end=j; break; }
                if(end==i) { while(end<s.Length && Letter(s[end])) end++; to=Latin(s[i..end]); if(missed.Count<3000) missed.Add(s[i..end]); }
                b.Append(to); i=end;
            }
            return b.ToString();
        }
        static bool Letter(char c) => Ours(c) || c is '’' or '\'' or 'ʼ';
        static readonly Dictionary<char,string> letters=new()
        {
            ['а']="a",['б']="b",['в']="v",['г']="h",['ґ']="g",['д']="d",['е']="e",['є']="ie",['ж']="zh",['з']="z",['и']="y",['і']="i",['ї']="i",['й']="i",['к']="k",['л']="l",['м']="m",['н']="n",['о']="o",['п']="p",
            ['р']="r",['с']="s",['т']="t",['у']="u",['ф']="f",['х']="kh",['ц']="ts",['ч']="ch",['ш']="sh",['щ']="shch",['ь']="",['ю']="iu",['я']="ia",['ы']="y",['э']="e",['ё']="yo",['ъ']=""
        };
        static string Latin(string s)
        {
            var b=new StringBuilder();
            for(int i=0;i<s.Length;i++)
            {
                char c=char.ToLowerInvariant(s[i]);
                if(!letters.TryGetValue(c,out var t)) { if(!Letter(s[i])) b.Append(s[i]); continue; }
                if(i==0) t=c switch{'є'=>"ye",'ї'=>"yi",'й'=>"y",'ю'=>"yu",'я'=>"ya",_=>t};
                if(t.Length>0 && char.IsUpper(s[i])) t=char.ToUpperInvariant(t[0])+t[1..];
                b.Append(t);
            }
            return b.ToString();
        }
    }
}
