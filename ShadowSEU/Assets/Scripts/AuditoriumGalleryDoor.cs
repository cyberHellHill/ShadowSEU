using UnityEngine;

namespace ShadowSEU
{
    internal sealed class AuditoriumGalleryDoor : MonoBehaviour
    {
        private Vector3 threshold;
        private float swing;
        private float angle;
        private float hold;
        private float outerSide;
        private CharacterController player;
        private CharacterController shadow;

        internal void Initialize(float side, float doorZ)
        {
            threshold = new Vector3(transform.position.x, transform.position.y + .67f, doorZ);
            outerSide = side;
            swing = -side * 95f;
        }

        private void Update() => Advance(Time.deltaTime);

        internal void Track(CharacterController owner, CharacterController companion)
        {
            player = owner;
            shadow = companion;
        }

        internal void Advance(float seconds)
        {
            bool approached = IsApproaching(player) || IsApproaching(shadow);
            hold = approached ? 1.20f : Mathf.Max(0, hold - seconds);
            float next = Mathf.MoveTowards(angle, hold > 0 ? swing : 0, seconds * 310f);
            if (Mathf.Approximately(next, angle)) return;
            angle = next;
            transform.localRotation = Quaternion.Euler(0, angle, 0);
        }

        private bool IsApproaching(CharacterController actor)
        {
            if (actor == null || !actor.enabled || !actor.gameObject.activeInHierarchy) return false;
            Vector3 offset = actor.transform.position - threshold;
            // The leaf swings into the gallery, so it needs more clearance on that side.
            float approach = offset.x * outerSide;
            return approach > -2.55f && approach < .66f && Mathf.Abs(offset.z) < .72f
                && offset.y > -1.22f && offset.y < .90f;
        }
    }
}
