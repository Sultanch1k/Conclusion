// Editor-only pictures without a build and without a window: -executeMethod Stills.Women. CHECK COPY. Nothing is saved.
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;

public static class Stills
{
    const string Dir="Assets/Art/Characters/", Shots="D:/CONCLUSION/Checks/Shots/";
    public static void Women()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        var names=new[]{"Oksana","Kin_F1","Kin_F2","Kin_F3","Folk_MillerWife","Folk_Keeper"};
        var clips=AssetDatabase.LoadAllAssetsAtPath(Dir+"Charm.fbx").OfType<AnimationClip>().ToDictionary(c=>c.name);
        var moves=new (string clip,float t)[]{("IdleW",0),("IdleW",3.4f),("TalkW",.8f),("IdleW",6),("WalkW",.1f),("WalkW",.35f)};
        var centre=host.player.transform.position+new Vector3(0,0,5);
        AnimationMode.StartAnimationMode();
        var cam=new GameObject("still").AddComponent<Camera>(); cam.nearClipPlane=.05f; cam.farClipPlane=600; cam.allowHDR=true;
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;
        for(int i=0;i<names.Length;i++)
        {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Villager.prefab"));
            g.transform.SetPositionAndRotation(centre+Vector3.right*((i-2.5f)*1.5f),Quaternion.Euler(0,180,0));
            if(Physics.Raycast(g.transform.position+Vector3.up*3,Vector3.down,out var hit,8)) g.transform.position=hit.point;
            var v=g.GetComponent<CharacterVisual>(); v.Apply(AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/"+names[i]+".asset")); v.lod.ForceLOD(0);
            AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(g,clips[moves[i].clip],moves[i].t); AnimationMode.EndSampling();
            var head=g.GetComponentsInChildren<Transform>().First(t=>t.name=="Head").position; var fore=g.transform.forward;
            Debug.Log($"ART still {names[i]} head {head-g.transform.position} controller {g.GetComponent<Animator>().runtimeAnimatorController.name}");
            Take(cam,head+Quaternion.Euler(0,20,0)*fore*1.05f+Vector3.up*.1f,head+Vector3.up*.03f,38,560,700,"c-"+names[i]+"-face");
        }
        Take(cam,centre+new Vector3(-1.2f,1.7f,-6.6f),centre+new Vector3(0,.85f,0),45,1600,800,"c-row");
        AnimationMode.StopAnimationMode();
    }
    static void Take(Camera cam,Vector3 at,Vector3 to,float fov,int w,int h,string name)
    {
        cam.transform.SetPositionAndRotation(at,Quaternion.LookRotation(to-at)); cam.fieldOfView=fov;
        var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4}; cam.targetTexture=rt; cam.Render(); cam.Render();
        RenderTexture.active=rt; var t=new Texture2D(w,h,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,w,h),0,0); t.Apply();
        File.WriteAllBytes(Shots+name+".png",t.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null;
    }
}
