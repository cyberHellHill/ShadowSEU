using UnityEngine;

namespace ShadowSEU
{
    // CharacterController and the imported hall meshes own contacts. This class only
    // shapes requested speed, keeps contact on shallow descents and smooths the view.
    internal sealed class HallWalker
    {
        internal const float WalkSpeed = 3f;
        internal const float RunSpeed = 5.25f;
        private const float Acceleration = 22f;
        private const float Braking = 42f;
        private const float GroundBias = 2.2f;
        private const float StepDown = .225f;
        private const float EyeHeight = 1.68f;
        private const float MaxEyeLag = .24f;
        private const int WorldLayer = 0;
        internal const int PlayerLayer = 2; // Unity's built-in Ignore Raycast layer.

        private readonly CharacterController capsule;
        private Vector3 velocity;
        private float verticalSpeed;
        private float eyeY;
        private float eyeVelocity;

        internal HallWalker(CharacterController capsule)
        {
            this.capsule = capsule;
            Reset();
        }

        internal void Reset()
        {
            velocity = Vector3.zero;
            verticalSpeed = 0f;
            eyeY = capsule.transform.position.y + EyeHeight;
            eyeVelocity = 0f;
            coyote = jumpBuffer = 0f;
        }

        internal void StopImmediately()
        {
            velocity = Vector3.zero;
        }

        internal bool IsGrounded => capsule.isGrounded;
        private float coyote;
        private float jumpBuffer;

        internal Vector3 Move(Vector3 input, bool sprint, float seconds, bool jump = false)
        {
            Vector3 before = capsule.transform.position;
            // Bound work after a hitch and keep capsule sweeps short even at low frame rates.
            float tick = Mathf.Min(seconds, .1f);
            if (jump) jumpBuffer = .14f;
            else jumpBuffer = Mathf.Max(0, jumpBuffer - tick);
            coyote = capsule.isGrounded ? .10f : Mathf.Max(0, coyote - tick);
            bool launched = jumpBuffer > 0 && coyote > 0;
            if (launched)
            {
                verticalSpeed = Mathf.Sqrt(2f * 13.734f * .88f);
                jumpBuffer = coyote = 0f;
            }
            int steps = Mathf.Max(1, Mathf.CeilToInt(tick * 90f));
            float dt = tick / steps;
            Vector3 desired = Vector3.ClampMagnitude(input, 1f) * (sprint ? RunSpeed : WalkSpeed);

            for (int i = 0; i < steps; i++)
            {
                bool wasGrounded = capsule.isGrounded;
                verticalSpeed = wasGrounded && verticalSpeed <= 0f ? -GroundBias :
                    Mathf.Max(-20f, verticalSpeed + Physics.gravity.y * 1.4f * dt);
                float rate = desired.sqrMagnitude < .0001f || Vector3.Dot(velocity, desired) < 0f ? Braking : Acceleration;
                Vector3 next = Vector3.MoveTowards(velocity, desired, rate * dt);
                Vector3 planar = (velocity + next) * (.5f * dt);
                velocity = next;

                Vector3 position = capsule.transform.position;
                planar.x = Mathf.Clamp(position.x + planar.x, CampusReconstruction.MinX, CampusReconstruction.MaxX) - position.x;
                planar.z = Mathf.Clamp(position.z + planar.z, CampusReconstruction.MinZ, CampusReconstruction.MaxZ) - position.z;

                var flags = capsule.Move(planar + Vector3.up * (verticalSpeed * dt));
                if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
                if ((flags & CollisionFlags.Below) != 0 && verticalSpeed < 0) verticalSpeed = -GroundBias;
                if (!launched && verticalSpeed <= 0 && (flags & CollisionFlags.Below) == 0 && (flags & CollisionFlags.Sides) == 0 &&
                    wasGrounded && planar.sqrMagnitude > 0f)
                    FollowDescendingTread();
            }

            return capsule.transform.position - before;
        }

        private void FollowDescendingTread()
        {
            Vector3 feet = capsule.transform.position + capsule.center - Vector3.up * (capsule.height * .5f);
            const float radius = .11f;
            const float castHeight = .2f;
            if (!Physics.SphereCast(feet + Vector3.up * castHeight, radius, Vector3.down, out var hit,
                    castHeight - radius + StepDown, 1 << WorldLayer, QueryTriggerInteraction.Ignore) ||
                hit.normal.y < Mathf.Cos(capsule.slopeLimit * Mathf.Deg2Rad))
                return;

            float drop = feet.y - hit.point.y;
            if (drop > .007f && drop <= StepDown)
                capsule.Move(Vector3.down * (drop + .01f));
        }

        internal Vector3 Eye(Vector3 right, float gaitLift, float gaitSway, float seconds)
        {
            Vector3 feet = capsule.transform.position;
            float targetY = feet.y + EyeHeight;
            eyeY = !capsule.isGrounded ? targetY :
                Mathf.SmoothDamp(eyeY, targetY, ref eyeVelocity, .075f, Mathf.Infinity, seconds);
            float limited = Mathf.Clamp(eyeY, targetY - MaxEyeLag, targetY + MaxEyeLag);
            if (limited != eyeY)
            {
                eyeY = limited;
                eyeVelocity = 0f;
            }
            return new Vector3(feet.x, eyeY + gaitLift * .28f, feet.z) + right * (gaitSway * .28f);
        }
    }
}
