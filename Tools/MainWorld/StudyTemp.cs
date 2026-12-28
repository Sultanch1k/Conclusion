// Temporary views of learning in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -study.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class StudyTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-study")) new GameObject("studytour").AddComponent<StudyTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    void Did(int n) => typeof(HamletServer).GetMethod("Deed",F,null,new[]{typeof(Fighter),typeof(Course),typeof(int)},null).Invoke(host,new object[]{host.Hero,Course.Supply,n});
    VisualElement Root=>view.hud.Document.rootVisualElement;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/s-"+n+".png"); yield return null; yield return null; }
    IEnumerator Look(string n,Vector3 eye,Vector3 at,float fov=45) { view.enabled=false; var c=Camera.main; c.transform.position=eye; c.transform.LookAt(at); c.fieldOfView=fov; yield return Shot(n); }
    void Put(Vector3 p,Vector3 face) { host.player.enabled=false; host.player.transform.position=p+Vector3.up*.05f; host.player.transform.forward=face; host.player.enabled=true; Physics.SyncTransforms(); }
    static Vector3 Flat(Vector3 v) { v.y=0; return v.normalized; }
    // A press on the button that carries these words.
    IEnumerator Click(string words,int which=0)
    {
        var b=Root.Query<Button>().Where(x=>x.resolvedStyle.display!=DisplayStyle.None && (x.text==words || x.Query<Label>().Where(l=>l.text==words).First()!=null)).ToList();
        if(b.Count<=which) { Debug.Log("TOUR no button "+words); yield break; }
        var one=b[which]; Debug.Log($"TOUR click {words} enabled {one.enabledInHierarchy} {one.worldBound}");
        using(var e=NavigationSubmitEvent.GetPooled()) { e.target=one; one.SendEvent(e); }
        yield return new WaitForSeconds(.35f);
    }
    string Overflow() { var w=Root.Q(className:"window"); var r=w.worldBound; return string.Join("; ",w.Query<VisualElement>().Where(e=>e is Label or Button && e.worldBound.width>0 && e.GetFirstAncestorOfType<ScrollView>()==null && (e.worldBound.xMax>r.xMax+1 || e.worldBound.yMax>r.yMax+1)).ToList().Select(e=>(e is Label l?l.text:((Button)e).text)+" "+e.worldBound).Take(4)); }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        typeof(Stock).GetMethod("Add",F).Invoke(host.Bag,new object[]{Item.Coin,460});
        var c=host.office.access.position; var man=host.office.transform.position;
        Put(c,Flat(man-c)); view.yaw=180; view.pitch=10; view.distance=4.5f; yield return new WaitForSeconds(.8f);
        Debug.Log("TOUR open "+view.hud.Open(host.office.transform)); yield return new WaitForSeconds(.5f); yield return Shot("1-list"); Debug.Log("TOUR over "+Overflow());
        yield return Click("Вчитися  100",1); yield return Shot("2-lesson"); Debug.Log("TOUR over "+Overflow()+" studying "+host.Studying);
        yield return Click("Далі"); yield return Click("Далі"); yield return Shot("3-page"); yield return Click("Далі"); yield return Click("Далі"); yield return Shot("4-last"); yield return Click("Зрозуміло"); yield return Shot("5-learning"); Debug.Log("TOUR over "+Overflow()+" learned "+host.Learned);
        view.hud.Toggle(GameHud.Panel.None); yield return new WaitForSeconds(.3f); view.hud.Toggle(GameHud.Panel.None); yield return new WaitForSeconds(.4f);
        Did(3); yield return new WaitForSeconds(.4f); yield return Shot("6-goal");
        Did(5); view.hud.Open(host.office.transform); yield return new WaitForSeconds(.5f); yield return Shot("7-ready"); yield return Click("Складати іспит"); yield return Shot("8-exam"); Debug.Log("TOUR over "+Overflow());
        for(int i=0;i<5;i++)
        {
            var paper=ExamPaper.Of(Course.Supply,host.Exam.number,5)[host.Exam.at]; int k=System.Array.IndexOf(paper.order,i==1?1:0);
            yield return Click(paper.asked.answers[paper.order[k]]); if(i<2) yield return Shot("9-answer"+i); yield return new WaitForSeconds(1.7f);
        }
        yield return new WaitForSeconds(.5f); yield return Shot("10-paper"); Debug.Log("TOUR passed "+host.Passed(Course.Supply)+" bag "+host.Bag.Capacity+" over "+Overflow());
        yield return Click("До наук"); yield return Shot("11-list"); view.hud.Toggle(GameHud.Panel.Study); yield return new WaitForSeconds(.3f);
        // The relatives and their books.
        var r=host.Household.First(x=>x.job==SiteKind.Timber); var bench=host.sites.First(s=>s.kind==SiteKind.Seat && s.Lot==-1);
        r.Agent.Warp(host.Pantry.access.position); Put(host.Pantry.access.position+new Vector3(1.6f,0,0),Vector3.left); yield return new WaitForSeconds(.5f);
        view.hud.Toggle(GameHud.Panel.Orders); yield return new WaitForSeconds(.3f); yield return Click(r.Name,1); yield return Click("Характер"); yield return new WaitForSeconds(.3f); yield return Shot("12-books"); Debug.Log("TOUR over "+Overflow());
        var no=host.GiveBook(Me,r,Skill.Farming); Debug.Log("TOUR book "+(no??"given")+" job "+r.job); yield return new WaitForSeconds(.3f); yield return Shot("13-given"); yield return Click("Накази",1); yield return Shot("14-orders"); view.hud.Toggle(GameHud.Panel.Orders);
        for(float t=Time.time+50;Time.time<t && !r.Reading;) yield return null; Debug.Log("TOUR reads "+r.Reading+" "+host.StateOf(r)+" problem "+r.Problem);
        yield return new WaitForSeconds(2.5f); var fig=r.GetComponent<VillagerPose>().figure; var front=fig.forward; var mid=fig.position+Vector3.up*.85f;
        Debug.Log("TOUR figure "+fig.position+" "+r.GetComponent<VillagerPose>().Current);
        yield return Look("15-reads",mid+front*2.1f+fig.right*1.1f+Vector3.up*.5f,mid,45); yield return Look("16-side",mid+fig.right*1.9f+front*.3f+Vector3.up*.3f,mid+front*.15f,42); yield return Look("17-over",mid-front*.75f+Vector3.up*1.15f+fig.right*.35f,mid+front*.4f,55);
        yield return new WaitForSeconds(1.6f); yield return Look("18-turn",mid+front*1.6f-fig.right*.8f+Vector3.up*.7f,mid+front*.1f,42);
        // The teachers of the settlement.
        view.enabled=true; var smith=host.folk.First(x=>x.home=="Smith" && !x.feminine); foreach(var h in host.Houses) typeof(HamletServer).GetMethod("RegardOf",F,null,new[]{typeof(Ties),typeof(string)},null).Invoke(host,new object[]{host.Ties,h.Rule.id}); var regards=(IDictionary)typeof(Ties).GetField("regards",F).GetValue(host.Ties); foreach(var g in regards.Values) g.GetType().GetField("opinion",F).SetValue(g,60f);
        Put(smith.transform.position+smith.transform.forward*1.6f,-smith.transform.forward); yield return new WaitForSeconds(1.5f); Debug.Log("TOUR smith "+view.hud.Open(smith.transform)); yield return new WaitForSeconds(.6f);
        var scroll=Root.Q<ScrollView>(); if(scroll!=null) scroll.scrollOffset=new Vector2(0,900); yield return new WaitForSeconds(.4f); yield return Shot("19-smith");
        double xp=host.PracticeOf(null,Skill.Crafting); Debug.Log("TOUR lesson "+host.Speak(Me,Parley.Serve,smith,host.HomeOf(smith).Rule.services.ToList().FindIndex(s=>s.kind==Favour.Teach))+" xp "+xp+" -> "+host.PracticeOf(null,Skill.Crafting)+" notice "+host.Notice);
        yield return new WaitForSeconds(.4f); yield return Shot("20-taught");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
