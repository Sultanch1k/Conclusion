using System;
using UnityEngine;

namespace Conclusion.World
{
    // Block 63. Hangs on the prefab with all the rich clothes and their stuffs. It lives in its own file, or the prefab would lose it.
    public sealed class AttireKit : MonoBehaviour { public Material[] rich=Array.Empty<Material>(); }
}
