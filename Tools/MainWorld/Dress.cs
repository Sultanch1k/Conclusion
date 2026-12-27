using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;
using static BuildHamlet;

public static class Dress
{
    static void Pole(Transform p,string color,float x,float y,float z,float r,float h)
    {
        Part(p,"Post",color,new Vector3(x,y,z),new Vector3(r,h*.5f,r),PrimitiveType.Cylinder);
    }

    public static void Generate()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        Random.InitState(1648);
        var decor=new GameObject("Garden • wildflowers").transform;
        RenderSettings.fogStartDistance=23;
        RenderSettings.fogEndDistance=86;
        RenderSettings.sun.intensity=1.38f;
        var view=Object.FindAnyObjectByType<PlayerView>();
        view.pitch=14;
        view.distance=5.1f;
        view.view.transform.rotation=Quaternion.Euler(view.pitch,0,0);
        view.view.transform.position=view.transform.position+Vector3.up*1.48f-view.view.transform.forward*view.distance;
        string[] flowers={"B63135","FFCA54","F7E5BC","6474B9"};
        for(int i=0;i<80;i++)
        {
            float x=Random.Range(2f,8.7f),z=Random.Range(-9f,1.3f);
            if(i%3==0) x=-Random.Range(2.4f,3.8f);
            if(i>57) {x=Random.Range(-16f,16f);z=Random.Range(12.5f,15f);}
            for(int j=0;j<5;j++)
            {
                float a=x+Random.Range(-.38f,.38f), b=z+Random.Range(-.35f,.35f);
                float y=Random.Range(.13f,.46f);
                Part(decor,"Blade",j%2==0?"678437":"87A23B",new Vector3(a,y/2,b),new Vector3(.06f,y,.057f))
                    .transform.localRotation=Quaternion.Euler(0,0,j*15-30);
                if(j==2 || j==3)
                    Part(decor,"Bloom",flowers[i%4],new Vector3(a,y,b),new Vector3(.118f,.11f,.125f),PrimitiveType.Sphere);
            }
        }
        foreach(int s in new[]{-1,1})
        {
            var g=GameObject.Find("Homestead").transform;
            for(int i=0;i<5;i++)
            {
                float x=s*(.88f+i*.65f);
                Part(g,"Veranda","865236",new Vector3(x,2.52f,-3.33f),new Vector3(.67f,.13f,2.17f))
                    .transform.localRotation=Quaternion.Euler(-14,0,0);
                Part(g,"Trim","F1C174",new Vector3(x,2.26f,-4.4f),new Vector3(.67f,.16f,.12f));
            }
            Pole(g,"724531",s*3.35f,1.15f,-3.66f,.15f,2.3f);
            Pole(g,"724531",s*1.31f,1.15f,-3.66f,.15f,2.3f);
            for(int i=0;i<3;i++)
            {
                float x=s*(7.95f+i*.75f);
                Pole(decor,"A76639",x,.475f,6.12f,.72f,.95f);
                foreach(float h in new[]{.16f,.78f}) Pole(decor,"464041",x,h,6.12f,.74f,.067f);
            }
        }
        var barn=GameObject.Find("Granary").transform;
        foreach(Transform c in barn)
        {
            if(c.name=="Sheaf") c.GetComponent<Renderer>().sharedMaterial=Paint("B67A42");
            if(c.name=="Limewash") c.GetComponent<Renderer>().sharedMaterial=Paint("AA663C");
        }
        foreach(Transform c in GameObject.Find("Smithy").transform)
            if(c.name=="Sheaf") c.GetComponent<Renderer>().sharedMaterial=Paint("99523B");
        for(int i=0;i<4;i++)
        {
            float x=-16.6f+i*.82f;
            Pole(decor,"D69A3F",x,.58f,5.51f,.82f,1.16f);
            Pole(decor,"9F652A",x,.6f,5.51f,.85f,.12f);
            Part(decor,"Hay","EAB95C",new Vector3(x,1.18f,5.51f),new Vector3(.82f,.56f,.82f),PrimitiveType.Sphere);
        }
        // Keep props against buildings outside all interaction points.
        var surface=Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>();
        foreach(var x in new[]{-8.7f,8.7f,-15.35f})
        {
            var t=new GameObject("Storage footprint").transform;
            t.SetParent(surface.transform,false);
            t.position=new Vector3(x,.75f,x<-12?5.51f:6.12f);
            var col=t.gameObject.AddComponent<BoxCollider>();
            col.size=new Vector3(x<-12?3.3f:2.24f,1.5f,.85f);
            t.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>().area=1;
            t.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>().size=col.size;
        }
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Hamlet/HamletNav.asset");
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
