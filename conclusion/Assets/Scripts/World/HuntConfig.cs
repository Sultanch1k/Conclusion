using System;
using UnityEngine;

namespace Conclusion.World
{
    [Serializable]
    public struct Species
    {
        public string name;
        public float health, damage, interval, reach, walk, run, notice, leash;
        [Tooltip("Attacks on sight. Others run and turn only when hurt")] public bool predator;
        [Tooltip("Never turns, and the whole herd runs together")] public bool shy;
        public Item loot;
        public int amount;
        public Item second;
        public int more;
    }

    [CreateAssetMenu(menuName="Conclusion/Hunt")]
    public sealed class HuntConfig : ScriptableObject
    {
        [Header("The pack walks around the yard from point to point, seconds")]
        public Vector2[] trail={new(21,19),new(22.5f,8),new(22.5f,-3),new(21,-13),new(12,-20.5f),new(2,-20.5f),new(-9,-20.5f),new(-19,-17),
            new(-22.5f,-8),new(-22.5f,3),new(-21,13),new(-12,19),new(0,19),new(11,19)};
        public float packPause=13, packRest=150, packWalk=2.8f;
        [Header("Relatives come to help")]
        public float helpRange=20, helpLeash=16, helpRun=6.2f, helpMemory=6, helpHunt=14;
        [Header("LOGIC 8.2 and 8.5")]
        public Species boar=new(){name="Кабан",health=100,damage=18,interval=2,reach=1.9f,walk=1.1f,run=5.4f,notice=8,leash=20,loot=Item.Food,amount=8};
        public Species wolf=new(){name="Вовк",health=60,damage=10,interval=1.5f,reach=1.8f,walk=1.4f,run=5.9f,notice=9,leash=17,predator=true,loot=Item.Hide,amount=1};
        public Species bear=new(){name="Ведмідь",health=200,damage=25,interval=2,reach=2.3f,walk=1,run=5.2f,notice=7,leash=15,predator=true,loot=Item.Hide,amount=3,second=Item.Food,more=12};
        [Tooltip("Not in LOGIC, the numbers are ours")] public Species deer=new(){name="Козуля",health=30,interval=2,reach=1.5f,walk=1.2f,run=7.6f,notice=17,leash=30,shy=true,loot=Item.Food,amount=5,second=Item.Hide,more=1};
        public Species bandit=new(){name="Розбійник",health=80,damage=18,interval=1.2f,reach=2,walk=2.4f,run=4.9f,notice=9,leash=60,predator=true,loot=Item.Coin,amount=10};
        public MoraleRules morale=new();
        public RaidRules raid=new();
        public DefeatRules defeat=new();
        public float sabreDamage=16, sabreInterval=.8f, fistDamage=3, fistInterval=.6f, musketDamage=45, musketLoad=12;
        public float bowDamage=16, bowInterval=2, axeDamage=13.5f, axeInterval=.9f;
        [Tooltip("Seconds from the press to the hit, and until the arm is free again")] public float strikeLand=.24f, strikeTime=.52f;
        public float skillDamage=.05f, skillAim=5, head=1.5f, limb=.7f, headChance=.15f, limbChance=.25f;
        [Header("LOGIC 8.3, the numbers are ours")]
        public float aimBase=82, closeRange=8, perMetre=1.6f, movePenalty=18, chanceMin=10, chanceMax=95;
        public float draw=.55f, range=45, arrowSpeed=42, assist=.35f;
        [Range(0,1)] public float arrowSurvives=.7f;
        public float hitXp=4;
        [Tooltip("LOGIC 8.3 and 8.4")] public float lightCover=20, heavyCover=40, flankCrit=1.5f, leatherArmour=.2f;
        [Tooltip("Harm the armour takes upon itself until it breaks")] public float armourStrength=40;
        [Header("Musket, the numbers are ours")]
        public float musketDraw=.9f, musketRange=60, musketPerMetre=.9f, noise=35;
        [Range(0,1)] public float scare=.5f;
        [Header("The hero")]
        public float health=100, reviveHealth=20, reviveSeconds=5, reviveRange=2.6f, aloneSeconds=60, graceSeconds=12;
        public float mendDelay=10, mendPerSecond=.6f, mealHealth=20;
        [Header("Return of the animals, game hours")]
        public float returnHours=6, carcassHours=6;
        [Tooltip("Animals stay on the flat part of the map")] public Rect land=Rect.MinMaxRect(-24.5f,-25,24.5f,24);
        public HerdRules herds=new();
        public float relativeRange=11;
        [Tooltip("A spare bow for the family")] public int pantryBows=1, pantryArrows=10;

        public float Chance(int skill,float distance,bool moving,float cover=0,bool gun=false) => Mathf.Clamp(
            aimBase+skillAim*skill-cover-(gun?musketPerMetre:perMetre)*Mathf.Max(0,distance-closeRange)-(moving?movePenalty:0),chanceMin,chanceMax)/100;

        // One roll chooses where the blow lands.
        public float Damage(float weapon,int skill,double place,bool flank=false)
        {
            float crit=headChance*(flank?flankCrit:1);
            return weapon*(1+skillDamage*skill)*(place<crit?head:place<crit+limbChance?limb:1);
        }
    }
}
