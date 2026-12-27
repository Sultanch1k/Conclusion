using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using System.Collections;
public class Preview
{
    void Save(string filename)
    {
        var camera=Camera.main;
        var rt=new RenderTexture(1120,630,24);
        var previous=RenderTexture.active;
        camera.targetTexture=rt;
        camera.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(1120,630,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,1120,630),0,0);
        tex.Apply();
        System.IO.File.WriteAllBytes("D:/CONCLUSION/Checks/"+filename+".png",tex.EncodeToPNG());
        camera.targetTexture=null;
        RenderTexture.active=previous;
        Object.Destroy(tex);
        Object.Destroy(rt);
    }
    [UnityTest] public IEnumerator Opening()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        yield return null;
        Save("Warmup");
        yield return new WaitForSecondsRealtime(.32f);
        Save("MainWorld");
        yield return new WaitForSecondsRealtime(1.5f);
        var view=Camera.main;
        Object.FindAnyObjectByType<Conclusion.World.PlayerView>().enabled=false;
        view.transform.position=new Vector3(3,22,-24);
        view.transform.LookAt(new Vector3(0,0,1));
        Save("Hamlet");
        yield return new WaitForSecondsRealtime(1.5f);
    }
}
