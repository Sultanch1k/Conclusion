#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

// In twelve yards a manor stands two metres behind the gate, that is how they are built.
// The player walks through the gate of every yard, as far as the hero really can. Once a mirrored wall of wattle stood in them.
public class Yard56Tests : Wire48Base
{
    [UnityTest,Timeout(300000)] public IEnumerator EveryGateIsOpen()
    {
        yield return null;
        var me=host.player.GetComponent<CharacterController>(); var bump=me.gameObject.AddComponent<Bump>(); var shut=new List<string>(); var path=new NavMeshPath();
        for(int n=0;n<host.land.lots.Length;n++)
        {
            var l=host.land.lots[n]; var way=new Vector3(l.inward.x,0,l.inward.y).normalized; var across=Vector3.Cross(Vector3.up,way); var gate=new Vector3(l.gate.x,0,l.gate.y);
            foreach(float side in new[]{-.3f,0,.3f})
            {
                me.enabled=false; me.transform.position=host.land.Rest(gate-way*2.5f+across*side)+Vector3.up*.15f; me.enabled=true; Physics.SyncTransforms(); var from=me.transform.position; bump.what="";
                for(int i=0;i<45;i++) me.Move(way*.12f+Vector3.down*.15f);
                float far=Vector3.Dot(me.transform.position-from,way);
                if(far<3.5f) shut.Add($"{n} {l.name} side {side} went {far:0.0} of 5.4, {string.Join(",",bump.what.Split('|').Distinct().Take(4))}");
            }
            bool On(Vector3 p,out NavMeshHit h)=>NavMesh.SamplePosition(host.land.Rest(p),out h,1.5f,NavMesh.AllAreas);
            if(!On(gate-way*2.5f,out var a) || !On(gate+way*1.2f,out var b) || !NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete || path.corners.Zip(path.corners.Skip(1),Vector3.Distance).Sum()>6) shut.Add($"{n} {l.name} people find no straight way");
            if(n%20==0) yield return null;
        }
        foreach(var s in shut) Debug.Log("GATE56 "+s);
        Debug.Log($"GATE56 shut {shut.Count} of {host.land.lots.Length}"); Assert.IsEmpty(shut);
    }
}
public class Bump : MonoBehaviour { public string what=""; void OnControllerColliderHit(ControllerColliderHit h) { if(h.normal.y<.6f) { string n=h.collider.name; for(var t=h.transform.parent;t;t=t.parent) n=t.name+"/"+n; what+=n+$" {h.collider.bounds.center} {h.collider.bounds.size}|"; }; } }
#endif
