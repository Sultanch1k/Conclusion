using System;
using UnityEngine;

namespace Conclusion.World
{
    // Drums over every fight near by, horns and bows when it is close, a heart for the duel. All loops have the same length, so they begin together and only grow louder.
    public sealed class WarMusic : MonoBehaviour
    {
        AudioSource drums, storm, duel, voice;
        AudioClip horn, victory, cheer, warn;
        March was;
        string goal="";
        Side attacker, held;
        bool joined, close, swept;

        public static WarMusic Make(Transform parent)
        {
            var g=new GameObject("War music");
            g.transform.SetParent(parent,false);
            return g.AddComponent<WarMusic>();
        }
        void Awake()
        {
            AudioClip Clip(string n)=>Resources.Load<AudioClip>("War/war_"+n);
            AudioSource Source(AudioClip c) { var s=gameObject.AddComponent<AudioSource>(); s.playOnAwake=false; s.spatialBlend=0; s.loop=c; s.clip=c; s.volume=0; return s; }
            drums=Source(Clip("drums")); storm=Source(Clip("storm")); duel=Source(Clip("duel"));
            voice=Source(null); voice.volume=1;
            horn=Clip("horn"); victory=Clip("victory"); cheer=Clip("cheer"); warn=Clip("warn");
        }
        void Say(AudioClip c,float k=1) { if(c) voice.PlayOneShot(c,k*Loudness.Get(Mix.Effects)); }
        public void Tick(HamletServer host,WarNews w,bool near,float dt)
        {
            bool fight=w.stage==March.Fight && near;
            var post=host.Goal;
            if(w.stage==March.Fight && was!=March.Fight && near) Say(horn);
            if(w.stage==March.Fight && post!=null) { goal=post.id; attacker=w.side; held=host.HolderOf(post); joined=w.joined || host.MyFlag==held; close=near; }
            else if(was==March.Fight && close && joined && Array.Find(host.farm.war.posts,p=>p.id==goal) is {} old)
            {
                bool won=(host.HolderOf(old)==attacker)==(host.MyFlag==attacker);
                if(won) { Say(victory); Say(cheer,.8f); } else Say(horn,.5f);
            }
            if(w.sweep && !swept && near) Say(warn);
            swept=w.sweep;
            was=w.stage;
            bool single=w.court==3, hot=w.court==4 || w.relief || w.taken>0 || w.theirs<=2 || w.ours<=2;
            float level=Loudness.Get(Mix.Effects);
            Fade(drums,fight && !single && w.court!=2?.55f:fight && w.court==2?.22f:0);
            Fade(storm,fight && !single && w.court!=2 && hot?.6f:0);
            Fade(duel,fight && (single || w.court==2)?.75f:0);
            void Fade(AudioSource s,float to)
            {
                if(!s.clip) return;
                if(to>0 && !s.isPlaying) { s.timeSamples=drums.isPlaying && drums.clip?drums.timeSamples%s.clip.samples:0; s.Play(); }
                s.volume=Mathf.MoveTowards(s.volume,to*level,dt*(to>0?.5f:.35f));
                if(to<=0 && s.volume<=0 && s.isPlaying) s.Stop();
            }
        }
    }
}
