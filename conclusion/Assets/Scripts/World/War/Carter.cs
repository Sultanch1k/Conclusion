using UnityEngine;

namespace Conclusion.World
{
    // The wagon that goes round the capitals. He never fights, he waits for help.
    public sealed class Carter : Rover
    {
        public Transform cart;
        public Transform[] wheels={};
        Vector3 was;
        public override string Breed=>"Carter";
        void Start() { was=transform.position; }
        void LateUpdate()
        {
            float gone=Vector3.Dot(transform.position-was,transform.forward);
            was=transform.position;
            if(Mathf.Abs(gone)<2) foreach(var w in wheels) w.Rotate(gone*110,0,0,Space.Self);
        }
    }
}
