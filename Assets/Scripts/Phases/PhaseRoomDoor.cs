using UnityEngine;

namespace Dreamscape.Phases
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class PhaseRoomDoor : MonoBehaviour
    {
        [SerializeField] float openAngle = -82f;
        Quaternion openRotation;
        bool opening;

        public bool IsOpen { get; private set; }

        void Awake() => openRotation = transform.localRotation * Quaternion.Euler(0f, openAngle, 0f);

        public void Open() => opening = true;

        void Update()
        {
            if (!opening || IsOpen)
                return;

            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, openRotation, 175f * Time.deltaTime);
            IsOpen = Quaternion.Angle(transform.localRotation, openRotation) < 0.1f;
        }
    }
}
