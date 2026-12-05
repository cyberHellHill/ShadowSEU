using System.Collections.Generic;
using UnityEngine;

namespace ShadowSEU
{
    public sealed partial class ShadowCompanion
    {
        private enum OrderPhase { None, Planning, Outbound, Inspecting, Returning, Waiting }

        private readonly List<Vector3> orderPath = new List<Vector3>();
        private ShadowScoutingRoute orderSearch;
        private OrderPhase orderPhase;
        private string orderPlace;
        private Vector3 orderGoal, observationDirection;
        private bool inspectOrder, headingHome, mergeAtHome, announceReturn, hasIntermediateDestination;
        private bool departureAnnounced;
        private float departureDelay, observationElapsed, orderBlockedTime, targetShade;
        private int orderIndex, orderRetries;

        internal ShadowPersonality Personality { get; set; }
        internal IReadOnlyList<Vector3> StreetPoints { get; set; }
        internal event System.Action<string> OrderReport;
        internal int OrderRevision { get; private set; }
        internal int DialogueState => orderPhase == OrderPhase.None ? (returning ? 4 : detached ? 1 : 0) :
            orderPhase == OrderPhase.Waiting ? 5 : orderPhase == OrderPhase.Inspecting ? 3 : headingHome ? 4 : 2;

        private string OrderStatus
        {
            get
            {
                switch (orderPhase)
                {
                    case OrderPhase.Planning: return headingHome ? "影子在找回来的路" : $"影子在找去{orderPlace}的路";
                    case OrderPhase.Outbound: return departureDelay > 0 ? $"影子准备前往{orderPlace}" :
                        $"影子正前往{orderPlace} · 直线约 {Mathf.RoundToInt(Vector3.Distance(capsule.transform.position, orderGoal))} 米";
                    case OrderPhase.Inspecting: return $"影子正在查看{orderPlace}";
                    case OrderPhase.Returning: return "影子正走回你身边";
                    case OrderPhase.Waiting: return "影子在原地等你";
                    default: return null;
                }
            }
        }

        internal string InspectPoint(Ray ray, bool inspect = true)
        {
            bool hitsGround = Physics.Raycast(ray, out var hit, 40f, 1, QueryTriggerInteraction.Ignore);
            bool hitsMasonry = hitsGround && hit.collider.name == "八角涌泉池";
            if (FountainWater.TryPoolLookout(ray, hitsGround ? hit.distance : 40f, hitsMasonry, out Vector3 lookout))
                return StartOrder(lookout, "涌泉池边", inspect, ray.direction);
            if (!hitsGround)
                return "把准星对准附近的地面或物体，我才能找到你指的位置。";
            if (CampusReconstruction.Ready && AuditoriumPhotoDetails.IsStageSurface(hit.collider))
                return GoToStage(inspect);

            Vector3 position = hit.point;
            if (hit.normal.y < .67f)
            {
                Vector3 approach = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                position += approach * .9f;
                if (!Physics.Raycast(position + Vector3.up * .15f, Vector3.down, out var floor, 3.8f,
                    1, QueryTriggerInteraction.Ignore) || floor.normal.y < .67f)
                    return "那儿没有我能站稳的地方。试着指向旁边的地面。";
                position = floor.point;
            }

            return StartOrder(position, "你指的地方", inspect, ray.direction);
        }

        internal string GoToStage(bool inspect) =>
            StartOrder(AuditoriumPhotoDetails.StageInspectionPoint, "大礼堂舞台", inspect, Vector3.back);

        internal string StartOrder(Vector3 target, string place, bool inspect, Vector3 look)
        {
            OrderRevision++;
            if (!TryOrderStand(target, out Vector3 goal))
                return $"我找不到{place}附近可以站稳的地方。";

            EnsureDetached();
            orderPlace = place;
            inspectOrder = inspect;
            observationDirection = Vector3.ProjectOnPlane(look, Vector3.up);
            targetShade = ShadeAt(goal);
            departureDelay = Personality.DepartureDelay(targetShade);
            departureAnnounced = false;
            orderRetries = 0;
            headingHome = mergeAtHome = false;
            PlanOrder(goal);
            return $"我先找条能走到{place}的路。";
        }

        private bool TryOrderStand(Vector3 target, out Vector3 stand)
        {
            if (CanStandAt(target, out stand)) return true;
            for (int ring = 1; ring <= 2; ring++)
                for (int side = 0; side < 8; side++)
                {
                    float angle = side * Mathf.PI * .25f;
                    Vector3 offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (ring * .45f);
                    if (CanStandAt(target + offset, out stand)) return true;
                }
            return false;
        }

        private bool CanStandAt(Vector3 point, out Vector3 stand) =>
            ShadowScoutingRoute.TryStand(point, capsule, out stand) && Mathf.Abs(stand.y - point.y) < .32f &&
            ShadowRoutePlanner.ClearBody(stand, stand, capsule);

        internal string WaitHere()
        {
            OrderRevision++;
            EnsureDetached();
            ClearOrder();
            orderPhase = OrderPhase.Waiting;
            return Personality.Rebellion >= 65 ? "行，我就在这儿等。想走了再叫我。" : "我在这里等你。";
        }

        internal string FollowPlayer()
        {
            OrderRevision++;
            EnsureDetached();
            ReturnFromOrder(false, true);
            return "我这就回到你身边。";
        }

        private void EnsureDetached()
        {
            if (!detached) Toggle();
            if (recallFade > 0) rig.transform.localPosition = revealTime < .4f ? Vector3.down * .18f : Vector3.zero;
            returning = false;
            recallFade = 0;
            detour.Clear();
            detourIndex = 0;
            blockedTime = routeHold = stuckTime = 0;
        }

        private void ClearOrder()
        {
            orderPhase = OrderPhase.None;
            orderSearch = null;
            orderPath.Clear();
            orderIndex = 0;
            departureDelay = 0;
            routing = false;
        }

        private void ReturnFromOrder(bool merge, bool announce = false)
        {
            headingHome = true;
            mergeAtHome = merge;
            announceReturn = announce;
            departureDelay = 0;
            orderRetries = 0;
            PlanReturn();
        }

        private void PlanReturn()
        {
            Vector3 position = owner.transform.position;
            if (Physics.Raycast(position + Vector3.up * .34f, Vector3.down, out var floor, 2.2f, 1,
                QueryTriggerInteraction.Ignore) && ShadowScoutingRoute.TryStand(floor.point, capsule, out Vector3 goal))
                PlanOrder(goal);
            else
                FailReturn();
        }

        private void PlanOrder(Vector3 goal, bool allowIntermediate = true)
        {
            orderGoal = goal;
            orderIndex = 0;
            orderBlockedTime = 0;
            orderPath.Clear();
            Vector3 stageGoal = goal;
            Vector3 start = capsule.transform.position;
            hasIntermediateDestination = allowIntermediate && CampusReconstruction.Ready && (goal - start).sqrMagnitude > 35f * 35f &&
                AtAuditoriumInterior(start) != AtAuditoriumInterior(goal) &&
                ShadowScoutingRoute.TryStand(new Vector3(0, .065f, -32.5f), capsule, out stageGoal);
            if (!hasIntermediateDestination && CampusReconstruction.Ready &&
                AuditoriumPhotoDetails.TryStageWaypoint(start, goal, out Vector3 stairWaypoint))
                hasIntermediateDestination = ShadowScoutingRoute.TryStand(stairWaypoint, capsule, out stageGoal);
            if (!hasIntermediateDestination && allowIntermediate && !headingHome && Personality.Rebellion >= 65)
                hasIntermediateDestination = TryChooseIndependentRoute(start, goal, out stageGoal);
            orderSearch = new ShadowScoutingRoute(capsule, hasIntermediateDestination ? stageGoal : goal);
            orderPhase = OrderPhase.Planning;
            routing = true;
        }

        private bool TryChooseIndependentRoute(Vector3 start, Vector3 goal, out Vector3 waypoint)
        {
            waypoint = goal;
            Vector3 gap = Vector3.ProjectOnPlane(goal - start, Vector3.up);
            float distance = gap.magnitude;
            if (StreetPoints == null || distance < 14 || distance > 45 || Mathf.Abs(goal.y - start.y) > .4f)
                return false;
            Vector3 direction = gap / distance;
            foreach (Vector3 point in StreetPoints)
            {
                if (Mathf.Abs(point.y - start.y) > .5f) continue;
                Vector3 relative = Vector3.ProjectOnPlane(point - start, Vector3.up);
                float progress = Vector3.Dot(direction, relative);
                if (progress < distance * .32f || progress > distance * .68f) continue;
                float offset = (relative - direction * progress).magnitude;
                if (offset < 1.25f || offset > 1.5f + Personality.Rebellion * .045f ||
                    !ShadowScoutingRoute.TryStand(point, capsule, out Vector3 stand) ||
                    !ShadowScoutingRoute.ClearWalk(start, stand, capsule) || !ShadowScoutingRoute.ClearWalk(stand, goal, capsule))
                    continue;
                waypoint = stand;
                return true;
            }
            return false;
        }

        private void TickOrder(float dt)
        {
            if (orderPhase == OrderPhase.Planning)
            {
                ShadowScoutingRoute.State search = orderSearch.Advance(orderPath);
                rig.SetAttention(0, 0, dt);
                TravelForOrder(Vector3.zero, dt);
                if (search == ShadowScoutingRoute.State.Searching) return;
                orderSearch = null;
                routing = false;
                if (search == ShadowScoutingRoute.State.Ready)
                {
                    orderPhase = headingHome ? OrderPhase.Returning : OrderPhase.Outbound;
                    if (!headingHome && !departureAnnounced)
                    {
                        departureAnnounced = true;
                        OrderReport?.Invoke(Personality.Acknowledge(orderPlace, inspectOrder, targetShade));
                    }
                }
                else if (headingHome)
                    FailReturn();
                else
                    FailOutbound();
                return;
            }

            if (orderPhase == OrderPhase.Waiting || orderPhase == OrderPhase.Inspecting || departureDelay > 0)
            {
                TravelForOrder(Vector3.zero, dt);
                if (orderPhase == OrderPhase.Inspecting) Observe(dt);
                else if (departureDelay > 0)
                {
                    FaceOrder(orderPath[orderIndex] - capsule.transform.position, dt);
                    rig.SetAttention(targetShade * (4f + Personality.Caution * .15f), 0, dt);
                    departureDelay -= dt;
                }
                else rig.SetAttention(0, 0, dt);
                return;
            }

            if (headingHome && NearOwner())
            {
                ClearOrder();
                if (mergeAtHome) { returning = true; recallFade = .001f; }
                else if (announceReturn) OrderReport?.Invoke("我回来了。接着走吧。");
                return;
            }
            if (headingHome && Vector3.ProjectOnPlane(owner.transform.position - orderGoal, Vector3.up).sqrMagnitude > 4f)
            {
                PlanReturn();
                return;
            }

            Vector3 here = capsule.transform.position;
            while (orderIndex < orderPath.Count && Reached(here, orderPath[orderIndex],
                orderIndex == orderPath.Count - 1 ? .22f : .30f)) orderIndex++;
            if (orderIndex == orderPath.Count)
            {
                walker.StopImmediately();
                if (hasIntermediateDestination)
                {
                    PlanOrder(orderGoal, false);
                    return;
                }
                if (headingHome) RetryOrder();
                else if (inspectOrder)
                {
                    observationElapsed = 0;
                    orderPhase = OrderPhase.Inspecting;
                }
                else
                {
                    OrderReport?.Invoke($"我已经到了{orderPlace}，在这儿等你。");
                    orderPhase = OrderPhase.Waiting;
                }
                return;
            }

            NavigationTarget = orderPath[orderIndex];
            Vector3 delta = Vector3.ProjectOnPlane(NavigationTarget - here, Vector3.up);
            float pace = Personality.WalkingPace(ShadeAt(here));
            // Slow down as we approach turns or the destination, so narrow entrances stay passable.
            float steering = Mathf.Clamp(delta.magnitude * 2.3f, .25f, 1f);
            Vector3 move = delta.normalized * (pace * steering);
            rig.SetAttention(0, 0, dt);
            float lookAhead = Mathf.Min(.34f, delta.magnitude);
            if (!ShadowScoutingRoute.TryStand(here + delta.normalized * lookAhead, capsule, out _)) move = Vector3.zero;
            bool hurryHome = headingHome && delta.sqrMagnitude > 16f &&
                Vector3.ProjectOnPlane(owner.transform.position - here, Vector3.up).sqrMagnitude > 25f;
            Vector3 travelled = TravelForOrder(move, dt, hurryHome);
            if (Vector3.Dot(delta.normalized, travelled) > dt * .15f) orderBlockedTime = 0;
            else orderBlockedTime += dt;
            if (orderBlockedTime > .85f) RetryOrder();
        }

        private Vector3 TravelForOrder(Vector3 movement, float dt, bool sprint = false)
        {
            Vector3 travelled = walker.Move(movement, sprint, dt);
            rig.SetAirborne(!walker.IsGrounded);
            rig.Advance(travelled, dt);
            return travelled;
        }

        private void RetryOrder()
        {
            if (++orderRetries <= 2)
            {
                if (headingHome) PlanReturn();
                else PlanOrder(orderGoal);
            }
            else if (headingHome) FailReturn();
            else FailOutbound();
        }

        private void FailOutbound()
        {
            OrderReport?.Invoke($"去{orderPlace}的路走不通，我先回来。你可以改指门口或附近的地面。");
            ReturnFromOrder(false);
        }

        private void FailReturn()
        {
            ClearOrder();
            orderPhase = OrderPhase.Waiting;
            OrderReport?.Invoke("我暂时找不到回去的路，会留在这里等你。");
        }

        private void Observe(float dt)
        {
            if (observationElapsed == 0 && observationDirection.sqrMagnitude < .01f)
                observationDirection = rig.transform.forward;
            observationElapsed += dt;
            float progress = Mathf.Clamp01(observationElapsed / Personality.ObservationTime);
            float sweep = Mathf.Sin(progress * Mathf.PI * 2) * Personality.ObservationArc * .5f;
            FaceOrder(Quaternion.Euler(0, sweep * .55f, 0) * observationDirection, dt);
            rig.SetAttention(3f + Mathf.Sin(progress * Mathf.PI) * 7f, sweep * .45f, dt);
            if (progress < 1) return;
            Vector3 eye = capsule.transform.position + Vector3.up * 1.68f;
            string sight = "前面能看出去。";
            Vector3 forward = observationDirection.normalized;
            if (Physics.Raycast(eye, forward, out var seen, 5.5f, 1, QueryTriggerInteraction.Ignore) ||
                Physics.Raycast(eye, (forward + Vector3.down * .31f).normalized, out seen, 5.5f, 1, QueryTriggerInteraction.Ignore) &&
                seen.normal.y < .65f)
                sight = LandmarkDescription(seen.collider.transform);
            if (Personality.Curiosity >= 65)
                sight += ShadeAt(eye) > .5f ? "这儿在阴影里。" : "这儿还有光。";
            OrderReport?.Invoke($"我看过{orderPlace}了。{sight}我现在回来。");
            ReturnFromOrder(false);
        }

        private static string LandmarkDescription(Transform hit)
        {
            for (Transform part = hit; part != null; part = part.parent)
            {
                string name = part.name.ToLowerInvariant();
                if (name.Contains("涌泉池") || name.Contains("fountain")) return "前面是涌泉池的石栏。";
                if (name.Contains("百年鼎")) return "前面是百年鼎的青铜鼎身。";
                if (name.Contains("台阶") || name.Contains("stair") || name.Contains("tread")) return "前面有一段台阶。";
                if (name.Contains("入口") || name.Contains("door") || name.Contains("正门")) return "前面有一道门。";
                if (name.Contains("树") || name.Contains("trunk")) return "前面有树。";
                if (name.Contains("柱") || name.Contains("pier") || name.Contains("pillar")) return "前面有一根柱子。";
            }
            return "前面有遮挡。";
        }

        private void FaceOrder(Vector3 direction, float dt)
        {
            if (direction.x * direction.x + direction.z * direction.z > .0025f)
                rig.Face(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, dt);
        }

        private static float ShadeAt(Vector3 position)
        {
            Light sun = RenderSettings.sun;
            if (sun == null || sun.intensity < .35f) return 1f;
            Vector3 light = -sun.transform.forward;
            return light.y < .15f || Physics.Raycast(position + Vector3.up * .5f, light, 36f,
                1, QueryTriggerInteraction.Ignore) ? 1f : 0f;
        }

        private bool NearOwner() => Reached(capsule.transform.position, owner.transform.position, .75f);

        private static bool AtAuditoriumInterior(Vector3 point) => Mathf.Abs(point.x) < 20f &&
            point.z > -23f && point.z < 16f && point.y < 16f;

        private static bool Reached(Vector3 from, Vector3 to, float radius)
        {
            Vector3 gap = to - from;
            return Mathf.Abs(gap.y) < .35f && gap.x * gap.x + gap.z * gap.z < radius * radius;
        }
    }
}
