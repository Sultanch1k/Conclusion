using System;
using UnityEngine;

namespace Conclusion.World
{
    // LOGIC 11.1. A course confirms basic competence. It gives the right to ask for an office, never the office itself.
    public enum Course { Tactics, Supply, Administration, Diplomacy, Trade, Finance }

    [Serializable]
    public sealed class CourseRules
    {
        [Header("LOGIC 11.1")] public int price=100;
        public float hours=8;
        [Header("Ours")] [Tooltip("Metres from the clerk. Going farther ends the lesson")] public float room=5;
    }

    [Serializable] public sealed class StudyData { public string now=""; public double until; public string[] passed={}, paid={}; }

    public sealed partial class HamletServer
    {
        public WorldSite office;
        StudyData study=new();
        CourseRules Lessons=>farm.courses;
        public int StudyRevision { get; private set; }
        public Course? Studying=>Enum.TryParse<Course>(study.now,out var c) && Enum.IsDefined(typeof(Course),c)?c:null;
        public bool Passed(Course c)=>Array.IndexOf(study.passed,c.ToString())>=0;
        // The fee is taken once. An interrupted course costs time and nothing more.
        public bool Paid(Course c)=>Array.IndexOf(study.paid,c.ToString())>=0;
        public double StudyLeft=>Math.Max(0,study.until-Seconds);
        public float StudyShare=>Mathf.Clamp01(1-(float)(StudyLeft/(Lessons.hours*3600)));
        public bool AtOffice => office && office.isActiveAndEnabled && Vector3.Distance(player.transform.position,office.access.position)<interactionRange && Nearby()==office.transform;

        public string Enrol(string sender,Course c)
        {
            if(!IsServer || sender!=Owner || !Enum.IsDefined(typeof(Course),c)) return "Наука недоступна";
            if(Studying!=null) return "Ви вже вчитеся";
            if(Passed(c)) return "Цю науку вже пройдено";
            if(RaidOn(-1)) return "Спершу відбийте напад";
            if(!AtOffice) return "Підійдіть до писаря";
            if(!Paid(c))
            {
                if(!Bag.Take(Item.Coin,Lessons.price)) return $"Потрібно {Lessons.price} монет";
                Append(ref study.paid,c);
            }
            StopWork();
            study.now=c.ToString();
            study.until=Seconds+Lessons.hours*3600;
            StudyRevision++;
            SaveSoon();
            return null;
        }

        public bool LeaveCourse(string sender)
        {
            if(!IsServer || sender!=Owner || Studying==null) return false;
            Interrupt("Науку перервано  •  платити вдруге не треба");
            return true;
        }

        void Interrupt(string why)
        {
            study.now="";
            StudyRevision++;
            Report(why);
            SaveSoon();
        }

        void StudyTick()
        {
            if(Studying is not {} c) return;
            if(Seconds>=study.until)
            {
                Append(ref study.passed,c);
                study.now="";
                StudyRevision++;
                Report("Науку завершено  •  "+Labels.Name(c));
                SaveSoon();
            }
            else if(Helpless || RaidOn(-1) || !office || Vector3.Distance(player.transform.position,office.access.position)>Lessons.room)
                Interrupt("Науку перервано  •  платити вдруге не треба");
        }

        static void Append(ref string[] list,Course c)
        {
            Array.Resize(ref list,list.Length+1);
            list[^1]=c.ToString();
        }
    }
}
