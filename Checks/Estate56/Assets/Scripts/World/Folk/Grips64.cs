using UnityEngine;

namespace Conclusion.World
{
    // Block 64: the hammer, the tongs and the scraper for whoever works at a workshop, the same as in the hands of the people of a settlement.
    public sealed class Grips64 : MonoBehaviour
    {
        public Grip[] tools={}; public float metre=1;
        static Grips64 kit; static bool sought;
        internal static void Show(Animator body,VillagerPose.Motion doing,ref GameObject[] held)
        {
            bool works=doing is VillagerPose.Motion.Forge or VillagerPose.Motion.Scrape; if(held==null && !works) return;
            if(held==null)
            {
                if(!sought) { sought=true; kit=Resources.Load<Grips64>("Work/Grips"); } held=new GameObject[kit?kit.tools.Length:0];
                for(int i=0;i<held.Length;i++) { var t=kit.tools[i]; held[i]=Instantiate(t.thing,body.GetBoneTransform(t.left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand)); held[i].transform.SetLocalPositionAndRotation(t.at,t.lie); held[i].transform.localScale=Vector3.one*kit.metre; held[i].SetActive(false); }
            }
            for(int i=0;i<held.Length;i++) { bool on=kit.tools[i].when==doing; if(held[i] && held[i].activeSelf!=on) held[i].SetActive(on); }
        }
    }
}
