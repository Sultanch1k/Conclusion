using UnityEngine;

namespace Conclusion.World
{
    public enum Doing { Stand, Sleep, Forge, Scrape, Tend, Sit, Dine, Talk, Read }

    // A place where a neighbour does something. He stands here and looks along it.
    public sealed class Standing : MonoBehaviour
    {
        public Doing act;
        [Tooltip("The bed or the bench itself: it looks where the sitting one looks. For a talk it is the place of the other one")] public Transform rest;
#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color=act==Doing.Sleep?Color.blue:act is Doing.Sit or Doing.Dine or Doing.Read?Color.cyan:act==Doing.Talk?Color.yellow:Color.green;
            Gizmos.DrawWireSphere(transform.position,.25f);
            Gizmos.DrawRay(transform.position+Vector3.up*.05f,transform.forward*.7f);
        }
#endif
    }
}
