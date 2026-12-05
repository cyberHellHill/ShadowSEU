using UnityEngine;
using System.Collections.Generic;

namespace ShadowSEU
{
    // The embodied shadow shares the walking and collision rules of the player.
    public sealed partial class ShadowCompanion : MonoBehaviour
    {
        private CharacterController owner;
        private HumanShadow body;
        private CharacterController capsule;
        private HumanShadow rig;
        private HallWalker walker;
        private bool detached;
        private bool returning;
        private float stillTime;
        private Vector3 lastOwner;
        private readonly List<Vector3> trail = new List<Vector3>();
        private bool routing;
        private float stuckTime;
        private float recallFade;
        private float revealTime;
        private float formationSide;
        private float blockedTime;
        private float routeHold;
        private readonly List<Vector3> detour = new List<Vector3>();
        private int detourIndex;
        private float replanCooldown;
        internal int DetoursPlanned { get; private set; }
        internal Vector3 NavigationTarget { get; private set; }
        internal CharacterController Actor => capsule;
        public bool Routing => routing;
        public string Status => OrderStatus ?? (returning ? "影子正在返回……" : detached ? routing ? "影子正在绕行" : "影子在你身旁" : "影子与身体相连");
        public bool Detached => detached;

        internal bool TryGetFacePoint(out Vector3 point)
        {
            point = rig == null ? Vector3.zero : rig.transform.position + Vector3.up * 1.62f;
            return detached && !returning && orderPhase == OrderPhase.None && revealTime >= .4f;
        }

        public void Initialize(CharacterController owner, HumanShadow body)
        {
            this.owner = owner; this.body = body;
            Personality = ShadowPersonality.Load();
            var actor = new GameObject("Independent human shadow");
            actor.layer = HallWalker.PlayerLayer;
            capsule = actor.AddComponent<CharacterController>();
            capsule.center = new Vector3(0, .94f, 0); capsule.height = 1.8f;
            capsule.radius = .24f; capsule.skinWidth = .035f;
            capsule.stepOffset = .36f; capsule.minMoveDistance = 0;
            var visual = new GameObject("Shadow human anatomy");
            visual.transform.SetParent(actor.transform, false);
            rig = visual.AddComponent<HumanShadow>(); rig.Initialize(false, true);
            rig.SetShadowDetached(true);
            Physics.IgnoreCollision(owner, capsule);
            walker = new HallWalker(capsule);
            actor.SetActive(false);
        }

        public void Toggle()
        {
            OrderRevision++;
            if (orderPhase != OrderPhase.None)
            {
                ReturnFromOrder(true);
                return;
            }
            if (detached) { returning = !returning; return; }
            detached = true; returning = false;
            capsule.gameObject.SetActive(true);
            capsule.enabled = false;
            Vector3 origin = owner.transform.position;
            formationSide = 1;
            if (!TryFindEntrance(origin, 1, out Vector3 appearance) && TryFindEntrance(origin, -1, out appearance))
                formationSide = -1;
            capsule.transform.position = appearance;
            capsule.enabled = true;
            rig.ResetFootContacts();
            Vector3 towardsOwner = origin - appearance;
            towardsOwner.y = 0;
            rig.transform.rotation = towardsOwner.sqrMagnitude > .01f ? Quaternion.LookRotation(towardsOwner) : body.transform.rotation;
            revealTime = 0;
            rig.transform.localScale = Vector3.one;
            rig.transform.localPosition = Vector3.down * .18f;
            body.SetShadowDetached(true);
            lastOwner = owner.transform.position; stillTime = 0; walker.Reset();
            trail.Clear(); trail.Add(lastOwner); routing = false; stuckTime = recallFade = 0;
            blockedTime = routeHold = 0;
            detour.Clear(); detourIndex = 0; replanCooldown = 0;
            DetoursPlanned = 0;
        }

        public void RecallImmediately()
        {
            OrderRevision++;
            ClearOrder();
            detached = returning = routing = false;
            if (body != null) body.SetShadowDetached(false);
            if (capsule != null) capsule.gameObject.SetActive(false);
        }

        internal void MoveWithPlayer()
        {
            if (!detached) return;
            RecallImmediately();
            Toggle();
        }

        public void Tick(float dt, bool paused)
        {
            if (!detached) return;
            rig.UpdateExpression(paused, dt);
            if (revealTime < .4f && recallFade <= 0)
            {
                revealTime = Mathf.Min(.4f, revealTime + dt);
                float blend = Mathf.SmoothStep(0, 1, revealTime / .4f);
                rig.transform.localPosition = Vector3.down * (.18f * (1f - blend));
            }
            if (paused && orderPhase == OrderPhase.None)
            {
                walker.StopImmediately();
                Vector3 fall = walker.Move(Vector3.zero, false, dt);
                rig.SetAirborne(!walker.IsGrounded); rig.Advance(fall, dt);
                return;
            }
            if (recallFade > 0)
            {
                recallFade += dt;
                rig.transform.localPosition = Vector3.down * Mathf.SmoothStep(0, 1.8f, recallFade / .5f);
                if (recallFade >= .5f) RecallImmediately();
                return;
            }
            if (orderPhase != OrderPhase.None)
            {
                TickOrder(dt);
                return;
            }
            rig.SetAttention(0, 0, dt);
            Vector3 ownerPosition = owner.transform.position;
            routeHold = Mathf.Max(0, routeHold - dt);
            replanCooldown = Mathf.Max(0, replanCooldown - dt);
            if (trail.Count == 0 || (trail[trail.Count - 1] - ownerPosition).sqrMagnitude > .25f)
            {
                trail.Add(ownerPosition);
                if (trail.Count > 96) trail.RemoveAt(0);
            }
            Vector3 ownerDelta = owner.transform.position - lastOwner;
            lastOwner = owner.transform.position;
            stillTime = ownerDelta.sqrMagnitude < .00001f ? stillTime + dt : 0;
            Vector3 desired = returning ? ownerPosition : FormationPosition(ownerPosition, formationSide);
            routing = detourIndex < detour.Count || routeHold > 0 || !Reachable(desired);
            if (routing && !returning && routeHold <= 0 && detourIndex >= detour.Count)
            {
                Vector3 alternate = FormationPosition(ownerPosition, -formationSide);
                if (Reachable(alternate)) { formationSide = -formationSide; desired = alternate; routing = false; }
            }
            if (routing)
            {
                desired = capsule.transform.position;
                bool found = false;
                for (int i = trail.Count - 1; i >= 0; i--)
                    if ((trail[i] - desired).sqrMagnitude > .09f && Reachable(trail[i]))
                    { desired = trail[i]; found = true; break; }
                if ((!found || blockedTime > .35f) && detourIndex >= detour.Count && replanCooldown <= 0)
                {
                    replanCooldown = .8f;
                    int attempts = 0;
                    for (int i = trail.Count - 1; i >= 0; i--)
                    {
                        Vector3 gap = trail[i] - capsule.transform.position;
                        if (gap.sqrMagnitude > 16f || gap.sqrMagnitude < .25f || Mathf.Abs(gap.y) > 2f) continue;
                        if (ShadowRoutePlanner.TryPlan(capsule, trail[i], detour))
                        { detourIndex = 0; DetoursPlanned++; break; }
                        if (++attempts >= 4) break;
                    }
                }
                while (detourIndex < detour.Count && (detour[detourIndex] - capsule.transform.position).sqrMagnitude < .04f)
                    detourIndex++;
                if (detourIndex < detour.Count)
                {
                    desired = detour[detourIndex];
                    if (!Reachable(desired)) { detour.Clear(); detourIndex = 0; }
                }
            }
            NavigationTarget = desired;
            Vector3 delta = desired - capsule.transform.position; delta.y = 0;
            if ((owner.transform.position - capsule.transform.position).sqrMagnitude > 144f ||
                capsule.transform.position.y < -4f)
            { recallFade = .001f; return; } // Fade home instead of teleporting through walls.
            // A path point has a tighter stop radius than the relaxed formation.
            // It must be smaller than the .20m waypoint acceptance radius.
            float stopRadius = returning || detourIndex < detour.Count ? .08f : .24f;
            Vector3 movement = delta.magnitude > stopRadius ? delta.normalized : Vector3.zero;
            // Probe the next footfall so the actor does not walk off a platform edge.
            if (movement.sqrMagnitude > 0 && !Supported(capsule.transform.position + movement * .45f))
                movement = Vector3.zero;
            Vector3 travelled = walker.Move(movement, delta.magnitude > 3f, dt);
            Vector3 planarTravel = travelled; planarTravel.y = 0;
            Vector3 followGap = ownerPosition - capsule.transform.position; followGap.y = 0;
            if ((delta.magnitude > .4f || routing && followGap.magnitude > .75f) &&
                Vector3.Dot(planarTravel, delta.normalized) < dt * .45f)
                blockedTime += dt;
            else blockedTime = 0;
            if (blockedTime > .35f) routeHold = 2f;
            Vector3 ownerGap = ownerPosition - capsule.transform.position; ownerGap.y = 0;
            if (returning && ownerGap.magnitude > .2f && travelled.sqrMagnitude < .00001f)
                stuckTime += dt;
            else stuckTime = 0;
            if (returning && stuckTime > 2.5f) recallFade = .001f;
            rig.SetAirborne(!walker.IsGrounded);
            rig.Advance(travelled, dt);
            if (movement == Vector3.zero && stillTime > .8f)
                rig.Face(Quaternion.LookRotation(owner.transform.position - capsule.transform.position + Vector3.up * .001f).eulerAngles.y, dt);
            Vector3 home = ownerPosition - capsule.transform.position; home.y = 0;
            if (returning && home.magnitude < .65f && Mathf.Abs(ownerPosition.y - capsule.transform.position.y) < .5f)
                recallFade = .001f;
        }

        private bool Supported(Vector3 position)
        {
            return Physics.Raycast(position + Vector3.up * .5f, Vector3.down, out var ground, 1.05f,
                1, QueryTriggerInteraction.Ignore) && ground.normal.y > .64f;
        }

        private Vector3 FormationPosition(Vector3 origin, float side) =>
            origin + body.transform.right * (Personality.FollowingSide * side) + body.transform.forward * 1.85f;

        private bool TryFindEntrance(Vector3 origin, float side, out Vector3 position)
        {
            position = origin;
            Vector3 candidate = FormationPosition(origin, side);
            if (candidate.x < CampusReconstruction.MinX || candidate.x > CampusReconstruction.MaxX ||
                candidate.z < CampusReconstruction.MinZ || candidate.z > CampusReconstruction.MaxZ)
                return false;
            if (!Physics.Raycast(candidate + Vector3.up * .5f, Vector3.down, out var ground, 1.05f,
                1, QueryTriggerInteraction.Ignore) || ground.normal.y <= .64f)
                return false;
            candidate.y = ground.point.y + capsule.height * .5f - capsule.center.y + capsule.skinWidth;
            if (!ShadowRoutePlanner.ClearBody(origin, candidate, capsule)) return false;
            position = candidate;
            return true;
        }

        private bool Reachable(Vector3 target)
        {
            if (!Supported(target) || Mathf.Abs(target.y - capsule.transform.position.y) > .55f) return false;
            return ShadowRoutePlanner.ClearBody(capsule.transform.position, target, capsule);
        }

        private void OnDestroy()
        {
            if (body != null) body.SetShadowDetached(false);
            if (capsule != null) Destroy(capsule.gameObject);
        }
    }
}
