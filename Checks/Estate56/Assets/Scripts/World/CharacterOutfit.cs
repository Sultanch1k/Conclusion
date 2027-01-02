using System;
using UnityEngine;

namespace Conclusion.World
{
    public enum WearSlot { Head, Hair, Beard, Hat, Hands, Shirt, Coat, Belt, Bag, Neck, Legs, Feet, Tool, Strap, Wrists, Ears }

    [Serializable]
    public struct Dye
    {
        public string surface;
        public Material material;
    }

    // Static look preset. It never holds needs, orders or any other simulation state.
    [CreateAssetMenu(menuName="Conclusion/Character outfit")]
    public sealed class CharacterOutfit : ScriptableObject
    {
        [Tooltip("Names of parts in Villager.fbx, at most one per slot")]
        public string[] parts;
        public Dye[] dyes;
        [Range(.8f,1.15f)] public float scale=1;
        [Tooltip("How this person stands, walks and talks. Empty: as everybody does")] public RuntimeAnimatorController manner;

        public Material Find(string surface)
        {
            foreach(var d in dyes)
                if(d.surface==surface) return d.material;
            return null;
        }
    }
}
