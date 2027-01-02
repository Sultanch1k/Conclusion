using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Reads the simulation and drives the shared Animator. It never writes back to the server.
    public sealed class VillagerPose : MonoBehaviour
    {
        public enum Motion { Move, Chop, Gather, Reap, Sleep, Trade, Jump, Talk, Sit, Dine, Forge, Scrape, Read }
        public Transform figure;
        public Animator animator;
        public CharacterVisual visual;
        [Tooltip("The hero in armour")] public CharacterOutfit armoured;
        CharacterOutfit plain, mail;
        [Tooltip("Ground speed at which the run clip plays at its authored rate")]
        public float runSpeed=4.2f;
        public Vector3 bedOffset=new Vector3(.93f,1.02f,0);
        [Tooltip("From the middle of a bench to the feet of the figure")] public float seatShift;
        [Tooltip("What is in the hands while reading")] public Grip book;
        [Tooltip("One metre in the space of a hand bone")] public float metre=1;
        [Tooltip("A figure without a life of its own: it only does what is written on this place")] public Standing post;
        GameObject opened;
        public Motion Current { get; private set; }
        static readonly int speedId=Animator.StringToHash("Speed"), rateId=Animator.StringToHash("Rate"), actId=Animator.StringToHash("Act");
        NavMeshAgent agent;
        CharacterController controller;
        Relative relative;
        Bandit bandit;
        PlayerView player;
        float speed, hold, carry, laid;
        HandView hand;
        Visitor visitor;
        Neighbour neighbour; GameObject[] held64;
        // The player who leads this figure, if any.
        internal Fighter Fighter { get; private set; }
        Puppet puppet;
        // The same figure in a few bytes, for the other players.
        public Look Seen { get; private set; }

        void Awake()
        {
            agent=GetComponent<NavMeshAgent>();
            controller=GetComponent<CharacterController>();
            relative=GetComponent<Relative>();
            bandit=GetComponent<Bandit>();
            player=GetComponent<PlayerView>();
            hand=GetComponent<HandView>();
            neighbour=GetComponent<Neighbour>();
        }

        // Whoever has no tool for it works with bare hands.
        public static (Motion motion,string tool) WorkFor(WorldSite site,Item with)
        {
            if(!site) return (Motion.Move,null);
            return site.kind switch
            {
                _ when Gear.Heavy(with)=>(Motion.Chop,Gear.Model(with)),
                SiteKind.Field when site.Plot!=null && site.Plot.Stage is Phase.Ready or Phase.Harvesting=>(Motion.Reap,"Tool_Sickle"),
                _=>(Motion.Gather,null)
            };
        }

        void LateUpdate()
        {
            if(!animator) return;
            if(Dedicated.Headless){
                if(animator.enabled)animator.enabled=false;
                if(post || neighbour){enabled=false;return;}
            }
            if(post) { Pose(); return; }
            if(neighbour) { Live(neighbour); return; }
            if(!Dedicated.Headless && !puppet) TryGetComponent(out puppet);
            if(puppet) { Mimic(puppet.Now); return; }
            if(!relative && !bandit && !visitor) TryGetComponent(out visitor);
            Fighter??=player?player.host.Hero:visitor?visitor.Fighter:null;
            var f=Fighter;
            var v=agent?agent.velocity:controller?controller.velocity:Vector3.zero;
            v.y=0;
            speed=Mathf.MoveTowards(speed,v.magnitude,Time.deltaTime*22);
            var site=relative?relative.ActiveSite:f?.Work;
            var place=relative?relative.Seat:f?.Seat;
            var bed=relative?relative.State?.ActivityMode==NPCActivityMode.Sleeping?relative.Bed:null:f!=null && f.Veil>.02f?f.SickBed:place && place.kind==SiteKind.Bed?place.transform:null;
            var bench=!bed && place && place.kind==SiteKind.Seat?place.transform:null;
            bool rest=bed;
            var (motion,tool)=rest?(Motion.Sleep,null):WorkFor(site,!site || f==null && !relative?Item.Count:(relative?relative.Host:f.Host).ToolFor(site,f,relative));
            if(!agent && !controller) motion=Motion.Trade;
            var counter=relative && relative.Keeps && relative.Keeps.Premises?relative.Keeps.Premises.keeper:null;
            if(counter) { motion=counter.act==Doing.Talk?Motion.Talk:Motion.Trade; tool=null; }
            if(speed>.6f && motion!=Motion.Sleep) { motion=Motion.Move; tool=null; }
            if(f!=null && f.Airborne) { motion=Motion.Jump; tool=null; }
            bool over=(relative || bandit) && agent.enabled && agent.isOnOffMeshLink;
            if(over) { motion=Motion.Jump; tool=null; }
            bool down=f!=null && f.Plight.Down || relative && relative.Plight.Down || bandit && !bandit.Alive;
            var tends=relative?relative.Tending:player?player.host.Nursed:visitor && visitor.Nursing!=null?visitor.Nursing.who:null;
            if(tends && speed<.6f) { motion=Motion.Gather; tool=null; }
            var toils=relative && speed<.6f && !tends && !site?relative.Toils:null;
            if(toils) { motion=relative.Craft==SiteKind.Forge && relative.Carries==Item.Count?Motion.Forge:relative.Craft is SiteKind.Bench or SiteKind.Hands or SiteKind.Trestle?Motion.Scrape:Motion.Gather; tool=null; }
            var pit=f!=null && f.Dig && speed<.6f && !down?f.Dig.transform:null;
            if(pit) { motion=Motion.Chop; tool="Tool_Pick"; }
            if(f!=null && f.Bench && speed<.6f && !down && !tends) { motion=f.Bench.kind==SiteKind.Forge?Motion.Forge:f.Bench.kind is SiteKind.Oven or SiteKind.Kiln or SiteKind.Brew?Motion.Gather:Motion.Scrape; tool=null; }
            if(bandit && bandit.Robbing) { motion=Motion.Gather; tool=null; }
            if(bench && speed<.6f) { motion=f!=null && f.dines?Motion.Dine:relative && relative.Reading?Motion.Read:Motion.Sit; tool=null; }
            else bench=null;
            if(down) { motion=Motion.Sleep; tool=null; bench=null; }
            bool listens=relative && relative.Listening && !rest;
            var gaze=relative && !listens && motion==Motion.Move && speed<.6f && !relative.Quarry && (relative.GazeUntil>Time.time || relative.Gaze && relative.Brain!=null && relative.AtLeisure)?relative.Gaze:null;
            if(gaze && Time.time<relative.SpeakUntil) { motion=Motion.Talk; tool=null; }
            if(listens && !bench && speed<.6f) { motion=Time.time<relative.SpeakUntil?Motion.Talk:Motion.Move; tool=null; }
            Current=motion;
            bool swings=!down && (f!=null && f.Striking || relative && relative.Striking || bandit && bandit.Striking);
            bool free=motion is Motion.Move or Motion.Jump;
            var item=free && f!=null ? f.InHand : free && bandit ? bandit.Mounted>0?Item.Horse:bandit.weapon : free && relative && relative.Quarry ? (relative.Melee?Item.Axe:Item.Bow) : free && relative ? relative.Carries : Item.Count;
            if(Gear.Heavy(item)) tool=Gear.Model(item);
            bool rides=false;
            // The server still records every gameplay flag and movement, without posing a skeleton.
            if(Dedicated.Headless){
                blows=f!=null?f.Strikes:relative?relative.Strikes:bandit?bandit.Blows:0;
                if(rest || bench || down){
                    Record(tool,item,rest?Look.Rest:down?Look.Down:(byte)0,0,(bench?bench:transform).eulerAngles.y);
                    return;
                }
            }else{
            Open(motion==Motion.Read);
            animator.SetFloat(speedId,speed);
            animator.SetFloat(rateId,Mathf.Clamp(speed/runSpeed,1,2.2f));
            animator.SetInteger(actId,(int)motion);
            Grips64.Show(animator,motion,ref held64);
            rides=Saddle(item==Item.Horse && !down,item==Item.Horse?f!=null?f.Host.StyleOf(f):Raider:0);
            visual.Hold(tool);
            if(f!=null && armoured)
            {
                Wear(f.Armoured);
            }
            Carry(item=rides?Armed(f!=null && f.Drawing,swings):item);
            if(rides) { item=Item.Horse; mount.arms=f!=null && f.Drawing?2:blow>.05f?1:0; }
            Blow(swings,f!=null?f.Strikes:relative?relative.Strikes:bandit?bandit.Blows:0,relative?Item.Axe:bandit?bandit.weapon:f!=null?f.Swung:Item.Count);
            if(rest)
            {
                figure.SetPositionAndRotation(bed.TransformPoint(bedOffset),Quaternion.LookRotation(Vector3.up,-bed.right));
                Record(tool,item,Look.Rest,0,transform.eulerAngles.y);
                return;
            }
            if(bench)
            {
                Sit(bench);
                Record(tool,item,0,0,figure.eulerAngles.y);
                return;
            }
            if(Lay(down))
            {
                Record(tool,item,down?Look.Down:(byte)0,0,transform.eulerAngles.y);
                return;
            }
            }
            float hop=0;
            if(over)
            {
                var link=agent.currentOffMeshLinkData;
                float whole=Vector3.Distance(link.startPos,link.endPos);
                hop=whole<.1f?0:Mathf.Sin(Mathf.Clamp01(Vector3.Distance(transform.position,link.startPos)/whole)*Mathf.PI)*.95f;
            }
            if(!Dedicated.Headless)figure.localPosition=Vector3.up*hop;
            var facing=counter?counter.transform.rotation:transform.rotation;
            if(site && motion!=Motion.Move)
            {
                var d=site.transform.position-transform.position;
                if(site.kind==SiteKind.Field && Vector3.Distance(transform.position,site.access.position)<1.2f) d=site.transform.position-site.access.position;
                d.y=0;
                if(d.sqrMagnitude>.01f) facing=Quaternion.LookRotation(d);
            }
            if(relative && (relative.Aiming || relative.Striking) && relative.Quarry)
            {
                var d=relative.Quarry.transform.position-transform.position;
                d.y=0;
                if(d.sqrMagnitude>.01f) facing=Quaternion.LookRotation(d);
            }
            if(tends) gaze=tends;
            if(toils) gaze=toils;
            if(pit) gaze=pit;
            if(gaze)
            {
                var d=gaze.position-transform.position;
                d.y=0;
                if(d.sqrMagnitude>.01f) facing=Quaternion.LookRotation(d);
            }
            if(listens)
            {
                var d=relative.Host.player.transform.position-transform.position;
                d.y=0;
                if(d.sqrMagnitude>.01f) facing=Quaternion.LookRotation(d);
            }
            if(Dedicated.Headless){Record(tool,item,swings?Look.Swings:(byte)0,hop,facing.eulerAngles.y);return;}
            figure.rotation=Quaternion.Slerp(figure.rotation,facing,1-Mathf.Exp(-12*Time.deltaTime));
            if(rides) mount.Carry(speed,hop);
            Record(tool,item,swings?Look.Swings:(byte)0,hop,figure.eulerAngles.y);
        }

        void Pose()
        {
            Current=post.act==Doing.Read?Motion.Read:Motion.Sit;
            animator.SetFloat(speedId,0);
            animator.SetInteger(actId,(int)Current);
            visual.Hold(null);
            Open(Current==Motion.Read);
            // A child takes less of the bench.
            figure.SetPositionAndRotation(post.rest.position+post.rest.forward*(seatShift*figure.localScale.x),post.rest.rotation);
        }

        // Somebody of the settlement. What he does is written on the place where he stands.
        void Live(Neighbour n)
        {
            // Behind the horizon nobody looks at him.
            // Behind the horizon nobody looks at him, on a dedicated server nobody at all.
            bool seen=n.Seen && !n.host.Blind;
            if(animator.enabled!=seen) animator.enabled=seen;
            if(!seen) return;
            var v=agent.enabled?agent.velocity:Vector3.zero;
            v.y=0;
            speed=Mathf.MoveTowards(speed,v.magnitude,Time.deltaTime*14);
            var at=speed<.6f?n.At:null;
            var hears=n.Listener;
            var motion=!at?Motion.Move:at.act switch
            {
                Doing.Sleep=>Motion.Sleep, Doing.Sit=>Motion.Sit, Doing.Dine=>Motion.Dine, Doing.Forge=>Motion.Forge, Doing.Scrape=>Motion.Scrape,
                Doing.Tend=>Motion.Gather, Doing.Read=>Motion.Read, Doing.Talk=>n.Speaks?Motion.Talk:Motion.Move, _=>Motion.Move
            };
            if(motion is Motion.Sleep or Motion.Sit or Motion.Dine or Motion.Read && !at.rest) motion=Motion.Move;
            bool settled=motion is Motion.Sleep or Motion.Sit or Motion.Dine or Motion.Read;
            if(hears && !settled && speed<.6f) motion=Time.time<n.SpeakUntil?Motion.Talk:Motion.Move;
            Current=motion;
            animator.SetFloat(speedId,speed);
            animator.SetFloat(rateId,Mathf.Clamp(speed/runSpeed,1,2.2f));
            animator.SetInteger(actId,(int)motion);
            visual.Hold(null);
            Open(motion==Motion.Read);
            n.Show(animator,motion);
            if(motion==Motion.Sleep) { figure.SetPositionAndRotation(at.rest.TransformPoint(bedOffset),Quaternion.LookRotation(at.rest.up,-at.rest.right)); return; }
            if(settled) { Sit(at.rest); return; }
            figure.localPosition=Vector3.zero;
            var facing=transform.rotation;
            if(hears)
            {
                var d=hears.position-transform.position;
                d.y=0;
                if(d.sqrMagnitude>.01f) facing=Quaternion.LookRotation(d);
            }
            figure.rotation=Quaternion.Slerp(figure.rotation,facing,1-Mathf.Exp(-9*Time.deltaTime));
        }

        // The book appears with the pose.
        void Open(bool on)
        {
            if(!opened)
            {
                if(!on || !book.thing) return;
                opened=Instantiate(book.thing,animator.GetBoneTransform(book.left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand));
                opened.transform.SetLocalPositionAndRotation(book.at,book.lie);
                opened.transform.localScale=Vector3.one*metre;
            }
            if(opened.activeSelf!=on) opened.SetActive(on);
        }

        // The body stays before the bench, only the figure takes its seat.
        void Sit(Transform bench)
        {
            // A bench that nobody has built looks where people look from it.
            var (at,turn)=bench.TryGetComponent<Building>(out var b)?b.Sitting():(bench.position,bench.rotation);
            figure.SetPositionAndRotation(at+turn*Vector3.forward*seatShift,turn);
        }

        public void Wear(bool armour)
        {
            if(!plain) plain=visual.outfit;
            if(armour && !mail) mail=visual.Dress(plain,armoured);
            var wear=armour?mail:plain;
            if(visual.outfit!=wear) visual.Apply(wear);
        }
        // His own clothes, whatever armour is over them.
        internal CharacterOutfit Plain=>plain?plain:visual.outfit;
        internal void Clad(CharacterOutfit look)
        {
            bool armour=mail && visual.outfit==mail; if(mail) { Destroy(mail); mail=null; } plain=look; visual.Apply(look); if(armour) Wear(true);
        }
        void OnDestroy() { if(mail) Destroy(mail); if(mount) Destroy(mount.gameObject); }

        // In the saddle he sits as on a bench, only higher. Everybody else learns it from the thing in his hand.
        Mount mount;
        public Mount Horse=>mount;
        // A bay of the steppe under a black cloth.
        const uint Raider=3|4<<6;
        float drawnUntil;
        Item Armed(bool aims,bool swings)
        {
            if(aims) return Item.Bow;
            if(swings || bandit) drawnUntil=Time.time+2;
            return Time.time<drawnUntil?Item.Sabre:Item.Count;
        }
        void OnDisable() { if(mount) Destroy(mount.gameObject); }
        bool Saddle(bool on,uint style)
        {
            if(on && !(mount && mount.Ridden)) mount=Mount.Under(this,mount);
            else if(!on && mount && mount.Ridden) mount.Rest();
            if(!on || !mount) return false;
            mount.Dress(style);
            animator.SetFloat(speedId,0);
            animator.SetInteger(actId,(int)Motion.Sit);
            return true;
        }

        // The arms and the chest strike on a layer of their own, so the legs go on walking.
        const int BlowLayer=3;
        int blows=-1;
        float blow;
        bool blowing;
        static readonly int[] cuts={Animator.StringToHash("Hew"),Animator.StringToHash("Slash"),Animator.StringToHash("Back"),Animator.StringToHash("Punch")};
        void Blow(bool on,int count,Item with,bool start=false)
        {
            if(blows<0) blows=count;
            if(on && (start || count!=blows))
            {
                // The sabre goes there and back again.
                int cut=Gear.Heavy(with)?0:with==Item.Sabre?count%2==0?2:1:3;
                animator.CrossFadeInFixedTime(cuts[cut],blow>.2f?.06f:0,BlowLayer,0);
                blow=Mathf.Max(blow,.35f);
            }
            blows=count;
            blowing=on;
            blow=Mathf.MoveTowards(blow,on?1:0,Time.deltaTime*(on?16:7));
            animator.SetLayerWeight(BlowLayer,Mathf.SmoothStep(0,1,blow));
        }

        void Carry(Item item)
        {
            if(!hand) return;
            int grip=hand.Show(item);
            if(Gear.Heavy(item)) grip=1;
            hold=Mathf.MoveTowards(hold,grip==1?1:0,Time.deltaTime*6);
            carry=Mathf.MoveTowards(carry,grip==2?1:0,Time.deltaTime*6);
            animator.SetLayerWeight(1,hold);
            animator.SetLayerWeight(2,carry);
        }

        // A body falls back and gets up again instead of changing its place in one moment. True while it is not upright.
        bool Lay(bool down)
        {
            laid=Mathf.MoveTowards(laid,down?1:0,Time.deltaTime/(down?.55f:.9f));
            if(laid<=0) return false;
            float k=down?laid*laid:Mathf.SmoothStep(0,1,laid);
            figure.SetPositionAndRotation(transform.position+Vector3.up*(.17f*k),Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(Vector3.up,-transform.forward),k));
            return true;
        }

        void Record(string tool,Item item,byte flags,float hop,float turn)
        {
            var l=new Look{at=transform.position,turn=turn,speed=speed,hop=hop,motion=(byte)Current,tool=(byte)Mathf.Max(0,System.Array.IndexOf(Look.Tools,tool)),item=(byte)item,flags=flags};
            var chest=transform.position+Vector3.up*1.35f;
            bool aims=false;
            if(Fighter is {} h)
            {
                // A rider has no tool in his hands. The same byte tells which horse is under him.
                if(item==Item.Horse) l.mount=h.Host.StyleOf(h);
                aims=h.Drawing || h.Line!=null;
                if(h.Line is {} line) { l.Way=line.at-chest; l.pull=Mathf.Min(1,Vector3.Distance(line.at,chest)/14); }
                else if(aims) { l.Way=h.AimWay; l.pull=h.DrawShare; }
                l.shots=(byte)h.Shots; l.hurts=(byte)h.Harmed;
                if(armoured && h.Armoured) l.flags|=Look.Armoured;
            }
            else if(relative)
            {
                aims=relative.Aiming && relative.Quarry;
                if(aims) { l.Way=relative.Quarry.Heart-chest; l.pull=1; }
                l.shots=(byte)relative.Shots; l.hurts=(byte)relative.Wounds;
            }
            else if(bandit)
            {
                if(item==Item.Horse) l.mount=Raider;
                aims=bandit.Aiming;
                if(aims) { l.Way=bandit.AimAt-chest; l.pull=1; }
                l.shots=(byte)bandit.Shots; l.hurts=(byte)bandit.Hits;
            }
            if(aims) l.flags|=Look.Aims;
            if(l.Has(Look.Swings)) l.StrikeNumber=blows;
            Seen=l;
        }

        // The figure of somebody who is moved by another computer.
        void Mimic(in Look l)
        {
            speed=l.speed;
            Current=(Motion)l.motion;
            animator.SetFloat(speedId,speed);
            animator.SetFloat(rateId,Mathf.Clamp(speed/runSpeed,1,2.2f));
            animator.SetInteger(actId,l.motion);
            Grips64.Show(animator,Current,ref held64);
            Open(Current==Motion.Read);
            var item=(Item)l.item;
            bool rides=Saddle(item==Item.Horse && !l.Has(Look.Down),item==Item.Horse?l.mount:0);
            visual.Hold(Gear.Model(item) ?? (item==Item.Horse?null:Look.Tools[l.tool]));
            if(armoured)
            {
                Wear(l.Has(Look.Armoured));
            }
            Carry(rides?Armed(l.Has(Look.Aims),l.Has(Look.Swings)):item);
            if(rides) { mount.arms=l.Has(Look.Aims)?2:blow>.05f?1:0; if(l.Has(Look.Swings)) item=Item.Sabre; }
            // Only the beginning of a blow is news here.
            bool strikes=l.Has(Look.Swings);
            Blow(strikes,l.StrikeNumber,item,l.StartsStrike(blowing,blows));
            if(l.Has(Look.Rest) && puppet.Bed) figure.SetPositionAndRotation(puppet.Bed.TransformPoint(bedOffset),Quaternion.LookRotation(Vector3.up,-puppet.Bed.right));
            else if(l.motion>=(byte)Motion.Sit && puppet.Bed) Sit(puppet.Bed);
            else if(!Lay(l.Has(Look.Down))) { figure.localPosition=Vector3.up*l.hop; figure.rotation=Quaternion.Slerp(figure.rotation,transform.rotation,1-Mathf.Exp(-18*Time.deltaTime)); if(rides) mount.Carry(speed,l.hop); }
        }
    }
}

