using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;
using static BuildHamlet;

public static class BuildFamily
{
    static Transform Joint(Transform parent,string name,float x,float y,float z)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition=new Vector3(x,y,z);
        return t;
    }

    static GameObject Actor(string id,Vector3 position,string cloth,bool sister=false)
    {
        var root=new GameObject(id);
        root.transform.position=position;
        var pose=root.AddComponent<VillagerPose>();
        var body=pose.figure=Joint(root.transform,"Costume",0,0,0);
        const string linen="F9EAC4",leather="59342D",skin="EDAF79",red="A7342B",hair="482B24";
        void Ball(Transform p,string name,string hex,float x,float y,float z,float a,float b,float c)
            => Part(p,name,hex,new Vector3(x,y,z),new Vector3(a,b,c),PrimitiveType.Sphere);
        void Band(Transform p,string name,string hex,float y,float w,float h,float d)
            => Part(p,name,hex,new Vector3(0,y,0),new Vector3(w,h*.5f,d),PrimitiveType.Cylinder);
        Band(body,"Coat",cloth,1.04f,.59f,.69f,.425f);
        Band(body,"Hem","F1BC64",.735f,.61f,.041f,.44f);
        Band(body,"Sash",red,.93f,.62f,.146f,.46f);
        Band(body,"Belt",leather,.96f,.63f,.061f,.47f);
        Band(body,"Collar",linen,1.39f,.39f,.132f,.36f);
        Part(body,"Embroidery",red,new Vector3(0,1.255f,.208f),new Vector3(.089f,.29f,.04f));
        Ball(body,"Head",skin,0,1.625f,0,.49f,.541f,.469f);
        Ball(body,"Hair",hair,0,1.753f,-.049f,.529f,.38f,.51f);
        Ball(body,"Nose",skin,0,1.586f,.222f,.073f,.095f,.07f);
        Ball(body,"Smile",red,0,1.513f,.207f,.105f,.026f,.024f);
        if(sister)
        {
            Band(body,"Skirt",cloth,.598f,.665f,.49f,.495f);
            Band(body,"Ribbon",red,1.79f,.54f,.081f,.54f);
            for(int j=0;j<7;j++) Ball(body,"Braid",hair,.179f,1.65f-j*.086f,-.22f,.142f,.154f,.145f);
            for(int j=-3;j<=3;j++) Ball(body,"Wreath",j%2==0?red:"F7BE43",j*.072f,1.857f,.199f-.01f*j*j,.119f,.115f,.119f);
        }
        else
        {
            Band(body,"Fur hat",hair,1.868f,.572f,.19f,.56f);
            Ball(body,"Crown",cloth,0,1.942f,0,.498f,.25f,.485f);
            Band(body,"Trim",red,1.785f,.59f,.046f,.569f);
        }
        for(int i=-1;i<=1;i+=2)
        {
            Ball(body,"Eye",hair,.092f*i,1.643f,.214f,.043f,.069f,.033f);
            if(!sister) Ball(body,"Moustache",hair,.067f*i,1.546f,.216f,.16f,.053f,.057f);
            var arm=Joint(body,"Sleeve",i*.343f,1.33f,0);
            Ball(arm,"Shirt",linen,0,-.224f,0,.238f,.596f,.26f);
            Band(arm,"Cuff",red,-.44f,.194f,.069f,.218f);
            Ball(arm,"Hand",skin,0,-.553f,.021f,.164f,.197f,.173f);
            var leg=Joint(body,"Leg",i*.146f,.76f,0);
            Ball(leg,"Trousers","364154",0,-.202f,0,.26f,.58f,.32f);
            Band(leg,"Boot",leather,-.516f,.212f,.394f,.25f);
            Ball(leg,"Foot",leather,0,-.648f,.068f,.239f,.214f,.382f);
            if(i<0){pose.leftArm=arm;pose.leftBoot=leg;}
            else {pose.rightArm=arm;pose.rightBoot=leg;}
        }
        return root;
    }

    public static void Generate()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var server=new GameObject("Household • Listen Host").AddComponent<HamletServer>();
        server.needsConfig=AssetDatabase.LoadAssetAtPath<NPCNeedsConfig>("Assets/Configs/NPC/NPCNeedsConfig.asset");
        server.brainConfig=AssetDatabase.LoadAssetAtPath<NPCBrainConfig>("Assets/Configs/NPC/NPCBrainConfig.asset");
        server.sites=Object.FindObjectsByType<WorldSite>(FindObjectsSortMode.InstanceID);
        var hero=Actor("Господар",new Vector3(0,.035f,-6),"235774");
        var controller=server.player=hero.AddComponent<CharacterController>();
        controller.center=Vector3.up*.99f;
        controller.height=1.98f;
        controller.radius=.37f;
        controller.stepOffset=.32f;
        var input=hero.AddComponent<PlayerView>();
        input.host=server;
        input.view=Camera.main;
        input.view.nearClipPlane=.07f;
        input.view.fieldOfView=55;
        input.view.transform.rotation=Quaternion.Euler(input.pitch,0,0);
        input.view.transform.position=hero.transform.position+Vector3.up*1.48f-input.view.transform.forward*input.distance;
        server.family=new Relative[2];
        for(int i=0;i<2;i++)
        {
            var id=i==0?"Оксана":"Остап";
            var actor=Actor(id,new Vector3(i==0?-2.8f:2.8f,0,-2.5f),i==0?"9D373A":"2D6657",i==0);
            var agent=actor.AddComponent<NavMeshAgent>();
            agent.radius=.4f;
            agent.height=2;
            agent.stoppingDistance=.29f;
            agent.speed=2.65f;
            agent.acceleration=12;
            agent.angularSpeed=420;
            var r=server.family[i]=actor.AddComponent<Relative>();
            r.id=id;
            r.initialFood=i==0?28:94;
            r.initialEnergy=i==0?86:24;
            r.job=i==0?SiteKind.Berries:SiteKind.Timber;
        }
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
