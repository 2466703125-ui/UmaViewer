using UnityEngine;

namespace Gallop
{
    // Serialized bounds of a course vegetation group, in prefab space.
    public sealed class CourseBillboardBounds : MonoBehaviour
    {
        [SerializeField] Bounds _bounds;
        public Bounds Bounds => _bounds;
    }
}
