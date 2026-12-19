using UnityEngine;

namespace UnityMcp.Tests
{
    public class LayerMaskFixture : ScriptableObject
    {
        [SerializeField] private LayerMask mask;

        public int Mask => mask.value;
    }
}
