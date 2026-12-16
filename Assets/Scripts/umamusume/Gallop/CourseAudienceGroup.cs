using UnityEngine;

namespace Gallop
{
    // Retain the authored active flags. Event-specific crowd changes are outside day preview.
    public sealed class CourseAudienceGroup : MonoBehaviour
    {
        [System.Serializable]
        public struct Group
        {
            public int _groupId;
            public GameObject _object;
        }

        [SerializeField] Group[] _groupArray;
        public int Count => _groupArray?.Length ?? 0;
    }
}
