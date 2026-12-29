using UnityEngine;

namespace Conclusion.World
{
    // Men of the empty lands: a band that holds a place, or the guard of a foreign throne. The war of the two sides knows nothing of them.
    public class Rover : Trooper
    {
        [Tooltip("A robber, nobody's man")] public bool lawless;
        [Tooltip("The first of his band, or the champion of a ruler")] public bool first;
        public override string Breed=>first?"Rover elder":"Rover";
        public override string Victim=>lawless?first?"отамана ватаги":"розбійника":first?"поборника":"вартового";
        public override float Whole=>Kind.health*Edge;
        internal void Fresh() => Health=Whole;
    }
}
