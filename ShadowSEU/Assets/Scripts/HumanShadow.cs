using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace ShadowSEU
{
    public sealed class HumanShadow : MonoBehaviour
    {
        private const float ThighLength = .435f;
        private const float ShinLength = .445f;
        internal const float WalkStep = .69f;
        private const float Stride = 2f * WalkStep;
        private readonly Limb[] legs = new Limb[2];
        private readonly Limb[] arms = new Limb[2];
        private Transform chest;
        private Transform headRoot;
        internal bool HasAuthoredAnatomy { get; private set; }
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        private float phase;
        private float gaitBlend;
        private bool firstPerson;
        private bool projectionOnly;
        private bool companionRig;
        private bool shadowDetached;
        private bool airborne;
        private float landing;
        private float breath;
        private Vector3 travelAxis = Vector3.forward;
        private float runBlend;
        private float frameSeconds = 1f / 60f;
        private bool moving;
        private bool feetReady;
        private Vector3 previousRoot;
        private bool resting;
        private readonly Vector3[] lastAnkle = new Vector3[2];
        private readonly float[] lastYaw = new float[2];
        private readonly float[] plantedYaw = new float[2];
        private readonly Vector3[] restPoint = new Vector3[2];
        private readonly float[] restYaw = new float[2];
        private int replant = -1;
        private float replantTime;
        private Vector3 stepFrom, stepTo;
        private float yawFrom, yawTo;
        internal int ReplantingFoot => replant;
        private readonly Vector3[] plantedWorld = new Vector3[2];
        private readonly bool[] planted = new bool[2];
        internal bool FootPlanted(int index) => planted[index];
        private readonly Transform[] thumbs = new Transform[2];
        private readonly Transform[,] fingers = new Transform[2, 4];
        private readonly System.Collections.Generic.List<Transform> eyeParts = new System.Collections.Generic.List<Transform>();
        private float blinkClock;
        private float eyesClosed;
        private float smile = .15f;
        private Vector2 attentionAngles;
        private SkinnedCharacter texturedCharacter;
        internal bool HasTexturedCharacter => texturedCharacter != null;

        internal void UpdateExpression(bool conversing, float seconds)
        {
            smile = Mathf.MoveTowards(smile, conversing ? .36f : .15f, 1.2f * seconds);
        }

        internal void SetAttention(float pitch, float yaw, float seconds)
        {
            Vector2 target = new Vector2(pitch, yaw);
            attentionAngles = Vector2.Lerp(attentionAngles, target, 1f - Mathf.Exp(-seconds * 8f));
            if (headRoot != null) headRoot.localRotation = Quaternion.Euler(attentionAngles.x, attentionAngles.y, 0);
            texturedCharacter?.SetAttention(attentionAngles);
        }

        public void SetFirstPerson(bool value)
        {
            firstPerson = value;
            ApplyVisibility();
        }

        public void SetProjectionOnly(bool value)
        {
            projectionOnly = value;
            ApplyVisibility();
        }

        public void SetShadowDetached(bool value)
        {
            shadowDetached = value;
            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            if (texturedCharacter != null)
            {
                texturedCharacter.SetVisibility(projectionOnly, firstPerson, shadowDetached, companionRig);
                return;
            }
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                bool hiddenHead = firstPerson && ((headRoot != null && r.transform.IsChildOf(headRoot)) ||
                    r.name == "Head" || r.name == "Jaw" || r.name == "Nose" || r.name == "Ear" || r.name == "Neck" || r.name == "Hair");
                // A hidden first-person head must not become visible when its shadow leaves.
                r.enabled = projectionOnly || !hiddenHead || !shadowDetached;
                r.shadowCastingMode = companionRig ? ShadowCastingMode.Off : projectionOnly ? ShadowCastingMode.ShadowsOnly :
                    shadowDetached ? ShadowCastingMode.Off : hiddenHead ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }

        // Transfer the actual stride and planted feet so separation starts with the same silhouette.
        public void CopyPoseFrom(HumanShadow source)
        {
            phase = source.phase; gaitBlend = source.gaitBlend; runBlend = source.runBlend;
            airborne = source.airborne; landing = source.landing; breath = source.breath;
            travelAxis = source.travelAxis; moving = source.moving; feetReady = source.feetReady;
            resting = source.resting; replant = source.replant; replantTime = source.replantTime;
            stepFrom = source.stepFrom; stepTo = source.stepTo;
            yawFrom = source.yawFrom; yawTo = source.yawTo;
            for (int i = 0; i < 2; i++)
            {
                lastAnkle[i] = source.lastAnkle[i]; lastYaw[i] = source.lastYaw[i];
                plantedWorld[i] = source.plantedWorld[i]; plantedYaw[i] = source.plantedYaw[i];
                planted[i] = source.planted[i]; restPoint[i] = source.restPoint[i]; restYaw[i] = source.restYaw[i];
            }
            previousRoot = transform.position; frameSeconds = 0;
            Pose(phase, gaitBlend);
        }

        public void SetAirborne(bool value)
        {
            if (airborne != value) planted[0] = planted[1] = false;
            if (airborne && !value) landing = 1f;
            airborne = value;
        }

        public void SetShadowMaterial(Material material)
        {
            if (texturedCharacter != null)
            {
                texturedCharacter.SetMaterial(material);
                return;
            }
            foreach (var r in GetComponentsInChildren<Renderer>()) r.sharedMaterial = material;
        }

        public void ResetFootContacts()
        {
            planted[0] = planted[1] = false;
            feetReady = resting = moving = false; replant = -1;
            previousRoot = transform.position;
            gaitBlend = runBlend = 0; landing = 0; phase = 0;
        }

        public void Face(float yaw, float seconds)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, yaw, 0),
                1f - Mathf.Exp(-seconds * 15f));
        }

        public float CameraLift { get; private set; }
        public float CameraSway { get; private set; }
        public float CameraRoll { get; private set; }

        public void Initialize(bool shadowsOnly, bool companion = false)
        {
            projectionOnly = shadowsOnly;
            companionRig = companion;
            chest = new GameObject("Torso rig").transform;
            chest.SetParent(transform, false);
            texturedCharacter = SkinnedCharacter.TryLoad(transform, companion);
            if (texturedCharacter != null)
            {
                ApplyVisibility();
                Pose(0f, 0f);
                previousRoot = transform.position;
                return;
            }
            var cloth = companion ? Palette(.17f, .22f, .34f) : Palette(.38f, .50f, .55f);
            var trousers = companion ? Palette(.11f, .13f, .22f) : Palette(.18f, .22f, .27f);
            var skin = companion ? Palette(.53f, .52f, .66f) : Palette(.72f, .53f, .42f);
            var shoes = Palette(.13f, .15f, .19f);
            var hair = companion ? Palette(.19f, .20f, .32f) : Palette(.10f, .07f, .06f);
            var trim = companion ? Palette(.38f, .60f, .69f) : Palette(.82f, .84f, .80f);
            var torso = Part("Torso", chest, cloth, shadowsOnly, Vector3.zero, Vector3.one);
            SetMesh(torso, AnatomyGeometry.Shirt());
            for (int side = -1; side <= 1; side += 2)
            {
                var collar = Part("Collar facing", chest, trim, shadowsOnly,
                    Vector3.zero, Vector3.one);
                SetMesh(collar, CharacterDetails.Collar(side));
            }
            Part(companion ? "Pendant" : "Shirt button", chest, trim, shadowsOnly,
                new Vector3(0, 1.349f, .123f), new Vector3(companion ? .025f : .012f, .020f, .012f));
            SetMesh(Part("Trouser hips", chest, trousers, shadowsOnly, Vector3.zero, Vector3.one), AnatomyGeometry.Pelvis());
            HasAuthoredAnatomy = AuthoredHumanParts.Available;
            if (HasAuthoredAnatomy)
            {
                headRoot = Part("Head", chest, skin, shadowsOnly, Vector3.zero, Vector3.one);
                SetMesh(headRoot, AuthoredHumanParts.CreateMesh("Head"));
                SetMesh(Part("Hair",headRoot,hair,shadowsOnly,Vector3.zero,Vector3.one),AuthoredHumanParts.CreateMesh("Hair"));
                SetMesh(Part("Swept fringe", headRoot, hair, shadowsOnly, Vector3.zero, Vector3.one), CharacterDetails.Fringe(companion));
                var white = Palette(.81f, .82f, .78f);
                var iris = companion ? Palette(.10f, .24f, .34f) : Palette(.12f, .075f, .05f);
                var pupil = Palette(.07f, .08f, .11f);
                for(int i=0;i<2;i++)
                {
                    float side = i == 0 ? -1 : 1;
                    var eye = new GameObject("Blinking eye").transform;
                    eye.SetParent(headRoot, false);
                    eye.localPosition = new Vector3(side * .03262f, 1.66147f, .10551f);
                    eyeParts.Add(eye);
                    Part("Eye", eye, white, shadowsOnly, Vector3.zero, new Vector3(.035f,.027f,.036f));
                    Part("Iris", eye, iris, shadowsOnly, new Vector3(0, 0, .018f), new Vector3(.015f,.018f,.004f));
                    Part("Pupil", eye, pupil, shadowsOnly, new Vector3(0, 0, .0201f), new Vector3(.007f,.010f,.003f));
                    Part("Eye highlight", eye, white, shadowsOnly, new Vector3(-.002f, .003f, .0217f), new Vector3(.003f, .003f, .0017f));
                    var eyebrow = Part("Eyebrow", headRoot, hair, shadowsOnly,
                        new Vector3(side * .034f, 1.684f, .1125f), new Vector3(.030f, .005f, .010f));
                    eyebrow.localRotation = Quaternion.Euler(0, -side * 19f, side * 7f);
                }
            }
            else
            {
                SetMesh(Part("Neck", chest, skin, shadowsOnly, Vector3.zero, Vector3.one), AnatomyGeometry.Neck());
                SetMesh(Part("Head", chest, skin, shadowsOnly, Vector3.zero, Vector3.one), AnatomyGeometry.Head());
                SetMesh(Part("Hair", chest, hair, shadowsOnly, Vector3.zero, Vector3.one), AnatomyGeometry.Hair());
                Part("Nose", chest, skin, shadowsOnly, new Vector3(0, 1.657f, .087f),
                    new Vector3(.035f, .052f, .049f));
            }
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                if(!HasAuthoredAnatomy) Part("Ear", chest, skin, shadowsOnly, new Vector3(side * .083f, 1.661f, .011f),
                    new Vector3(.033f, .059f, .035f));
                legs[i] = CreateLimb("Leg", trousers, shoes, shadowsOnly);
                arms[i] = CreateLimb("Arm", cloth, skin, shadowsOnly);
                if(HasAuthoredAnatomy)SetMesh(arms[i].End,AuthoredHumanParts.CreateMesh(i==0?"HandLeft":"HandRight"));
            }
            // Separate fingers and thumbs retain a readable human silhouette in grazing light.
            for (int i = 0; i < 2; i++)
            {
                if(HasAuthoredAnatomy)continue;
                thumbs[i] = Part("Thumb", arms[i].End, skin, shadowsOnly,
                    new Vector3(i == 0 ? .44f : -.44f, -.02f, .12f), new Vector3(.29f, .48f, .4f));
                thumbs[i].localRotation = Quaternion.Euler(0, 0, i == 0 ? -32 : 32);
                for (int f = 0; f < 4; f++)
                    fingers[i,f] = Part("Finger", arms[i].End, skin, shadowsOnly,
                        new Vector3((f - 1.5f) * .205f, -.52f, .02f),
                        new Vector3(.19f, f == 0 || f == 3 ? .48f : .59f, .52f));
            }
            Pose(0f, 0f);
            previousRoot = transform.position;
        }

        public void Advance(Vector3 displacement, float seconds)
        {
            blinkClock = Mathf.Repeat(blinkClock + seconds, 4.15f);
            float eyelid = Mathf.Lerp(.08f, 1f, Mathf.Clamp01(Mathf.Abs(blinkClock - 3.88f) / .095f));
            eyesClosed = 1f - eyelid;
            foreach (var eye in eyeParts) eye.localScale = new Vector3(1, eyelid, 1);
            if ((transform.position - previousRoot).sqrMagnitude > 2.25f) ResetFootContacts();
            previousRoot = transform.position;
            frameSeconds = Mathf.Clamp(seconds, 0, .1f);
            landing = Mathf.MoveTowards(landing, 0, seconds * 6);
            breath += seconds * 1.6f;
            displacement.y = 0;
            float distance = displacement.magnitude;
            float speed = seconds > 0 ? distance / seconds : 0;
            moving = speed > .08f;
            if (moving || airborne) { resting = false; replant = -1; }
            runBlend = Mathf.MoveTowards(runBlend, Mathf.InverseLerp(HallWalker.WalkSpeed, HallWalker.RunSpeed, speed), seconds * 4f);
            float targetBlend = Mathf.Clamp01(speed / 1.35f);
            gaitBlend = Mathf.MoveTowards(gaitBlend, targetBlend, seconds * 7f);
            if (distance > .0001f)
            {
                phase = Mathf.Repeat(phase + Mathf.Min(distance / (Stride + runBlend * .30f), seconds * 3.6f), 1f);
                Quaternion facing = firstPerson ? transform.rotation : Quaternion.LookRotation(displacement);
                transform.rotation = Quaternion.Slerp(transform.rotation, facing, 1f - Mathf.Exp(-seconds * 17f));
            }
            if (distance > .0001f)
                travelAxis = Vector3.Slerp(travelAxis, transform.InverseTransformDirection(displacement).normalized,
                    1f - Mathf.Exp(-19f * seconds)).normalized;
            Pose(phase, gaitBlend);
        }

        private void Pose(float cycle, float blend)
        {
            float wave = cycle * 2f * Mathf.PI;
            float hipsLift = (airborne ? 0 : Mathf.Cos(wave * 2f - .4f) * .027f * blend)
                - blend * (.024f + runBlend * .045f) - landing * .045f + Mathf.Sin(breath) * .0025f * (1f - blend);
            float weightShift = Mathf.Sin(wave - .28f) * blend;
            chest.localPosition = new Vector3(weightShift * .034f, hipsLift, .018f * blend);
            chest.localRotation = Quaternion.Euler((2.5f + runBlend * 7f) * blend, Mathf.Sin(wave + .3f) * 8f * blend, weightShift * -3.7f);
            texturedCharacter?.UpdateTorso(chest.localPosition, chest.localRotation, eyesClosed, smile);
            CameraLift = (airborne ? 0 : Mathf.Cos(wave * 2f) * .037f * blend) - landing * .07f;
            CameraSway = Mathf.Sin(wave) * .025f * blend;
            CameraRoll = Mathf.Sin(wave) * .58f * blend;

            bool useRest = !airborne && !moving && blend < .35f && transform.lossyScale.y > .95f;
            if (useRest) UpdateRestFeet();
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float step = Mathf.Repeat(cycle + i * .5f, 1f);
                Vector2 foot = Foot(step) * (airborne ? 0f : blend);
                if (airborne) foot = new Vector2(i == 0 ? .10f : -.08f, .12f);
                foot.x *= 1f + runBlend * .30f / Stride;
                foot.y *= 1f + runBlend * .6f;
                // Standing uses nearly straight knees; walking retains room
                // for the pelvis drop and the planted foot behind the body.
                var hip = new Vector3(side * .105f + weightShift * .024f,
                    .922f + hipsLift + (1f - blend) * .02f, side * weightShift * .025f);
                var ankle = new Vector3(side * .122f, .105f + foot.y, 0) +
                    (airborne ? Vector3.forward : travelAxis) * foot.x;
                // Hold the support foot in world space until toe-off. Rotation,
                // strafing and sprinting then move the body over a planted sole.
                bool supporting = !airborne && blend > .35f && step >= .43f && transform.lossyScale.y > .95f;
                Vector3 candidate = transform.TransformPoint(ankle);
                float worldFootYaw = transform.eulerAngles.y;
                if (supporting)
                {
                    if (!planted[i] || (plantedWorld[i] - candidate).sqrMagnitude > .36f ||
                        Mathf.Abs(plantedWorld[i].y - candidate.y) > .4f)
                    {
                        plantedWorld[i] = candidate;
                        plantedYaw[i] = transform.eulerAngles.y;
                    }
                    ankle = transform.InverseTransformPoint(plantedWorld[i]);
                    worldFootYaw = plantedYaw[i];
                }
                if (useRest)
                {
                    ankle = transform.InverseTransformPoint(restPoint[i]);
                    ankle.y = .105f + (replant == i ? Mathf.Sin(replantTime * Mathf.PI) * .045f : 0);
                    worldFootYaw = restYaw[i];
                    supporting = replant != i;
                    foot = Vector2.zero;
                }
                planted[i] = supporting;
                Quaternion sole = Quaternion.identity;
                if (!airborne && transform.lossyScale.y > .95f)
                {
                    Vector3 soleWorld = transform.TransformPoint(new Vector3(ankle.x, 0, ankle.z + .05f));
                    if (Physics.Raycast(soleWorld + Vector3.up * .42f, Vector3.down, out var contact,
                        .8f, 1, QueryTriggerInteraction.Ignore) && contact.normal.y > .65f)
                    {
                        float level = transform.InverseTransformPoint(contact.point).y;
                        ankle.y += Mathf.Clamp(level, -.22f, .30f);
                        sole = Quaternion.FromToRotation(Vector3.up,
                            transform.InverseTransformDirection(contact.normal));
                    }
                }
                Vector3 axis = ankle - hip;
                float distance = Mathf.Min(axis.magnitude, ThighLength + ShinLength - .003f);
                Vector3 direction = axis.normalized;
                ankle = hip + direction * distance;
                float along = (ThighLength * ThighLength - ShinLength * ShinLength + distance * distance)
                    / (2f * distance);
                float forward = Mathf.Sqrt(Mathf.Max(0, ThighLength * ThighLength - along * along));
                Vector3 knee = hip + direction * along +
                    Vector3.ProjectOnPlane(Vector3.forward, direction).normalized * forward;
                Quaternion footYaw = Quaternion.Euler(0, Mathf.DeltaAngle(transform.eulerAngles.y, worldFootYaw), 0);
                float toe = !airborne && !useRest ? (Mathf.Sin(step * Mathf.PI * 2f + .18f) * -11f) * blend : 0f;
                Quaternion shoeRotation = sole * footYaw * Quaternion.Euler(toe, 0, 0);
                lastAnkle[i] = transform.TransformPoint(ankle);
                lastYaw[i] = worldFootYaw;

                float armPhase = step * Mathf.PI * 2f - .14f;
                float swing = airborne ? -.58f : Mathf.Cos(armPhase) * (.38f + runBlend * .32f) * blend;
                float forearmSwing = Mathf.Cos(armPhase - .38f) * (.29f + runBlend * .20f) * blend;
                var shoulder = new Vector3(side * (.174f + .012f * blend), 1.408f + hipsLift, side * weightShift * -.023f);
                var elbow = shoulder + new Vector3(side * .027f, -.276f * Mathf.Cos(swing), Mathf.Sin(swing) * .276f);
                var wrist = elbow + new Vector3(-side * .018f, -.246f + (runBlend * .09f + Mathf.Max(0,forearmSwing) * .031f) * blend,
                    Mathf.Sin(forearmSwing + .13f + runBlend * .36f) * .241f);
                if (texturedCharacter != null)
                {
                    // Use the authored proportions for a relaxed stance and blend toward the contact pose when moving.
                    float motion = airborne ? 1f : .22f + .78f * blend;
                    Vector3 thigh = Vector3.Slerp(Vector3.down, (knee - hip).normalized, motion);
                    Vector3 shin = Vector3.Slerp(Vector3.down, (ankle - knee).normalized, motion);
                    Vector3 upperArm = elbow - shoulder + Vector3.right * (side * .042f);
                    Vector3 forearm = wrist - elbow + Vector3.right * (side * .026f);
                    texturedCharacter.UpdateLimbs(i, thigh, shin, shoeRotation, upperArm, forearm);
                    continue;
                }
                legs[i].Surface.Pose(hip, knee, ankle);
                var shoe = legs[i].End;
                shoe.localPosition = ankle + footYaw * new Vector3(0, -.052f, .064f);
                shoe.localRotation = shoeRotation;
                shoe.localScale = new Vector3(.125f, .097f, .259f);
                arms[i].Surface.Pose(shoulder, elbow, wrist);
                var hand = arms[i].End;
                hand.localPosition = wrist + new Vector3(0, -.05f, .012f);
                hand.localRotation = Quaternion.Euler(swing * Mathf.Rad2Deg, HasAuthoredAnatomy ? -side * 70f : 0, -side * 7f);
                hand.localScale = new Vector3(.078f, .095f, .041f);
            }
            feetReady = true;
        }

        // Replant one foot at a time while turning or settling after a stop.
        // The other support foot retains its world position and orientation.
        private void UpdateRestFeet()
        {
            if (!resting)
            {
                for (int i = 0; i < 2; i++)
                {
                    restPoint[i] = feetReady ? lastAnkle[i] : transform.TransformPoint(new Vector3(i == 0 ? -.122f : .122f, .105f, 0));
                    restYaw[i] = feetReady ? lastYaw[i] : transform.eulerAngles.y;
                }
                resting = true; replant = -1;
            }
            if (replant < 0)
            {
                float worst = 0;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 target = transform.TransformPoint(new Vector3(i == 0 ? -.122f : .122f, .105f, 0));
                    Vector3 gap = target - restPoint[i]; gap.y = 0;
                    float turn = Mathf.Abs(Mathf.DeltaAngle(restYaw[i], transform.eulerAngles.y));
                    float error = gap.magnitude + turn * .0015f;
                    if ((gap.magnitude > .045f || turn > 28f) && error > worst)
                    { worst = error; replant = i; stepTo = target; }
                }
                if (replant >= 0)
                {
                    stepFrom = restPoint[replant]; yawFrom = restYaw[replant];
                    yawTo = transform.eulerAngles.y; replantTime = 0;
                }
            }
            if (replant >= 0)
            {
                replantTime = Mathf.Min(1, replantTime + frameSeconds / .22f);
                float t = Mathf.SmoothStep(0, 1, replantTime);
                restPoint[replant] = Vector3.Lerp(stepFrom, stepTo, t);
                restYaw[replant] = Mathf.LerpAngle(yawFrom, yawTo, t);
                if (replantTime >= 1) replant = -1;
            }
        }

        private static Vector2 Foot(float step)
        {
            const float swing = .43f;
            if (step < swing)
            {
                float t = step / swing;
                return new Vector2(Mathf.SmoothStep(-.373f, .373f, t), Mathf.Sin(t * Mathf.PI) * .14f);
            }
            return new Vector2(Mathf.Lerp(.373f, -.373f, (step - swing) / (1f - swing)), 0f);
        }

        private Limb CreateLimb(string label, Material fabric, Material end, bool shadowsOnly)
        {
            var limb = new Limb
            {
                Surface = new AnatomicalLimb(transform, label, fabric, shadowsOnly, label == "Arm"),
                End = Part(label + " end", transform, end, shadowsOnly, Vector3.zero, Vector3.one)
            };
            ownedMeshes.Add(limb.Surface.Mesh);
            if (label == "Leg") SetMesh(limb.End, AnatomyGeometry.Shoe());
            return limb;
        }

        private void SetMesh(Transform part, Mesh mesh)
        {
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            ownedMeshes.Add(mesh);
        }

        private void OnDestroy()
        {
            texturedCharacter?.Dispose();
            foreach (var mesh in ownedMeshes) if (mesh != null) Destroy(mesh);
            foreach (var material in ownedMaterials) if (material != null) Destroy(material);
        }

        private readonly System.Collections.Generic.List<Material> ownedMaterials = new System.Collections.Generic.List<Material>();

        private Material Palette(float r, float g, float b)
        {
            var material = Auditorium.MakeMaterial(r, g, b);
            ownedMaterials.Add(material);
            return material;
        }

        private static Transform Part(string label, Transform parent, Material material, bool shadowsOnly,
            Vector3 position, Vector3 scale)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.name = label;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Collider>().enabled = false;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.receiveShadows = true;
            renderer.shadowCastingMode = shadowsOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            return part.transform;
        }

        private sealed class Limb
        {
            public AnatomicalLimb Surface;
            public Transform End;
        }
    }
}
