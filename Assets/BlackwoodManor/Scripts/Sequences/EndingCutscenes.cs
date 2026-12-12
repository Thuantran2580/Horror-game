using System.Collections;
using System.Collections.Generic;
using Blackwood.AI;
using Blackwood.Core;
using Blackwood.Horror;
using Blackwood.Narrative;
using Blackwood.Notebook;
using UnityEngine;

namespace Blackwood.Sequences
{
    /// <summary>
    /// Cutscene của các kết thúc (đăng ký vào EndingDirector.CutsceneHook), chạy trước màn chữ kết:
    /// I — Giải thoát; II — Tân Chủ Nhân; Ẩn — Kẻ Hèn Nhát;
    /// Bản B — Siêu Thoát (hai đốm sáng bay lên trong bình minh ấm) & Bình minh không đến (trời xám, đèn tắt, bóng bà Peake).
    /// </summary>
    public class EndingCutscenes : MonoBehaviour
    {
        public static bool IsPlanBSceneVisible { get; private set; }

        [SerializeField] private RitualSequence ritual;
        [SerializeField] private GameObject carModel;
        [SerializeField] private Transform asylumCell;
        [SerializeField] private Vector3 houseView = new Vector3(80.7f, 12.2f, -26f);
        [SerializeField] private Vector3 houseTarget = new Vector3(88f, 16f, 14f);
        [SerializeField] private Vector3 windowPos = new Vector3(92.7f, 18.02f, 8.3f); // ô cửa tầng 2 không đóng ván
        [SerializeField] private AudioClip shatterClip, rumbleClip, whisperClip, engineLoop, stingClip, scratchClip, chainsClip;
        [SerializeField] private AudioClip planBFreedClip, planBLostCryClip, planBLostDroneClip;
        [SerializeField] private TalismanData fifthVerse;

        public void Configure(RitualSequence r, GameObject car, Transform cell, TalismanData verse,
            AudioClip shatter, AudioClip rumble, AudioClip whisper, AudioClip engine, AudioClip sting, AudioClip scratch, AudioClip chains)
        {
            ritual = r; carModel = car; asylumCell = cell; fifthVerse = verse;
            shatterClip = shatter; rumbleClip = rumble; whisperClip = whisper; engineLoop = engine; stingClip = sting; scratchClip = scratch; chainsClip = chains;
        }

        public void ConfigurePlanBAudio(AudioClip freedClip, AudioClip lostCry, AudioClip lostDrone)
        {
            planBFreedClip = freedClip;
            planBLostCryClip = lostCry;
            planBLostDroneClip = lostDrone;
        }

        private void OnEnable() => EndingDirector.CutsceneHook = Play;
        private void OnDisable()
        {
            IsPlanBSceneVisible = false;
            if (EndingDirector.CutsceneHook == (System.Func<EndingId, IEnumerator>)Play) EndingDirector.CutsceneHook = null;
        }

        private IEnumerator Play(EndingId id)
        {
            IsPlanBSceneVisible = false;
            switch (id)
            {
                case EndingId.Release: yield return Release(); break;
                case EndingId.NewMaster: yield return NewMaster(); break;
                case EndingId.PlanBFreed: yield return PlanBFreed(); break;
                case EndingId.PlanBDawnLost: yield return PlanBDawnLost(); break;
                default: yield return Coward(); break;
            }
            IsPlanBSceneVisible = false;
            CutsceneKit.SetFade(1f);
        }

        /// <summary>Góc máy nghiêng nhìn Cổ Vật (Lord ở hậu cảnh), tránh bị tường/cột che.</summary>
        private Camera RitualShot(Vector3 focus, float dist)
        {
            var lord = ritual != null ? ritual.Lord : null;
            var lordP = lord != null ? lord.position + Vector3.up * 1.5f : focus + Vector3.back;
            var dir = focus - lordP; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            var side = Vector3.Cross(Vector3.up, dir);
            var pos = focus + side * dist + dir * 0.9f + Vector3.up * 0.35f;
            var cam = CutsceneKit.Active ? CutsceneKit.Camera : CutsceneKit.Begin(pos, Quaternion.identity);
            cam.transform.SetParent(null);
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.Lerp(focus, lordP, 0.25f) - pos));
            HorrorPostFX.CinematicFocus = false;
            return cam;
        }

        /// <summary>Tắt bớt sương thể tích cho cảnh ngoài trời có nắng (không thì tán xạ trắng xóa).</summary>
        private static GameObject ClearSky()
        {
            var go = new GameObject("BW_ClearSkyVolume");
            var v = go.AddComponent<UnityEngine.Rendering.Volume>(); v.isGlobal = true; v.priority = 90;
            var p = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            var f = p.Add<Blackwood.Rendering.BWVolumetricFog>(true);
            f.density.value = 0.012f; f.mainLightIntensity.value = 0.35f; f.additionalLightsIntensity.value = 0.5f; f.baseHeight.value = 10f; f.heightFalloff.value = 0.4f;
            f.tint.value = new Color(1f, 0.85f, 0.75f);
            v.sharedProfile = p;
            RenderSettings.fogDensity = 0.004f;
            RenderSettings.fogColor = new Color(0.55f, 0.45f, 0.42f);
            return go;
        }

        // ------------------------------------------------------------------ Kết 1
        private IEnumerator Release()
        {
            var relic = ritual != null ? ritual.Relic : null;
            var lord = ritual != null ? ritual.Lord : null;
            var focus = relic != null ? relic.position : transform.position;
            var cam = RitualShot(focus, 2.6f);
            yield return CutsceneKit.Line(T.Get("end.1.a"), 3.5f);
            // Vạc bùng lửa đỏ
            var fire = new GameObject("BW_CauldronFire").AddComponent<Light>();
            fire.transform.position = focus - Vector3.up * 1.0f; fire.type = LightType.Point; fire.range = 9f; fire.color = new Color(1f, 0.35f, 0.1f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { fire.intensity = Mathf.Lerp(0f, 18f, t / 1.5f) * (0.8f + 0.2f * Mathf.PerlinNoise(t * 20f, 0f)); yield return null; }
            yield return CutsceneKit.Line(T.Get("end.1.b"), 3f);
            // Búa giáng xuống — Cổ Vật vỡ
            if (shatterClip != null) AmbientScares.Play2D(shatterClip, 1f);
            if (chainsClip != null) AmbientScares.Play2D(chainsClip, 0.8f);
            CameraShake.Shake(2.5f, 0.07f);
            HorrorPostFX.Instance?.Flash(1f);
            if (relic != null) relic.gameObject.SetActive(false);
            yield return CutsceneKit.Fade(0.85f, 0.15f, Color.white);
            yield return CutsceneKit.Fade(0f, 1.2f, Color.white);
            // Lord tan thành tro
            if (lord != null)
                for (float t = 0f; t < 2f; t += Time.deltaTime) { lord.localScale = Vector3.one * Mathf.Lerp(1f, 0.05f, t / 2f); lord.position += Vector3.up * Time.deltaTime * 0.4f; yield return null; }
            yield return CutsceneKit.Line(T.Get("end.1.c"), 4f);
            if (rumbleClip != null) AmbientScares.Play2D(rumbleClip, 1f);
            yield return CutsceneKit.Fade(1f, 2f, Color.white);
            Destroy(fire.gameObject);

            // Bình minh ngoài dinh thự
            CutsceneKit.Camera.transform.SetPositionAndRotation(houseView, Quaternion.LookRotation(houseTarget - houseView));
            ClearSky();
            var sun = new GameObject("BW_Dawn").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, 0.72f, 0.48f); sun.intensity = 0.9f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(8f, 60f, 0f);
            RenderSettings.ambientLight = new Color(0.16f, 0.13f, 0.14f);
            yield return CutsceneKit.Fade(0f, 2.5f, Color.white);
            if (rumbleClip != null) AmbientScares.Play2D(rumbleClip, 0.8f);
            CameraShake.Shake(3f, 0.03f);
            float k = 0f;
            var p0 = houseView;
            while (k < 6f) { k += Time.deltaTime; CutsceneKit.Camera.transform.position = p0 + new Vector3(0f, 0f, -k * 0.35f); yield return null; }
            yield return CutsceneKit.Line(T.Get("end.1.d"), 3.5f);
        }

        // ------------------------------------------------------------------ Kết 2
        private IEnumerator NewMaster()
        {
            var relic = ritual != null ? ritual.Relic : null;
            var focus = relic != null ? relic.position : transform.position;
            var cam = RitualShot(focus, 2.0f);
            yield return CutsceneKit.Line(T.Get("end.2.a"), 3.2f);
            HorrorPostFX.Instance?.Flash(0.8f);
            // Đọc ngược bài chú thứ năm
            var lines = fifthVerse != null ? fifthVerse.ChantLines : null;
            if (lines != null)
                for (int i = lines.Count - 1; i >= 0; i--)
                {
                    if (whisperClip != null) AmbientScares.Play2D(whisperClip, 0.5f);
                    var words = lines[i].TrimEnd('.').Split(' ');
                    System.Array.Reverse(words);
                    yield return CutsceneKit.Line("<color=#C03A30><i>" + string.Join(" ", words) + "</i></color>", 2.4f);
                    var a = cam.transform.position; cam.transform.position = Vector3.Lerp(a, focus, 0.12f);
                }
            CameraShake.Shake(2f, 0.05f);
            yield return CutsceneKit.Line(T.Get("end.2.b"), 4f);
            yield return CutsceneKit.Fade(1f, 2f);
            // Vài tháng sau
            yield return CutsceneKit.Line(T.Get("end.2.later"), 2.5f);
            var view = new Vector3(93f, 13.6f, -15f);
            cam.transform.SetPositionAndRotation(view, Quaternion.LookRotation(windowPos + Vector3.up * 0.9f - view));
            cam.fieldOfView = 38f;
            var fig = CutsceneKit.Silhouette(windowPos, view);
            var glow = new GameObject("BW_WindowGlow").AddComponent<Light>();
            glow.transform.position = windowPos + new Vector3(0f, 1.4f, 1.6f); glow.type = LightType.Point; glow.range = 7f; glow.intensity = 45f; glow.color = new Color(1f, 0.4f, 0.2f);
            GameObject car = null;
            if (carModel != null) { car = Instantiate(carModel, new Vector3(84f, 10f, -16f), Quaternion.Euler(0f, 20f, 0f)); foreach (var c in car.GetComponentsInChildren<Collider>()) Destroy(c); }
            yield return CutsceneKit.Fade(0f, 2f);
            yield return CutsceneKit.Wait(1.5f);
            float t2 = 0f;
            while (t2 < 3f) { t2 += Time.deltaTime; cam.fieldOfView = Mathf.Lerp(38f, 18f, t2 / 3f); yield return null; }
            yield return CutsceneKit.Line(T.Get("end.2.quote"), 3.5f, new Color(0.9f, 0.3f, 0.25f));
            Destroy(fig); Destroy(glow.gameObject); if (car != null) Destroy(car);
        }

        // ------------------------------------------------------------------ Kết ẩn
        private IEnumerator Coward()
        {
            yield return CutsceneKit.Fade(1f, 1f);
            var car = carModel != null ? Instantiate(carModel) : new GameObject("Car");
            foreach (var c in car.GetComponentsInChildren<Collider>()) Destroy(c);
            car.transform.SetPositionAndRotation(new Vector3(86f, 10f, -18f), Quaternion.Euler(0f, -90f, 0f));
            var hl = new GameObject("Headlight").AddComponent<Light>();
            hl.transform.SetParent(car.transform, false); hl.transform.localPosition = new Vector3(0f, 0.7f, 2.4f);
            hl.type = LightType.Spot; hl.range = 35f; hl.spotAngle = 55f; hl.intensity = 25f; hl.color = new Color(1f, 0.92f, 0.78f);
            var cam = CutsceneKit.Begin(car.transform.TransformPoint(new Vector3(-0.38f, 1.18f, -0.15f)), car.transform.rotation, 62f);
            cam.transform.SetParent(car.transform, true);
            var eng = car.AddComponent<AudioSource>(); eng.clip = engineLoop; eng.loop = true; eng.volume = 0.5f * AudioMix.Sfx; if (engineLoop != null) eng.Play();
            yield return CutsceneKit.Fade(0f, 1.5f);
            yield return CutsceneKit.Line(T.Get("end.3.a"), 3f);
            float t = 0f;
            while (t < 4f) { t += Time.deltaTime; car.transform.position += car.transform.forward * 9f * Time.deltaTime; yield return null; }
            // Liếc gương chiếu hậu… quay lại ghế sau
            var ghost = CutsceneKit.Silhouette(car.transform.TransformPoint(new Vector3(0.35f, 0.15f, -0.9f)), car.transform.position + car.transform.forward * 5f);
            ghost.transform.SetParent(car.transform, true);
            ghost.transform.localScale = Vector3.one * 0.62f;
            var r0 = cam.transform.localRotation;
            t = 0f;
            while (t < 2.2f) { t += Time.deltaTime; car.transform.position += car.transform.forward * 9f * Time.deltaTime; cam.transform.localRotation = Quaternion.Slerp(r0, Quaternion.Euler(10f, 160f, 0f), Mathf.SmoothStep(0, 1, t / 2.2f)); yield return null; }
            if (stingClip != null) AmbientScares.Play2D(stingClip, 1f);
            HorrorPostFX.Instance?.Flash(1f);
            CameraShake.Shake(0.6f, 0.05f);
            yield return CutsceneKit.Wait(0.8f);
            CutsceneKit.SetFade(1f);
            eng.Stop();
            cam.transform.SetParent(null); // camera đang là con của xe — tách ra trước khi xóa xe
            Destroy(car);
            yield return CutsceneKit.Wait(1.2f);

            // Phòng 13
            if (asylumCell != null)
            {
                var cell = CutsceneKit.Camera;
                var p = asylumCell.position + new Vector3(0f, 1.6f, -2.2f);
                cell.transform.SetParent(null);
                cell.transform.SetPositionAndRotation(p, Quaternion.LookRotation(asylumCell.position + new Vector3(0f, 1.2f, 2f) - p));
                var src = asylumCell.gameObject.AddComponent<AudioSource>(); src.clip = scratchClip; src.loop = true; src.spatialBlend = 0f; src.volume = 0.6f * AudioMix.Sfx;
                if (scratchClip != null) src.Play();
                yield return CutsceneKit.Fade(0f, 2f);
                yield return CutsceneKit.Line(T.Get("end.3.b"), 4f);
                t = 0f;
                while (t < 3f) { t += Time.deltaTime; cell.transform.position += cell.transform.forward * 0.15f * Time.deltaTime; yield return null; }
                src.Stop();
            }
        }

        // ------------------------------------------------------------------ Bản B — Siêu Thoát (<= 12s)
        private IEnumerator PlanBFreed()
        {
            var camPos = new Vector3(85.5f, 13.6f, -14.2f);
            var camTarget = new Vector3(85.5f, 18.2f, 5.0f);
            var cam = CutsceneKit.Begin(camPos, Quaternion.LookRotation(camTarget - camPos), 52f);
            cam.transform.SetParent(null);

            var cleanup = new List<GameObject>();
            var sky = ClearSky();
            if (sky != null) cleanup.Add(sky);
            var m0Sun = GameObject.Find("BW_M0_Daylight");
            if (m0Sun != null) m0Sun.SetActive(false);

            var sunGo = new GameObject("BW_PlanB_DawnSun");
            cleanup.Add(sunGo);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(14f, 42f, 0f);
            Color coldDawn = new Color(0.52f, 0.58f, 0.74f);
            Color warmDawn = new Color(1.0f, 0.78f, 0.52f);
            sun.color = coldDawn;
            sun.intensity = 0.35f;
            RenderSettings.ambientLight = new Color(0.10f, 0.11f, 0.14f);

            var wisp1 = CreateCutsceneWisp("OllieWisp", new Vector3(84.2f, 13.6f, -6.5f), new Color(0.20f, 0.80f, 1.0f), out var light1, out var mat1);
            var wisp2 = CreateCutsceneWisp("TobyWisp", new Vector3(86.8f, 13.6f, -6.5f), new Color(0.96f, 0.74f, 0.24f), out var light2, out var mat2);
            cleanup.Add(wisp1);
            cleanup.Add(wisp2);

            var audioGo = new GameObject("BW_PlanB_Audio");
            cleanup.Add(audioGo);
            var musicSrc = audioGo.AddComponent<AudioSource>();
            musicSrc.spatialBlend = 0f;
            musicSrc.loop = true;
            var clip = planBFreedClip != null ? planBFreedClip : whisperClip;
            if (clip != null)
            {
                musicSrc.clip = clip;
                musicSrc.volume = 0f;
                musicSrc.Play();
            }
            if (chainsClip != null) AmbientScares.Play2D(chainsClip, 0.35f);

            CutsceneKit.SetFade(1f);
            yield return CutsceneKit.Fade(0f, 1.2f);
            IsPlanBSceneVisible = true;

            string subText = T.Table != null && T.Table.Has("end.b_free.cut")
                ? T.Get("end.b_free.cut")
                : Loc.Pick("Hai đốm sáng tan vào bình minh…", "Two wisps dissolve into the dawn…");
            StartCoroutine(CutsceneKit.Line(subText, 4.2f));

            const float dur = 6.2f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float smooth = u * u * (3f - 2f * u);

                if (sun != null)
                {
                    sun.color = Color.Lerp(coldDawn, warmDawn, smooth);
                    sun.intensity = Mathf.Lerp(0.35f, 1.25f, smooth);
                }
                RenderSettings.ambientLight = Color.Lerp(new Color(0.10f, 0.11f, 0.14f), new Color(0.34f, 0.27f, 0.22f), smooth);
                if (musicSrc.isPlaying)
                    musicSrc.volume = Mathf.Lerp(0f, 0.42f * AudioMix.Music, Mathf.Clamp01(u * 2.5f)) * (u > 0.8f ? Mathf.Clamp01((1f - u) / 0.2f) : 1f);

                float rise = Mathf.Lerp(0f, 8.8f, smooth);
                float inward = Mathf.Lerp(1.3f, 0.35f, smooth);
                float angle = elapsed * 1.15f;
                if (wisp1 != null) wisp1.transform.position = new Vector3(85.5f - Mathf.Cos(angle) * inward, 13.6f + rise, -6.5f + Mathf.Sin(angle) * 0.6f);
                if (wisp2 != null) wisp2.transform.position = new Vector3(85.5f + Mathf.Cos(angle) * inward, 13.6f + rise, -6.5f - Mathf.Sin(angle) * 0.6f);

                float fadeScale = u < 0.72f ? Mathf.Lerp(0.95f, 1.15f, u / 0.72f) : Mathf.Lerp(1.15f, 0.02f, (u - 0.72f) / 0.28f);
                float lightFade = u < 0.70f ? 1f : Mathf.Clamp01(1f - (u - 0.70f) / 0.30f);
                if (wisp1 != null) wisp1.transform.localScale = Vector3.one * fadeScale;
                if (wisp2 != null) wisp2.transform.localScale = Vector3.one * fadeScale;
                if (light1 != null) light1.intensity = 9.0f * lightFade;
                if (light2 != null) light2.intensity = 9.0f * lightFade;

                yield return null;
            }

            IsPlanBSceneVisible = false;
            yield return CutsceneKit.Fade(1f, 1.3f);
            if (musicSrc != null) musicSrc.Stop();
            foreach (var g in cleanup) if (g != null) Destroy(g);
            if (mat1 != null) Destroy(mat1);
            if (mat2 != null) Destroy(mat2);
        }

        // ------------------------------------------------------------------ Bản B — Bình minh không đến (<= 12s)
        private IEnumerator PlanBDawnLost()
        {
            var camPos = new Vector3(81.6f, 19.65f, 25.35f);
            var camTarget = new Vector3(90.7f, 19.35f, 25.50f);
            var cam = CutsceneKit.Begin(camPos, Quaternion.LookRotation(camTarget - camPos), 46f);
            cam.transform.SetParent(null);

            var cleanup = new List<GameObject>();
            var m0Sun = GameObject.Find("BW_M0_Daylight");
            if (m0Sun != null) m0Sun.SetActive(false);

            var hk = HousekeeperAI.Instance;
            if (hk != null)
            {
                hk.SetSuspended(true);
                hk.PoseAt(new Vector3(90.70f, 18.08f, 25.50f), -90f);
            }

            var sunGo = new GameObject("BW_PlanB_LostDawn");
            cleanup.Add(sunGo);
            var dawn = sunGo.AddComponent<Light>();
            dawn.type = LightType.Directional;
            dawn.color = new Color(0.62f, 0.68f, 0.76f);
            dawn.intensity = 0.90f;
            dawn.shadows = LightShadows.None;
            dawn.transform.rotation = Quaternion.Euler(20f, 150f, 0f);

            var rimGo = new GameObject("BW_PlanB_PeakeBacklight");
            cleanup.Add(rimGo);
            rimGo.transform.position = new Vector3(92.4f, 19.7f, 25.5f);
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.58f, 0.66f, 0.76f);
            rim.intensity = 2.4f;
            rim.range = 6.5f;
            rim.shadows = LightShadows.None;

            RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.22f);
            RenderSettings.fogColor = new Color(0.24f, 0.27f, 0.32f);
            RenderSettings.fogDensity = 0.011f;

            // Tìm đèn trong hành lang tầng trệt & tầng 2 để tắt dần
            var indoorLights = new List<(Light light, float orig)>();
            foreach (var li in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (li == null || li == dawn || li == rim || li.type == LightType.Directional) continue;
                Vector3 p = li.transform.position;
                if (p.y > 9f && p.y < 24f && p.z > 0f && p.z < 35f && li.intensity > 0.01f)
                    indoorLights.Add((li, li.intensity));
            }

            var audioGo = new GameObject("BW_PlanB_LostAudio");
            cleanup.Add(audioGo);
            var crySrc = audioGo.AddComponent<AudioSource>();
            crySrc.spatialBlend = 0f;
            crySrc.loop = true;
            var cryClip = planBLostCryClip != null ? planBLostCryClip : whisperClip;
            if (cryClip != null)
            {
                crySrc.clip = cryClip;
                crySrc.volume = 0.36f * AudioMix.Sfx;
                crySrc.Play();
            }
            var droneSrc = audioGo.AddComponent<AudioSource>();
            droneSrc.spatialBlend = 0f;
            droneSrc.loop = true;
            if (planBLostDroneClip != null)
            {
                droneSrc.clip = planBLostDroneClip;
                droneSrc.volume = 0.38f * AudioMix.Music;
                droneSrc.Play();
            }

            CutsceneKit.SetFade(1f);
            yield return CutsceneKit.Fade(0f, 1.2f);
            IsPlanBSceneVisible = true;

            string subText = T.Table != null && T.Table.Has("end.b_lost.cut")
                ? T.Get("end.b_lost.cut")
                : Loc.Pick("Trời đã sáng… nhưng tiếng khóc vẫn còn trong dinh thự.", "Dawn has come… yet the crying remains inside the manor.");
            StartCoroutine(CutsceneKit.Line(subText, 4.2f));

            const float dur = 5.6f;
            float elapsed = 0f;
            Vector3 p0 = cam.transform.position;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                cam.transform.position = p0 + cam.transform.forward * (elapsed * 0.14f);

                float dim = Mathf.Clamp01(1f - u / 0.85f);
                for (int i = 0; i < indoorLights.Count; i++)
                {
                    var item = indoorLights[i];
                    if (item.light == null) continue;
                    float flicker = dim > 0.05f ? (0.85f + 0.15f * Mathf.PerlinNoise(elapsed * 14f, i * 1.7f)) : 0f;
                    item.light.intensity = item.orig * dim * flicker;
                }
                if (u > 0.82f)
                {
                    float f = Mathf.Clamp01((1f - u) / 0.18f);
                    if (crySrc.isPlaying) crySrc.volume = 0.36f * AudioMix.Sfx * f;
                    if (droneSrc.isPlaying) droneSrc.volume = 0.38f * AudioMix.Music * f;
                }
                yield return null;
            }

            IsPlanBSceneVisible = false;
            yield return CutsceneKit.Fade(1f, 1.3f);
            if (crySrc != null) crySrc.Stop();
            if (droneSrc != null) droneSrc.Stop();
            foreach (var g in cleanup) if (g != null) Destroy(g);
        }

        private static GameObject CreateCutsceneWisp(string name, Vector3 pos, Color col, out Light lightComp, out Material mat)
        {
            var root = new GameObject(name);
            root.transform.position = pos;

            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            mat = new Material(shader) { color = new Color(Mathf.Min(1f, col.r * 1.2f), Mathf.Min(1f, col.g * 1.2f), Mathf.Min(1f, col.b * 1.2f), 1f) };

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * 0.38f;
            var r = core.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(root.transform, false);
            lightComp = lightGo.AddComponent<Light>();
            lightComp.type = LightType.Point;
            lightComp.color = col;
            lightComp.intensity = 9.0f;
            lightComp.range = 11f;
            lightComp.shadows = LightShadows.None;

            var ps = root.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = col;
            main.startSize = 0.08f;
            main.startSpeed = 0.55f;
            main.startLifetime = 1.4f;
            main.maxParticles = 48;
            var em = ps.emission;
            em.rateOverTime = 24f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.16f;
            var psr = ps.GetComponent<ParticleSystemRenderer>();
            if (psr != null) psr.sharedMaterial = mat;

            return root;
        }
    }
}
