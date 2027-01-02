using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    [Serializable]
    public sealed class WearPart
    {
        public string name;
        public WearSlot slot;
        public SkinnedMeshRenderer near, far;
        public string[] surfaces;
    }

    // View only. Swapping an outfit leaves the agent, needs, brain and inventory untouched.
    public sealed class CharacterVisual : MonoBehaviour
    {
        [NonSerialized] public bool remote48;
        public CharacterOutfit outfit;
        public WearPart[] wardrobe;
        public LODGroup lod;
        public float nearHeight=.17f, farHeight=.012f;
        string tool;
        public string Held=>tool;

        public WearPart Find(string part)=>Array.Find(wardrobe,p=>p.name==part);

        public void Apply(CharacterOutfit look)
        {
            if(!look) return;
            outfit=look;
            transform.localScale=Vector3.one*look.scale;
            if(look.manner && TryGetComponent(out Animator moves) && moves.runtimeAnimatorController!=look.manner) moves.runtimeAnimatorController=look.manner;
            var near=new List<Renderer>();
            var far=new List<Renderer>();
            foreach(var p in wardrobe)
            {
                bool worn=Array.IndexOf(look.parts,p.name)>=0;
                bool held=p.slot==WearSlot.Tool;
                p.near.gameObject.SetActive(worn || held && p.name==tool);
                if(p.far) p.far.gameObject.SetActive(worn);
                if(!worn && !held) continue;
                var set=new Material[p.surfaces.Length];
                for(int i=0;i<set.Length;i++) set[i]=look.Find(p.surfaces[i]);
                p.near.sharedMaterials=set;
                if(p.far) p.far.sharedMaterials=set;
                near.Add(p.near);
                if(!held && p.far){
                    if(remote48){
                        p.far.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                        p.far.quality=SkinQuality.Bone2;
                        p.far.updateWhenOffscreen=false;
                        p.far.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
                        p.far.skinnedMotionVectors=false;
                    }
                    far.Add(p.far);
                }
            }
            if(!lod) return;
            lod.SetLODs(new[]{new LOD(remote48?Mathf.Max(.22f,nearHeight):nearHeight,near.ToArray()),new LOD(farHeight,far.ToArray())});
            lod.RecalculateBounds();
        }

        // Clothes of one look with the face of another, so that armour does not make everybody the same man.
        public CharacterOutfit Dress(CharacterOutfit person,CharacterOutfit clothes)
        {
            static bool Face(WearPart p)=>p.slot is WearSlot.Head or WearSlot.Hair or WearSlot.Beard or WearSlot.Hat or WearSlot.Ears;
            var parts=new List<string>();
            var own=new HashSet<string>();
            foreach(var p in wardrobe)
            {
                if(p.slot==WearSlot.Tool || Array.IndexOf((Face(p)?person:clothes).parts,p.name)<0) continue;
                parts.Add(p.name);
                if(Face(p)) own.UnionWith(p.surfaces);
            }
            var look=ScriptableObject.CreateInstance<CharacterOutfit>();
            look.name=clothes.name;
            look.parts=parts.ToArray();
            look.scale=person.scale;
            look.manner=person.manner;
            look.dyes=Array.ConvertAll(clothes.dyes,d=>own.Contains(d.surface) && person.Find(d.surface) is {} m?new Dye{surface=d.surface,material=m}:d);
            // A rich hat above the armour keeps its own stuffs.
            if(person.dyes.Length>clothes.dyes.Length) { var all=new List<Dye>(look.dyes); foreach(var d in person.dyes) if(!clothes.Find(d.surface)) all.Add(d); look.dyes=all.ToArray(); }
            return look;
        }

        public void Hold(string part)
        {
            if(tool==part) return;
            tool=part;
            foreach(var p in wardrobe)
                if(p.slot==WearSlot.Tool) p.near.gameObject.SetActive(p.name==part);
        }
    }
}

