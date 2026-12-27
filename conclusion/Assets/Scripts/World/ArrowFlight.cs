using System;
using UnityEngine;

namespace Conclusion.World
{
    // Flies straight, reports to the host on arrival, then waits to be picked up.
    public sealed class ArrowFlight : MonoBehaviour
    {
        public float dip=.35f, stay=240;
        public Prey Stuck { get; private set; }
        public bool Landed { get; private set; }
        // The same arrow has the same number on every computer.
        public int Number { get; private set; }
        public bool Whole { get; private set; }
        HamletServer host;
        Prey prey;
        Vector3 from, to;
        float time, speed, length, height;
        Action landed;

        internal void Launch(Vector3 start,Vector3 end,float pace,Prey target,Action onLanded,bool survives,int number)
        {
            host=GetComponentInParent<HamletServer>();
            from=start; to=end; speed=pace; prey=target; landed=onLanded; Whole=survives; Number=number;
            transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
        }

        void Update()
        {
            if(Landed) { Wait(); return; }
            if(prey && prey.Alive) to=prey.Heart;
            length=Mathf.Max(.1f,Vector3.Distance(from,to));
            time+=Time.deltaTime*speed/length;
            float t=Mathf.Min(1,time), arc=dip*Mathf.Clamp01(length/25);
            var next=Vector3.Lerp(from,to,t)+Vector3.up*(4*arc*t*(1-t));
            if((next-transform.position).sqrMagnitude>1e-6f) transform.rotation=Quaternion.LookRotation(next-transform.position);
            transform.position=next;
            if(t<1) return;
            Landed=true;
            time=0;
            landed?.Invoke();
            if(prey)
            {
                Stuck=prey;
                if(Whole && !host.Visiting) prey.Arrows++;
                transform.SetParent(prey.transform,true);
            }
            else if(!Whole) stay=2;
        }

        void Wait()
        {
            time+=Time.deltaTime;
            if(prey)
            {
                if(!prey.Alive && prey.Arrows==0) Destroy(gameObject);
                return;
            }
            if(time>stay) { Destroy(gameObject); return; }
            if(Whole && time>.5f && !host.Visiting && host.CollectArrow(transform.position,Number)) Destroy(gameObject);
        }
        void OnDisable() { if(Landed && prey && !prey.gameObject.activeSelf) Destroy(gameObject); }
    }
}
