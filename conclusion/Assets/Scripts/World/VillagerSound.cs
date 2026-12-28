using UnityEngine;

namespace Conclusion.World
{
    // Footsteps and tool strikes follow the animation phase, so sound and picture stay together at any pace.
    [RequireComponent(typeof(VillagerPose))]
    public sealed class VillagerSound : MonoBehaviour
    {
        public SoundKit kit;
        public AudioSource source;
        // The same sounds for things that have no voice of their own.
        internal static SoundKit Kit { get; private set; }
        VillagerPose pose;
        PlayerView player;
        VillagerPose.Motion last;
        Relative relative;
        Bandit bandit;
        int hurts;
        int beat, jumps, shots, harmed;
        bool airborne, drawing, striking;
        int remoteStrike;
        float ram;
        Puppet puppet;
        bool met;

        void Awake()
        {
            pose=GetComponent<VillagerPose>();
            Kit=kit;
            player=GetComponent<PlayerView>();
            relative=GetComponent<Relative>();
            bandit=GetComponent<Bandit>();
            // Nobody listens on a dedicated server, and every missing channel is a line in its log.
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) enabled=false;
        }

        // Share of the loop at which contact happens, and contacts per loop.
        static (float at,int count) Beat(VillagerPose.Motion m)=>m switch
        {
            VillagerPose.Motion.Move=>(.30f,2), VillagerPose.Motion.Chop=>(.62f,1), VillagerPose.Motion.Gather=>(.25f,2),
            VillagerPose.Motion.Reap=>(.08f,2), VillagerPose.Motion.Forge=>(.5f,1), VillagerPose.Motion.Scrape=>(.3f,1), _=>(0,0)
        };

        void LateUpdate()
        {
            if(player)
            {
                if(player.host.Jumps!=jumps) { jumps=player.host.Jumps; Play(kit.jump,.8f); }
                if(airborne && !player.host.Airborne) Play(kit.land,.8f);
                airborne=player.host.Airborne;
            }
            if(!puppet) TryGetComponent(out puppet);
            var l=puppet?puppet.Now:default;
            if(puppet && !met) { met=puppet.Waiting>0; shots=l.shots; hurts=l.hurts; }
            var f=pose.Fighter;
            int fired=puppet?l.shots:f!=null?f.Shots:relative?relative.Shots:bandit?bandit.Shots:0;
            int taken=puppet?l.hurts:f!=null && !player?f.Harmed:relative?relative.Wounds:bandit?bandit.Hits:0;
            if(taken!=hurts) { hurts=taken; Play(kit.hits,.8f); Play(kit.hurt,.7f); }
            if(fired!=shots) { shots=fired; Play((puppet?(Item)l.item==Item.Musket:f!=null && f.InHand==Item.Musket)?kit.musket:kit.shot,.9f); }
            if(player)
            {
                var h=player.host;
                if(h.Drawing && !drawing && h.InHand==Item.Bow) Play(kit.draw,.6f);
                if(h.Loading && Time.time>=ram) { ram=Time.time+3.4f; Play(kit.reload,.7f); }
                if(!h.Loading) ram=Time.time+1;
                if(h.Striking && !striking) Play(h.Swung==Item.Sabre?kit.blade:kit.swing,.7f);
                if(h.Harmed!=harmed) { harmed=h.Harmed; Play(kit.hurt,.9f); }
                drawing=h.Drawing; striking=h.Striking;
                if(striking) { last=pose.Current; beat=int.MinValue; return; }
            }
            else if(puppet || relative || bandit || f!=null)
            {
                bool strikes=puppet?l.Has(Look.Swings):relative?relative.Striking:bandit?bandit.Striking:f.Striking;
                bool start=puppet?l.StartsStrike(striking,remoteStrike):strikes && !striking;
                if(puppet) remoteStrike=l.StrikeNumber;
                if(start) Play((puppet?(Item)l.item==Item.Sabre:bandit?bandit.weapon==Item.Sabre:f!=null && f.Swung==Item.Sabre)?kit.blade:kit.swing,.7f);
                striking=strikes;
                if(striking) { last=pose.Current; beat=int.MinValue; return; }
            }
            var (at,count)=Beat(pose.Current);
            if(count==0 || pose.animator.IsInTransition(0)) { last=pose.Current; beat=int.MinValue; return; }
            float phase=pose.animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            int now=Mathf.FloorToInt((phase-at)*count);
            bool struck=now>beat && beat!=int.MinValue && last==pose.Current;
            beat=now;
            last=pose.Current;
            if(!struck) return;
            switch(pose.Current)
            {
                case VillagerPose.Motion.Move:
                    float v=pose.animator.GetFloat("Speed");
                    if(v>.5f) Play(kit.steps,Mathf.Lerp(.35f,.75f,v/6));
                    break;
                case VillagerPose.Motion.Chop:
                    var tree=f!=null?f.Work:relative?relative.ActiveSite:null;
                    if(tree && tree.Wild>=0 && tree.transform.parent && tree.transform.parent.TryGetComponent<Forest>(out var woods)) woods.Shiver(tree.Wild,transform.position);
                    Play(pose.visual.Held=="Tool_Pick"?kit.picks:kit.chops,.9f); break;
                case VillagerPose.Motion.Gather: Play(kit.rustles,.6f); break;
                case VillagerPose.Motion.Forge: Play(kit.anvil,.8f); break;
                case VillagerPose.Motion.Scrape: Play(kit.scrapes,.5f); break;
                case VillagerPose.Motion.Reap: Play(kit.reaps,.7f); break;
            }
        }
        void Play(AudioClip[] set,float volume) { if(set.Length>0) Play(set[Random.Range(0,set.Length)],volume); }
        void Play(AudioClip clip,float volume)
        {
            if(!clip) return;
            source.pitch=Random.Range(.94f,1.06f);
            source.PlayOneShot(clip,volume*Loudness.Get(Mix.Effects));
        }
    }
}
