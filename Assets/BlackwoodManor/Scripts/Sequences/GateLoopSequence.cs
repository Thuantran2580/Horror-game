using System;
using System.Collections;
using Blackwood.Core;
using Blackwood.Horror;
using Blackwood.Rendering;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Blackwood.Sequences
{
    /// <summary>
    /// Giai đoạn 0 — "Chiếc bẫy không lối thoát": ngồi trong xe trước cổng dinh thự giữa đêm mưa, giữ W để lái đi.
    /// Lần 1: bóng phụ nữ giữa đường → phanh → tối sầm → tỉnh lại trước cổng.
    /// Lần 2: biển báo đổi thành tên người mất tích, radio phát tiếng khóc → lại về cổng.
    /// Lần 3: động cơ chết máy, cổng sắt tự mở → bước vào sân.
    /// Nhìn quanh bằng chuột; S/Space để phanh. Có thể bỏ qua bằng giữ Esc 1 giây (chỉ khi đã từng xem).
    /// </summary>
    public class GateLoopSequence : MonoBehaviour
    {
        public static GateLoopSequence Instance { get; private set; }

        [Header("Đường đi (z = const, lái về phía tây)")]
        [SerializeField] private Vector3 start = new Vector3(86f, 10f, -18f);
        [SerializeField] private float endX = 46f;
        [SerializeField] private GameObject carModel;
        [SerializeField] private GameObject signModel;
        [SerializeField] private Transform[] gateDoors = new Transform[0];
        [SerializeField] private AudioClip engineLoop, brakeClip, engineDieClip, radioClip, gateClip, stingerClip;

        private Transform car;
        private Transform steerWheel, speedNeedle, rpmNeedle;
        private Light[] headlights;
        private AudioSource engine, radio;
        private float yaw, pitch, speed;
        private bool engineStalled;
        private GameObject[] signs;
        private GameObject carHud;
        private TextMeshPro promptText;
        private TextMeshProUGUI hudSpeedText, hudGearText;
        private Material gaugeMat, engineWarnMat;

        public void Configure(GameObject carPrefab, GameObject sign, Transform[] doors, AudioClip eng, AudioClip brake, AudioClip die, AudioClip radioC, AudioClip gate, AudioClip sting)
        {
            carModel = carPrefab; signModel = sign; gateDoors = doors; engineLoop = eng; brakeClip = brake; engineDieClip = die; radioClip = radioC; gateClip = gate; stingerClip = sting;
        }

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public bool ShouldRun => GameManager.Instance != null && !GameManager.Instance.Has(StoryFlag.GateLoop3);

        public void Run(Action done) => StartCoroutine(Sequence(done));

        private IEnumerator Sequence(Action done)
        {
            GameFlow.Set(FlowState.Intro);
            BuildCar();
            var cam = CutsceneKit.Begin(car.TransformPoint(new Vector3(-0.36f, 1.12f, 0.12f)), car.rotation, 66f, false);
            cam.transform.SetParent(car, true);
            BuildCarHud();
            CutsceneKit.SetFade(1f);
            float oldFog = RenderSettings.fogDensity;
            RenderSettings.fogDensity = 0.035f;
            var fogVol = ThickFog(0.11f);

            for (int loop = 1; loop <= 3; loop++)
            {
                engineStalled = false;
                ResetCar();
                UpdateCockpit();
                yield return CutsceneKit.Fade(0f, 1.6f);
                if (loop == 1) yield return CutsceneKit.Line(T.Get("gate.hint"), 3.2f);
                if (loop == 2) yield return CutsceneKit.Line(T.Get("gate.again"), 2.6f);
                if (loop == 3)
                {
                    yield return Loop3();
                    break;
                }
                yield return Drive(loop);
                GameManager.Instance?.SetFlag(loop == 1 ? StoryFlag.GateLoop1 : StoryFlag.GateLoop2);
            }

            // Bước ra khỏi xe, vào sân
            GameManager.Instance?.SetFlag(StoryFlag.GateLoop3);
            yield return CutsceneKit.Fade(1f, 1.2f);
            RenderSettings.fogDensity = oldFog;
            if (fogVol != null) Destroy(fogVol);
            if (engine != null) engine.Stop();
            if (radio != null) radio.Stop();
            CutsceneKit.End(false);
            if (carHud != null) Destroy(carHud);
            car.gameObject.SetActive(true); // xe để lại trước cổng
            foreach (var l in headlights) if (l != null) l.enabled = false;
            if (signs != null) foreach (var s in signs) if (s != null) Destroy(s);
            CutsceneKit.SetFade(0f);
            done?.Invoke();
        }

        private void BuildCar()
        {
            if (car != null) return;
            car = (carModel != null ? Instantiate(carModel) : GameObject.CreatePrimitive(PrimitiveType.Cube)).transform;
            car.name = "BW_IntroCar";
            foreach (var col in car.GetComponentsInChildren<Collider>()) Destroy(col);
            headlights = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Headlight" + i);
                go.transform.SetParent(car, false);
                go.transform.localPosition = new Vector3(i == 0 ? -0.6f : 0.6f, 0.65f, 2.3f);
                go.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot; l.range = 38f; l.spotAngle = 48f; l.innerSpotAngle = 18f; l.intensity = 22f;
                l.color = new Color(1f, 0.93f, 0.78f); l.shadows = LightShadows.Soft;
                headlights[i] = l;
            }
            BuildCockpit();
            var dash = new GameObject("DashGlow").AddComponent<Light>();
            dash.transform.SetParent(car, false); dash.transform.localPosition = new Vector3(-0.36f, 0.99f, 0.38f);
            dash.type = LightType.Point; dash.range = 0.6f; dash.intensity = 0.015f; dash.color = new Color(0.28f, 0.58f, 0.9f);
            engine = car.gameObject.AddComponent<AudioSource>(); engine.clip = engineLoop; engine.loop = true; engine.spatialBlend = 0f; engine.volume = 0.5f * AudioMix.Sfx;
            radio = car.gameObject.AddComponent<AudioSource>(); radio.loop = true; radio.spatialBlend = 0f; radio.volume = 0f;
        }

        private void BuildCockpit()
        {
            var urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material Mat(Color baseCol, Color em, float smooth)
            {
                var m = new Material(urp);
                m.SetColor("_BaseColor", baseCol);
                m.SetFloat("_Smoothness", smooth);
                if (em.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", em); }
                return m;
            }
            var trimMat = Mat(new Color(0.05f, 0.055f, 0.06f), Color.black, 0.25f);
            var leatherMat = Mat(new Color(0.08f, 0.075f, 0.07f), Color.black, 0.35f);
            gaugeMat = Mat(new Color(0.02f, 0.04f, 0.05f), new Color(0.08f, 0.24f, 0.28f), 0.1f);
            var needleMat = Mat(new Color(0.95f, 0.3f, 0.15f), new Color(1.4f, 0.35f, 0.15f), 0.2f);
            engineWarnMat = Mat(new Color(0.25f, 0.05f, 0.04f), Color.black, 0.2f);

            var cockpit = new GameObject("BW_Cockpit").transform;
            cockpit.SetParent(car, false);

            Transform Part(Transform p, string n, PrimitiveType pt, Vector3 lp, Vector3 lr, Vector3 ls, Material m)
            {
                var g = GameObject.CreatePrimitive(pt); g.name = n;
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(p, false);
                g.transform.localPosition = lp; g.transform.localRotation = Quaternion.Euler(lr); g.transform.localScale = ls;
                var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
                return g.transform;
            }

            // Bảng táp-lô & hốc đồng hồ
            Part(cockpit, "Dashboard", PrimitiveType.Cube, new Vector3(0f, 0.800f, 0.64f), Vector3.zero, new Vector3(1.38f, 0.22f, 0.34f), trimMat);
            Part(cockpit, "BinnacleHood", PrimitiveType.Cube, new Vector3(-0.36f, 0.960f, 0.585f), Vector3.zero, new Vector3(0.32f, 0.095f, 0.22f), trimMat);
            Part(cockpit, "GaugeBezel", PrimitiveType.Cube, new Vector3(-0.36f, 0.958f, 0.470f), Vector3.zero, new Vector3(0.29f, 0.092f, 0.01f), trimMat);

            // Đồng hồ tốc độ & vòng tua
            Part(cockpit, "SpeedoDial", PrimitiveType.Cylinder, new Vector3(-0.305f, 0.958f, 0.462f), new Vector3(90f, 0f, 0f), new Vector3(0.078f, 0.004f, 0.078f), gaugeMat);
            speedNeedle = new GameObject("SpeedNeedle").transform; speedNeedle.SetParent(cockpit, false);
            speedNeedle.localPosition = new Vector3(-0.305f, 0.958f, 0.456f);
            Part(speedNeedle, "Pin", PrimitiveType.Cube, new Vector3(0f, 0.013f, 0f), Vector3.zero, new Vector3(0.004f, 0.032f, 0.003f), needleMat);

            Part(cockpit, "RpmDial", PrimitiveType.Cylinder, new Vector3(-0.415f, 0.958f, 0.462f), new Vector3(90f, 0f, 0f), new Vector3(0.064f, 0.004f, 0.064f), gaugeMat);
            rpmNeedle = new GameObject("RpmNeedle").transform; rpmNeedle.SetParent(cockpit, false);
            rpmNeedle.localPosition = new Vector3(-0.415f, 0.958f, 0.456f);
            Part(rpmNeedle, "Pin", PrimitiveType.Cube, new Vector3(0f, 0.011f, 0f), Vector3.zero, new Vector3(0.0035f, 0.026f, 0.003f), needleMat);

            Part(cockpit, "EngineWarnDot", PrimitiveType.Sphere, new Vector3(-0.36f, 0.992f, 0.460f), Vector3.zero, Vector3.one * 0.012f, engineWarnMat);

            // Vô lăng
            steerWheel = new GameObject("SteeringWheel").transform; steerWheel.SetParent(cockpit, false);
            steerWheel.localPosition = new Vector3(-0.36f, 0.915f, 0.365f);
            steerWheel.localRotation = Quaternion.Euler(22f, 0f, 0f);
            Part(steerWheel, "Column", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.09f), new Vector3(90f, 0f, 0f), new Vector3(0.040f, 0.09f, 0.040f), trimMat);
            Part(steerWheel, "Hub", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.01f), new Vector3(90f, 0f, 0f), new Vector3(0.072f, 0.016f, 0.072f), leatherMat);
            Part(steerWheel, "SpokeL", PrimitiveType.Cube, new Vector3(-0.064f, 0f, 0f), Vector3.zero, new Vector3(0.098f, 0.018f, 0.014f), trimMat);
            Part(steerWheel, "SpokeR", PrimitiveType.Cube, new Vector3(0.064f, 0f, 0f), Vector3.zero, new Vector3(0.098f, 0.018f, 0.014f), trimMat);
            Part(steerWheel, "SpokeB", PrimitiveType.Cube, new Vector3(0f, -0.064f, 0f), Vector3.zero, new Vector3(0.020f, 0.098f, 0.014f), trimMat);
            for (int k = 0; k < 18; k++)
            {
                float a = k * 20f * Mathf.Deg2Rad;
                Part(steerWheel, "Rim" + k, PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a) * 0.140f, Mathf.Sin(a) * 0.140f, 0f),
                    new Vector3(0f, 0f, k * 20f),
                    new Vector3(0.020f, 0.053f, 0.020f), leatherMat);
            }

            // Gương chiếu hậu
            Part(cockpit, "MirrorStem", PrimitiveType.Cube, new Vector3(0f, 1.40f, 0.50f), Vector3.zero, new Vector3(0.018f, 0.08f, 0.018f), trimMat);
            Part(cockpit, "MirrorBody", PrimitiveType.Cube, new Vector3(0f, 1.36f, 0.49f), Vector3.zero, new Vector3(0.16f, 0.042f, 0.018f), trimMat);
        }

        private void BuildCarHud()
        {
            if (carHud != null) Destroy(carHud);
            carHud = UIFactory.Stretch("BW_CarHUD", CutsceneKit.CanvasTransform).gameObject;
            var style = GameManager.Instance != null ? GameManager.Instance.Style : null;

            // Góc phải dưới: công-tơ-mét số + số hộp số
            var spdBox = UIFactory.Panel("SpeedoPanel", carHud.transform, new Color(0.03f, 0.035f, 0.045f, 0.82f),
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-274, 28), new Vector2(-34, 110));
            UIFactory.Panel("Accent", spdBox.transform, new Color(0.55f, 0.12f, 0.12f, 0.9f),
                new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(4, 0));
            hudSpeedText = UIFactory.Text("SpeedVal", spdBox.transform, style, false, 40, new Color(0.92f, 0.90f, 0.86f), TextAlignmentOptions.MidlineRight);
            hudSpeedText.textWrappingMode = TextWrappingModes.NoWrap;
            hudSpeedText.rectTransform.offsetMin = new Vector2(16, 12); hudSpeedText.rectTransform.offsetMax = new Vector2(-102, -10);
            var unit = UIFactory.Text("Unit", spdBox.transform, style, false, 16, new Color(0.65f, 0.64f, 0.60f), TextAlignmentOptions.BottomLeft);
            unit.textWrappingMode = TextWrappingModes.NoWrap;
            unit.text = "km/h"; unit.rectTransform.offsetMin = new Vector2(148, 18); unit.rectTransform.offsetMax = new Vector2(-14, -14);
            hudGearText = UIFactory.Text("Gear", spdBox.transform, style, false, 24, new Color(0.38f, 0.75f, 0.85f), TextAlignmentOptions.TopRight);
            hudGearText.textWrappingMode = TextWrappingModes.NoWrap;
            hudGearText.rectTransform.offsetMin = new Vector2(148, 18); hudGearText.rectTransform.offsetMax = new Vector2(-14, -10);

            // Dưới giữa: hướng dẫn điều khiển xe
            var bar = UIFactory.Panel("ControlsBar", carHud.transform, new Color(0.02f, 0.02f, 0.025f, 0.74f),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-360, 28), new Vector2(360, 72));
            var ctrlTxt = UIFactory.Text("Controls", bar.transform, style, true, 20, new Color(0.84f, 0.82f, 0.78f), TextAlignmentOptions.Center);
            ctrlTxt.text = T.Get("gate.hud_controls");
        }

        private void UpdateCockpit()
        {
            if (speedNeedle != null) speedNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(120f, -120f, Mathf.Clamp01(speed / 15f)));
            if (rpmNeedle != null)
            {
                float targetZ = engineStalled ? 125f : Mathf.Lerp(78f, -55f, Mathf.Clamp01(speed / 13f));
                rpmNeedle.localRotation = Quaternion.Euler(0f, 0f, targetZ);
            }
            if (steerWheel != null)
            {
                float jitter = engineStalled ? 0f : Mathf.Sin(Time.time * 18f) * Mathf.Clamp01(speed / 13f) * 1.4f;
                steerWheel.localRotation = Quaternion.Euler(22f, 0f, -yaw * 0.45f + jitter);
            }
            if (gaugeMat != null)
                gaugeMat.SetColor("_EmissionColor", engineStalled ? Color.black : new Color(0.08f, 0.24f, 0.28f));
            if (engineWarnMat != null)
                engineWarnMat.SetColor("_EmissionColor", engineStalled ? new Color(1.8f, 0.22f, 0.1f) : Color.black);
            if (hudSpeedText != null) hudSpeedText.text = Mathf.RoundToInt(speed * 3.6f).ToString();
            if (hudGearText != null)
            {
                hudGearText.text = engineStalled ? "!" : (speed > 0.4f ? "D" : "N");
                hudGearText.color = engineStalled ? new Color(0.95f, 0.25f, 0.2f) : new Color(0.38f, 0.75f, 0.85f);
            }
        }

        private void ResetCar()
        {
            car.SetPositionAndRotation(start, Quaternion.Euler(0f, -90f, 0f)); // mũi xe hướng tây
            yaw = 0f; pitch = 0f; speed = 0f;
            foreach (var l in headlights) l.enabled = true;
            if (engineLoop != null && !engine.isPlaying) engine.Play();
        }

        private void LookAround()
        {
            var m = Mouse.current;
            if (m != null)
            {
                var d = m.delta.ReadValue() * 0.08f;
                yaw = Mathf.Clamp(yaw + d.x, -75f, 75f);
                pitch = Mathf.Clamp(pitch - d.y, -25f, 25f);
            }
            var cam = CutsceneKit.Camera;
            if (cam != null) cam.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            UpdateCockpit();
        }

        private bool Accel => Keyboard.current != null && Keyboard.current.wKey.isPressed;
        private bool Brake => Keyboard.current != null && (Keyboard.current.sKey.isPressed || Keyboard.current.spaceKey.isPressed);

        /// <summary>Lái tới cuối đường; trả về khi sự kiện của vòng lặp kết thúc.</summary>
        private IEnumerator Drive(int loop)
        {
            GameObject woman = null;
            bool eventFired = false;
            if (loop == 2)
            {
                SpawnSigns();
                if (radioClip != null) { radio.clip = radioClip; radio.Play(); }
            }
            float idle = 0f;
            while (true)
            {
                LookAround();
                float target = Brake ? 0f : (Accel ? 13f : speed);
                // Không bấm gì lâu quá thì xe tự lăn bánh để không kẹt
                idle = Accel || Brake ? 0f : idle + Time.deltaTime;
                if (idle > 6f) target = 7f;
                speed = Mathf.MoveTowards(speed, target, Time.deltaTime * (Brake ? 14f : 4f));
                car.position += car.forward * speed * Time.deltaTime;
                engine.pitch = 0.7f + speed / 13f * 0.8f;
                float x = car.position.x;

                if (loop == 1)
                {
                    if (woman == null && x < start.x - 18f)
                        woman = CutsceneKit.Silhouette(new Vector3(x - 14f, start.y, start.z), car.position);
                    if (woman != null && !eventFired && Vector3.Distance(car.position, woman.transform.position) < 9f)
                    {
                        eventFired = true;
                        if (brakeClip != null) AmbientScares.Play2D(brakeClip, 1f);
                        if (stingerClip != null) AmbientScares.Play2D(stingerClip, 0.9f);
                        HorrorPostFX.Instance?.Flash(1f);
                        CameraShake.Shake(0.8f, 0.04f);
                        float t = 0f;
                        while (t < 0.9f) { t += Time.deltaTime; speed = Mathf.MoveTowards(speed, 0f, Time.deltaTime * 25f); car.position += car.forward * speed * Time.deltaTime; yield return null; }
                        CutsceneKit.SetFade(1f);
                        engine.Stop();
                        if (woman != null) Destroy(woman);
                        yield return CutsceneKit.Wait(1.5f);
                        yield return CutsceneKit.Line(T.Get("gate.wake"), 2.8f);
                        yield break;
                    }
                }
                else if (loop == 2)
                {
                    radio.volume = Mathf.MoveTowards(radio.volume, 0.6f * AudioMix.Sfx, Time.deltaTime * 0.3f);
                    if (x < endX + 4f)
                    {
                        yield return CutsceneKit.Fade(1f, 1.4f);
                        radio.Stop(); engine.Stop();
                        if (signs != null) foreach (var s in signs) if (s != null) Destroy(s);
                        yield return CutsceneKit.Line(T.Get("gate.wake2"), 2.8f);
                        yield break;
                    }
                }
                yield return null;
            }
        }

        private IEnumerator Loop3()
        {
            yield return CutsceneKit.Line(T.Get("gate.try"), 2.2f);
            float t = 0f;
            while (t < 2.5f) { t += Time.deltaTime; LookAround(); speed = Mathf.MoveTowards(speed, 5f, Time.deltaTime * 3f); car.position += car.forward * speed * Time.deltaTime; yield return null; }
            // Chết máy: đèn chập chờn rồi tắt
            engineStalled = true;
            UpdateCockpit();
            engine.Stop();
            if (engineDieClip != null) AmbientScares.Play2D(engineDieClip, 1f);
            for (int i = 0; i < 6; i++) { foreach (var l in headlights) l.enabled = i % 2 == 1; yield return new WaitForSeconds(0.12f + i * 0.04f); }
            foreach (var l in headlights) l.enabled = false;
            t = 0f;
            while (t < 1.2f) { t += Time.deltaTime; LookAround(); speed = Mathf.MoveTowards(speed, 0f, Time.deltaTime * 6f); car.position += car.forward * speed * Time.deltaTime; yield return null; }
            yield return CutsceneKit.Line(T.Get("gate.dead"), 2.6f);
            // Cổng sắt tự mở
            if (gateClip != null) AmbientScares.Play2D(gateClip, 1f);
            t = 0f;
            var baseRot = new Quaternion[gateDoors.Length];
            for (int i = 0; i < gateDoors.Length; i++) if (gateDoors[i] != null) baseRot[i] = gateDoors[i].localRotation;
            while (t < 3f)
            {
                t += Time.deltaTime; LookAround();
                for (int i = 0; i < gateDoors.Length; i++)
                    if (gateDoors[i] != null) gateDoors[i].localRotation = baseRot[i] * Quaternion.Euler(0f, (i % 2 == 0 ? -1f : 1f) * Mathf.SmoothStep(0f, 80f, t / 3f), 0f);
                yield return null;
            }
            yield return CutsceneKit.Line(T.Get("gate.open"), 3f);
        }

        private void SpawnSigns()
        {
            string[] names = { T.Get("gate.sign.1"), T.Get("gate.sign.2"), T.Get("gate.sign.3") };
            signs = new GameObject[names.Length];
            var style = GameManager.Instance != null ? GameManager.Instance.Style : null;

            for (int i = 0; i < names.Length; i++)
            {
                var s = signModel != null ? Instantiate(signModel) : new GameObject("Sign");
                s.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                // Đo chiều cao chân cọc + mặt bảng xanh (submesh 2 = M_BW_SignGreen) trong không gian cục bộ
                float minY = 0f;
                var plateLocalCenter = new Vector3(0f, 0.75f, 0.081f);
                float plateFrontZ = 0.089f;
                var rend = s.GetComponentInChildren<Renderer>();
                if (rend != null) minY = rend.bounds.min.y;
                var mf = s.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable && mf.sharedMesh.subMeshCount > 2)
                {
                    var mesh = mf.sharedMesh;
                    var tris = mesh.GetTriangles(2);
                    var verts = mesh.vertices;
                    if (tris != null && tris.Length > 0)
                    {
                        var pb = new Bounds(s.transform.InverseTransformPoint(mf.transform.TransformPoint(verts[tris[0]])), Vector3.zero);
                        for (int k = 1; k < tris.Length; k++)
                            pb.Encapsulate(s.transform.InverseTransformPoint(mf.transform.TransformPoint(verts[tris[k]])));
                        plateLocalCenter = pb.center;
                        plateFrontZ = pb.max.z + 0.008f;
                    }
                }

                var pos = new Vector3(start.x - 14f - i * 9f, start.y - minY, start.z - 2.6f);
                s.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 90f, 0f)); // mặt +Z quay về phía xe đang tới (+X)

                var tgo = new GameObject("Text");
                tgo.transform.SetParent(s.transform, false);
                tgo.transform.localPosition = new Vector3(plateLocalCenter.x, plateLocalCenter.y, plateFrontZ);
                tgo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // -Z của TMP nhìn ra +Z của bảng (người lái đọc thuận trái->phải)
                var t = tgo.AddComponent<TextMeshPro>();
                if (style != null) t.font = style.sansBoldFont ?? style.sansFont;
                t.text = names[i];
                t.rectTransform.sizeDelta = new Vector2(1.30f, 0.42f);
                t.enableAutoSizing = true; t.fontSizeMin = 0.65f; t.fontSizeMax = 1.65f;
                t.textWrappingMode = TextWrappingModes.Normal;
                t.alignment = TextAlignmentOptions.Center;
                t.color = new Color(0.96f, 0.95f, 0.88f);
                signs[i] = s;
            }
        }

        private static GameObject ThickFog(float density)
        {
            var go = new GameObject("BW_IntroFogVolume");
            var v = go.AddComponent<Volume>(); v.isGlobal = true; v.priority = 80;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var f = p.Add<BWVolumetricFog>(true);
            f.density.value = density; f.baseHeight.value = 10f; f.heightFalloff.value = 0.25f; f.maxDistance.value = 60f;
            f.additionalLightsIntensity.value = 1.6f; f.mainLightIntensity.value = 1.2f; f.noiseIntensity.value = 0.75f;
            f.tint.value = new Color(0.75f, 0.8f, 0.88f);
            v.sharedProfile = p;
            return go;
        }
    }
}
