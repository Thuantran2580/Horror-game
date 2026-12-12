using System;
using System.Collections.Generic;
using System.IO;
using Blackwood.AI;
using Blackwood.AI.RL;
using Blackwood.Characters;
using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Inventory;
using Blackwood.Narrative;
using Blackwood.Net;
using Blackwood.Sequences;
using Blackwood.Story;
using Blackwood.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Chơi thử tự động chuỗi Ollie trọn vẹn trên slot 2 theo cấu hình B (1 ngày + 1 đêm tới giải thoát + nạp save kiểm chứng không hiện lại).
    /// Ghi log vào Temp/Blackwood/m0_playtest_report.txt và chụp bộ ảnh Temp/Blackwood/r5b/*.png.
    /// </summary>
    public static class BlackwoodM0Playtest
    {
        private const string ShotDirOllie = "Temp/Blackwood/r5b";
        private const string ShotDirR6 = "Temp/Blackwood/r6";
        private const string ShotDirR7 = "Temp/Blackwood/r7";
        private const string ShotDirR8 = "Temp/Blackwood/r8";
        private const string ShotDirF = "Temp/Blackwood/f";
        private static string activeShotDir = ShotDirOllie;
        private static string activeMode = "ollie";
        private static string activeReportPath = "Temp/Blackwood/m0_playtest_report.txt";
        private static readonly List<string> walkLogs = new List<string>();
        private static readonly List<string> fpsLogs = new List<string>();
        private static int campaignEndedCount;
        private static bool? campaignEndedWon;
        private static int walkStuckCount;
        private static double fpsStart;
        private static int fpsStartFrame;
        private static int mlChaseCount;
        private static HousekeeperState mlPrevState;

        private class Step
        {
            public string Name;
            public Action Enter;
            public Func<bool> Done;
            public float Timeout = 15f;
            public Func<string> Check;
            public bool Critical;
        }

        private static readonly List<Step> steps = new List<Step>();
        private static readonly List<string> report = new List<string>();
        private static readonly List<string> errors = new List<string>();
        private static int idx, fails;
        private static double stepStart;
        private static bool entered, running;
        private static Vector3 savedCamLocal;
        private static bool camLocalSaved;
        private static double releaseStartedAt;
        private static double releaseDurationMeasured;
        private static M0SliceController prevM0BeforeReload;

        public static bool Running => running;

        [MenuItem("Blackwood/Test/Auto Playthrough - M0 Vertical Slice (Ollie)")]
        public static void MenuStart() => Start();

        [MenuItem("Blackwood/Test/Auto Playthrough - R6 Toby (Slot 2)")]
        public static void MenuStartToby() => StartToby();

        [MenuItem("Blackwood/Test/AutoWalker Check - R6 Routes (Slot 2)")]
        public static void MenuStartR6AutoWalk() => StartR6AutoWalk();

        [MenuItem("Blackwood/Test/Auto Playthrough - R7 Two Days Lost (Slot 2)")]
        public static void MenuStartTwoDays() => StartTwoDays();

        [MenuItem("Blackwood/Test/Auto Playthrough - R8 Ending Freed (Slot 2)")]
        public static void MenuStartEndingFreed() => StartEnding(true);

        [MenuItem("Blackwood/Test/Auto Playthrough - R8 Ending Lost (Slot 2)")]
        public static void MenuStartEndingLost() => StartEnding(false);

        [MenuItem("Blackwood/Test/Auto Playthrough - F Full Win (Slot 2)")]
        public static void MenuStartFullWin() => StartFull(true);

        [MenuItem("Blackwood/Test/Auto Playthrough - F Full Lose (Slot 2)")]
        public static void MenuStartFullLose() => StartFull(false);

        [MenuItem("Blackwood/Test/Auto Playthrough - F ML & AI Lens (Slot 2)")]
        public static void MenuStartFMLAndLens() => StartF_MLAndLens();

        [MenuItem("Blackwood/Test/Auto Playthrough - F Docker Co-op + LLM")]
        public static void MenuStartFCoopDocker() => StartF_CoopDocker();

        public static string Start()
        {
            if (!EditorApplication.isPlaying) return "Cần vào Play Mode (menu chính) trước.";
            activeMode = "ollie";
            activeShotDir = ShotDirOllie;
            activeReportPath = "Temp/Blackwood/m0_playtest_report.txt";
            Directory.CreateDirectory(activeShotDir);
            BuildSteps();
            return BeginRun("=== M0 Vertical Slice Playtest (Ollie R5b, slot 2) ");
        }

        public static string StartToby()
        {
            if (!EditorApplication.isPlaying) return "Cần vào Play Mode (menu chính) trước.";
            activeMode = "toby";
            activeShotDir = ShotDirR6;
            activeReportPath = "Temp/Blackwood/r6_playtest_report.txt";
            Directory.CreateDirectory(activeShotDir);
            BuildTobySteps();
            return BeginRun("=== R6 Playtest (Toby Night 2, slot 2) ");
        }

        public static string StartR6AutoWalk()
        {
            if (!EditorApplication.isPlaying) return "Cần vào Play Mode (menu chính) trước.";
            activeMode = "autowalk";
            activeShotDir = ShotDirR6;
            activeReportPath = "Temp/Blackwood/r6_autowalk_report.txt";
            Directory.CreateDirectory(activeShotDir);
            walkLogs.Clear();
            BuildR6AutoWalkSteps();
            return BeginRun("=== R6 AutoWalker Route Check (slot 2) ");
        }

        public static string StartTwoDays()
        {
            if (!EditorApplication.isPlaying) return "Cần vào Play Mode (menu chính) trước.";
            activeMode = "twodays";
            activeShotDir = ShotDirR7;
            activeReportPath = "Temp/Blackwood/r7_playtest_report.txt";
            Directory.CreateDirectory(activeShotDir);
            BuildTwoDaysSteps();
            return BeginRun("=== R7 Two Days Lost Playtest (slot 2) ");
        }

        public static string StartEnding(bool won)
        {
            if (!EditorApplication.isPlaying) return "Cần vào Play Mode (menu chính) trước.";
            activeMode = won ? "ending_freed" : "ending_lost";
            activeShotDir = ShotDirR8;
            activeReportPath = won ? "Temp/Blackwood/r8_freed_playtest_report.txt" : "Temp/Blackwood/r8_lost_playtest_report.txt";
            Directory.CreateDirectory(activeShotDir);
            BuildEndingSteps(won);
            return BeginRun(won ? "=== R8 Ending Freed Playtest (slot 2) " : "=== R8 Ending Lost Playtest (slot 2) ");
        }

        public static string StartFull(bool win)
        {
            if (!EditorApplication.isPlaying) return "Cần vào Play Mode (menu chính) trước.";
            activeMode = win ? "full_win" : "full_lose";
            activeShotDir = ShotDirF;
            activeReportPath = "Temp/Blackwood/full_playtest_report.txt";
            Directory.CreateDirectory(activeShotDir);
            BuildFullSteps(win);
            return BeginRun(win ? "=== F Full Win Playtest (slot 2) " : "=== F Full Lose Playtest (slot 2) ");
        }

        public static string StartF_MLAndLens()
        {
            if (!EditorApplication.isPlaying) return "Cần vào Play Mode (menu chính) trước.";
            activeMode = "f_ml";
            activeShotDir = ShotDirF;
            activeReportPath = "Temp/Blackwood/f_ml_report.txt";
            Directory.CreateDirectory(activeShotDir);
            BuildFMLSteps();
            return BeginRun("=== F ML & AI Lens Playtest (Alex, slot 2) ");
        }

        public static string StartF_CoopDocker()
        {
            if (!EditorApplication.isPlaying) return "Cần vào Play Mode (menu chính) trước.";
            activeMode = "f_coop";
            activeShotDir = ShotDirF;
            activeReportPath = "Temp/Blackwood/f_coop_report.txt";
            Directory.CreateDirectory(activeShotDir);
            BuildFCoopSteps();
            return BeginRun("=== F Docker Co-op + Ollama LLM Playtest ");
        }

        public static string StartF_AndroidSmoke()
        {
            if (!EditorApplication.isPlaying) return "Cần vào Play Mode (menu chính) trước.";
            activeMode = "f_android";
            activeShotDir = ShotDirF;
            activeReportPath = "Temp/Blackwood/f_android_report.txt";
            Directory.CreateDirectory(activeShotDir);
            fpsLogs.Clear();
            walkLogs.Clear();
            BuildFAndroidSmokeSteps();
            return BeginRun("=== F Android Device Simulator Smoke ");
        }

        private static void OnCampaignEnded(bool won)
        {
            campaignEndedCount++;
            campaignEndedWon = won;
            Log($"  [StoryEvents.CampaignEnded] count={campaignEndedCount} won={won}");
        }

        private static string BeginRun(string header)
        {
            report.Clear(); errors.Clear();
            idx = 0; fails = 0; entered = false; running = true;
            camLocalSaved = false;
            releaseStartedAt = 0;
            releaseDurationMeasured = 0;
            walkLogs.Clear();
            fpsLogs.Clear();
            walkStuckCount = 0;
            mlChaseCount = 0;
            mlPrevState = HousekeeperState.Patrol;
            campaignEndedCount = 0;
            campaignEndedWon = null;
            StoryEvents.CampaignEnded -= OnCampaignEnded;
            StoryEvents.CampaignEnded += OnCampaignEnded;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Log(header + DateTime.Now.ToString("HH:mm:ss"));
            return $"PLAYTEST ({activeMode}) started ({steps.Count} steps)";
        }

        private static void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (msg.StartsWith("Curl error") || msg.Contains("Licensing") || msg.Contains("WebSocket")) return;
            if (errors.Count < 30) errors.Add(type + ": " + msg.Split('\n')[0]);
        }

        private static void Log(string s)
        {
            report.Add(s);
            Debug.Log("M0_PLAYTEST " + s);
        }

        private static void Tick()
        {
            if (!running) { EditorApplication.update -= Tick; return; }
            if (!EditorApplication.isPlaying) { Log("Play dừng sớm"); Finish(); return; }
            if (idx >= steps.Count) { Finish(); return; }

            var s = steps[idx];
            double now = EditorApplication.timeSinceStartup;
            try
            {
                if (!entered) { entered = true; stepStart = now; s.Enter?.Invoke(); }
                bool done = s.Done == null || s.Done();
                bool timeout = now - stepStart > s.Timeout;
                if (!done && !timeout) return;

                string fail = !done ? $"timeout ({s.Timeout}s)" : s.Check?.Invoke();
                if (fail == null) Log($"[{idx + 1:00}] OK   {s.Name} ({now - stepStart:F1}s)");
                else
                {
                    fails++;
                    Log($"[{idx + 1:00}] FAIL {s.Name}: {fail}");
                    if (s.Critical) { Finish(); return; }
                }
            }
            catch (Exception e)
            {
                fails++;
                Log($"[{idx + 1:00}] EXC  {s.Name}: {e.GetType().Name}: {e.Message}");
                if (s.Critical) { Finish(); return; }
            }
            idx++;
            entered = false;
        }

        private static void Finish()
        {
            RestoreCameraOffsetIfNeeded();
            running = false;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            StoryEvents.CampaignEnded -= OnCampaignEnded;
            Log($"=== KẾT QUẢ ({activeMode}): {steps.Count - fails}/{steps.Count} OK, {errors.Count} Console errors");
            foreach (var e in errors) Log("  console " + e);
            if (activeMode == "ollie")
            {
                bool freed = M0 != null && M0.Loop != null && M0.Loop.IsChildFreed("ollie");
                if (fails == 0 && errors.Count == 0 && freed)
                {
                    Log("PLAYTEST OLLIE FREED");
                    Debug.Log("PLAYTEST OLLIE FREED");
                }
            }
            else if (activeMode == "toby")
            {
                bool freed = M0 != null && M0.Loop != null && M0.Loop.IsChildFreed("toby");
                if (fails == 0 && errors.Count == 0 && freed)
                {
                    Log("PLAYTEST TOBY FREED");
                    Debug.Log("PLAYTEST TOBY FREED");
                }
            }
            else if (activeMode == "autowalk")
            {
                if (fails == 0 && errors.Count == 0)
                {
                    Log("AUTOWALK R6 OK");
                    Debug.Log("AUTOWALK R6 OK");
                }
            }
            else if (activeMode == "twodays")
            {
                bool lost = M0 != null && M0.Loop != null && M0.Loop.campaignLost && !M0.Loop.curseBroken;
                if (fails == 0 && errors.Count == 0 && lost && campaignEndedCount == 1 && campaignEndedWon == false)
                {
                    Log("PLAYTEST TWO DAYS LOST");
                    Debug.Log("PLAYTEST TWO DAYS LOST");
                }
            }
            else if (activeMode == "ending_freed")
            {
                if (fails == 0 && errors.Count == 0 && campaignEndedCount == 1 && campaignEndedWon == true && GameFlow.State == FlowState.Menu)
                {
                    Log("PLAYTEST ENDING FREED");
                    Log("PLAYTEST BACK TO MENU");
                    Debug.Log("PLAYTEST ENDING FREED");
                    Debug.Log("PLAYTEST BACK TO MENU");
                }
            }
            else if (activeMode == "ending_lost")
            {
                if (fails == 0 && errors.Count == 0 && campaignEndedCount == 1 && campaignEndedWon == false && GameFlow.State == FlowState.Menu)
                {
                    Log("PLAYTEST ENDING LOST");
                    Log("PLAYTEST BACK TO MENU");
                    Debug.Log("PLAYTEST ENDING LOST");
                    Debug.Log("PLAYTEST BACK TO MENU");
                }
            }
            else if (activeMode == "full_win")
            {
                foreach (var fl in fpsLogs) Log(fl);
                foreach (var wl in walkLogs) Log(wl);
                if (fails == 0 && errors.Count == 0 && campaignEndedCount == 1 && campaignEndedWon == true && GameFlow.State == FlowState.Menu && walkStuckCount == 0)
                {
                    Log("PLAYTEST FULL WIN");
                    Log("PLAYTEST BACK TO MENU");
                    Debug.Log("PLAYTEST FULL WIN");
                    Debug.Log("PLAYTEST BACK TO MENU");
                }
            }
            else if (activeMode == "full_lose")
            {
                foreach (var wl in walkLogs) Log(wl);
                if (fails == 0 && errors.Count == 0 && campaignEndedCount == 1 && campaignEndedWon == false && GameFlow.State == FlowState.Menu && walkStuckCount == 0)
                {
                    Log("PLAYTEST FULL LOSE");
                    Log("PLAYTEST BACK TO MENU");
                    Debug.Log("PLAYTEST FULL LOSE");
                    Debug.Log("PLAYTEST BACK TO MENU");
                }
            }
            else if (activeMode == "f_ml")
            {
                foreach (var wl in walkLogs) Log(wl);
                if (fails == 0 && errors.Count == 0 && mlChaseCount >= 1 && walkStuckCount == 0)
                {
                    Log("F ML OK");
                    Debug.Log("F ML OK");
                }
            }
            else if (activeMode == "f_coop")
            {
                foreach (var wl in walkLogs) Log(wl);
                bool freed = M0 != null && M0.Loop != null && M0.Loop.IsChildFreed("ollie");
                if (fails == 0 && errors.Count == 0 && freed)
                {
                    Log("NET COOP OLLIE FREED");
                    Log("LLM OK");
                    Debug.Log("NET COOP OLLIE FREED");
                    Debug.Log("LLM OK");
                }
            }
            else if (activeMode == "f_android")
            {
                foreach (var fl in fpsLogs) Log(fl);
                foreach (var wl in walkLogs) Log(wl);
                if (fails == 0 && errors.Count == 0)
                {
                    Log("ANDROID SMOKE OK");
                    Debug.Log("ANDROID SMOKE OK");
                }
            }
            Time.timeScale = 1f;
            Directory.CreateDirectory("Temp/Blackwood");
            string content = string.Join("\n", report) + "\n";
            if (activeMode == "full_lose" && File.Exists(activeReportPath))
                File.AppendAllText(activeReportPath, "\n" + content);
            else
                File.WriteAllText(activeReportPath, content);
        }

        private static PlayerController PC => UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        private static M0SliceController M0 => M0SliceController.Instance;
        private static double Elapsed => EditorApplication.timeSinceStartup - stepStart;

        private static void RestoreCameraOffsetIfNeeded()
        {
            if (camLocalSaved && PC != null && PC.playerCamera != null)
            {
                PC.playerCamera.localPosition = savedCamLocal;
                camLocalSaved = false;
            }
        }

        private static void SetFlashlight(bool on)
        {
            var fl = UnityEngine.Object.FindFirstObjectByType<FlashlightItem>();
            if (fl != null && fl.IsOn != on) fl.SetLightStateImmediate(on);
        }

        private static void PlacePlayerLookingAt(Vector3 eyePos, Vector3 targetPos)
        {
            var pc = PC;
            if (pc == null) return;
            pc.mouseSensitivity = 0f;
            var cc = pc.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Vector3 d = targetPos - eyePos;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float flat = Mathf.Max(0.01f, new Vector2(d.x, d.z).magnitude);
            float pitch = -Mathf.Atan2(d.y, flat) * Mathf.Rad2Deg;
            float eyeH = pc.playerCamera != null ? pc.playerCamera.localPosition.y : 1.6f;
            pc.transform.SetPositionAndRotation(new Vector3(eyePos.x, eyePos.y - eyeH, eyePos.z), Quaternion.Euler(0f, yaw, 0f));
            pc.SetPitch(Mathf.Clamp(pitch, -75f, 75f));
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
        }

        private static void BuildSteps()
        {
            steps.Clear();
            void Add(string name, Action enter, Func<bool> done, float timeout = 12f, Func<string> check = null, bool critical = false)
                => steps.Add(new Step { Name = name, Enter = enter, Done = done, Timeout = timeout, Check = check, Critical = critical });

            Add("Vào bản B (slot 2) từ Menu", () =>
            {
                prevM0BeforeReload = M0;
                SaveSystem.CurrentSlot = 2;
                SaveSystem.PendingLoad = null;
                GameFlow.PendingCharacter = PlayerCharacter.Evelyn;
                GameFlow.VerticalSliceM0 = true;
                GameFlow.PendingStart = StartMode.M0Slice;
                ModalUI.Reset();
                UI.LoadingScreen.Load();
            }, () => !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && Elapsed > 1.0f, 30f, () =>
            {
                PC.mouseSensitivity = 0f;
                if (SaveSystem.CurrentSlot != 2) return "Không đúng slot 2";
                if (!M0.Active) return "M0SliceController chưa Active";
                if (M0.Loop.TotalDays != 2) return "Cấu hình B phải là 2 ngày (hiện: " + M0.Loop.TotalDays + ")";
                if (M0.Loop.IsNight) return "Phải bắt đầu ở Ban ngày (Sáng)";
                if (!M0.Loop.WaterTankDrained) return "Bể nước phải rút cạn ban ngày";
                var hk = HousekeeperAI.Instance;
                if (hk != null && hk.transform.position.y < 16f) return "Bà Peake không được ở tầng trệt ban ngày";
                return null;
            }, true);

            Add("Ngày 1 Bếp: chụp cận thuyền gỗ BW_WoodenBoat trong bể cạn (<= 1.5m)", () =>
            {
                SetFlashlight(false);
                var tank = UnityEngine.Object.FindFirstObjectByType<M0WaterTankInteractable>();
                var boatT = tank != null ? tank.transform.Find("M0_WoodenBoat") : null;
                Vector3 boatTarget = boatT != null ? boatT.position + Vector3.up * 0.11f : tank.transform.position + Vector3.up * 0.19f;
                if (PC != null && PC.playerCamera != null)
                {
                    savedCamLocal = PC.playerCamera.localPosition;
                    camLocalSaved = true;
                    PC.playerCamera.localPosition = new Vector3(0f, 1.05f, 0.32f);
                }
                // Đứng ngay sát thành Nam của bể, nhìn chếch xuống thấp hơn tâm thuyền một chút để thân thuyền nằm trọn phía trên dòng prompt [E] (<= 1.5m)
                PlacePlayerLookingAt(new Vector3(74.40f, 12.08f, 20.12f), boatTarget + new Vector3(0f, -0.14f, -0.16f));
            }, () => Elapsed > 0.45f, 8f, () =>
            {
                var tank = UnityEngine.Object.FindFirstObjectByType<M0WaterTankInteractable>();
                var boatT = tank != null ? tank.transform.Find("M0_WoodenBoat") : null;
                if (boatT == null) return "Không thấy M0_WoodenBoat trong M0_KitchenCistern";
                float camDist = PC != null && PC.playerCamera != null
                    ? Vector3.Distance(PC.playerCamera.position, boatT.position + Vector3.up * 0.11f)
                    : 99f;
                Log($"  boat_day camDist={camDist:F2}m boatPos={boatT.position:F3}");
                if (camDist > 1.5f) return $"Khoảng cách chụp thuyền vượt 1.5m ({camDist:F2}m)";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r5b_boat_day.png");
                return null;
            });

            Add("Chờ flush ảnh thuyền & nhặt đủ đồ ban ngày (3 manh mối + túi đất + thuyền + bức vẽ)", () =>
            {
                RestoreCameraOffsetIfNeeded();
                var tank = UnityEngine.Object.FindFirstObjectByType<M0WaterTankInteractable>();
                tank.Interact();
                var notes = UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var n in notes)
                {
                    if (n.Kind == M0NoteKind.PeakeDiary1812
                        || n.Kind == M0NoteKind.OllieSuitcaseSoil
                        || n.Kind == M0NoteKind.AdoptLedgerSafe
                        || n.Kind == M0NoteKind.OllieWishDrawing)
                    {
                        n.Interact();
                        M0.CloseModal();
                    }
                }
            }, () => Elapsed > 0.40f, 8f, () =>
            {
                var ollie = M0.Loop.GetChildProgress("ollie");
                if (!ollie.hasRelic) return "Chưa nhặt được Con thuyền gỗ nhỏ ban ngày";
                if (!ollie.knowsRealName) return "Chưa biết tên thật Ollie";
                if (ollie.stage != ChildStage.LacLoi) return "Đọc manh mối ban ngày không được nhảy cóc sang NhanRa (hiện: " + ollie.stage + ")";
                if (!ollie.readClues.Contains(0) || !ollie.readClues.Contains(2) || !ollie.readClues.Contains(3))
                    return "Thiếu 1 trong 3 manh mối ban ngày (readClues=" + string.Join(",", ollie.readClues) + ")";
                if (!M0.HasGraveSoil) return "Thiếu Túi đất mộ mẹ";
                if (!ollie.hasWishItem) return "Thiếu Bức vẽ của Ollie";
                return null;
            });

            Add("Ngủ giường Nhà Hale sang Đêm Ngày 1", () =>
            {
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                bed.Interact();
            }, () => Elapsed > 0.35f, 8f, () =>
            {
                if (!M0.Loop.IsNight) return "Ngủ xong phải chuyển sang Ban Đêm";
                if (M0.Loop.WaterTankDrained) return "Ban đêm bể nước phải dâng";
                var hk = HousekeeperAI.Instance;
                if (hk == null || hk.transform.position.y > 14f) return "Ban đêm Bà Peake phải xuống tầng trệt";
                return null;
            });

            Add("Đêm: kiểm tra Bà Peake rọi đèn pin & làm tắt đốm sáng khi < 7.5m", () =>
            {
                var hk = HousekeeperAI.Instance;
                hk.PoseAt(new Vector3(93.00f, 11.08f, 15.00f), 180f);
                PlacePlayerLookingAt(new Vector3(93.0f, 12.68f, 10.0f), hk.transform.position + Vector3.up * 1.55f);
                SetFlashlight(true);
            }, () =>
            {
                var hk = HousekeeperAI.Instance;
                return Elapsed > 0.9f && hk != null && (hk.BeingLit || hk.LightExposure01 > 0.05f || hk.BlindedStun);
            }, 6f, () =>
            {
                var hk = HousekeeperAI.Instance;
                if (hk == null) return "Không thấy HousekeeperAI";
                if (!hk.GetComponent<NavMeshAgent>().isOnNavMesh) return "Bà Peake không nằm trên NavMesh tầng trệt";
                if (hk.LightExposure01 <= 0f && !hk.BlindedStun) return "Đèn pin không tích tụ chói mắt lên Bà Peake";
                SetFlashlight(false);
                return null;
            });

            Add("Đêm: xác nhận đốm sáng Ollie tắt khi Bà Peake < 7.5m", () =>
            {
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                ollie.transform.position = new Vector3(74.0f, 11.00f, 19.2f);
                HousekeeperAI.Instance?.PoseAt(new Vector3(74.0f, 11.08f, 16.5f), 0f);
            }, () => Elapsed > 0.25f, 5f, () =>
            {
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                if (ollie.IsVisualVisible || ollie.CanInteract())
                    return "Đốm sáng Ollie phải tắt khi Bà Peake ở gần (< 7.5m)";
                // Đưa Bà Peake ra hành lang phía Đông để đốm sáng hiện lại
                HousekeeperAI.Instance?.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 0f);
                return null;
            });

            Add("Đêm Bếp: đọc vết cào nắp bể & chụp đốm sáng Ollie (r5b_wisp_night.png)", () =>
            {
                HousekeeperAI.Instance?.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 0f);
                SetFlashlight(false);
                var notes = UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var n in notes)
                {
                    if (n.Kind == M0NoteKind.TankScratchesNight)
                    {
                        n.Interact();
                        M0.CloseModal();
                        break;
                    }
                }
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                ollie.transform.position = new Vector3(74.40f, 11.00f, 19.2f);
                PlacePlayerLookingAt(new Vector3(74.40f, 12.60f, 16.8f), ollie.transform.position + Vector3.up * 1.05f);
            }, () => Elapsed > 0.45f, 8f, () =>
            {
                var prog = M0.Loop.GetChildProgress("ollie");
                if (!prog.readClues.Contains(1)) return "Chưa đọc được vết cào nắp bể ban đêm";
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                if (!ollie.IsVisualVisible || !ollie.CanInteract()) return "Đốm sáng Ollie không hiện khi Bà Peake ở xa";
                if (prog.stage != ChildStage.LacLoi) return "Ollie phải còn ở LacLoi trước khi gọi tên";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r5b_wisp_night.png");
                return null;
            });

            Add("Gọi tên Ollie (LacLoi -> NhanRa) & rắc đất (bình tĩnh 30s, 3->2) + chụp r5b_calm.png", () =>
            {
                HousekeeperAI.Instance?.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 0f);
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                ollie.transform.position = new Vector3(74.40f, 11.00f, 19.2f);
                PlacePlayerLookingAt(new Vector3(74.40f, 12.60f, 16.8f), ollie.transform.position + Vector3.up * 1.05f);
                ollie.Interact(); // gọi tên: LacLoi -> NhanRa
                ollie.Interact(); // rắc đất: bình tĩnh 30s, trừ 1/3 lượt
            }, () => Elapsed > 0.45f, 8f, () =>
            {
                var prog = M0.Loop.GetChildProgress("ollie");
                if (prog.stage != ChildStage.NhanRa) return "Ollie phải ở NhanRa sau khi gọi tên (hiện: " + prog.stage + ")";
                if (M0.Loop.counterUsesRemaining != 2) return "Lượt vật gọi hồn phải trừ từ 3 xuống 2 (hiện: " + M0.Loop.counterUsesRemaining + ")";
                float remainCalm = prog.counterCalmUntil - Time.time;
                if (remainCalm < 25f || remainCalm > 31f) return $"Thời gian bình tĩnh không đúng ~30s (còn: {remainCalm:F1}s)";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r5b_calm.png");
                return null;
            });

            Add("Trao thuyền (CamOn) -> trao bức vẽ (TryCompleteWish -> Giải thoát) + chụp r5b_freed.png", () =>
            {
                HousekeeperAI.Instance?.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 0f);
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                ollie.transform.position = new Vector3(74.0f, 11.00f, 19.2f);
                PlacePlayerLookingAt(new Vector3(74.0f, 12.60f, 16.6f), ollie.transform.position + Vector3.up * 1.65f);
                ollie.Interact(); // trao thuyền -> CamOn
                ollie.Interact(); // trao bức vẽ -> TryCompleteWish -> SanSangSieuThoat + hiệu ứng giải thoát >= 2s
                releaseStartedAt = EditorApplication.timeSinceStartup;
            }, () => Elapsed > 0.85f, 8f, () =>
            {
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                if (!M0.Loop.IsChildFreed("ollie")) return "Ollie chưa đạt trạng thái giải thoát (IsChildFreed=false)";
                if (!ollie.IsReleasing) return "Hiệu ứng giải thoát phải còn chạy ở t=0.85s (>= 2s)";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r5b_freed.png");
                return null;
            });

            Add("Chờ hiệu ứng giải thoát kết thúc (>= 2s), kiểm đốm sáng tắt hẳn & chụp r5b_hud.png", null, () =>
            {
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                if (ollie != null && !ollie.IsReleasing && releaseDurationMeasured <= 0)
                    releaseDurationMeasured = EditorApplication.timeSinceStartup - releaseStartedAt;
                return ollie != null && !ollie.IsReleasing && Elapsed > 2.1f;
            }, 8f, () =>
            {
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                Log($"  releaseDuration={releaseDurationMeasured:F2}s (req >= 2.0s)");
                if (releaseDurationMeasured < 1.95) return $"Hiệu ứng giải thoát quá ngắn ({releaseDurationMeasured:F2}s)";
                if (ollie.IsVisualVisible || ollie.IsPuddleVisible || ollie.CanInteract())
                    return "Đốm sáng Ollie phải tắt hoàn toàn sau khi giải thoát";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r5b_hud.png");
                return null;
            });

            Add("Lưu & nạp lại slot 2 lúc ban đêm: xác nhận đốm sáng Ollie không hiện lại", () =>
            {
                prevM0BeforeReload = M0;
                SaveSystem.CurrentSlot = 2;
                GameManager.Instance?.SaveNow(showToast: false);
                SaveSystem.PendingLoad = SaveSystem.ReadSlot(2);
                GameFlow.VerticalSliceM0 = SaveSystem.PendingLoad != null && !string.IsNullOrEmpty(SaveSystem.PendingLoad.m0StateJson);
                GameFlow.PendingStart = StartMode.Continue;
                ModalUI.Reset();
                UI.LoadingScreen.Load();
            }, () => !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && SaveSystem.PendingLoad == null && Elapsed > 2.0f, 30f, () =>
            {
                if (!M0.Loop.IsNight) return "Nạp lại save đêm Ngày 1 nhưng không còn ban đêm";
                if (!M0.Loop.IsChildFreed("ollie")) return "Mất trạng thái IsChildFreed(\"ollie\") sau khi nạp save";
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                if (ollie == null) return "Không tìm thấy M0OllieWisp sau nạp save";
                if (ollie.IsVisualVisible || ollie.IsPuddleVisible || ollie.CanInteract())
                    return "Đốm sáng Ollie hiện lại sau khi nạp save!";
                return null;
            }, true);

            Add("Kiểm cuối telemetry & kết thúc lượt thử", null, () => Elapsed > 0.35f, 5f, () =>
            {
                if (!M0.Loop.IsChildFreed("ollie")) return "Ollie chưa giải thoát ở bước cuối";
                if (M0.Loop.telemetry.Count > 0 && M0.Loop.telemetry[0].deathsPeake > 0)
                    return "Người chơi bị giết ngoài ý muốn trong lượt thử";
                if (!File.Exists("Temp/Blackwood/m0_telemetry.log")) return "Chưa ghi file telemetry M0";
                return null;
            });
        }

        private static StoryChildWisp FindChildWisp(string childKey)
        {
            var wisps = UnityEngine.Object.FindObjectsByType<StoryChildWisp>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < wisps.Length; i++)
                if (wisps[i] != null && string.Equals(wisps[i].ChildKey, childKey, StringComparison.OrdinalIgnoreCase))
                    return wisps[i];
            return null;
        }

        private static StoryClueInteractable FindStoryClue(string collectedId)
        {
            var clues = UnityEngine.Object.FindObjectsByType<StoryClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < clues.Length; i++)
                if (clues[i] != null && string.Equals(clues[i].CollectedId, collectedId, StringComparison.OrdinalIgnoreCase))
                    return clues[i];
            return null;
        }

        private static StoryWishTargetInteractable FindWishTarget(string childKey)
        {
            var targets = UnityEngine.Object.FindObjectsByType<StoryWishTargetInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < targets.Length; i++)
                if (targets[i] != null && string.Equals(targets[i].ChildKey, childKey, StringComparison.OrdinalIgnoreCase))
                    return targets[i];
            return null;
        }

        private static void OpenUnlockedDoorsOnRoute(params string[] doorNames)
        {
            var doors = UnityEngine.Object.FindObjectsByType<Blackwood.Interaction.DoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var d in doors)
            {
                if (d == null || d.IsLocked || d.IsOpen) continue;
                foreach (var n in doorNames)
                {
                    if (d.name == n || d.DoorId == n)
                    {
                        d.Interact();
                        break;
                    }
                }
            }
        }

        private static void BuildTobySteps()
        {
            steps.Clear();
            void Add(string name, Action enter, Func<bool> done, float timeout = 14f, Func<string> check = null, bool critical = false)
                => steps.Add(new Step { Name = name, Enter = enter, Done = done, Timeout = timeout, Check = check, Critical = critical });

            Add("Vào bản B (slot 2) từ Menu", () =>
            {
                prevM0BeforeReload = M0;
                SaveSystem.CurrentSlot = 2;
                SaveSystem.PendingLoad = null;
                GameFlow.PendingCharacter = PlayerCharacter.Evelyn;
                GameFlow.VerticalSliceM0 = true;
                GameFlow.PendingStart = StartMode.M0Slice;
                ModalUI.Reset();
                UI.LoadingScreen.Load();
            }, () => !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && Elapsed > 1.0f, 30f, () =>
            {
                PC.mouseSensitivity = 0f;
                if (SaveSystem.CurrentSlot != 2) return "Không đúng slot 2";
                if (M0.Loop.TotalDays != 2) return "Phải là cấu hình 2 ngày";
                return null;
            }, true);

            Add("Hoàn tất Ollie (API StoryLoopState) & ngủ sang Sáng Ngày 2", () =>
            {
                // Dùng API StoryLoopState thuần (không chạm trạng thái GameFlow) để giải thoát Ollie và chuyển sang Sáng Ngày 2
                var loop = M0.Loop;
                var ollie = loop.GetChildProgress("ollie");
                loop.TryLearnRealName("ollie");
                loop.AddCounter("ollie");
                ollie.hasRelic = true;
                ollie.hasWishItem = true;
                loop.SleepAtBed(); // Đêm 1
                loop.TryCallChildName("ollie");
                loop.TryUseCounterOnChild("ollie", Time.time, true);
                loop.TryDeliverRelic("ollie", Time.time);
                loop.TryCompleteWish("ollie");
                M0.SleepAndAdvance(); // Sáng Ngày 2 (hồi 3/3 lượt chung)
                M0.SyncAllCluesFromLoop();
                M0.RefreshHud();
            }, () => Elapsed > 0.45f, 8f, () =>
            {
                if (M0.Loop.currentDay != 2 || M0.Loop.IsNight) return $"Phải ở Sáng Ngày 2 (hiện: Day {M0.Loop.currentDay}, Night={M0.Loop.IsNight})";
                if (!M0.Loop.IsChildFreed("ollie")) return "Ollie chưa đạt trạng thái giải thoát";
                if (M0.Loop.counterUsesRemaining != 3) return "Bình minh Ngày 2 phải hồi 3/3 lượt chung";
                return null;
            }, true);

            Add("Ngày 2 Hầm sập: chụp r6_tunnel.png (bàn tay xương + viên bi + bản đồ phấn, có đèn pin)", () =>
            {
                SetFlashlight(true);
                // Hạ camera sát sàn hơn (chân ở y=-2.88 > sàn -2.94) để gom rõ cả BW_ChalkMap trên V11_TunnelBoards lẫn V11_SkeletonHand + BW_ClayMarble dưới đèn pin
                if (PC != null && PC.playerCamera != null)
                {
                    savedCamLocal = PC.playerCamera.localPosition;
                    camLocalSaved = true;
                    PC.playerCamera.localPosition = new Vector3(0f, 0.78f, 0.15f);
                }
                PlacePlayerLookingAt(new Vector3(93.62f, -2.10f, -97.72f), new Vector3(93.08f, -2.74f, -95.75f));
            }, () => Elapsed > 0.6f, 8f, () =>
            {
                var fl = UnityEngine.Object.FindFirstObjectByType<FlashlightItem>();
                if (fl == null || !fl.IsOn) return "Đèn pin phải bật khi chụp r6_tunnel.png";
                var marble = FindStoryClue("toby_relic_marble");
                var map = FindStoryClue("toby_wish_chalkmap");
                if (marble == null || map == null) return "Thiếu M0_TobyClayMarble hoặc M0_TobyChalkMap";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r6_tunnel.png");
                return null;
            });

            Add("Ngày 2 Hầm & Phòng Tám Người: nhặt Viên bi, Bản đồ phấn & đọc 3 manh mối ban ngày", () =>
            {
                RestoreCameraOffsetIfNeeded();
                SetFlashlight(false);
                var ids = new[] { "toby_clue_0", "toby_clue_1", "toby_clue_2", "toby_relic_marble", "toby_wish_chalkmap" };
                foreach (var id in ids)
                {
                    var c = FindStoryClue(id);
                    if (c != null)
                    {
                        c.Interact();
                        M0.CloseModal();
                    }
                }
            }, () => Elapsed > 0.45f, 8f, () =>
            {
                var toby = M0.Loop.GetChildProgress("toby");
                if (!toby.knowsRealName) return "Chưa biết tên thật Toby sau khi đọc nhật ký 21/12 & bản nhạc ru";
                if (toby.stage != ChildStage.LacLoi) return "Đọc manh mối ban ngày không được nhảy cóc khỏi LacLoi";
                if (!toby.readClues.Contains(0) || !toby.readClues.Contains(1) || !toby.readClues.Contains(2))
                    return "Thiếu manh mối ban ngày của Toby (" + string.Join(",", toby.readClues) + ")";
                if (!toby.hasRelic) return "Chưa nhặt được Viên bi đất nung";
                if (!toby.hasWishItem) return "Chưa nhặt được Bản đồ phấn";
                var chalkWall = FindStoryClue("toby_clue_3");
                if (chalkWall == null || chalkWall.CanInteract()) return "Hình phấn trên vách hầm phải khóa ban ngày";
                var wisp = FindChildWisp("toby");
                if (wisp == null || wisp.IsVisualVisible) return "Đốm sáng Toby không được hiện ban ngày";
                return null;
            });

            Add("Ngày 2 Phòng Trẻ Em tầng 2: chụp r6_musicbox.png & nhặt Hộp nhạc gỗ", () =>
            {
                SetFlashlight(false);
                var mb = FindStoryClue("toby_counter_musicbox");
                Vector3 mbPos = mb != null ? mb.transform.position : new Vector3(68.20f, 18.70f, 20.60f);
                PlacePlayerLookingAt(new Vector3(69.25f, 19.68f, 21.25f), mbPos + Vector3.up * 0.12f);
            }, () => Elapsed > 0.55f, 8f, () =>
            {
                var mb = FindStoryClue("toby_counter_musicbox");
                if (mb == null || !mb.CanInteract()) return "Không tương tác được M0_TobyMusicBox";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r6_musicbox.png");
                return null;
            });

            Add("Nhặt Hộp nhạc gỗ & ngủ giường Nhà Hale sang Đêm Ngày 2", () =>
            {
                var mb = FindStoryClue("toby_counter_musicbox");
                if (mb != null) { mb.Interact(); M0.CloseModal(); }
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                bed.Interact();
            }, () => Elapsed > 0.55f, 8f, () =>
            {
                if (!M0.Loop.HasCounter("toby")) return "Chưa sở hữu Hộp nhạc gỗ (HasCounter toby = false)";
                if (!M0.Loop.IsNight || M0.Loop.currentDay != 2) return "Phải chuyển sang Đêm Ngày 2";
                var hk = HousekeeperAI.Instance;
                if (hk == null || !hk.GetComponent<NavMeshAgent>().isOnNavMesh) return "Bà Peake không ở trên NavMesh Đêm 2";
                return null;
            });

            Add("Đêm 2 Hầm sập: đọc hình phấn ban đêm & chụp r6_wisp_toby.png (đốm sáng vàng đất sát sàn)", () =>
            {
                SetFlashlight(false);
                var wall = FindStoryClue("toby_clue_3");
                if (wall != null && wall.CanInteract()) { wall.Interact(); M0.CloseModal(); }
                var wisp = FindChildWisp("toby");
                Vector3 wp = wisp != null ? wisp.transform.position : new Vector3(93.30f, -2.94f, -95.28f);
                // Sàn hầm y=-2.94 -> mắt người chơi ở y=-1.26 (chân ở y=-2.86, luôn nằm trên sàn hầm)
                PlacePlayerLookingAt(new Vector3(93.45f, -1.26f, -96.90f), wp + Vector3.up * 0.28f);
            }, () => Elapsed > 0.6f, 8f, () =>
            {
                var toby = M0.Loop.GetChildProgress("toby");
                if (!toby.readClues.Contains(3)) return "Chưa đọc được hình vẽ phấn ban đêm (clue 3)";
                var wisp = FindChildWisp("toby");
                if (wisp == null || !wisp.IsVisualVisible || !wisp.CanInteract()) return "Đốm sáng Toby không hiện ban đêm";
                if (toby.stage != ChildStage.LacLoi) return "Toby phải còn ở LacLoi trước khi gọi tên";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r6_wisp_toby.png");
                return null;
            });

            Add("Gọi tên Toby -> mở Hộp nhạc gỗ (40s, trừ 1 lượt chung 3->2) & chụp r6_calm.png", () =>
            {
                var wisp = FindChildWisp("toby");
                Vector3 wp = wisp != null ? wisp.transform.position : new Vector3(93.30f, -2.94f, -95.28f);
                PlacePlayerLookingAt(new Vector3(93.45f, -1.26f, -96.90f), wp + Vector3.up * 0.28f);
                wisp.Interact(); // gọi tên: LacLoi -> NhanRa
                wisp.Interact(); // mở hộp nhạc gỗ: 40s, trừ 1 lượt chung
            }, () => Elapsed > 0.6f, 8f, () =>
            {
                var toby = M0.Loop.GetChildProgress("toby");
                var wisp = FindChildWisp("toby");
                if (toby.stage != ChildStage.NhanRa) return "Toby phải ở NhanRa sau khi gọi tên (hiện: " + toby.stage + ")";
                if (M0.Loop.counterUsesRemaining != 2) return "Lượt chung phải trừ từ 3 xuống 2 (hiện: " + M0.Loop.counterUsesRemaining + ")";
                float rem = toby.counterCalmUntil - Time.time;
                if (rem < 35f || rem > 41f) return $"Thời gian nằm yên Toby không đúng ~40s (còn: {rem:F1}s)";
                Log($"  toby_calm rem={rem:F1}s musicPlaying={wisp.IsCalmAudioPlaying}");
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r6_calm.png");
                return null;
            });

            Add("Đặt Viên bi đất nung cho Toby (NhanRa -> CamOn) & nhận nhiệm vụ nguyện vọng đồng hồ tầng 2", () =>
            {
                var wisp = FindChildWisp("toby");
                wisp.Interact(); // trao Viên bi -> CamOn
            }, () => Elapsed > 0.35f, 8f, () =>
            {
                var toby = M0.Loop.GetChildProgress("toby");
                if (toby.stage != ChildStage.CamOn) return "Toby phải lên CamOn sau khi đặt Viên bi (hiện: " + toby.stage + ")";
                return null;
            });

            Add("Đêm 2 Tầng 2 Đồng hồ lớn: đặt Bản đồ phấn -> Toby giải thoát (>= 2s) & chụp r6_clock.png", () =>
            {
                // Đưa Bà Peake xuống hành lang tầng trệt phía Đông để không cản góc chụp đồng hồ tầng 2
                HousekeeperAI.Instance?.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 0f);
                SetFlashlight(false);
                var clock = FindWishTarget("toby");
                Vector3 cp = clock != null ? clock.transform.position : new Vector3(79.30f, 18.00f, 21.50f);
                PlacePlayerLookingAt(new Vector3(81.55f, 19.60f, 21.50f), cp + Vector3.up * 1.45f);
                clock.Interact(); // đặt Bản đồ phấn -> TryCompleteWish -> giải thoát + hiệu ứng >= 2s
                releaseStartedAt = EditorApplication.timeSinceStartup;
            }, () => Elapsed > 0.85f, 8f, () =>
            {
                var clock = FindWishTarget("toby");
                if (!M0.Loop.IsChildFreed("toby")) return "Toby chưa giải thoát sau khi đặt Bản đồ phấn vào đồng hồ lớn";
                if (!M0.Loop.curseBroken) return "Cả Ollie và Toby đã giải thoát nhưng curseBroken = false";
                if (clock == null || !clock.IsReleasing) return "Hiệu ứng giải thoát tại đồng hồ lớn phải còn chạy ở t=0.85s (>= 2s)";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r6_clock.png");
                return null;
            });

            Add("Chờ hiệu ứng giải thoát kết thúc (>= 2s), kiểm đốm sáng Toby tắt hẳn & chụp r6_freed_hud.png", () =>
            {
                // Bật nhẹ đèn pin và hiện mục tiêu để ảnh HUD cuối rõ cả đồng hồ có Bản đồ phấn lẫn HUD 2 em Đã giải thoát
                SetFlashlight(true);
                UnityEngine.Object.FindFirstObjectByType<Blackwood.UI.ObjectiveTracker>()?.Show();
            }, () =>
            {
                var clock = FindWishTarget("toby");
                if (clock != null && !clock.IsReleasing && releaseDurationMeasured <= 0)
                    releaseDurationMeasured = EditorApplication.timeSinceStartup - releaseStartedAt;
                return clock != null && !clock.IsReleasing && Elapsed > 2.2f;
            }, 8f, () =>
            {
                var clock = FindWishTarget("toby");
                var wisp = FindChildWisp("toby");
                Log($"  toby_releaseDuration={releaseDurationMeasured:F2}s (req >= 2.0s)");
                if (releaseDurationMeasured < 1.95) return $"Hiệu ứng giải thoát Toby quá ngắn ({releaseDurationMeasured:F2}s)";
                if (wisp != null && (wisp.IsVisualVisible || wisp.CanInteract()))
                    return "Đốm sáng Toby dưới hầm phải tắt hoàn toàn sau khi giải thoát";
                if (clock != null && !clock.IsPlacedVisualVisible)
                    return "Bản đồ phấn đặt trên đồng hồ lớn phải hiện rõ";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r6_freed_hud.png");
                return null;
            });

            Add("Lưu & nạp lại slot 2 lúc Đêm 2: xác nhận Ollie & Toby giữ trạng thái đã giải thoát", () =>
            {
                prevM0BeforeReload = M0;
                SaveSystem.CurrentSlot = 2;
                GameManager.Instance?.SaveNow(showToast: false);
                SaveSystem.PendingLoad = SaveSystem.ReadSlot(2);
                GameFlow.VerticalSliceM0 = SaveSystem.PendingLoad != null && !string.IsNullOrEmpty(SaveSystem.PendingLoad.m0StateJson);
                GameFlow.PendingStart = StartMode.Continue;
                ModalUI.Reset();
                UI.LoadingScreen.Load();
            }, () => !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && SaveSystem.PendingLoad == null && Elapsed > 2.0f, 30f, () =>
            {
                if (!M0.Loop.IsChildFreed("ollie") || !M0.Loop.IsChildFreed("toby"))
                    return "Mất trạng thái giải thoát Ollie/Toby sau nạp save";
                var wisp = FindChildWisp("toby");
                if (wisp != null && (wisp.IsVisualVisible || wisp.CanInteract()))
                    return "Đốm sáng Toby hiện lại sau khi nạp save!";
                var clock = FindWishTarget("toby");
                if (clock != null && !clock.IsPlacedVisualVisible)
                    return "Bản đồ phấn trên đồng hồ mất sau khi nạp save";
                return null;
            }, true);
        }

        private static void BuildR6AutoWalkSteps()
        {
            steps.Clear();
            void Add(string name, Action enter, Func<bool> done, float timeout = 60f, Func<string> check = null, bool critical = false)
                => steps.Add(new Step { Name = name, Enter = enter, Done = done, Timeout = timeout, Check = check, Critical = critical });

            Add("Vào bản B (slot 2) chuẩn bị kiểm tra đi bộ AutoWalker", () =>
            {
                prevM0BeforeReload = M0;
                SaveSystem.CurrentSlot = 2;
                SaveSystem.PendingLoad = null;
                GameFlow.PendingCharacter = PlayerCharacter.Evelyn;
                GameFlow.VerticalSliceM0 = true;
                GameFlow.PendingStart = StartMode.M0Slice;
                ModalUI.Reset();
                UI.LoadingScreen.Load();
            }, () => !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && Elapsed > 1.0f, 30f, () =>
            {
                PC.mouseSensitivity = 0f;
                return null;
            }, true);

            Add("AutoWalker Tuyến 1: Giường Nhà Hale -> Hầm Nhà Hale -> Đoạn hầm sập -> Phòng Tám Người", () =>
            {
                // Mở các cửa bản lề không khóa nằm trên tuyến đi (kể cả cửa hầm gần chân cầu thang Asylum)
                OpenUnlockedDoorsOnRoute("Villa1_Door_B_2", "Villa1_Door_B (1)", "Villa1_Door_B_4", "MainDoor_Hinge", "DoorD_Left", "DoorD_Right");
                foreach (var d in UnityEngine.Object.FindObjectsByType<Blackwood.Interaction.DoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (d != null && !d.IsLocked && !d.IsOpen && d.transform.position.z < -90f && d.transform.position.y < 1f)
                        d.Interact();
                var pts = new[]
                {
                    new Vector3(89.5f, 10.6f, -62.4f),   // rời giường Nhà Hale sang sảnh trung tâm
                    new Vector3(88.0f, 10.6f, -70.0f),   // tới hành lang mở x=88
                    new Vector3(88.0f, 10.6f, -79.5f),   // đi qua cửa vòm x=88 về phía Nam
                    new Vector3(83.0f, 10.6f, -79.5f),   // hành lang ngang tầng trệt Villa 2 (tránh mép cầu thang x<=80)
                    new Vector3(83.0f, 10.6f, -89.0f),   // đi thẳng lối mở x=83 qua phía Nam cầu thang xuống hầm
                    new Vector3(72.2f, 10.6f, -89.0f),   // đầu cầu thang B_1 (cửa Villa1_Door_B_4)
                    new Vector3(72.2f, 5.6f, -77.6f),    // cuối dốc Villa2_Ramp_B1
                    new Vector3(75.5f, 4.5f, -76.9f),    // đầu dốc Villa2_Ramp_B2
                    new Vector3(81.2f, 1.0f, -76.9f),    // chiếu nghỉ Villa2_BasementLanding (nhật ký 21/12)
                    new Vector3(84.2f, 1.0f, -77.6f),    // qua MainDoor_Hinge vào Asylum tầng 1
                    new Vector3(91.5f, 1.0f, -77.6f),    // vào hành lang trung tâm tầng 1 Asylum
                    new Vector3(91.5f, 1.0f, -94.1f),    // đầu cầu thang Asylum xuống tầng hầm (đi Đông -> Tây)
                    new Vector3(81.5f, -2.9f, -94.1f),   // chân cầu thang Asylum_StairRamp_Basement
                    new Vector3(77.5f, -2.9f, -94.1f),   // đi thẳng Tây ra hành lang tầng hầm (tránh góc tường z=-95.15)
                    new Vector3(77.5f, -2.9f, -100.0f),  // rẽ Nam vào hành lang chính tầng hầm (z=-100)
                    new Vector3(93.4f, -2.9f, -100.0f),  // đi Đông tới ngã rẽ đoạn hầm sập
                    new Vector3(93.4f, -2.9f, -96.2f),   // đoạn hầm sập (bàn tay xương, xẻng, bản đồ phấn, đốm sáng Toby)
                    new Vector3(91.6f, -2.9f, -100.5f),  // trước cửa đôi Morgue
                    new Vector3(91.6f, -2.9f, -104.5f),  // vào Phòng Tám Người (Morgue - bản nhạc ru)
                };
                var straight = new bool[pts.Length];
                for (int i = 0; i < straight.Length; i++) straight[i] = true;
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, straight, walkSpeed: 5.5f);
            }, () => Elapsed > 1.0f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 55f, () =>
            {
                foreach (var l in Blackwood.DebugTools.BlackwoodAutoWalker.Log) Log("  [Route1] " + l);
                if (!Blackwood.DebugTools.BlackwoodAutoWalker.Success)
                    return "AutoWalker Tuyến 1 bị kẹt: " + string.Join(" | ", Blackwood.DebugTools.BlackwoodAutoWalker.Log);
                return null;
            });

            Add("AutoWalker Tuyến 2: Tầng trệt Foyer -> Cầu thang -> Đồng hồ lớn tầng 2 -> Phòng Trẻ Em (Hộp nhạc)", () =>
            {
                OpenUnlockedDoorsOnRoute("Door_95_13_22", "Door_79_20_25", "Door_79_20_17");
                PlacePlayerLookingAt(new Vector3(80.70f, 12.68f, 11.50f), new Vector3(85.0f, 12.68f, 16.0f));
                var pts = new[]
                {
                    new Vector3(80.70f, 11.08f, 11.50f), // Foyer
                    new Vector3(80.50f, 18.08f, 21.50f), // Trước V11_GrandfatherClock tầng 2
                    new Vector3(79.35f, 18.08f, 25.30f), // Hành lang trước Phòng Trẻ Em
                    new Vector3(69.50f, 18.08f, 20.60f), // Trong Phòng Trẻ Em cạnh V11_MusicBox
                };
                var straight = new[] { false, false, false, false };
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, straight, walkSpeed: 5.5f);
            }, () => Elapsed > 1.0f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 55f, () =>
            {
                foreach (var l in Blackwood.DebugTools.BlackwoodAutoWalker.Log) Log("  [Route2] " + l);
                if (!Blackwood.DebugTools.BlackwoodAutoWalker.Success)
                    return "AutoWalker Tuyến 2 bị kẹt: " + string.Join(" | ", Blackwood.DebugTools.BlackwoodAutoWalker.Log);
                return null;
            });
        }

        private static void BuildTwoDaysSteps()
        {
            steps.Clear();
            void Add(string name, Action enter, Func<bool> done, float timeout = 15f, Func<string> check = null, bool critical = false)
                => steps.Add(new Step { Name = name, Enter = enter, Done = done, Timeout = timeout, Check = check, Critical = critical });

            Add("Vào bản B (slot 2) từ Menu", () =>
            {
                prevM0BeforeReload = M0;
                SaveSystem.CurrentSlot = 2;
                SaveSystem.PendingLoad = null;
                GameFlow.PendingCharacter = PlayerCharacter.Evelyn;
                GameFlow.VerticalSliceM0 = true;
                GameFlow.PendingStart = StartMode.M0Slice;
                ModalUI.Reset();
                UI.LoadingScreen.Load();
            }, () => !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && Elapsed > 1.0f, 30f, () =>
            {
                PC.mouseSensitivity = 0f;
                if (SaveSystem.CurrentSlot != 2) return "Không đúng slot 2";
                if (M0.Loop.TotalDays != 2 || M0.Loop.currentDay != 1 || M0.Loop.IsNight)
                    return $"Phải bắt đầu ở Ngày 1/2 Sáng (hiện: {M0.Loop.currentDay}/{M0.Loop.TotalDays}, Night={M0.Loop.IsNight})";
                if (M0.Loop.CalendarUnlocked) return "Lịch không được mở ở Ngày 1";
                return null;
            }, true);

            Add("Ngày 1: nhặt đủ đồ ban ngày của Ollie theo đường R5b", () =>
            {
                var tank = UnityEngine.Object.FindFirstObjectByType<M0WaterTankInteractable>();
                tank.Interact();
                var notes = UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var n in notes)
                {
                    if (n.Kind == M0NoteKind.PeakeDiary1812
                        || n.Kind == M0NoteKind.OllieSuitcaseSoil
                        || n.Kind == M0NoteKind.AdoptLedgerSafe
                        || n.Kind == M0NoteKind.OllieWishDrawing)
                    {
                        n.Interact();
                        M0.CloseModal();
                    }
                }
            }, () => Elapsed > 0.35f, 8f, () =>
            {
                var ollie = M0.Loop.GetChildProgress("ollie");
                if (!ollie.hasRelic || !ollie.knowsRealName || !M0.HasGraveSoil || !ollie.hasWishItem)
                    return "Thiếu đồ ban ngày của Ollie";
                return null;
            });

            Add("Ngủ giường Nhà Hale sang Đêm Ngày 1", () =>
            {
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                bed.Interact();
            }, () => Elapsed > 0.4f, 8f, () =>
            {
                if (!M0.Loop.IsNight || M0.Loop.currentDay != 1) return "Phải ở Đêm Ngày 1";
                if (!M0.Loop.IsChildAvailableTonight("ollie")) return "Đêm 1 phải mở đốm sáng Ollie";
                if (M0.Loop.IsChildAvailableTonight("toby")) return "Đêm 1 không được mở đốm sáng Toby";
                return null;
            }, true);

            Add("Đêm 1 Hầm sập: kiểm tra KHÔNG có đốm sáng Toby & chụp r7_night1_no_toby.png", () =>
            {
                SetFlashlight(true);
                var wisp = FindChildWisp("toby");
                Vector3 wp = wisp != null ? wisp.transform.position : new Vector3(93.30f, -2.94f, -95.28f);
                PlacePlayerLookingAt(new Vector3(93.45f, -1.26f, -96.90f), wp + Vector3.up * 0.28f);
            }, () => Elapsed > 0.55f, 8f, () =>
            {
                var wisp = FindChildWisp("toby");
                if (wisp == null) return "Không tìm thấy StoryChildWisp của Toby";
                if (wisp.IsVisualVisible || wisp.CanInteract())
                    return "Đêm 1 đốm sáng Toby phải ẩn hoàn toàn";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r7_night1_no_toby.png");
                return null;
            });

            Add("Đêm 1 Bếp: giải thoát Ollie theo đường R5b", () =>
            {
                SetFlashlight(false);
                HousekeeperAI.Instance?.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 0f);
                var notes = UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var n in notes)
                {
                    if (n.Kind == M0NoteKind.TankScratchesNight)
                    {
                        n.Interact();
                        M0.CloseModal();
                        break;
                    }
                }
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                ollie.transform.position = new Vector3(74.40f, 11.00f, 19.2f);
                PlacePlayerLookingAt(new Vector3(74.40f, 12.60f, 16.8f), ollie.transform.position + Vector3.up * 1.05f);
                ollie.Interact(); // gọi tên
                ollie.Interact(); // rắc đất (3->2)
                ollie.Interact(); // trao thuyền
                ollie.Interact(); // trao bức vẽ -> giải thoát
            }, () => Elapsed > 0.5f, 8f, () =>
            {
                if (!M0.Loop.IsChildFreed("ollie")) return "Ollie chưa giải thoát ở Đêm 1";
                if (M0.Loop.counterUsesRemaining != 2) return $"Lượt chung phải còn 2 sau khi dùng đất (hiện: {M0.Loop.counterUsesRemaining})";
                if (campaignEndedCount != 0) return "Chưa giải thoát Toby nên chưa được phát CampaignEnded";
                return null;
            }, true);

            Add("Ngủ giường Nhà Hale sang Sáng Ngày 2: hiện thẻ NGÀY 2 / 2 & chụp r7_day2_card.png", () =>
            {
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                bed.Interact();
            }, () => Elapsed > 0.65f, 8f, () =>
            {
                if (M0.Loop.currentDay != 2 || M0.Loop.IsNight) return $"Phải ở Sáng Ngày 2 (hiện: Day {M0.Loop.currentDay}, Night={M0.Loop.IsNight})";
                if (!M0.IsDayCardVisible) return "Thẻ chuyển ngày NGÀY 2 / 2 phải đang hiện";
                if (!M0.Loop.CalendarUnlocked) return "Cuốn lịch phải mở từ Ngày 2";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r7_day2_card.png");
                return null;
            }, true);

            Add("Chờ thẻ chuyển ngày mờ hẳn (<= 3s) & mở Cuốn lịch chụp r7_calendar_day2.png", null, () => !M0.IsDayCardVisible && Elapsed > 2.2f, 6f, () =>
            {
                if (M0.IsDayCardVisible) return "Thẻ chuyển ngày không tự tắt trong <= 3s";
                if (M0.Loop.CalendarBoxesMarked != 1) return $"Ngày 2 phải đánh dấu X ở ô ngày 1 (CalendarBoxesMarked={M0.Loop.CalendarBoxesMarked})";
                M0.OpenCalendarModal();
                return null;
            });

            Add("Chụp ảnh Cuốn lịch Ngày 2 (r7_calendar_day2.png) & đóng lịch", null, () => Elapsed > 0.45f, 6f, () =>
            {
                if (!ModalUI.IsAnyOpen) return "Cuốn lịch chưa mở";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r7_calendar_day2.png");
                return null;
            });

            Add("Đóng lịch & nạp lại save Ngày 2 (slot 2) kiểm tra giữ trạng thái", () =>
            {
                M0.CloseModal();
                prevM0BeforeReload = M0;
                SaveSystem.CurrentSlot = 2;
                SaveSystem.PendingLoad = SaveSystem.ReadSlot(2);
                GameFlow.VerticalSliceM0 = SaveSystem.PendingLoad != null && !string.IsNullOrEmpty(SaveSystem.PendingLoad.m0StateJson);
                GameFlow.PendingStart = StartMode.Continue;
                ModalUI.Reset();
                UI.LoadingScreen.Load();
            }, () => !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && SaveSystem.PendingLoad == null && Elapsed > 1.5f, 30f, () =>
            {
                PC.mouseSensitivity = 0f;
                if (M0.Loop.currentDay != 2 || M0.Loop.IsNight) return $"Sau nạp save phải ở Sáng Ngày 2 (hiện: Day {M0.Loop.currentDay}, Night={M0.Loop.IsNight})";
                if (!M0.Loop.IsChildFreed("ollie")) return "Mất trạng thái Ollie đã giải thoát sau nạp save Ngày 2";
                if (!M0.Loop.HasCounter("ollie")) return "Mất vật gọi hồn đã nhặt sau nạp save Ngày 2";
                if (!M0.Loop.HasCollected("m0_clue_OllieSuitcaseSoil")) return "Mất collectedIds sau nạp save Ngày 2";
                if (M0.Loop.counterUsesRemaining != 3) return $"Lượt chung ngày 2 phải hồi 3/3 (hiện: {M0.Loop.counterUsesRemaining})";
                if (!M0.Loop.CalendarUnlocked) return "Mất trạng thái mở lịch sau nạp save Ngày 2";
                if (campaignEndedCount != 0) return "Nạp save Ngày 2 chưa kết thúc không được phát CampaignEnded";
                return null;
            }, true);

            Add("Ngủ sang Đêm Ngày 2 & chụp đốm sáng Toby (r7_night2_toby.png)", () =>
            {
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                bed.Interact();
                SetFlashlight(false);
                var wisp = FindChildWisp("toby");
                Vector3 wp = wisp != null ? wisp.transform.position : new Vector3(93.30f, -2.94f, -95.28f);
                PlacePlayerLookingAt(new Vector3(93.45f, -1.26f, -96.90f), wp + Vector3.up * 0.28f);
            }, () => Elapsed > 0.65f, 8f, () =>
            {
                if (!M0.Loop.IsNight || M0.Loop.currentDay != 2) return "Phải ở Đêm Ngày 2";
                if (!M0.Loop.IsChildAvailableTonight("toby")) return "Đêm 2 phải mở đốm sáng Toby";
                var wisp = FindChildWisp("toby");
                if (wisp == null || !wisp.IsVisualVisible || !wisp.CanInteract())
                    return "Đêm 2 đốm sáng Toby phải hiện và tương tác được";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r7_night2_toby.png");
                return null;
            }, true);

            Add("Đêm 2 không giải thoát Toby -> đẩy tới bình minh sau Đêm 2 -> campaignLost & chụp r7_dawn_lost.png", () =>
            {
                // Đưa người chơi lên sảnh tầng trệt để thấy rõ ánh sáng bình minh & thẻ thua tạm
                PlacePlayerLookingAt(new Vector3(93.0f, 12.60f, 10.0f), new Vector3(93.0f, 12.20f, 16.0f));
                // Dùng API StoryLoopState.Tick đẩy tới bình minh sau Đêm 2 (không gọi GameFlow.Set)
                M0.Loop.Tick(10000f);
            }, () => Elapsed > 0.65f && M0.IsEndCardVisible, 8f, () =>
            {
                if (!M0.Loop.campaignLost) return "Bình minh sau Đêm 2 chưa giải thoát Toby phải đặt campaignLost = true";
                if (M0.Loop.curseBroken) return "Chưa giải thoát Toby nên curseBroken phải false";
                if (campaignEndedCount != 1 || campaignEndedWon != false)
                    return $"StoryEvents.CampaignEnded phải bắn đúng 1 lần với won=false (count={campaignEndedCount}, won={campaignEndedWon})";
                // Gọi lại lần nữa để chắc chắn chỉ bắn 1 lần
                M0.CheckAndHandleCampaignEnd();
                if (campaignEndedCount != 1) return $"StoryEvents.CampaignEnded bị bắn lặp ({campaignEndedCount})";
                var hk = HousekeeperAI.Instance;
                if (hk != null && hk.transform.position.y < 16f)
                    return $"Bà Peake phải dừng/ẩn khi chiến dịch kết thúc (y={hk.transform.position.y:F2})";
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                if (bed != null && bed.CanInteract())
                    return "Tương tác phải dừng khi chiến dịch kết thúc";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/r7_dawn_lost.png");
                return null;
            }, true);

            Add("Chờ flush ảnh cuối r7_dawn_lost.png", null, () => Elapsed > 0.45f, 5f, () => null);
        }

        private static void BuildEndingSteps(bool won)
        {
            steps.Clear();
            void Add(string name, Action enter, Func<bool> done, float timeout = 20f, Func<string> check = null, bool critical = false)
                => steps.Add(new Step { Name = name, Enter = enter, Done = done, Timeout = timeout, Check = check, Critical = critical });

            if (won)
            {
                Add("Vào bản B (slot 2) từ Menu", () =>
                {
                    prevM0BeforeReload = M0;
                    SaveSystem.CurrentSlot = 2;
                    SaveSystem.PendingLoad = null;
                    GameFlow.PendingCharacter = PlayerCharacter.Evelyn;
                    GameFlow.VerticalSliceM0 = true;
                    GameFlow.PendingStart = StartMode.M0Slice;
                    ModalUI.Reset();
                    UI.LoadingScreen.Load();
                }, () => !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && Elapsed > 1.0f, 30f, () =>
                {
                    PC.mouseSensitivity = 0f;
                    if (SaveSystem.CurrentSlot != 2) return "Không đúng slot 2";
                    return null;
                }, true);

                Add("Giải thoát Ollie & ngủ sang Sáng Ngày 2 (lưu slot 2)", () =>
                {
                    var loop = M0.Loop;
                    var ollie = loop.GetChildProgress("ollie");
                    loop.TryLearnRealName("ollie");
                    loop.AddCounter("ollie");
                    ollie.hasRelic = true;
                    ollie.hasWishItem = true;
                    loop.SleepAtBed(); // Đêm 1
                    loop.TryCallChildName("ollie");
                    loop.TryUseCounterOnChild("ollie", Time.time, true);
                    loop.TryDeliverRelic("ollie", Time.time);
                    loop.TryCompleteWish("ollie");
                    M0.SleepAndAdvance(); // Sáng Ngày 2 & tự lưu slot 2
                }, () => Elapsed > 0.45f, 8f, () =>
                {
                    if (!M0.Loop.IsChildFreed("ollie")) return "Ollie chưa giải thoát";
                    if (!SaveSystem.SlotExists(2)) return "Save slot 2 phải tồn tại trước khi về kết thúc";
                    return null;
                }, true);

                Add("Ngày 2 Toby: nhặt đồ & ngủ sang Đêm Ngày 2", () =>
                {
                    var ids = new[] { "toby_clue_0", "toby_clue_1", "toby_clue_2", "toby_relic_marble", "toby_wish_chalkmap", "toby_counter_musicbox" };
                    foreach (var id in ids)
                    {
                        var c = FindStoryClue(id);
                        if (c != null) { c.Interact(); M0.CloseModal(); }
                    }
                    var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                    PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                    bed.Interact();
                }, () => Elapsed > 0.5f, 8f, () =>
                {
                    if (!M0.Loop.IsNight || M0.Loop.currentDay != 2) return "Phải ở Đêm Ngày 2";
                    if (!M0.Loop.HasCounter("toby")) return "Thiếu Hộp nhạc gỗ";
                    return null;
                }, true);

                Add("Đêm 2: hoàn thành chuỗi Toby & trả Bản đồ phấn tại đồng hồ -> Siêu Thoát", () =>
                {
                    var wall = FindStoryClue("toby_clue_3");
                    if (wall != null && wall.CanInteract()) { wall.Interact(); M0.CloseModal(); }
                    var wisp = FindChildWisp("toby");
                    wisp.Interact(); // gọi tên
                    wisp.Interact(); // mở hộp nhạc
                    wisp.Interact(); // đặt viên bi
                    HousekeeperAI.Instance?.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 0f);
                    var clock = FindWishTarget("toby");
                    clock.Interact(); // trả bản đồ -> curseBroken -> CampaignEnded(true)
                }, () => EndingDirector.Instance != null && EndingDirector.Instance.Running && EndingCutscenes.IsPlanBSceneVisible && Elapsed > 3.2f, 16f, () =>
                {
                    if (!M0.Loop.IsChildFreed("toby") || !M0.Loop.curseBroken) return "Toby chưa giải thoát / curseBroken=false";
                    if (campaignEndedCount != 1 || campaignEndedWon != true) return $"CampaignEnded không đúng (count={campaignEndedCount}, won={campaignEndedWon})";
                    if (EndingDirector.Instance.CurrentEndingId != EndingId.PlanBFreed) return "Phải chạy EndingId.PlanBFreed";
                    ScreenCapture.CaptureScreenshot(activeShotDir + "/r8_freed_scene.png");
                    return null;
                }, true);

                Add("Chờ màn chữ SIÊU THOÁT hiện & chụp r8_freed_title.png", null,
                    () => EndingDirector.Instance != null && EndingDirector.Instance.IsTitleScreenVisible && Elapsed > 0.45f, 20f, () =>
                {
                    Log("  PLAYTEST ENDING FREED (màn chữ hiện)");
                    ScreenCapture.CaptureScreenshot(activeShotDir + "/r8_freed_title.png");
                    return null;
                }, true);

                Add("Chờ flush r8_freed_title.png & nhấn tiếp tục sang Credits", null, () => Elapsed > 0.45f, 6f, () =>
                {
                    EndingDirector.Instance?.RequestContinue();
                    return null;
                });

                Add("Chờ Credits bản B cuộn giữa màn hình & chụp r8_credits.png", null,
                    () => CreditsRoll.IsRolling && CreditsRoll.CurrentScrollY > 420f && Elapsed > 0.5f, 20f, () =>
                {
                    ScreenCapture.CaptureScreenshot(activeShotDir + "/r8_credits.png");
                    return null;
                }, true);

                Add("Chờ flush r8_credits.png & bỏ qua Credits về Menu chính", null, () => Elapsed > 0.45f, 6f, () =>
                {
                    CreditsRoll.RequestSkip();
                    return null;
                });
            }
            else
            {
                Add("Vào bản B (slot 2) từ Menu", () =>
                {
                    prevM0BeforeReload = M0;
                    SaveSystem.CurrentSlot = 2;
                    SaveSystem.PendingLoad = null;
                    GameFlow.PendingCharacter = PlayerCharacter.Evelyn;
                    GameFlow.VerticalSliceM0 = true;
                    GameFlow.PendingStart = StartMode.M0Slice;
                    ModalUI.Reset();
                    UI.LoadingScreen.Load();
                }, () => !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && Elapsed > 1.0f, 30f, () =>
                {
                    PC.mouseSensitivity = 0f;
                    if (SaveSystem.CurrentSlot != 2) return "Không đúng slot 2";
                    return null;
                }, true);

                Add("Ngày 1 -> Đêm 1 giải thoát Ollie -> ngủ sang Ngày 2 (lưu slot 2)", () =>
                {
                    var tank = UnityEngine.Object.FindFirstObjectByType<M0WaterTankInteractable>();
                    tank.Interact();
                    foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        if (n.Kind == M0NoteKind.PeakeDiary1812 || n.Kind == M0NoteKind.OllieSuitcaseSoil || n.Kind == M0NoteKind.AdoptLedgerSafe || n.Kind == M0NoteKind.OllieWishDrawing)
                        {
                            n.Interact(); M0.CloseModal();
                        }
                    }
                    M0.SleepAndAdvance(); // Đêm 1
                    foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        if (n.Kind == M0NoteKind.TankScratchesNight) { n.Interact(); M0.CloseModal(); break; }
                    }
                    var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                    ollie.Interact(); ollie.Interact(); ollie.Interact(); ollie.Interact();
                    M0.SleepAndAdvance(); // Sáng Ngày 2 (tự lưu slot 2)
                }, () => Elapsed > 0.5f, 8f, () =>
                {
                    if (M0.Loop.currentDay != 2 || M0.Loop.IsNight) return "Phải ở Sáng Ngày 2";
                    if (!SaveSystem.SlotExists(2)) return "Save slot 2 phải tồn tại trước khi về kết thúc";
                    return null;
                }, true);

                Add("Ngủ sang Đêm 2 & đẩy qua bình minh (R7) -> Bình minh không đến", () =>
                {
                    M0.SleepAndAdvance(); // Đêm 2
                    M0.Loop.Tick(10000f); // Bình minh sau Đêm 2 -> campaignLost -> CampaignEnded(false)
                }, () => EndingDirector.Instance != null && EndingDirector.Instance.Running && EndingCutscenes.IsPlanBSceneVisible && Elapsed > 2.4f, 16f, () =>
                {
                    if (!M0.Loop.campaignLost || M0.Loop.curseBroken) return "Phải ở trạng thái campaignLost=true";
                    if (campaignEndedCount != 1 || campaignEndedWon != false) return $"CampaignEnded không đúng (count={campaignEndedCount}, won={campaignEndedWon})";
                    if (EndingDirector.Instance.CurrentEndingId != EndingId.PlanBDawnLost) return "Phải chạy EndingId.PlanBDawnLost";
                    ScreenCapture.CaptureScreenshot(activeShotDir + "/r8_lost_scene.png");
                    return null;
                }, true);

                Add("Chờ màn chữ BÌNH MINH KHÔNG ĐẾN hiện & chụp r8_lost_title.png", null,
                    () => EndingDirector.Instance != null && EndingDirector.Instance.IsTitleScreenVisible && Elapsed > 0.45f, 20f, () =>
                {
                    Log("  PLAYTEST ENDING LOST (màn chữ hiện)");
                    ScreenCapture.CaptureScreenshot(activeShotDir + "/r8_lost_title.png");
                    return null;
                }, true);

                Add("Chờ flush r8_lost_title.png & nhấn tiếp tục sang Credits", null, () => Elapsed > 0.45f, 6f, () =>
                {
                    EndingDirector.Instance?.RequestContinue();
                    return null;
                });

                Add("Chờ Credits bản B cuộn & bỏ qua về Menu chính", null,
                    () => CreditsRoll.IsRolling && CreditsRoll.CurrentScrollY > 360f && Elapsed > 0.5f, 20f, () =>
                {
                    CreditsRoll.RequestSkip();
                    return null;
                }, true);
            }

            Add("Chờ về Menu chính & kiểm tra xóa đúng save slot 2", null,
                () => !UI.LoadingScreen.IsLoading && GameFlow.State == FlowState.Menu && GameObject.Find("BW_MenuCamera") != null && Elapsed > 1.2f, 30f, () =>
            {
                if (SaveSystem.CurrentSlot != 2) return $"Slot hiện tại phải là 2 (hiện: {SaveSystem.CurrentSlot})";
                if (SaveSystem.SlotExists(2)) return "Save slot 2 chưa bị SaveSystem.Delete() xóa sau khi kết thúc";
                var hotbar = GameObject.Find("Canvas");
                if (hotbar != null && hotbar.activeInHierarchy) return "Thanh đồ Canvas không được hiện đè lên Menu chính";
                if (won) ScreenCapture.CaptureScreenshot(activeShotDir + "/r8_menu_after.png");
                return null;
            }, true);

            Add("Chờ flush cuối sau khi về Menu chính", null, () => Elapsed > 0.45f, 5f, () => null);
        }

        private static void OpenAllPlanBUnlockedDoors()
        {
            OpenUnlockedDoorsOnRoute("Villa1_Door_B_2", "Villa1_Door_B (1)", "Villa1_Door_B_4", "MainDoor_Hinge",
                "DoorD_Left", "DoorD_Right", "Door_80_13_7", "Door_81_13_7", "Door_79_13_14", "Door_79_13_22",
                "Door_83_13_22", "Door_79_20_17", "Door_79_20_25", "Door_79_20_9", "DoorD_V2_Left_Hinge", "DoorD_V2_Right_Hinge");
            foreach (var d in UnityEngine.Object.FindObjectsByType<Blackwood.Interaction.DoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (d != null && !d.IsLocked && !d.IsOpen && d.transform.position.z < -50f)
                    d.Interact();
        }

        private static void BeginWalkLeg(string legLabel, Vector3[] pts, bool[] straight, float speed = 5.5f)
        {
            OpenAllPlanBUnlockedDoors();
            Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, straight, walkSpeed: speed);
        }

        private static string EndWalkLeg(string legLabel)
        {
            bool ok = Blackwood.DebugTools.BlackwoodAutoWalker.Success;
            string line = $"WALK {legLabel}: ok={ok} stuck={!ok} dur={Elapsed:F1}s | " + string.Join(" ; ", Blackwood.DebugTools.BlackwoodAutoWalker.Log);
            walkLogs.Add(line);
            Log("  " + line);
            if (!ok) { walkStuckCount++; return $"AutoWalker kẹt chặng {legLabel}: {line}"; }
            return null;
        }

        private static Transform FindChildByName(Transform root, string childName)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == childName) return t;
            return null;
        }

        private static Transform FindMenu(string childName)
        {
            var r = GameObject.Find("BW_MenuCanvas");
            return r != null ? FindChildByName(r.transform, childName) : null;
        }

        private static Button FindButtonByText(Transform root, string exactOrContains)
        {
            if (root == null) return null;
            foreach (var b in root.GetComponentsInChildren<Button>(true))
            {
                var t = b.GetComponentInChildren<TMP_Text>(true);
                if (t != null && (string.Equals(t.text.Trim(), exactOrContains.Trim(), StringComparison.Ordinal) || t.text.Contains(exactOrContains)))
                    return b;
            }
            return null;
        }

        private static void SetGameView1080p()
        {
            try
            {
                var simType = typeof(Editor).Assembly.GetType("UnityEditor.DeviceSimulation.SimulatorWindow");
                if (simType != null)
                {
                    foreach (var w in Resources.FindObjectsOfTypeAll(simType))
                        if (w is EditorWindow ew) ew.Close();
                }
                var gvType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
                var gv = EditorWindow.GetWindow(gvType, false, null, false);
                var idxProp = gvType.GetProperty("selectedSizeIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                idxProp?.SetValue(gv, 3, null);
            }
            catch { }
        }

        private static void BuildFullSteps(bool win)
        {
            steps.Clear();
            void Add(string name, Action enter, Func<bool> done, float timeout = 30f, Func<string> check = null, bool critical = false)
                => steps.Add(new Step { Name = name, Enter = enter, Done = done, Timeout = timeout, Check = check, Critical = critical });

            double introStartedAt = 0;

            Add("Chuẩn bị Menu chính & cấu hình ML", () =>
            {
                SetGameView1080p();
                BlackwoodSettings.Load();
                BlackwoodSettings.BrightnessCalibrated = true;
                BlackwoodSettings.PeakeMachineLearning = win;
                BlackwoodSettings.Save();
                Time.timeScale = 1f;
            }, () =>
            {
                var bright = FindMenu("Brightness");
                if (bright != null && bright.gameObject.activeInHierarchy)
                {
                    var btn = bright.GetComponentInChildren<Button>(true);
                    btn?.onClick.Invoke();
                }
                var menu = FindMenu("Menu");
                return menu != null && menu.gameObject.activeInHierarchy && GameFlow.State == FlowState.Menu && Elapsed > 0.5f;
            }, 25f, null, true);

            if (win)
            {
                Add("Hồi quy Menu: mở Cài đặt -> đóng về Menu", () =>
                {
                    var menu = FindMenu("Menu");
                    var btn = FindButtonByText(menu, T.Get("ui.settings"));
                    if (btn != null) btn.onClick.Invoke();
                    else SettingsMenuUI.Instance?.Open(() => { if (menu != null) menu.gameObject.SetActive(true); });
                }, () => SettingsMenuUI.Instance != null && SettingsMenuUI.Instance.IsOpen && Elapsed > 0.4f, 10f, () =>
                {
                    SettingsMenuUI.Instance.Close();
                    var menu = FindMenu("Menu");
                    if (menu == null || !menu.gameObject.activeInHierarchy) return "Menu không hiện lại sau khi đóng Cài đặt";
                    return null;
                });

                Add("Hồi quy Menu: mở Thông tin -> Credits -> bỏ qua về Menu", () =>
                {
                    var menu = FindMenu("Menu");
                    var btn = FindButtonByText(menu, T.Get("ui.extras"));
                    btn?.onClick.Invoke();
                }, () =>
                {
                    var extras = FindMenu("Extras");
                    if (extras != null && extras.gameObject.activeInHierarchy && !CreditsRoll.IsRolling && Elapsed > 0.25f)
                    {
                        var credBtn = FindButtonByText(extras, T.Get("ui.credits"));
                        credBtn?.onClick.Invoke();
                    }
                    return CreditsRoll.IsRolling && Elapsed > 0.6f;
                }, 12f, () =>
                {
                    CreditsRoll.RequestSkip();
                    return null;
                });

                Add("Chờ Credits Menu đóng về Menu chính", null,
                    () => !CreditsRoll.IsRolling && FindMenu("Menu") != null && FindMenu("Menu").gameObject.activeInHierarchy && Elapsed > 0.2f, 8f, () => null);
            }

            bool clickedSlot2 = false;
            bool clickedConfirm = false;
            Add("Từ Menu chính -> Ván mới -> Slot 2 -> Chọn Evelyn (Bản B)", () =>
            {
                prevM0BeforeReload = M0;
                introStartedAt = 0;
                clickedSlot2 = false;
                clickedConfirm = false;
                var menu = FindMenu("Menu");
                var newBtn = FindButtonByText(menu, T.Get("ui.new_game"));
                newBtn?.onClick.Invoke();
            }, () =>
            {
                var cs = FindMenu("CharacterSelect");
                if (cs != null && cs.gameObject.activeInHierarchy && introStartedAt <= 0)
                {
                    introStartedAt = EditorApplication.timeSinceStartup;
                    var evelyn = cs.Find("Card_Evelyn")?.GetComponent<Button>();
                    evelyn?.onClick.Invoke();
                }
                else if (!clickedConfirm)
                {
                    var confirm = FindChildByName(UIKit.TopLayer, "Confirm");
                    if (confirm != null && confirm.gameObject.activeInHierarchy)
                    {
                        var yes = FindButtonByText(confirm, T.Get("ui.yes"));
                        if (yes != null) { clickedConfirm = true; yes.onClick.Invoke(); }
                    }
                    else if (!clickedSlot2)
                    {
                        var slots = FindMenu("Slots");
                        if (slots != null && slots.gameObject.activeInHierarchy)
                        {
                            var s2 = slots.Find("Slot2")?.GetComponent<Button>();
                            if (s2 != null) { clickedSlot2 = true; s2.onClick.Invoke(); }
                        }
                    }
                }
                return introStartedAt > 0 && !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && Elapsed > 1.0f;
            }, 50f, () =>
            {
                PC.mouseSensitivity = 0f;
                if (SaveSystem.CurrentSlot != 2) return "Không đúng slot 2: " + SaveSystem.CurrentSlot;
                if (M0.Loop.IsNight || M0.Loop.currentDay != 1) return "Phải bắt đầu Ban ngày Ngày 1";
                ScreenCapture.CaptureScreenshot(activeShotDir + (win ? "/f_win_start.png" : "/f_lose_start.png"));
                return null;
            }, true);

            Add("Ngày 1 AutoWalker Chặng 1: Giường Nhà Hale -> Cổng sân -> Foyer (Túi đất)", () =>
            {
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(84.6f, 11.0f, 11.4f),
                };
                BeginWalkLeg("D1_Hale_to_Foyer", pts, new[] { true, true, false }, 5.5f);
            }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 45f, () =>
            {
                string err = EndWalkLeg("D1_Hale_to_Foyer");
                if (err != null) return err;
                foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (n.Kind == M0NoteKind.OllieSuitcaseSoil) { n.Interact(); M0.CloseModal(); }
                return null;
            }, true);

            Add("Ngày 1 AutoWalker Chặng 2: Foyer -> Bức vẽ -> Nhật ký Bếp -> Bể nước (Thuyền gỗ)", () =>
            {
                var pts = new[]
                {
                    new Vector3(73.8f, 11.0f, 14.5f),
                    new Vector3(72.0f, 11.0f, 17.5f),
                    new Vector3(74.4f, 11.0f, 19.6f),
                };
                BeginWalkLeg("D1_Foyer_to_Kitchen", pts, new[] { false, false, false }, 5.5f);
            }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 35f, () =>
            {
                string err = EndWalkLeg("D1_Foyer_to_Kitchen");
                if (err != null) return err;
                var tank = UnityEngine.Object.FindFirstObjectByType<M0WaterTankInteractable>();
                tank?.Interact();
                foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (n.Kind == M0NoteKind.OllieWishDrawing || n.Kind == M0NoteKind.PeakeDiary1812) { n.Interact(); M0.CloseModal(); }
                return null;
            }, true);

            Add("Ngày 1 AutoWalker Chặng 3: Bếp -> Phòng làm việc (Sổ nhận nuôi)", () =>
            {
                BeginWalkLeg("D1_Kitchen_to_Study", new[] { new Vector3(100.2f, 11.0f, 11.2f) }, new[] { false }, 5.5f);
            }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 35f, () =>
            {
                string err = EndWalkLeg("D1_Kitchen_to_Study");
                if (err != null) return err;
                foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (n.Kind == M0NoteKind.AdoptLedgerSafe) { n.Interact(); M0.CloseModal(); }
                var o = M0.Loop.GetChildProgress("ollie");
                if (!o.hasRelic || !o.knowsRealName || !M0.HasGraveSoil || !o.hasWishItem) return "Thiếu vật phẩm/manh mối Ngày 1";
                return null;
            }, true);

            Add("Ngày 1 AutoWalker Chặng 4: Phòng làm việc -> Giường Nhà Hale & ngủ sang Đêm 1", () =>
            {
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(94.8f, 10.6f, -61.5f),
                };
                BeginWalkLeg("D1_Study_to_HaleBed", pts, new[] { false, true, true }, 5.5f);
            }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 45f, () =>
            {
                string err = EndWalkLeg("D1_Study_to_HaleBed");
                if (err != null) return err;
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                bed.Interact();
                if (!M0.Loop.IsNight) return "Ngủ chưa sang Đêm 1";
                return null;
            }, true);

            float elapsedBeforeCatch = 0f;
            Add("Đêm 1 Chặng 5: Đi ra hành lang tuần tra cho Bà Peake bắt thật -> Màn chết -> Hồi sinh (-2h)", () =>
            {
                SetFlashlight(false);
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(92.5f, 11.0f, 11.5f),
                };
                BeginWalkLeg("N1_Hale_to_PeakePatrol", pts, new[] { true, true, false }, 5.5f);
            }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 45f, () =>
            {
                string err = EndWalkLeg("N1_Hale_to_PeakePatrol");
                if (err != null) return err;
                elapsedBeforeCatch = M0.Loop.periodElapsedSeconds;
                PlacePlayerLookingAt(new Vector3(92.8f, 12.6f, 11.2f), new Vector3(93.0f, 12.2f, 15.0f));
                return null;
            }, true);

            Add("Chờ Bà Peake phát hiện, đuổi và bắt thật rồi chụp màn chết", null, () =>
            {
                var btnGo = GameObject.Find("RespawnButton");
                var btn = btnGo != null ? btnGo.GetComponent<Button>() : null;
                if (btn != null && btn.gameObject.activeInHierarchy && btn.IsInteractable() && Elapsed > 1.2f)
                    return true;
                var hk = HousekeeperAI.Instance;
                if (hk != null && PC != null && hk.State == HousekeeperState.Patrol && !Blackwood.DebugTools.BlackwoodAutoWalker.Running
                    && Vector3.Distance(hk.transform.position, PC.transform.position) > 5.5f && Elapsed < 25f)
                {
                    Blackwood.DebugTools.BlackwoodAutoWalker.Begin(new[] { hk.transform.position }, new[] { false }, 5.5f);
                }
                return false;
            }, 45f, () =>
            {
                if (win) ScreenCapture.CaptureScreenshot(activeShotDir + "/f_caught.png");
                return null;
            }, true);

            Add("Chờ flush f_caught.png rồi bấm HỒI SINH", null, () => Elapsed > 0.45f, 6f, () =>
            {
                DeathScreenManager.Instance.OnRespawnButtonClicked();
                return null;
            }, true);

            Add("Xác nhận hồi sinh tại giường, mất 2 giờ và chơi tiếp được", null,
                () => PC != null && PC.enabled && Elapsed > 0.8f, 15f, () =>
            {
                int deaths = M0.Loop.telemetry.Count > 0 ? M0.Loop.telemetry[0].deathsPeake : 0;
                if (deaths < 1) return "deathsPeake chưa tăng sau khi bị bắt thật";
                if (Mathf.Approximately(M0.Loop.periodElapsedSeconds, elapsedBeforeCatch) && M0.Loop.period == DayPeriod.ChapToi)
                    return "Giờ đêm chưa trừ phạt -2h";
                Log($"  Caught&Respawn OK: deathsPeake={deaths}, period={M0.Loop.period}, elapsed={M0.Loop.periodElapsedSeconds:F1}s");
                return null;
            }, true);

            Add("Đêm 1 Chặng 6: Giường Nhà Hale -> Bếp (gặp đốm sáng Ollie)", () =>
            {
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(74.4f, 11.0f, 19.6f),
                };
                BeginWalkLeg("N1_Hale_to_Kitchen", pts, new[] { true, true, false }, 5.5f);
            }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 45f, () =>
            {
                string err = EndWalkLeg("N1_Hale_to_Kitchen");
                if (err != null) return err;
                foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (n.Kind == M0NoteKind.TankScratchesNight) { n.Interact(); M0.CloseModal(); break; }
                var hk = HousekeeperAI.Instance;
                if (hk != null && Vector3.Distance(hk.transform.position, PC.transform.position) < 9f)
                    hk.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 0f);
                return null;
            }, true);

            if (win)
            {
                Add("Đo FPS 10s tại Bếp ban đêm (1920x1080) có đốm sáng Ollie", () =>
                {
                    SetGameView1080p();
                    var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                    if (ollie != null) PlacePlayerLookingAt(new Vector3(74.4f, 12.5f, 17.2f), ollie.transform.position + Vector3.up * 0.8f);
                    fpsStart = EditorApplication.timeSinceStartup;
                    fpsStartFrame = Time.frameCount;
                }, () => EditorApplication.timeSinceStartup - fpsStart >= 10.0, 16f, () =>
                {
                    double dt = EditorApplication.timeSinceStartup - fpsStart;
                    double fps = (Time.frameCount - fpsStartFrame) / Math.Max(0.1, dt);
                    fpsLogs.Add($"FPS Bếp ban đêm ({Screen.width}x{Screen.height}): {fps:F1} FPS ({Time.frameCount - fpsStartFrame} frames / {dt:F2}s)");
                    return null;
                });
            }

            Add("Đêm 1: Giải thoát Ollie (gọi tên -> rắc đất -> thuyền -> bức vẽ)", () =>
            {
                var hk = HousekeeperAI.Instance;
                if (hk != null && Vector3.Distance(hk.transform.position, PC.transform.position) < 9f)
                    hk.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 0f);
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                ollie.transform.position = new Vector3(74.4f, 11.0f, 18.8f);
                PlacePlayerLookingAt(new Vector3(74.4f, 12.6f, 16.8f), ollie.transform.position + Vector3.up * 1.0f);
                ollie.Interact(); ollie.Interact(); ollie.Interact(); ollie.Interact();
            }, () => Elapsed > 2.3f && M0.Loop.IsChildFreed("ollie"), 10f, () =>
            {
                if (!M0.Loop.IsChildFreed("ollie")) return "Ollie chưa được giải thoát";
                return null;
            }, true);

            if (win)
            {
                Add("Đo FPS 10s tại Sân nhìn về dinh thự (1920x1080) & đi về Giường ngủ Day 2", () =>
                {
                    var pts = new[] { new Vector3(85.0f, 10.6f, -18.0f) };
                    BeginWalkLeg("N1_Kitchen_to_Courtyard", pts, new[] { false }, 5.5f);
                }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 35f, () =>
                {
                    string err = EndWalkLeg("N1_Kitchen_to_Courtyard");
                    if (err != null) return err;
                    PlacePlayerLookingAt(new Vector3(85.0f, 12.2f, -18.0f), new Vector3(85.0f, 16.5f, 10.0f));
                    return null;
                }, true);

                Add("Đo FPS 10s Sân nhìn về dinh thự (1920x1080)", () =>
                {
                    SetGameView1080p();
                    fpsStart = EditorApplication.timeSinceStartup;
                    fpsStartFrame = Time.frameCount;
                }, () => EditorApplication.timeSinceStartup - fpsStart >= 10.0, 16f, () =>
                {
                    double dt = EditorApplication.timeSinceStartup - fpsStart;
                    double fps = (Time.frameCount - fpsStartFrame) / Math.Max(0.1, dt);
                    fpsLogs.Add($"FPS Sân nhìn dinh thự ({Screen.width}x{Screen.height}): {fps:F1} FPS ({Time.frameCount - fpsStartFrame} frames / {dt:F2}s)");
                    return null;
                });
            }

            Add("AutoWalker về Giường Nhà Hale & ngủ sang Sáng Ngày 2", () =>
            {
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(94.8f, 10.6f, -61.5f),
                };
                BeginWalkLeg("N1_to_HaleBed", pts, new[] { false, true, true }, 5.5f);
            }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 35f, () =>
            {
                string err = EndWalkLeg("N1_to_HaleBed");
                if (err != null) return err;
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                bed.Interact();
                if (M0.Loop.currentDay != 2 || M0.Loop.IsNight) return "Chưa sang Sáng Ngày 2";
                return null;
            }, true);

            if (win)
            {
                var basementDown = new[]
                {
                    new Vector3(89.5f, 10.6f, -62.4f),
                    new Vector3(88.0f, 10.6f, -70.0f),
                    new Vector3(88.0f, 10.6f, -79.5f),
                    new Vector3(83.0f, 10.6f, -79.5f),
                    new Vector3(83.0f, 10.6f, -89.0f),
                    new Vector3(72.2f, 10.6f, -89.0f),
                    new Vector3(72.2f, 5.6f, -77.6f),
                    new Vector3(75.5f, 4.5f, -76.9f),
                    new Vector3(81.2f, 1.0f, -76.9f),
                    new Vector3(84.2f, 1.0f, -77.6f),
                    new Vector3(91.5f, 1.0f, -77.6f),
                    new Vector3(91.5f, 1.0f, -94.1f),
                    new Vector3(81.5f, -2.9f, -94.1f),
                    new Vector3(77.5f, -2.9f, -94.1f),
                    new Vector3(77.5f, -2.9f, -100.0f),
                    new Vector3(93.4f, -2.9f, -100.0f),
                    new Vector3(93.4f, -2.9f, -96.2f),
                    new Vector3(91.6f, -2.9f, -100.5f),
                    new Vector3(91.6f, -2.9f, -104.5f),
                };
                var straightDown = new bool[basementDown.Length];
                for (int i = 0; i < straightDown.Length; i++) straightDown[i] = true;

                Add("Ngày 2 AutoWalker Chặng 7: Giường Hale -> Hầm sập -> Phòng Tám Người (nhặt đồ Toby)", () =>
                {
                    BeginWalkLeg("D2_Hale_to_Morgue", basementDown, straightDown, 6.0f);
                }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 55f, () =>
                {
                    string err = EndWalkLeg("D2_Hale_to_Morgue");
                    if (err != null) return err;
                    foreach (var id in new[] { "toby_clue_0", "toby_clue_1", "toby_clue_2", "toby_relic_marble", "toby_wish_chalkmap" })
                    {
                        var c = FindStoryClue(id);
                        if (c != null) { c.Interact(); M0.CloseModal(); }
                    }
                    return null;
                }, true);

                var basementUp = new Vector3[basementDown.Length];
                for (int i = 0; i < basementDown.Length; i++) basementUp[i] = basementDown[basementDown.Length - 1 - i];
                var upThenFoyer = new List<Vector3>(basementUp);
                upThenFoyer.Add(new Vector3(90.5f, 10.6f, -61.5f));
                upThenFoyer.Add(new Vector3(90.5f, 10.6f, -56.0f));
                upThenFoyer.Add(new Vector3(80.7f, 11.08f, 11.5f));
                upThenFoyer.Add(new Vector3(80.5f, 18.08f, 21.5f));
                upThenFoyer.Add(new Vector3(79.35f, 18.08f, 25.3f));
                upThenFoyer.Add(new Vector3(69.5f, 18.08f, 20.6f));
                var straightUpFoyer = new bool[upThenFoyer.Count];
                for (int i = 0; i < basementUp.Length + 2; i++) straightUpFoyer[i] = true;

                Add("Ngày 2 AutoWalker Chặng 8: Hầm -> Cầu thang -> Tầng 2 Phòng Trẻ Em (Hộp nhạc gỗ)", () =>
                {
                    BeginWalkLeg("D2_Morgue_to_ChildRoom", upThenFoyer.ToArray(), straightUpFoyer, 6.0f);
                }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 70f, () =>
                {
                    string err = EndWalkLeg("D2_Morgue_to_ChildRoom");
                    if (err != null) return err;
                    var mb = FindStoryClue("toby_counter_musicbox");
                    if (mb != null) { mb.Interact(); M0.CloseModal(); }
                    if (!M0.Loop.HasCounter("toby")) return "Chưa nhặt được Hộp nhạc gỗ Toby";
                    return null;
                }, true);

                Add("Ngày 2 AutoWalker Chặng 9: Phòng Trẻ Em -> Giường Hale & ngủ sang Đêm 2", () =>
                {
                    var pts = new[]
                    {
                        new Vector3(79.35f, 18.08f, 25.3f),
                        new Vector3(80.7f, 11.08f, 11.5f),
                        new Vector3(90.5f, 10.6f, -56.0f),
                        new Vector3(90.5f, 10.6f, -61.5f),
                        new Vector3(94.8f, 10.6f, -61.5f),
                    };
                    BeginWalkLeg("D2_ChildRoom_to_Bed", pts, new[] { false, false, false, true, true }, 6.0f);
                }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 50f, () =>
                {
                    string err = EndWalkLeg("D2_ChildRoom_to_Bed");
                    if (err != null) return err;
                    var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                    PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                    bed.Interact();
                    if (!M0.Loop.IsNight || M0.Loop.currentDay != 2) return "Chưa sang Đêm 2";
                    return null;
                }, true);

                var downToTunnel = new Vector3[basementDown.Length - 2];
                for (int i = 0; i < downToTunnel.Length; i++) downToTunnel[i] = basementDown[i];
                var straightTunnel = new bool[downToTunnel.Length];
                for (int i = 0; i < straightTunnel.Length; i++) straightTunnel[i] = true;

                Add("Đêm 2 AutoWalker Chặng 10: Giường Hale -> Đoạn hầm sập (Toby)", () =>
                {
                    BeginWalkLeg("N2_Hale_to_Tunnel", downToTunnel, straightTunnel, 6.0f);
                }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 55f, () =>
                {
                    return EndWalkLeg("N2_Hale_to_Tunnel");
                }, true);

                Add("Đo FPS 10s tại Hầm sập Đêm 2 (1920x1080) & hoàn tất Toby", () =>
                {
                    SetGameView1080p();
                    var wisp = FindChildWisp("toby");
                    if (wisp != null) PlacePlayerLookingAt(new Vector3(93.45f, -1.26f, -96.90f), wisp.transform.position + Vector3.up * 0.3f);
                    fpsStart = EditorApplication.timeSinceStartup;
                    fpsStartFrame = Time.frameCount;
                }, () => EditorApplication.timeSinceStartup - fpsStart >= 10.0, 16f, () =>
                {
                    double dt = EditorApplication.timeSinceStartup - fpsStart;
                    double fps = (Time.frameCount - fpsStartFrame) / Math.Max(0.1, dt);
                    fpsLogs.Add($"FPS Hầm sập đêm 2 ({Screen.width}x{Screen.height}): {fps:F1} FPS ({Time.frameCount - fpsStartFrame} frames / {dt:F2}s)");
                    var wall = FindStoryClue("toby_clue_3");
                    if (wall != null && wall.CanInteract()) { wall.Interact(); M0.CloseModal(); }
                    var wisp = FindChildWisp("toby");
                    wisp.Interact(); wisp.Interact(); wisp.Interact();
                    return null;
                }, true);

                var tunnelUpToClock = new List<Vector3>();
                for (int i = downToTunnel.Length - 1; i >= 0; i--) tunnelUpToClock.Add(downToTunnel[i]);
                tunnelUpToClock.Add(new Vector3(90.5f, 10.6f, -61.5f));
                tunnelUpToClock.Add(new Vector3(90.5f, 10.6f, -56.0f));
                tunnelUpToClock.Add(new Vector3(80.7f, 11.08f, 11.5f));
                tunnelUpToClock.Add(new Vector3(80.5f, 18.08f, 21.5f));
                var straightClock = new bool[tunnelUpToClock.Count];
                for (int i = 0; i < downToTunnel.Length + 2; i++) straightClock[i] = true;

                Add("Đêm 2 AutoWalker Chặng 11: Hầm sập -> Tầng 2 Đồng hồ lớn -> Siêu Thoát", () =>
                {
                    BeginWalkLeg("N2_Tunnel_to_Clock", tunnelUpToClock.ToArray(), straightClock, 6.0f);
                }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 65f, () =>
                {
                    string err = EndWalkLeg("N2_Tunnel_to_Clock");
                    if (err != null) return err;
                    HousekeeperAI.Instance?.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 0f);
                    var clock = FindWishTarget("toby");
                    PlacePlayerLookingAt(new Vector3(81.55f, 19.60f, 21.50f), clock.transform.position + Vector3.up * 1.4f);
                    clock.Interact();
                    return null;
                }, true);

                Add("Chờ màn chữ SIÊU THOÁT & chụp f_win_end.png", null,
                    () => EndingDirector.Instance != null && EndingDirector.Instance.IsTitleScreenVisible && Elapsed > 0.6f, 25f, () =>
                {
                    if (!M0.Loop.IsChildFreed("toby") || !M0.Loop.curseBroken) return "Toby chưa giải thoát";
                    if (campaignEndedCount != 1 || campaignEndedWon != true) return "CampaignEnded không đúng";
                    ScreenCapture.CaptureScreenshot(activeShotDir + "/f_win_end.png");
                    return null;
                }, true);
            }
            else
            {
                Add("Ngủ sang Đêm 2, bỏ mặc Toby và tua x4 / chờ bình minh -> Bình minh không đến", () =>
                {
                    var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                    PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                    bed.Interact();
                    Time.timeScale = 4f;
                    M0.Loop.Tick(10000f);
                }, () =>
                {
                    if (EndingDirector.Instance != null && EndingDirector.Instance.IsTitleScreenVisible && Elapsed > 0.6f)
                    {
                        Time.timeScale = 1f;
                        return true;
                    }
                    return false;
                }, 25f, () =>
                {
                    Time.timeScale = 1f;
                    if (!M0.Loop.campaignLost || M0.Loop.curseBroken) return "Phải thua chiến dịch (campaignLost=true)";
                    if (campaignEndedCount != 1 || campaignEndedWon != false) return "CampaignEnded không đúng";
                    ScreenCapture.CaptureScreenshot(activeShotDir + "/f_lose_end.png");
                    return null;
                }, true);
            }

            Add("Nhấn tiếp tục sang Credits -> bỏ qua về Menu chính", () =>
            {
                EndingDirector.Instance?.RequestContinue();
            }, () =>
            {
                if (CreditsRoll.IsRolling && CreditsRoll.CurrentScrollY > 300f) CreditsRoll.RequestSkip();
                return !UI.LoadingScreen.IsLoading && GameFlow.State == FlowState.Menu && FindMenu("Menu") != null && Elapsed > 1.2f;
            }, 30f, () =>
            {
                if (SaveSystem.CurrentSlot != 2) return $"Slot hiện tại phải là 2 (hiện: {SaveSystem.CurrentSlot})";
                if (SaveSystem.SlotExists(2)) return "Save slot 2 chưa bị xóa sau kết thúc";
                return null;
            }, true);

            Add("Chờ flush cuối sau về Menu", null, () => Elapsed > 0.5f, 5f, () => null);
        }

        private static void BuildFMLSteps()
        {
            steps.Clear();
            void Add(string name, Action enter, Func<bool> done, float timeout = 30f, Func<string> check = null, bool critical = false)
                => steps.Add(new Step { Name = name, Enter = enter, Done = done, Timeout = timeout, Check = check, Critical = critical });

            Add("Vào bản B với Alex & bật Bà Peake Học máy (slot 2)", () =>
            {
                SetGameView1080p();
                BlackwoodSettings.Load();
                BlackwoodSettings.BrightnessCalibrated = true;
                BlackwoodSettings.PeakeMachineLearning = true;
                BlackwoodSettings.Save();
                prevM0BeforeReload = M0;
                SaveSystem.CurrentSlot = 2;
                SaveSystem.PendingLoad = null;
                GameFlow.PendingCharacter = PlayerCharacter.Alex;
                GameFlow.VerticalSliceM0 = true;
                GameFlow.PendingStart = StartMode.M0Slice;
                ModalUI.Reset();
                UI.LoadingScreen.Load();
            }, () => !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && Elapsed > 1.0f, 30f, () =>
            {
                PC.mouseSensitivity = 0f;
                return null;
            }, true);

            Add("Ngủ sang Đêm 1 & xác nhận Bà Peake bật Học máy (UsesPeakePolicy)", () =>
            {
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                bed.Interact();
            }, () => M0.Loop.IsNight && HousekeeperAI.Instance != null && HousekeeperAI.Instance.UsesPeakePolicy && Elapsed > 0.3f, 10f, () =>
            {
                var hk = HousekeeperAI.Instance;
                if (hk == null || !hk.UsesPeakePolicy) return "Bà Peake chưa bật UsesPeakePolicy (Học máy)";
                return null;
            }, true);

            double mlWalkStart = 0;
            Add("Chơi 3 phút đêm 1 trong chế độ Học máy (tốc độ x3 = 60s thực), kiểm tra không kẹt & có đuổi", () =>
            {
                Time.timeScale = 3f;
                mlWalkStart = EditorApplication.timeSinceStartup;
                mlChaseCount = 0;
                mlPrevState = HousekeeperAI.Instance != null ? HousekeeperAI.Instance.State : HousekeeperState.Patrol;
                OpenAllPlanBUnlockedDoors();
                SetFlashlight(true);
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(92.0f, 11.0f, 11.5f),
                    new Vector3(84.6f, 11.0f, 11.4f),
                    new Vector3(74.4f, 11.0f, 19.6f),
                    new Vector3(100.2f, 11.0f, 11.2f),
                    new Vector3(85.0f, 11.0f, 10.5f),
                };
                BeginWalkLeg("ML_Night1_3Min", pts, new[] { true, true, false, false, false, false, false }, 5.5f);
            }, () =>
            {
                var hk = HousekeeperAI.Instance;
                if (hk != null)
                {
                    var st = hk.State;
                    if (st == HousekeeperState.Hunt && mlPrevState != HousekeeperState.Hunt) mlChaseCount++;
                    mlPrevState = st;
                    if (st == HousekeeperState.Kill || (PC != null && Vector3.Distance(hk.transform.position, PC.transform.position) < 2.8f))
                        hk.PoseAt(new Vector3(104.0f, 11.08f, 12.5f), 180f);
                }
                if (!Blackwood.DebugTools.BlackwoodAutoWalker.Running && EditorApplication.timeSinceStartup - mlWalkStart < 60.0)
                {
                    if (!Blackwood.DebugTools.BlackwoodAutoWalker.Success) walkStuckCount++;
                    var loopPts = new[]
                    {
                        new Vector3(92.0f, 11.0f, 11.5f),
                        new Vector3(74.4f, 11.0f, 19.6f),
                        new Vector3(100.2f, 11.0f, 11.2f),
                        new Vector3(85.0f, 11.0f, 10.5f),
                    };
                    Blackwood.DebugTools.BlackwoodAutoWalker.Begin(loopPts, new[] { false, false, false, false }, 5.5f);
                }
                return Elapsed > 1.0f && EditorApplication.timeSinceStartup - mlWalkStart >= 60.0;
            }, 75f, () =>
            {
                Time.timeScale = 1f;
                var w = PC != null ? PC.GetComponent<Blackwood.DebugTools.BlackwoodAutoWalker>() : null;
                if (w != null) w.StopAllCoroutines();
                if (PC != null) PC.enabled = true;
                SetFlashlight(false);
                walkLogs.Add($"ML 3-min Night1: chaseCount={mlChaseCount}, stuck={walkStuckCount}, peakeNav={HousekeeperAI.Instance?.PeakePolicyDebug}");
                Log($"  ML 3-min Night1: UsesPeakePolicy={HousekeeperAI.Instance?.UsesPeakePolicy}, chaseCount={mlChaseCount}, stuck={walkStuckCount}");
                return mlChaseCount >= 1 && walkStuckCount == 0 ? null : $"ML chưa đạt (chaseCount={mlChaseCount}, stuck={walkStuckCount})";
            }, true);

            Add("Bật Ống kính AI (Alex ô 3) nhìn Bà Peake -> xác nhận khung đỏ", () =>
            {
                Time.timeScale = 1f;
                var w = PC != null ? PC.GetComponent<Blackwood.DebugTools.BlackwoodAutoWalker>() : null;
                if (w != null) w.StopAllCoroutines();
                if (PC != null) PC.enabled = true;
                var inv = HotbarInventory.Instance;
                if (inv != null)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        inv.SelectSlot(i);
                        if (inv.CurrentItem != null && inv.CurrentItem.name.IndexOf("NightVision", StringComparison.OrdinalIgnoreCase) >= 0) break;
                    }
                }
                var hk = HousekeeperAI.Instance;
                hk.SetSuspended(true);
                hk.PoseAt(new Vector3(84.2f, 11.0f, 14.8f), 180f);
                PlacePlayerLookingAt(new Vector3(85.2f, 12.6f, 8.8f), new Vector3(85.8f, 12.2f, 14.8f));
            }, () =>
            {
                var yd = UnityEngine.Object.FindFirstObjectByType<YoloDetector>();
                if (yd != null && yd.Detections != null)
                    foreach (var d in yd.Detections)
                        if (d.ClassId == 0 && Elapsed > 1.2f) return true;
                return false;
            }, 15f, () =>
            {
                var yd = UnityEngine.Object.FindFirstObjectByType<YoloDetector>();
                float best = 0f;
                if (yd != null && yd.Detections != null)
                    foreach (var d in yd.Detections) if (d.ClassId == 0 && d.Score > best) best = d.Score;
                if (best <= 0f) return "Ống kính AI không nhận diện được Bà Peake";
                Log($"  AI Lens detected Peake: class=0 conf={best:F2} samples={yd.Samples} ms={yd.LastMilliseconds:F1}");
                ScreenCapture.CaptureScreenshot(activeShotDir + "/f_ml_lens.png");
                return null;
            }, true);

            Add("Chờ flush ảnh f_ml_lens.png", null, () => Elapsed > 0.5f, 5f, () => null);
        }

        private static readonly Dictionary<DoorInteractable, double> coopDoorCooldown = new Dictionary<DoorInteractable, double>();
        private static double nextAnyCoopDoorAt = 0;

        private static void OpenNearbyUnlockedDoorsCoop()
        {
            if (PC == null) return;
            double now = EditorApplication.timeSinceStartup;
            if (now < nextAnyCoopDoorAt) return;
            Vector3 eye = PC.playerCamera != null ? PC.playerCamera.position : PC.transform.position + Vector3.up * 1.6f;
            foreach (var d in UnityEngine.Object.FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (d == null || d.IsLocked || d.IsOpen) continue;
                if (coopDoorCooldown.TryGetValue(d, out double until) && now < until) continue;
                var col = d.GetComponentInChildren<Collider>();
                if (col == null || !col.enabled) continue;
                Vector3 near = col is MeshCollider mesh && !mesh.convex ? col.bounds.ClosestPoint(eye) : col.ClosestPoint(eye);
                Vector3 delta = near - eye;
                float dist = delta.magnitude;
                if (dist > 2.4f) continue;
                bool blocked = false;
                if (dist > 0.08f)
                {
                    foreach (var hit in Physics.RaycastAll(eye, delta / dist, dist - 0.08f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider.transform.IsChildOf(d.transform) ||
                            hit.collider.GetComponentInParent<NetPlayerProxy>() != null ||
                            hit.collider.GetComponentInParent<PlayerController>() != null) continue;
                        blocked = true;
                        break;
                    }
                }
                if (blocked) continue;
                coopDoorCooldown[d] = now + 1.2;
                nextAnyCoopDoorAt = now + 0.9;
                bool sent = NetPlayerProxy.TryRequestInteraction(d);
                Log($"  [CoopDoor] TryRequest {d.name} dist={dist:F2} sent={sent} isOpen={d.IsOpen}");
                break;
            }
        }

        private static void BuildFCoopSteps()
        {
            steps.Clear();
            coopDoorCooldown.Clear();
            nextAnyCoopDoorAt = 0;
            void Add(string name, Action enter, Func<bool> done, float timeout = 35f, Func<string> check = null, bool critical = false)
                => steps.Add(new Step { Name = name, Enter = enter, Done = done, Timeout = timeout, Check = check, Critical = critical });

            const string CmdPath = "Temp/Blackwood/f/client2_cmds.txt";
            const string DonePath = "Temp/Blackwood/f/client2_cmds.txt.done";
            double nextDoorScan = 0;

            void AppendClient2(string line)
            {
                for (int i = 0; i < 3; i++)
                {
                    try { File.AppendAllText(CmdPath, line + "\n"); return; }
                    catch (IOException) { System.Threading.Thread.Sleep(15); }
                }
            }
            bool Client2DoneHas(string token)
            {
                if (!File.Exists(DonePath)) return false;
                try
                {
                    using (var fs = new FileStream(DonePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var sr = new StreamReader(fs))
                        return sr.ReadToEnd().Contains(token);
                }
                catch (IOException) { return false; }
            }

            Add("Chờ Menu chính sẵn sàng trước khi vào phòng Co-op", () =>
            {
                SetGameView1080p();
                BlackwoodSettings.Load();
                BlackwoodSettings.BrightnessCalibrated = true;
                BlackwoodSettings.Save();
            }, () =>
            {
                var bright = FindMenu("Brightness");
                if (bright != null && bright.gameObject.activeInHierarchy)
                    bright.GetComponentInChildren<Button>(true)?.onClick.Invoke();
                var menu = FindMenu("Menu");
                return menu != null && menu.gameObject.activeInHierarchy && GameFlow.State == FlowState.Menu && Elapsed > 0.3f;
            }, 25f, null, true);

            Add("Kết nối Editor vào Docker UDP 127.0.0.1:7777 & chờ Blackwood.exe cùng vào phòng", () =>
            {
                if (File.Exists(DonePath)) File.Delete(DonePath);
                if (!File.Exists(CmdPath)) File.WriteAllText(CmdPath, "");
                UnityEngine.Object.FindFirstObjectByType<MainMenuController>()?.ShowCoopLobby();
                CoopSessionManager.Instance?.StartClient("127.0.0.1");
            }, () => CoopSessionManager.Instance != null && CoopSessionManager.Instance.IsInCoopGame
                     && NetPlayerProxy.ActiveProxies.Count >= 2 && PC != null && M0 != null && M0.Active && Elapsed > 1.5f, 60f, () =>
            {
                PC.mouseSensitivity = 0f;
                if (M0.Loop.IsNight) return "Phiên co-op mới phải bắt đầu ở Ban ngày";
                return null;
            }, true);

            bool shot3Sent = false;
            Add("Chụp 2 góc nhìn thấy đồng đội (f_coop_editor_client.png + f_coop_win_client.png)", () =>
            {
                shot3Sent = false;
                NetPlayerProxy remote = null;
                foreach (var p in NetPlayerProxy.ActiveProxies) if (p != null && !p.IsOwner) { remote = p; break; }
                if (remote != null)
                {
                    Vector3 eye = PC.playerCamera != null ? PC.playerCamera.position : PC.transform.position + Vector3.up * 1.6f;
                    PlacePlayerLookingAt(eye, remote.transform.position + Vector3.up * 1.15f);
                    AppendClient2($"LOOK {PC.transform.position.x:F2},{PC.transform.position.y + 1.15f:F2},{PC.transform.position.z:F2}");
                }
            }, () =>
            {
                NetPlayerProxy remote = null;
                foreach (var p in NetPlayerProxy.ActiveProxies) if (p != null && !p.IsOwner) { remote = p; break; }
                if (!shot3Sent && remote != null)
                {
                    Vector3 eye = PC.playerCamera != null ? PC.playerCamera.position : PC.transform.position + Vector3.up * 1.6f;
                    PlacePlayerLookingAt(eye, remote.transform.position + Vector3.up * 1.15f);
                    if (Elapsed > 0.45f)
                    {
                        shot3Sent = true;
                        AppendClient2($"LOOK {PC.transform.position.x:F2},{PC.transform.position.y + 1.15f:F2},{PC.transform.position.z:F2}");
                        AppendClient2("SCREENSHOT D:/github/Fork/refactored-adventure/Temp/Blackwood/f/f_coop_win_client.png");
                        ScreenCapture.CaptureScreenshot(activeShotDir + "/f_coop_editor_client.png");
                    }
                    return false;
                }
                return shot3Sent && Client2DoneHas("SCREENSHOT") && Elapsed > 1.1f;
            }, 15f, () => null);

            Add("Co-op Ngày 1: Client 1 mở cửa Villa1_Door_B_2 qua server -> chờ bản lề xoay", () =>
            {
                var pts = new[] { new Vector3(90.5f, 10.6f, -60.6f) };
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, new[] { true }, 5.5f);
            }, () =>
            {
                var doorObj = GameObject.Find("Villa1_Door_B_2");
                var door = doorObj != null ? doorObj.GetComponent<DoorInteractable>() : null;
                if (door != null && door.IsOpen) return Elapsed > 1.4f;
                if (door != null && !Blackwood.DebugTools.BlackwoodAutoWalker.Running && Elapsed > 1.6f && EditorApplication.timeSinceStartup >= nextDoorScan)
                {
                    nextDoorScan = EditorApplication.timeSinceStartup + 1.2;
                    Vector3 eye = PC != null && PC.playerCamera != null ? PC.playerCamera.position : (PC != null ? PC.transform.position + Vector3.up * 1.6f : Vector3.zero);
                    if (PC != null) PlacePlayerLookingAt(eye, door.transform.position + Vector3.up * 1.1f);
                    bool sent = NetPlayerProxy.TryRequestInteraction(door);
                    Log($"  [Step04] TryRequest {door.name} sent={sent} isOpen={door.IsOpen}");
                }
                return false;
            }, 20f, () =>
            {
                var doorObj = GameObject.Find("Villa1_Door_B_2");
                var door = doorObj != null ? doorObj.GetComponent<DoorInteractable>() : null;
                if (door == null || !door.IsOpen) return "Cửa Villa1_Door_B_2 không mở được qua Docker server";
                return null;
            }, true);

            Add("Co-op Ngày 1: Client 1 đi bộ nhặt đủ đồ Ollie (vali, bức vẽ, nhật ký, thuyền, sổ)", () =>
            {
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(83.25f, 10.0f, -41.5f),
                    new Vector3(83.25f, 10.7f, -35.5f),
                    new Vector3(83.25f, 10.0f, -30.5f),
                    new Vector3(84.6f, 11.0f, 11.4f),
                };
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, new[] { true, true, true, true, false }, 4.8f);
            }, () =>
            {
                if (EditorApplication.timeSinceStartup >= nextDoorScan)
                {
                    nextDoorScan = EditorApplication.timeSinceStartup + 0.25;
                    OpenNearbyUnlockedDoorsCoop();
                }
                return Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running;
            }, 45f, () =>
            {
                string err = EndWalkLeg("Coop_D1_Suitcase");
                if (err != null) return err;
                return null;
            }, true);

            double nextPickupRetry = 0;
            Add("Co-op Ngày 1: Xác nhận nhặt Vali (Đất mộ) qua mạng", () =>
            {
                nextPickupRetry = 0;
            }, () =>
            {
                if (M0.HasGraveSoil) return true;
                if (Elapsed > 0.25f && EditorApplication.timeSinceStartup >= nextPickupRetry)
                {
                    nextPickupRetry = EditorApplication.timeSinceStartup + 0.5;
                    foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (n.Kind == M0NoteKind.OllieSuitcaseSoil) { NetPlayerProxy.TryRequestInteraction(n); M0.CloseModal(); }
                }
                return M0.HasGraveSoil;
            }, 8f, () => !M0.HasGraveSoil ? "Chưa nhặt được Vali đất mộ qua mạng" : null, true);

            Add("Co-op Ngày 1: Client 1 tới cửa Bếp nhặt Bức vẽ Ollie qua mạng", () =>
            {
                nextPickupRetry = 0;
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(new[] { new Vector3(73.8f, 11.0f, 15.2f) }, new[] { false }, 4.8f);
            }, () =>
            {
                if (EditorApplication.timeSinceStartup >= nextDoorScan)
                {
                    nextDoorScan = EditorApplication.timeSinceStartup + 0.25;
                    OpenNearbyUnlockedDoorsCoop();
                }
                var op = M0.Loop.GetChildProgress("ollie");
                if (op != null && op.hasWishItem && !Blackwood.DebugTools.BlackwoodAutoWalker.Running) return true;
                if (!Blackwood.DebugTools.BlackwoodAutoWalker.Running && EditorApplication.timeSinceStartup >= nextPickupRetry)
                {
                    nextPickupRetry = EditorApplication.timeSinceStartup + 0.5;
                    foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (n.Kind == M0NoteKind.OllieWishDrawing) { NetPlayerProxy.TryRequestInteraction(n); M0.CloseModal(); }
                }
                return false;
            }, 25f, () =>
            {
                string err = EndWalkLeg("Coop_D1_Drawing");
                if (err != null) return err;
                if (M0.Loop.GetChildProgress("ollie")?.hasWishItem != true) return "Chưa nhặt được Bức vẽ của Ollie";
                return null;
            }, true);

            Add("Co-op Ngày 1: Tới bàn ăn đọc Nhật ký 18/12 qua mạng", () =>
            {
                nextPickupRetry = 0;
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(new[] { new Vector3(70.5f, 11.0f, 17.3f) }, new[] { false }, 4.8f);
            }, () =>
            {
                var op = M0.Loop.GetChildProgress("ollie");
                if (op != null && op.readClues != null && op.readClues.Contains(0) && !Blackwood.DebugTools.BlackwoodAutoWalker.Running) return true;
                if (!Blackwood.DebugTools.BlackwoodAutoWalker.Running && EditorApplication.timeSinceStartup >= nextPickupRetry)
                {
                    nextPickupRetry = EditorApplication.timeSinceStartup + 0.5;
                    foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (n.Kind == M0NoteKind.PeakeDiary1812) { NetPlayerProxy.TryRequestInteraction(n); M0.CloseModal(); }
                }
                return false;
            }, 15f, () =>
            {
                string err = EndWalkLeg("Coop_D1_Diary");
                if (err != null) return err;
                var op = M0.Loop.GetChildProgress("ollie");
                if (op?.readClues == null || !op.readClues.Contains(0)) return "Chưa đọc Nhật ký 18/12 qua mạng";
                return null;
            }, true);

            Add("Co-op Ngày 1: Tới Bể nước nhặt Thuyền gỗ qua mạng", () =>
            {
                nextPickupRetry = 0;
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(
                    new[] { new Vector3(73.8f, 11.0f, 17.5f), new Vector3(74.4f, 11.0f, 19.6f) },
                    new[] { true, false }, 4.8f);
            }, () =>
            {
                var op = M0.Loop.GetChildProgress("ollie");
                if (op != null && op.hasRelic && !Blackwood.DebugTools.BlackwoodAutoWalker.Running) return true;
                if (!Blackwood.DebugTools.BlackwoodAutoWalker.Running && EditorApplication.timeSinceStartup >= nextPickupRetry)
                {
                    nextPickupRetry = EditorApplication.timeSinceStartup + 0.5;
                    var tank = UnityEngine.Object.FindFirstObjectByType<M0WaterTankInteractable>();
                    if (tank != null) NetPlayerProxy.TryRequestInteraction(tank);
                }
                return false;
            }, 15f, () =>
            {
                string err = EndWalkLeg("Coop_D1_Tank");
                if (err != null) return err;
                if (M0.Loop.GetChildProgress("ollie")?.hasRelic != true) return "Chưa nhặt được Thuyền gỗ từ bể nước";
                return null;
            }, true);

            Add("Co-op Ngày 1: Đi tới Phòng làm việc & đọc Sổ nhận nuôi qua mạng", () =>
            {
                nextPickupRetry = 0;
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(new[] { new Vector3(100.3f, 11.0f, 11.2f) }, new[] { false }, 4.8f);
            }, () =>
            {
                if (EditorApplication.timeSinceStartup >= nextDoorScan)
                {
                    nextDoorScan = EditorApplication.timeSinceStartup + 0.25;
                    OpenNearbyUnlockedDoorsCoop();
                }
                var op = M0.Loop.GetChildProgress("ollie");
                if (op != null && op.readClues != null && op.readClues.Contains(3) && !Blackwood.DebugTools.BlackwoodAutoWalker.Running) return true;
                if (!Blackwood.DebugTools.BlackwoodAutoWalker.Running && EditorApplication.timeSinceStartup >= nextPickupRetry)
                {
                    nextPickupRetry = EditorApplication.timeSinceStartup + 0.5;
                    foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (n.Kind == M0NoteKind.AdoptLedgerSafe) { NetPlayerProxy.TryRequestInteraction(n); M0.CloseModal(); }
                }
                return false;
            }, 25f, () =>
            {
                string err = EndWalkLeg("Coop_D1_to_Study");
                if (err != null) return err;
                var op = M0.Loop.GetChildProgress("ollie");
                if (op?.readClues == null || !op.readClues.Contains(3)) return "Chưa đọc được Sổ nhận nuôi trong Phòng làm việc";
                return null;
            }, true);

            Add("Co-op Ngày 1: Từ Phòng làm việc đi bộ về Giường Hale", () =>
            {
                var pts = new[]
                {
                    new Vector3(83.25f, 10.0f, -30.5f),
                    new Vector3(83.25f, 10.7f, -35.5f),
                    new Vector3(83.25f, 10.0f, -41.5f),
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(94.8f, 10.6f, -61.5f),
                };
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, new[] { false, true, true, true, true, true }, 4.8f);
            }, () =>
            {
                if (EditorApplication.timeSinceStartup >= nextDoorScan)
                {
                    nextDoorScan = EditorApplication.timeSinceStartup + 0.25;
                    OpenNearbyUnlockedDoorsCoop();
                }
                return Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running;
            }, 45f, () =>
            {
                string err = EndWalkLeg("Coop_D1_Study_to_Bed");
                if (err != null) return err;
                var op = M0.Loop.GetChildProgress("ollie");
                if (op == null || !op.hasRelic || !op.knowsRealName || !M0.HasGraveSoil || !op.hasWishItem)
                    return $"Thiếu đồ/manh mối Ollie Day 1 (relic={op?.hasRelic}, name={op?.knowsRealName}, soil={M0.HasGraveSoil}, wish={op?.hasWishItem})";
                return null;
            }, true);

            Add("Co-op Ngủ đồng thuận: Client 1 bấm ngủ trước -> xác nhận CHƯA sang đêm", () =>
            {
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                NetPlayerProxy.TryRequestInteraction(bed);
            }, () => Elapsed > 1.2f, 6f, () =>
            {
                if (M0.Loop.IsNight) return "Chỉ 1 người bấm ngủ không được chuyển sang đêm";
                Log("  SleepVote 1/2: still Day (waiting for teammate OK)");
                return null;
            }, true);

            Add("Co-op Ngủ đồng thuận: Client 2 (Blackwood.exe) bấm ngủ -> chuyển sang Đêm 1", () =>
            {
                AppendClient2("INTERACT Bed");
            }, () => M0.Loop.IsNight && Elapsed > 0.5f, 15f, () =>
            {
                if (!M0.Loop.IsNight) return "Cả 2 đã đồng thuận ngủ nhưng chưa sang Đêm 1";
                Log("  SleepVote 2/2: Night 1 started OK");
                return null;
            }, true);

            Add("Co-op Bị bắt & Hồi sinh: Client 1 ra hành lang Foyer để Bà Peake server bắt -> hồi sinh", () =>
            {
                SetFlashlight(false);
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(83.25f, 10.0f, -41.5f),
                    new Vector3(83.25f, 10.7f, -35.5f),
                    new Vector3(83.25f, 10.0f, -30.5f),
                    new Vector3(92.5f, 11.0f, 11.5f),
                };
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, new[] { true, true, true, true, true, false }, 4.8f);
            }, () =>
            {
                if (EditorApplication.timeSinceStartup >= nextDoorScan)
                {
                    nextDoorScan = EditorApplication.timeSinceStartup + 0.25;
                    OpenNearbyUnlockedDoorsCoop();
                }
                return Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running;
            }, 45f, () =>
            {
                string err = EndWalkLeg("Coop_N1_to_Peake");
                if (err != null) return err;
                PlacePlayerLookingAt(new Vector3(92.8f, 12.6f, 11.2f), new Vector3(93.0f, 12.2f, 15.0f));
                return null;
            }, true);

            Add("Chờ server Bà Peake bắt Client 1 -> bấm HỒI SINH & kiểm tra hồi sinh tại Hale", null, () =>
            {
                var btnGo = GameObject.Find("RespawnButton");
                var btn = btnGo != null ? btnGo.GetComponent<Button>() : null;
                if (btn != null && btn.gameObject.activeInHierarchy && btn.IsInteractable() && Elapsed > 1.2f)
                    return true;
                var hk = HousekeeperAI.Instance;
                if (hk != null && PC != null && NetStorySync.LocalPlayer != null && !NetStorySync.LocalPlayer.IsDown
                    && !Blackwood.DebugTools.BlackwoodAutoWalker.Running && Vector3.Distance(hk.transform.position, PC.transform.position) > 5.0f && Elapsed < 30f)
                {
                    OpenNearbyUnlockedDoorsCoop();
                    Blackwood.DebugTools.BlackwoodAutoWalker.Begin(new[] { hk.transform.position }, new[] { false }, 5.5f);
                }
                return false;
            }, 45f, () =>
            {
                DeathScreenManager.Instance.OnRespawnButtonClicked();
                return null;
            }, true);

            Add("Xác nhận Client 1 hồi sinh xong về giường Nhà Hale", null,
                () => NetStorySync.LocalPlayer != null && !NetStorySync.LocalPlayer.IsDown && PC != null && PC.enabled
                      && Vector3.Distance(PC.transform.position, new Vector3(96.5f, 10.5f, -61.5f)) < 8f && Elapsed > 1.0f, 20f, () =>
            {
                Log($"  Coop Catch&Respawn OK: pos={PC.transform.position:F2}");
                return null;
            }, true);

            Vector3 CurrentEye() => PC.playerCamera != null ? PC.playerCamera.position : PC.transform.position + Vector3.up * 1.6f;
            float EyeOffsetY() => PC.playerCamera != null ? PC.playerCamera.localPosition.y : 1.6f;

            bool step17RewalkNeeded = false;
            Add("Cả 2 Client cùng đi bộ tới Bếp gặp đốm sáng Ollie", () =>
            {
                step17RewalkNeeded = false;
                SetFlashlight(false);
                AppendClient2("WALK 90.5,10.6,-61.5|s;90.5,10.6,-56.0|s;83.25,10.0,-41.5|s;83.25,10.7,-35.5|s;83.25,10.0,-30.5|s;84.6,11.0,11.4|n;74.4,11.0,19.6|n");
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(83.25f, 10.0f, -41.5f),
                    new Vector3(83.25f, 10.7f, -35.5f),
                    new Vector3(83.25f, 10.0f, -30.5f),
                    new Vector3(73.8f, 11.0f, 18.6f),
                };
                Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, new[] { true, true, true, true, true, false }, 4.8f);
            }, () =>
            {
                if (NetStorySync.LocalPlayer != null && NetStorySync.LocalPlayer.IsDown)
                {
                    if (Blackwood.DebugTools.BlackwoodAutoWalker.Running)
                        PC?.GetComponent<Blackwood.DebugTools.BlackwoodAutoWalker>()?.StopAllCoroutines();
                    var btnGo = GameObject.Find("RespawnButton");
                    var btn = btnGo != null ? btnGo.GetComponent<Button>() : null;
                    if (btn != null && btn.gameObject.activeInHierarchy && btn.IsInteractable())
                        DeathScreenManager.Instance.OnRespawnButtonClicked();
                    step17RewalkNeeded = true;
                    return false;
                }
                if (step17RewalkNeeded)
                {
                    if (PC != null && PC.enabled && Vector3.Distance(PC.transform.position, new Vector3(96.5f, 10.5f, -61.5f)) < 8f)
                    {
                        step17RewalkNeeded = false;
                        SetFlashlight(false);
                        var pts = new[]
                        {
                            new Vector3(90.5f, 10.6f, -61.5f),
                            new Vector3(90.5f, 10.6f, -56.0f),
                            new Vector3(83.25f, 10.0f, -41.5f),
                            new Vector3(83.25f, 10.7f, -35.5f),
                            new Vector3(83.25f, 10.0f, -30.5f),
                            new Vector3(73.8f, 11.0f, 18.6f),
                        };
                        Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, new[] { true, true, true, true, true, false }, 5.2f);
                    }
                    return false;
                }
                if (EditorApplication.timeSinceStartup >= nextDoorScan)
                {
                    nextDoorScan = EditorApplication.timeSinceStartup + 0.25;
                    OpenNearbyUnlockedDoorsCoop();
                }
                if (!Blackwood.DebugTools.BlackwoodAutoWalker.Running)
                {
                    var hk = HousekeeperAI.Instance;
                    bool peakeClose = hk != null && PC != null && hk.State != HousekeeperState.Stunned && hk.State != HousekeeperState.Kill
                                      && Vector3.Distance(hk.transform.position, PC.transform.position) < 11f;
                    SetFlashlight(peakeClose);
                    if (peakeClose)
                        PlacePlayerLookingAt(CurrentEye(), hk.transform.position + Vector3.up * 1.55f);
                }
                if (Client2DoneHas("WALK success=False")) return true;
                return Elapsed > 1.0f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running && Client2DoneHas("WALK success=True");
            }, 90f, () =>
            {
                if (Client2DoneHas("WALK success=False")) return "Client 2 AutoWalker bị kẹt trên đường tới Bếp";
                if (NetStorySync.LocalPlayer != null && NetStorySync.LocalPlayer.IsDown) return "Client 1 đang gục trước khi gọi Ollie";
                string err = EndWalkLeg("Coop_Both_to_Kitchen");
                if (err != null) return err;
                foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (n.Kind == M0NoteKind.TankScratchesNight) { NetPlayerProxy.TryRequestInteraction(n); M0.CloseModal(); break; }
                return null;
            }, true);

            double nextCallAt = 0;
            double callReadyAt = 0;
            Add("Chờ Ollie hiện rõ -> Client 1 gọi tên Ollie (LacLoi -> NhanRa)", () =>
            {
                SetFlashlight(true);
                nextCallAt = 0;
                callReadyAt = 0;
            }, () =>
            {
                if (M0.Loop.GetChildProgress("ollie")?.stage >= ChildStage.NhanRa) return true;
                if (NetStorySync.LocalPlayer != null && NetStorySync.LocalPlayer.IsDown) return false;
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                var hk = HousekeeperAI.Instance;
                if (hk != null && PC != null && hk.State != HousekeeperState.Stunned && hk.State != HousekeeperState.Kill
                    && Vector3.Distance(hk.transform.position, PC.transform.position) < 9f)
                {
                    PlacePlayerLookingAt(CurrentEye(), hk.transform.position + Vector3.up * 1.55f);
                    return false;
                }
                if (ollie != null && ollie.CanInteract() && Elapsed > 0.5f)
                {
                    Vector3 op = ollie.transform.position;
                    Vector3 spot = new Vector3(Mathf.Clamp(op.x, 72.5f, 75.5f), 11.18f + EyeOffsetY(), Mathf.Clamp(op.z - 1.15f, 16.5f, 19.8f));
                    if (Vector3.Distance(PC.transform.position, op) > 1.85f)
                    {
                        PlacePlayerLookingAt(spot, op + Vector3.up * 1.0f);
                        callReadyAt = EditorApplication.timeSinceStartup + 0.35;
                    }
                    double now = EditorApplication.timeSinceStartup;
                    if (now >= callReadyAt && now >= nextCallAt)
                    {
                        PlacePlayerLookingAt(CurrentEye(), op + Vector3.up * 1.0f);
                        nextCallAt = now + 1.0;
                        bool sent = NetPlayerProxy.TryRequestInteraction(ollie);
                        Log($"  [Step18] CallOllie sent={sent} isDown={NetStorySync.LocalPlayer?.IsDown} dist={Vector3.Distance(PC.transform.position, op):F2}");
                    }
                }
                return false;
            }, 30f, () =>
            {
                if (M0.Loop.GetChildProgress("ollie")?.stage < ChildStage.NhanRa)
                    return $"Ollie chưa chuyển sang NhanRa (stage={M0.Loop.GetChildProgress("ollie")?.stage})";
                return null;
            }, true);

            bool askedOllie = false;
            Add("Hỏi Ollie 1 câu qua LLM trong Co-op (Docker Ollama qwen2.5:1.5b) & chụp f_llm_coop.png", () =>
            {
                askedOllie = false;
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                if (ollie != null)
                {
                    Vector3 op = ollie.transform.position;
                    Vector3 spot = new Vector3(Mathf.Clamp(op.x, 72.5f, 75.5f), 11.18f + EyeOffsetY(), Mathf.Clamp(op.z - 1.15f, 16.5f, 19.8f));
                    PlacePlayerLookingAt(spot, op + Vector3.up * 1.0f);
                }
            }, () =>
            {
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                if (!askedOllie && Elapsed > 0.45f && ollie != null)
                {
                    Vector3 op = ollie.transform.position;
                    if (PC != null && Vector3.Distance(PC.transform.position, op) > 1.9f)
                    {
                        Vector3 spot = new Vector3(Mathf.Clamp(op.x, 72.5f, 75.5f), 11.18f + EyeOffsetY(), Mathf.Clamp(op.z - 1.15f, 16.5f, 19.8f));
                        PlacePlayerLookingAt(spot, op + Vector3.up * 1.0f);
                        return false;
                    }
                    askedOllie = true;
                    PlacePlayerLookingAt(CurrentEye(), op + Vector3.up * 1.0f);
                    NetPlayerProxy.TryAskChild(ollie, "Ollie, em đang sợ điều gì?");
                }
                return M0.Loop.GetChildProgress("ollie")?.stage >= ChildStage.NhanRa
                    && ChildConversation.LastLatencyMs >= 0 && !ChildConversation.LastWasFallback && Elapsed > 1.5f;
            }, 40f, () =>
            {
                if (ChildConversation.LastWasFallback || ChildConversation.LastLatencyMs < 0)
                    return $"LLM không dùng Ollama thật (fallback={ChildConversation.LastWasFallback}, ms={ChildConversation.LastLatencyMs})";
                Log($"  LLM OK latency={ChildConversation.LastLatencyMs} ms");
                ScreenCapture.CaptureScreenshot(activeShotDir + "/f_llm_coop.png");
                return null;
            }, true);

            bool c2WalkSent = false, c2NeedWalk = false, c2InteractSent = false;
            Add("Chờ flush f_llm_coop.png -> Client 2 (Blackwood.exe) tới gần & rắc đất -> NET COOP OLLIE FREED", () =>
            {
                c2WalkSent = false;
                c2NeedWalk = false;
                c2InteractSent = false;
            }, () =>
            {
                if (Elapsed < 0.6f) return false;
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                NetPlayerProxy remote = null;
                foreach (var p in NetPlayerProxy.ActiveProxies) if (p != null && !p.IsOwner) { remote = p; break; }
                if (!c2WalkSent && ollie != null && remote != null)
                {
                    c2WalkSent = true;
                    if (Vector3.Distance(remote.transform.position, ollie.transform.position) > 1.35f)
                    {
                        c2NeedWalk = true;
                        Vector3 op = ollie.transform.position;
                        AppendClient2($"WALK {Mathf.Clamp(op.x, 72.5f, 75.5f):F2},11.00,{Mathf.Clamp(op.z - 1.0f, 16.5f, 19.8f):F2}|s");
                    }
                    else
                    {
                        c2InteractSent = true;
                        AppendClient2("INTERACT Ollie");
                    }
                }
                if (c2WalkSent && c2NeedWalk && !c2InteractSent && (Client2DoneHas("OK 5 WALK") || Elapsed > 6.5f))
                {
                    c2InteractSent = true;
                    AppendClient2("INTERACT Ollie");
                }
                return c2InteractSent && (M0.Loop.counterUsesRemaining < 3 || (Client2DoneHas("INTERACT Ollie") && Elapsed > 3.5f));
            }, 15f, () => null, true);

            int wishDeliverStage = 0;
            double nextWishAt = 0;
            double ollieFreedAt = -1;
            Add("Xác nhận Ollie được cả 2 cùng giải thoát trên Docker Co-op", () =>
            {
                wishDeliverStage = 0;
                nextWishAt = 0;
                ollieFreedAt = -1;
            }, () =>
            {
                if (M0.Loop.IsChildFreed("ollie"))
                {
                    if (ollieFreedAt < 0) ollieFreedAt = EditorApplication.timeSinceStartup;
                    return EditorApplication.timeSinceStartup - ollieFreedAt > 1.5;
                }
                var hk = HousekeeperAI.Instance;
                if (hk != null && PC != null && hk.State != HousekeeperState.Stunned && hk.State != HousekeeperState.Kill
                    && Vector3.Distance(hk.transform.position, PC.transform.position) < 8.5f)
                {
                    PlacePlayerLookingAt(CurrentEye(), hk.transform.position + Vector3.up * 1.55f);
                    return false;
                }
                var ollie = UnityEngine.Object.FindFirstObjectByType<M0OllieWisp>();
                if (ollie != null && Elapsed > 0.4f && EditorApplication.timeSinceStartup >= nextWishAt && wishDeliverStage < 12)
                {
                    Vector3 op = ollie.transform.position;
                    Vector3 spot = new Vector3(Mathf.Clamp(op.x, 72.5f, 75.5f), 11.18f + EyeOffsetY(), Mathf.Clamp(op.z - 1.05f, 16.5f, 19.8f));
                    if (PC != null && Vector3.Distance(PC.transform.position, op) > 1.75f)
                        PlacePlayerLookingAt(spot, op + Vector3.up * 1.0f);
                    else
                        PlacePlayerLookingAt(CurrentEye(), op + Vector3.up * 1.0f);
                    wishDeliverStage++;
                    nextWishAt = EditorApplication.timeSinceStartup + 0.9;
                    bool sent = NetPlayerProxy.TryRequestInteraction(ollie);
                    var prog = M0.Loop.GetChildProgress("ollie");
                    Log($"  [Step21] TryOllie #{wishDeliverStage} sent={sent} stage={prog?.stage} counter={M0.Loop.counterUsesRemaining} calm={Time.time <= (prog?.counterCalmUntil ?? 0f)} isDown={NetStorySync.LocalPlayer?.IsDown} dist={Vector3.Distance(PC.transform.position, op):F2}");
                }
                return false;
            }, 25f, () =>
            {
                if (!M0.Loop.IsChildFreed("ollie")) return "Ollie chưa được giải thoát trong co-op";
                AppendClient2("QUIT");
                return null;
            }, true);

            Add("Chờ Client 2 thoát & hoàn tất phiên Co-op", null, () => Client2DoneHas("QUIT") || Elapsed > 2.0f, 6f, () => null);
        }

        private static void BuildFAndroidSmokeSteps()
        {
            steps.Clear();
            void Add(string name, Action enter, Func<bool> done, float timeout = 30f, Func<string> check = null, bool critical = false)
                => steps.Add(new Step { Name = name, Enter = enter, Done = done, Timeout = timeout, Check = check, Critical = critical });

            double introStartedAt = 0;
            bool clickedSlot2 = false;
            bool clickedConfirm = false;

            Add("Kiểm tra Device Simulator Android & Menu chính", () =>
            {
                BlackwoodSettings.Load();
                BlackwoodSettings.BrightnessCalibrated = true;
                BlackwoodSettings.Save();
                Time.timeScale = 1f;
            }, () =>
            {
                var bright = FindMenu("Brightness");
                if (bright != null && bright.gameObject.activeInHierarchy)
                    bright.GetComponentInChildren<Button>(true)?.onClick.Invoke();
                var menu = FindMenu("Menu");
                return menu != null && menu.gameObject.activeInHierarchy && GameFlow.State == FlowState.Menu && Elapsed > 0.5f;
            }, 25f, () =>
            {
                if (!Blackwood.Mobile.MobileControls.Enabled)
                    return $"MobileControls.Enabled=false (platform={UnityEngine.Device.Application.platform}, isMobile={UnityEngine.Device.Application.isMobilePlatform})";
                Log($"  Device Simulator active: {Screen.width}x{Screen.height}, platform={UnityEngine.Device.Application.platform}");
                return null;
            }, true);

            Add("Menu -> Ván mới -> Slot 2 -> Chọn Alex (Bản B)", () =>
            {
                prevM0BeforeReload = M0;
                introStartedAt = 0;
                clickedSlot2 = false;
                clickedConfirm = false;
                var menu = FindMenu("Menu");
                FindButtonByText(menu, T.Get("ui.new_game"))?.onClick.Invoke();
            }, () =>
            {
                var cs = FindMenu("CharacterSelect");
                if (cs != null && cs.gameObject.activeInHierarchy && introStartedAt <= 0)
                {
                    introStartedAt = EditorApplication.timeSinceStartup;
                    cs.Find("Card_Alex")?.GetComponent<Button>()?.onClick.Invoke();
                }
                else if (!clickedConfirm)
                {
                    var confirm = FindChildByName(UIKit.TopLayer, "Confirm");
                    if (confirm != null && confirm.gameObject.activeInHierarchy)
                    {
                        var yes = FindButtonByText(confirm, T.Get("ui.yes"));
                        if (yes != null) { clickedConfirm = true; yes.onClick.Invoke(); }
                    }
                    else if (!clickedSlot2)
                    {
                        var slots = FindMenu("Slots");
                        if (slots != null && slots.gameObject.activeInHierarchy)
                        {
                            var s2 = slots.Find("Slot2")?.GetComponent<Button>();
                            if (s2 != null) { clickedSlot2 = true; s2.onClick.Invoke(); }
                        }
                    }
                }
                return introStartedAt > 0 && !UI.LoadingScreen.IsLoading && GameFlow.IsPlaying && PC != null && M0 != null && M0 != prevM0BeforeReload && M0.Active && Elapsed > 1.0f;
            }, 50f, () =>
            {
                PC.mouseSensitivity = 0f;
                var mc = UnityEngine.Object.FindFirstObjectByType<Blackwood.Mobile.MobileControls>();
                if (mc == null) return "Không thấy MobileControls trên cảnh chơi";
                return null;
            }, true);

            Add("Android Smoke: Đi tới Foyer & nhặt 1 đồ (Túi đất mộ từ Vali)", () =>
            {
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(84.6f, 11.0f, 11.4f),
                };
                BeginWalkLeg("Android_Hale_to_Foyer", pts, new[] { true, true, false }, 5.5f);
            }, () => Elapsed > 0.5f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 45f, () =>
            {
                string err = EndWalkLeg("Android_Hale_to_Foyer");
                if (err != null) return err;
                foreach (var n in UnityEngine.Object.FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (n.Kind == M0NoteKind.OllieSuitcaseSoil) { n.Interact(); M0.CloseModal(); break; }
                if (!M0.HasGraveSoil) return "Chưa nhặt được Túi đất mộ trên Android Simulator";
                return null;
            }, true);

            Add("Android Smoke: Bật Ống kính AI (ô 3) kiểm tra YoloDetector không lỗi & quay về Nhà Hale", () =>
            {
                var inv = HotbarInventory.Instance;
                if (inv != null)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        inv.SelectSlot(i);
                        if (inv.CurrentItem != null && inv.CurrentItem.name.IndexOf("NightVision", StringComparison.OrdinalIgnoreCase) >= 0) break;
                    }
                }
                var pts = new[]
                {
                    new Vector3(90.5f, 10.6f, -56.0f),
                    new Vector3(90.5f, 10.6f, -61.5f),
                    new Vector3(94.8f, 10.6f, -61.5f),
                };
                BeginWalkLeg("Android_Foyer_to_HaleBed", pts, new[] { false, true, true }, 5.5f);
            }, () => Elapsed > 1.2f && !Blackwood.DebugTools.BlackwoodAutoWalker.Running, 45f, () =>
            {
                var yd = UnityEngine.Object.FindFirstObjectByType<YoloDetector>();
                Log($"  Android Lens check: active={yd?.IsActive}, samples={yd?.Samples ?? -1}, ms={yd?.LastMilliseconds ?? 0:F1}");
                string err = EndWalkLeg("Android_Foyer_to_HaleBed");
                if (err != null) return err;
                var bed = UnityEngine.Object.FindFirstObjectByType<M0SleepBedInteractable>();
                PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), bed.transform.position + Vector3.up * 0.4f);
                bed.Interact();
                if (!M0.Loop.IsNight) return "Chưa ngủ sang Đêm 1";
                bed.Interact();
                if (M0.Loop.currentDay != 2 || M0.Loop.IsNight || !M0.Loop.CalendarUnlocked)
                    return "Chưa sang Sáng Ngày 2 để mở lịch";
                return null;
            }, true);

            Add("Android Smoke: Đo FPS 6s trên Simulator & chụp Touch HUD (f_android_hud.png)", () =>
            {
                HotbarInventory.Instance?.SelectSlot(0);
                fpsStart = EditorApplication.timeSinceStartup;
                fpsStartFrame = Time.frameCount;
            }, () => EditorApplication.timeSinceStartup - fpsStart >= 6.0, 12f, () =>
            {
                double dt = EditorApplication.timeSinceStartup - fpsStart;
                double fps = (Time.frameCount - fpsStartFrame) / Math.Max(0.1, dt);
                fpsLogs.Add($"FPS Android Simulator ({Screen.width}x{Screen.height}): {fps:F1} FPS ({Time.frameCount - fpsStartFrame} frames / {dt:F2}s)");
                ScreenCapture.CaptureScreenshot(activeShotDir + "/f_android_hud.png");
                return null;
            });

            Add("Android Smoke: Mở Lịch (M0CalendarInteractable) & chụp f_android_sim.png", () =>
            {
                var cal = UnityEngine.Object.FindFirstObjectByType<M0CalendarInteractable>();
                if (cal != null)
                {
                    PlacePlayerLookingAt(new Vector3(95.0f, 12.1f, -61.5f), cal.transform.position);
                    cal.Interact();
                }
                else
                {
                    M0.OpenCalendarModal();
                }
            }, () => GameObject.Find("M0_CalendarModal") != null && Elapsed > 0.6f, 12f, () =>
            {
                if (GameObject.Find("M0_CalendarModal") == null) return "Không mở được Lịch ngày 2 trên Android Simulator";
                ScreenCapture.CaptureScreenshot(activeShotDir + "/f_android_cal.png");
                return null;
            }, true);

            Add("Chờ flush ảnh Lịch -> đóng Lịch & hoàn tất", null, () => Elapsed > 0.6f, 6f, () =>
            {
                M0.CloseModal();
                return null;
            });
        }
    }
}
