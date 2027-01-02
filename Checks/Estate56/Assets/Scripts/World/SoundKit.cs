using UnityEngine;

namespace Conclusion.World
{
    [CreateAssetMenu(menuName="Conclusion/Sound kit")]
    public sealed class SoundKit : ScriptableObject
    {
        public AudioClip[] steps, chops, picks, rustles, reaps, anvil={}, scrapes={}, splash={};
        public AudioClip[] hits;
        public AudioClip draw, shot, swing, hurt, grunt, squeal, growl, yelp, howl, musket, reload, blade, roar, bear, alarm, bark, bleat;
        public AudioClip jump, land, craft, day, night, fall;
        public AudioClip open, close, click, hover, done, error, talk, coins, item;
    }

    public enum Mix { Effects, Nature, Interface }

    // Player volume choices. Kept on this machine, never part of the simulation.
    public static class Loudness
    {
        static readonly float[] standard={.8f,.55f,.6f};
        static readonly float[] cached={-1,-1,-1};
        public static float Get(Mix m) => cached[(int)m]<0 ? cached[(int)m]=PlayerPrefs.GetFloat("volume."+m,standard[(int)m]) : cached[(int)m];
        public static void Set(Mix m,float value) => PlayerPrefs.SetFloat("volume."+m,cached[(int)m]=Mathf.Clamp01(value));
    }
}
