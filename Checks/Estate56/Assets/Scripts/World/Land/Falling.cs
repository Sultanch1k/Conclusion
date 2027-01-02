using UnityEngine;

namespace Conclusion.World
{
    // A cut tree goes down, lies for a moment and sinks into the grass. Only a picture.
    sealed class Falling : MonoBehaviour
    {
        const float Down=1.55f, Lie=2.6f, Sink=1.6f, Flat=87;
        Vector3 axis;
        Quaternion stood;
        float time;

        static Falling Stand(Vector3 at,Quaternion turn,Vector3 way)
        {
            var g=new GameObject("Falling tree").AddComponent<Falling>();
            way.y=0;
            g.axis=Vector3.Cross(Vector3.up,way.sqrMagnitude>.01f?way.normalized:Vector3.forward);
            g.stood=turn;
            g.transform.SetPositionAndRotation(at,turn);
            return g;
        }
        // The old trees of the yard are objects of their own.
        internal static void Begin(Transform tree,Vector3 way,AudioClip sound)
        {
            var g=Stand(tree.position,tree.rotation,way);
            var body=Instantiate(tree.gameObject,tree.position,tree.rotation,g.transform);
            body.transform.localScale=tree.lossyScale;
            foreach(var c in body.GetComponentsInChildren<Collider>()) Destroy(c);
            body.SetActive(true);
            g.Cry(sound);
        }
        internal static void Begin(Shape shape,Vector3 at,Quaternion turn,float size,Vector3 way,AudioClip sound)
        {
            var g=Stand(at,turn,way);
            g.transform.localScale=Vector3.one*size;
            var body=new GameObject("Tree");
            body.transform.SetParent(g.transform,false);
            body.transform.SetLocalPositionAndRotation(shape.lie.GetPosition(),shape.lie.rotation);
            body.transform.localScale=shape.lie.lossyScale;
            body.AddComponent<MeshFilter>().sharedMesh=shape.mesh;
            body.AddComponent<MeshRenderer>().sharedMaterials=shape.materials;
            g.Cry(sound);
        }
        void Cry(AudioClip sound)
        {
            if(!sound) return;
            var voice=gameObject.AddComponent<AudioSource>();
            voice.spatialBlend=1;
            voice.minDistance=4;
            voice.maxDistance=60;
            voice.rolloffMode=AudioRolloffMode.Linear;
            voice.pitch=Random.Range(.92f,1.06f);
            voice.PlayOneShot(sound,Loudness.Get(Mix.Effects));
        }

        void Update()
        {
            time+=Time.deltaTime;
            float after=time-Down;
            // Slowly at first, then faster and faster, and a short spring when the crown meets the ground.
            float lean=after<0?Mathf.Pow(time/Down,2.7f):1-Mathf.Exp(-after*5)*Mathf.Abs(Mathf.Sin(after*9))*.07f;
            transform.rotation=Quaternion.AngleAxis(Flat*lean,axis)*stood;
            if(after<=Lie) return;
            transform.position+=Vector3.down*(Time.deltaTime*1.5f);
            if(after>Lie+Sink) Destroy(gameObject);
        }
    }
}
