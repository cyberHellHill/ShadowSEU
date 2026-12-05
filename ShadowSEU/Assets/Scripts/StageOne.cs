using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    public sealed class StageOne : MonoBehaviour
    {
        private CharacterController player;
        private HallWalker walker;
        private Camera view;
        private HumanShadow human;
        private ShadowCompanion companion;
        private Light sun;
        private Light characterFill;
        private ShadowChat chat;
        private CampusVisits visits;
        private Auditorium auditorium;
        private bool showExterior;
        private bool walkableExterior;
        private float yaw;
        private float pitch = 4.5f;
        private bool mouseLooking;
        private float sunAngle = 35f;
        private float verticalVelocity;
        private Material auditoriumText;

        private void Awake()
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 85f;
            QualitySettings.shadowCascade4Split = new Vector3(.06f, .18f, .45f);
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = 4;
            QualitySettings.antiAliasing = 4;
            QualitySettings.pixelLightCount = Mathf.Max(8, QualitySettings.pixelLightCount);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.40f, .43f, .45f);
            RenderSettings.skybox = null;

            var hall = new GameObject("Auditorium blockout");
            auditorium = hall.AddComponent<Auditorium>();
            walkableExterior = auditorium.TryCreateImported();
            if (!walkableExterior)
                auditorium.Create();

            var avatar = new GameObject("Player");
            avatar.transform.position = StartPosition();
            if (walkableExterior)
                avatar.layer = HallWalker.PlayerLayer;
            player = avatar.AddComponent<CharacterController>();
            player.center = new Vector3(0, 0.94f, 0);
            player.height = 1.8f;
            player.radius = 0.27f;
            player.stepOffset = walkableExterior ? 0.36f : 0.3f;
            if (walkableExterior)
            {
                player.skinWidth = .04f;
                player.minMoveDistance = 0f;
                walker = new HallWalker(player);
            }

            var silhouette = new GameObject("Human shadow rig");
            silhouette.transform.SetParent(avatar.transform, false);
            human = silhouette.AddComponent<HumanShadow>();
            human.Initialize(false);
            human.SetFirstPerson(walkableExterior);
            companion = gameObject.AddComponent<ShadowCompanion>();
            companion.Initialize(player, human);
            foreach (var door in hall.GetComponentsInChildren<AuditoriumGalleryDoor>())
                door.Track(player, companion.Actor);

            var cameraObject = new GameObject("Auditorium camera");
            cameraObject.tag = "MainCamera";
            view = cameraObject.AddComponent<Camera>();
            view.orthographic = !walkableExterior;
            view.fieldOfView = 65f;
            view.farClipPlane = 800f;
            view.nearClipPlane = 0.05f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.51f, .73f, .88f);

            sun = new GameObject("Adjustable sunlight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .97f, .89f);
            sun.intensity = 1.48f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sun.shadowBias = 0.016f;
            sun.shadowNormalBias = 0.028f;
            sun.shadowResolution = LightShadowResolution.VeryHigh;
            RenderSettings.sun = sun;
            characterFill = new GameObject("Character fill light").AddComponent<Light>();
            characterFill.transform.SetParent(transform);
            characterFill.type = LightType.Directional;
            characterFill.color = new Color(.77f, .86f, 1f);
            characterFill.intensity = .52f;
            characterFill.cullingMask = 1 << HallWalker.PlayerLayer;
            characterFill.renderMode = LightRenderMode.ForcePixel;
            if (walkableExterior)
            {
                hall.AddComponent<FountainWater>().Initialize(view);
                LightInterior();
                if (!CampusReconstruction.Ready) AddReferenceSigns();
            }
            UpdateSun();
            if (walkableExterior) pitch = 1.5f;
            PositionCamera();
            chat = gameObject.AddComponent<ShadowChat>();
            chat.SetDialogue(System.Environment.GetEnvironmentVariable("SSEU_LIVE_DIALOGUE") != "0"
                ? (IShadowDialogue)new DeepSeekShadowDialogue() : new LocalShadowPreview());
            chat.FreeLook = walkableExterior;
            if (CampusReconstruction.Ready)
            {
                visits = new CampusVisits(transform);
                companion.StreetPoints = visits.StreetPoints;
            }
            if (walkableExterior) chat.InitializeOrders(companion, view, visits);
            if (walkableExterior)
                chat.TourHint = RouteHint(player.transform.position);
        }

        private void Update()
        {
            Vector3 movement = Vector3.zero;
            if (!walkableExterior && !chat.BlocksMovement && Input.GetKeyDown(KeyCode.V))
            {
                showExterior = !showExterior;
                auditorium.Exterior.SetActive(showExterior);
                human.gameObject.SetActive(!showExterior);
            }
            if (!chat.BlocksMovement && !showExterior)
            {
                if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
                {
                    companion.Toggle();
                    if (companion.Detached && !shadowIntroduced)
                    {
                        shadowIntroduced = true;
                        chat.ShowEncounter("夏天的树荫正好。走吧，我想看看今天的校园。");
                    }
                }
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) movement.z++;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) movement.z--;
                if (Input.GetKey(KeyCode.D) || (!walkableExterior && Input.GetKey(KeyCode.RightArrow))) movement.x++;
                if (Input.GetKey(KeyCode.A) || (!walkableExterior && Input.GetKey(KeyCode.LeftArrow))) movement.x--;
                if (walkableExterior)
                {
                    UpdateLook();
                    bool fountainView = Input.GetKeyDown(KeyCode.P);
                    bool avenueView = Input.GetKeyDown(KeyCode.L);
                    if (visits != null && Input.GetKeyDown(KeyCode.F) &&
                        visits.Switch(player.transform.position, Quaternion.Euler(pitch, yaw, 0) * Vector3.forward,
                            out Vector3 doorway, out float doorwayYaw))
                    {
                        ResetPosition(doorway, 0f, doorwayYaw, true);
                        movement = Vector3.zero;
                    }
                    else if (visits != null && Input.GetKeyDown(KeyCode.M))
                        ResetPosition(SummerCampus.MemorialEntrance, -4.5f);
                    else if (CampusReconstruction.Ready && Input.GetKeyDown(KeyCode.G))
                        ResetPosition(SummerCampus.ToWorld(SummerCampus.GateStart), -7f);
                    else if (CampusReconstruction.Ready && Input.GetKeyDown(KeyCode.J))
                        ResetPosition(SummerCampus.ToWorld(SummerCampus.GardenStart), 1.5f, 90f);
                    else if (CampusReconstruction.Ready && Input.GetKeyDown(KeyCode.K))
                        ResetPosition(SummerCampus.ToWorld(SummerCampus.FrontEngineeringStart), -3f);
                    else if (fountainView || avenueView || Input.GetKeyDown(KeyCode.R))
                        ResetPosition(fountainView ? FountainStart() :
                            avenueView ? AvenueStart() : StartPosition(), 1.5f);
                    movement = Quaternion.Euler(0f, yaw, 0f) * movement;
                }
                movement = movement.normalized;


                float turn = 0;
                if (Input.GetKey(KeyCode.Q)) turn--;
                if (Input.GetKey(KeyCode.E)) turn++;
                sunAngle = Mathf.Repeat(sunAngle + turn * 70f * Time.deltaTime, 360f);
                UpdateSun();
            }

            bool sprint = !chat.BlocksMovement && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
            bool jump = !chat.BlocksMovement && !showExterior && Input.GetKeyDown(KeyCode.Space);
            float dt = Time.deltaTime;
            if (walkableExterior)
            {
                if (chat.BlocksMovement)
                {
                    EndMouseLook();
                    walker.StopImmediately();
                }
                Vector3 travelled = walker.Move(movement, sprint, dt, jump);
                if (player.transform.position.y < -4f)
                {
                    ResetPosition(StartPosition(), 1.5f);
                    travelled = Vector3.zero;
                }
                human.SetAirborne(!walker.IsGrounded);
                human.Face(yaw, dt);
                human.Advance(travelled, dt);
                companion.Tick(dt, chat.BlocksMovement);
                chat.TourHint = visits?.Prompt(player.transform.position, view.transform.forward) ?? RouteHint(player.transform.position);
                UpdateWorldContext(travelled, dt);
                return;
            }

            Vector3 current = player.transform.position;
            Vector3 next = current + movement * ((sprint ? 6f : 4f) * dt);
            next.x = Mathf.Clamp(next.x, -10.3f, 10.3f);
            next.z = Mathf.Clamp(next.z, Auditorium.Front, Auditorium.Back);
            if (jump && player.isGrounded) verticalVelocity = Mathf.Sqrt(2f * 14f * .88f);
            else verticalVelocity = player.isGrounded && verticalVelocity <= 0 ? -2f : verticalVelocity - 14f * dt;
            next.y += verticalVelocity * dt;
            player.Move(next - current);
            human.SetAirborne(!player.isGrounded);
            human.Advance(player.transform.position - current, dt);
            companion.Tick(dt, chat.BlocksMovement);
            UpdateWorldContext(player.transform.position - current, dt);
        }

        private void UpdateWorldContext(Vector3 travelled, float dt)
        {
            Vector3 p = player.transform.position;
            float poolZ = CampusReconstruction.Ready ? SummerCampus.ToWorldZ(SummerCampus.PoolZ) : FountainWater.OriginalPoolZ;
            int area = p.z < poolZ - 18f ? 0 : p.z < poolZ + 18f ? 1 : p.z < -23 ? 2 : p.y > 6.5f ? 5 : p.z < -17 ? 3 : 4;
            if (CampusReconstruction.Ready)
            {
                Vector3 site = SummerCampus.ToPlan(p);
                if (AtSouthGate(site)) area = 8;
                else if (ByFrontEngineering(site)) area = 10;
                else if (ByMengfang(site)) area = 6;
                else if (ByZhongda(site)) area = 7;
                else if (Mathf.Abs(site.x) > 60 || p.z > 42) area = 9;
            }
            travelled.y = 0;
            string location = visits?.CurrentLocation(p);
            if (CampusReconstruction.Ready && InMemorial(p)) location = "吴健雄纪念馆";
            chat.WorldContext = new ShadowWorldContext { area = area, detached = companion.Detached,
                grounded = player.isGrounded, speed = dt > 0 ? travelled.magnitude / dt : 0, sun_angle = sunAngle,
                location = location };
        }

        private void LateUpdate()
        {
            PositionCamera();
        }

        private bool shadowIntroduced;
        private float dialogueFraming;

        private static Vector3 AvenueStart()
        {
            return CampusReconstruction.Ready ? SummerCampus.ToWorld(SummerCampus.AvenueStart) : new Vector3(0, .04f, -155.7f);
        }

        private static Vector3 FountainStart()
        {
            return CampusReconstruction.Ready ? SummerCampus.ToWorld(new Vector3(SummerCampus.AxisX, .12f, SummerCampus.PoolZ - 19f))
                : new Vector3(1.2f, .12f, -101.3f);
        }

        private Vector3 StartPosition()
        {
            return new Vector3(0, 0.04f, walkableExterior ? -38f : -10f);
        }

        private void UpdateLook()
        {
            if (Input.GetKey(KeyCode.LeftArrow)) yaw -= 95f * Time.deltaTime;
            if (Input.GetKey(KeyCode.RightArrow)) yaw += 95f * Time.deltaTime;

            if (Input.GetMouseButtonDown(1) && Application.isFocused)
            {
                mouseLooking = true;
                Cursor.lockState = CursorLockMode.Locked;
                return;
            }
            if (!mouseLooking)
                return;
            if (!Input.GetMouseButton(1) || Input.GetKeyDown(KeyCode.Escape) ||
                Cursor.lockState != CursorLockMode.Locked)
            {
                EndMouseLook();
                return;
            }

            const float sensitivity = 1.8f;
            yaw = Mathf.Repeat(yaw + Input.GetAxisRaw("Mouse X") * sensitivity, 360f);
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, -78f, 87f);
        }

        private void EndMouseLook()
        {
            if (!mouseLooking)
                return;
            mouseLooking = false;
            Cursor.lockState = CursorLockMode.None;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                EndMouseLook();
        }

        private void ResetPosition(Vector3 position, float startingPitch, float startingYaw = 0f, bool throughDoor = false)
        {
            if (!throughDoor) visits?.ClearRoom();
            player.enabled = false;
            player.transform.position = position;
            player.enabled = true;
            walker.Reset();
            human.ResetFootContacts();
            if (throughDoor) companion.MoveWithPlayer();
            else companion.RecallImmediately();
            yaw = startingYaw;
            pitch = startingPitch;
            PositionCamera();
        }

        private static bool InMemorial(Vector3 point)
        {
            Vector3 local = point - SummerCampus.MemorialCenter;
            return Mathf.Abs(local.x) < 13 && local.z > -14 && local.z < 8 && point.y < 13;
        }

        private static string RouteHint(Vector3 p)
        {
            if (CampusReconstruction.Ready)
            {
                if (InMemorial(p)) return p.y > 6.7f ? "吴健雄纪念馆三层 · 生平与足迹" :
                    p.y > 3.35f ? "吴健雄纪念馆二层 · 科学与实验" : "吴健雄纪念馆 · 走上红色石阶，穿过玻璃入口。";
                Vector3 site = SummerCampus.ToPlan(p);
                if (AtSouthGate(site))
                    return "南门。沿中央大道向北，可以到涌泉池与大礼堂。";
                if (ByFrontEngineering(site)) return "前工院。南楼朝樱花步道，沿西侧道路向北可到逸夫建筑馆。";
                if (site.z < -230f && site.z > -276f && site.x > 19f && site.x < 145f)
                    return site.x < 96f ? "中山院。东侧的短连廊接东南院。" : "东南院。西侧的短连廊接中山院。";
                if (ByMengfang(site)) return "孟芳图书馆。南侧柱廊附近可按 F 进入。";
                if (ByZhongda(site)) return "中大院。靠近南侧正门可按 F 进入。";
                if (p.y < 1.6f && p.z > -23.4f && p.z < -16.63f && Mathf.Abs(p.x) < 12.3f)
                    return "门厅。前方三扇小门都通向一楼观众厅，左侧短廊通往二楼。";
                if (p.x < -12.3f && p.x > -18.5f && p.z > -24.05f && p.z < -16.15f && p.y < 6.95f)
                    return "左侧楼梯。走到有窗的平台，再沿转折的石阶上楼。";
                if (p.y < 1.6f && p.z >= -16.63f && p.z < -7f && Mathf.Abs(p.x) < 2.3f)
                    return "一楼观众厅。沿中央过道走向舞台。";
                if (p.y > 6.96f && Mathf.Abs(p.x) > 14.15f && Mathf.Abs(p.x) < 18.45f
                    && p.z > -18.65f && p.z < -3.8f)
                {
                    if (p.x < -15.83f && p.z < -15.42f)
                        return "从楼梯平台转入二楼外围走廊，楼座门在走廊右侧。";
                    if (Mathf.Abs(p.x) > 15.83f) return "沿楼梯上方的短廊走到平台，再转入二楼外围走廊。";
                    if (Mathf.Abs(p.z + 13.05f) > 1.1f) return "沿二楼外围走廊走到带小玻璃窗的门。";
                    return "靠近带小玻璃窗的门，穿门后沿灰色台阶进入楼座。";
                }
            }
            if (p.z < -46f || p.z > -1f || p.x < -3f || p.x > 18.5f)
                return null;
            if (p.z < -22.8f)
                return "沿中线走上石阶，穿过中央正门。";
            if (p.y < 1.4f && p.z < -20.2f)
                return "再往前几步，到木回廊后右转。";
            if (p.y < 6.95f || (p.x > 15.5f && p.z < -4.9f))
                return p.x < 16.25f ? "进门右转，沿木回廊走到右侧楼梯。" : "沿右侧楼梯上二楼。";
            if (p.x > 15.25f)
                return "在楼梯平台左转，走进二楼回廊。";
            if (p.z > -12.85f)
                return "进入回廊后左转，沿回廊走到楼座门洞。";
            if (p.x > 11.65f)
                return "向右穿过门洞，进入楼座。";
            return "已到二楼楼座。停下，面向舞台看看。";
        }

        private static bool AtSouthGate(Vector3 p) => p.z < SummerCampus.GateZ + 13f && Mathf.Abs(p.x - SummerCampus.AxisX) < 23f;
        private static bool ByFrontEngineering(Vector3 p) => p.x > 104 && p.x < 160 && p.z > -234 && p.z < -144;
        private static bool ByMengfang(Vector3 p) => p.z > -140 && p.z < -82 && p.x < -21 && p.x > -90;
        private static bool ByZhongda(Vector3 p) => p.z > -142 && p.z < -80 && p.x > 21 && p.x < 100;

        private void PositionCamera()
        {
            if (walkableExterior)
            {
                var look = Quaternion.Euler(pitch, yaw, 0f);
                Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                Vector3 eye = walker.Eye(right, human.CameraLift, human.CameraSway, Time.deltaTime);
                eye += Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, .24f);
                bool portrait = companion != null && companion.TryGetFacePoint(out var face) && chat != null &&
                    chat.DialogueOpen && (face - eye).sqrMagnitude > .55f && (face - eye).sqrMagnitude < 20f &&
                    !Physics.Linecast(eye, face, 1, QueryTriggerInteraction.Ignore);
                dialogueFraming = Mathf.MoveTowards(dialogueFraming, portrait ? 1f : 0f, Time.deltaTime * 4f);
                if (dialogueFraming > 0 && companion != null && companion.TryGetFacePoint(out var target))
                    look = Quaternion.Slerp(look, Quaternion.LookRotation(target - eye), Mathf.SmoothStep(0, 1, dialogueFraming));
                view.fieldOfView = Mathf.Lerp(65f, 52f, dialogueFraming);
                view.transform.SetPositionAndRotation(eye, look);
                return;
            }

            if (showExterior)
            {
                view.orthographicSize = 13.5f;
                view.transform.position = new Vector3(18f, 13.5f, -44f);
                view.transform.LookAt(new Vector3(0, 4.5f, -1f));
                return;
            }

            view.orthographicSize = 10.6f;
            Vector3 focus = player.transform.position;
            focus.y = 0;
            focus.z = Mathf.Clamp(focus.z + 3f, -3.7f, 5.8f);
            focus.x = Mathf.Clamp(focus.x * 0.5f, -4.7f, 4.7f);
            view.transform.position = focus + new Vector3(0, 19f, -17f);
            view.transform.LookAt(focus);
        }

        private void AddReferenceSigns()
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei" }, 80);
            if (font == null)
                return;

            var banner = new GameObject("Welcome fabric banner", typeof(MeshFilter), typeof(MeshRenderer));
            banner.transform.SetParent(transform, false);
            banner.AddComponent<WelcomeBanner>().Initialize();
            var labelShader = Resources.Load<Shader>("AuditoriumLabel");
            if (labelShader != null)
            {
                font.RequestCharactersInTexture("东南大学2026级新生集训营8月30日", 80);
                auditoriumText = new Material(labelShader) { mainTexture = font.material.mainTexture };
            }
            PlaceText("东南大学", new Vector3(0, 8.04f, 17.945f), 2.65f, font);
            PlaceText("2026级新生集训营", new Vector3(0, 6.83f, 17.945f), 6.65f, font);
            PlaceText("2026年8月30日", new Vector3(0, 5.75f, 17.945f), 2.8f, font);
        }

        private void PlaceText(string content, Vector3 position, float width, Font font)
        {
            var sign = new GameObject(content);
            sign.transform.SetParent(transform);
            sign.transform.position = position;
            var text = sign.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = 80;
            text.characterSize = .10f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(.98f, .94f, .86f);
            text.text = content;
            var renderer = sign.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = auditoriumText != null ? auditoriumText : font.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            float measured = renderer.bounds.size.x;
            if (measured > .01f)
                sign.transform.localScale = Vector3.one * (width / measured);
        }

        private void OnDestroy()
        {
            EndMouseLook();
            visits?.Dispose();
            if (auditoriumText != null)
                Destroy(auditoriumText);
        }

        private void LightInterior()
        {
            if (CampusReconstruction.Ready)
            {
                foreach (float x in new[] { -9f, -4.5f, 0f, 4.5f, 9f })
                    Spot("Entrance ceiling wash", new Vector3(x, 5.26f, -21.0f), new Vector3(x, 2.4f, -18.65f),
                        new Color(1f, .94f, .82f), 1.36f, 113f, 8.8f);
                Spot("West stair approach light", new Vector3(-13.58f, 4.29f, -19.73f), new Vector3(-15.51f, 1.78f, -19.73f),
                    new Color(1f, .95f, .84f), 1.46f, 110f, 6.6f);
                Spot("West stair landing light", new Vector3(-16.15f, 5.65f, -22.35f), new Vector3(-16.91f, 3.0f, -23.4f),
                    new Color(.91f, .94f, 1f), .98f, 110f, 6.3f);
            }
            else
                Spot("Foyer warm wash", new Vector3(0, 5.85f, -20.3f), new Vector3(0, 1.18f, -19.7f),
                    new Color(1f, .9f, .74f), 2.05f, 116f, 14f);
            Spot("Stage cool wash", new Vector3(0, 13f, 9f), new Vector3(0, 6f, 21f),
                new Color(.98f, .95f, .87f), 1.30f, 70f, 28f);
            Spot("House fill", new Vector3(0, 14f, -9f), new Vector3(0, 3f, 1f),
                new Color(1f, .94f, .83f), 2.05f, 115f, 35f);
            Spot("Vault fill", new Vector3(0, 11f, -3f), new Vector3(0, 24f, -3f),
                new Color(1f, .91f, .76f), 2.55f, 115f, 38f);
            if (CampusReconstruction.Ready)
                Spot("Rear house wash", new Vector3(0, 6.45f, -13f), new Vector3(0, 2f, -19f),
                    new Color(1f, .94f, .83f), 1.35f, 115f, 13f);
            foreach (float side in new[] { -1f, 1f })
            {
                for (int bay = 0; bay < 4; bay++)
                {
                    float z = -16f + bay * 10.7f;
                    Spot("Corridor ceiling light", new Vector3(side * 14.4f, 5.7f, z),
                        new Vector3(side * 14.4f, 1.18f, z), new Color(1f, .88f, .69f), 1.25f, 110f, 9.5f);
                }
                foreach (float z in new[] { -1.8f, 5.1f, 13.1f })
                    Spot("Second-floor corridor light", new Vector3(side * 14.45f, 10.55f, z),
                        new Vector3(side * 14.45f, 7.06f, z), new Color(1f, .88f, .72f), 1.35f, 108f, 7.6f);
                Spot("Upper entrance corridor wash", new Vector3(side * 15.48f, 10.29f, -11.4f),
                    new Vector3(side * 14.16f, 8.10f, -13.08f), new Color(1f, .94f, .82f), .91f, 109f, 6.5f);
                foreach (float z in new[] { -10.5f, .25f, 7.25f })
                    Spot("Gallery seat lights", new Vector3(side * 12.66f, 10.6f, z),
                        new Vector3(side * 12.72f, 7.63f, z + 1.1f), new Color(1f, .92f, .80f), 1.10f, 115f, 8f);
                foreach (float z in new[] { 3.5f, 12.7f })
                    Spot("Second-floor room pendant", new Vector3(side * 17.1f, 10.26f, z),
                        new Vector3(side * 17.1f, 7.06f, z), new Color(1f, .92f, .79f), 1.7f, 108f, 6.8f);
                Spot("Gallery amber", new Vector3(side * 15.3f, 8.2f, 4f),
                    new Vector3(side * 17.5f, 5.0f, 6f), new Color(1f, .84f, .62f), 1.18f, 105f, 16f);
                Spot("Gallery upper amber", new Vector3(side * 15.4f, 12.1f, -5f),
                    new Vector3(side * 17.4f, 8.4f, -2f), new Color(1f, .85f, .66f), 1.08f, 105f, 16f);
            }
        }

        private void Spot(string label, Vector3 position, Vector3 target, Color color,
            float intensity, float angle, float range)
        {
            var light = new GameObject(label).AddComponent<Light>();
            light.transform.SetParent(transform);
            light.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * .58f;
            light.renderMode = LightRenderMode.ForcePixel;
            if (label == "House fill" || label == "Stage cool wash")
            {
                light.shadows = LightShadows.Soft;
                light.shadowStrength = .71f;
                light.shadowBias = .032f;
                light.shadowNormalBias = .08f;
            }
        }

        private void UpdateSun()
        {
            sun.transform.rotation = Quaternion.Euler(43f, sunAngle, 0);
            characterFill.transform.rotation = Quaternion.Euler(22f, sunAngle + 180f, 0);
        }

    }
}
