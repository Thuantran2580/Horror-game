using Blackwood.AI;
using Blackwood.AI.RL;
using Blackwood.Core;
using Blackwood.EditorTools;
using Blackwood.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Blackwood.Tests
{
    /// <summary>
    /// Kiểm thử logic thuần cho tuần tra ngoài sân ban đêm và vùng cấm Nhà Hale của Bà Peake (MAP).
    /// </summary>
    public class HousekeeperCourtyardTests
    {
        private static readonly Vector3 SafeCenter = new Vector3(88.0f, 12.2f, -75.0f);
        private static readonly Vector3 SafeSize = new Vector3(48.0f, 8.0f, 34.0f);
        private static readonly Vector3 DoorPos = new Vector3(89.6f, 10.5f, -59.1f);
        private const float DoorBuffer = 3.0f;

        [Test]
        public void HaleForbiddenZone_BlocksInsideAndDoorBuffer_AllowsCourtyard()
        {
            // Bên trong Nhà Hale
            Assert.IsTrue(HousekeeperCourtyardRules.IsInHaleForbiddenZone(
                new Vector3(94.6f, 10.6f, -62.4f), SafeCenter, SafeSize, DoorPos, DoorBuffer));
            // Ngay trước cửa Nhà Hale trong bán kính đệm 3 m
            Assert.IsTrue(HousekeeperCourtyardRules.IsInHaleForbiddenZone(
                new Vector3(89.6f, 10.5f, -56.6f), SafeCenter, SafeSize, DoorPos, DoorBuffer));
            // Ngoài đoạn sân (cách cửa > 3 m, z = -46)
            Assert.IsFalse(HousekeeperCourtyardRules.IsInHaleForbiddenZone(
                new Vector3(84.5f, 10.1f, -46.0f), SafeCenter, SafeSize, DoorPos, DoorBuffer));
        }

        [Test]
        public void CourtyardPatrolScheduler_VisitsCourtyardAndKeepsTargetRatio()
        {
            var sched = new CourtyardPatrolScheduler();
            sched.Configure(new[]
            {
                "WP_Foyer", "WP_Dining", "WP_KitchenDoor",
                "WP_Courtyard_Porch", "WP_Courtyard_NorthGate", "WP_Courtyard_Well", "WP_Courtyard_SouthGate"
            });

            int cur = sched.PickInitialIndex(enableCourtyard: true);
            Assert.AreEqual(0, cur); // bắt đầu ở Foyer (indoorIndices[0])

            // Ngay khi rời Foyer đầu tiên -> bắt đầu lượt tuần ngoài sân
            cur = sched.NextIndex(cur, enableCourtyard: true, targetCourtyardRatio: 0.25f);
            Assert.AreEqual(3, cur);
            Assert.IsTrue(sched.InCourtyardSweep);

            // Mô phỏng nhiều chu kỳ tuần tra
            int courtyardSteps = 0;
            int totalSteps = 0;
            for (int step = 0; step < 120; step++)
            {
                bool isCy = cur >= 3;
                sched.RecordTime(isCy, 5f);
                if (isCy) courtyardSteps++;
                totalSteps++;
                cur = sched.NextIndex(cur, enableCourtyard: true, targetCourtyardRatio: 0.25f);
            }

            float ratio = (float)courtyardSteps / totalSteps;
            Assert.GreaterOrEqual(ratio, 0.15f);
            Assert.LessOrEqual(ratio, 0.45f);
        }

        [Test]
        public void CourtyardPatrolScheduler_StaysIndoorWhenDisabled()
        {
            var sched = new CourtyardPatrolScheduler();
            sched.Configure(new[] { "WP_Foyer", "WP_Dining", "WP_Courtyard_Porch" });
            int cur = sched.PickInitialIndex(enableCourtyard: false);
            for (int i = 0; i < 10; i++)
            {
                cur = sched.NextIndex(cur, enableCourtyard: false, targetCourtyardRatio: 0.25f);
                Assert.Less(cur, 2);
            }
        }

        [Test]
        public void IsInCourtyard_MatchesActualCourtyardBounds()
        {
            Assert.IsFalse(HousekeeperCourtyardRules.IsInCourtyard(new Vector3(80.7f, 11.08f, 11.5f))); // Foyer trong nhà
            Assert.IsFalse(HousekeeperCourtyardRules.IsInCourtyard(new Vector3(80.7f, 18.08f, 3.0f)));  // Tầng 2
            Assert.IsTrue(HousekeeperCourtyardRules.IsInCourtyard(new Vector3(81.0f, 10.4f, 3.0f)));    // Hiên trước ngoài sân
            Assert.IsTrue(HousekeeperCourtyardRules.IsInCourtyard(new Vector3(84.5f, 10.1f, -46.0f)));  // Cổng Nam ngoài sân
            Assert.IsFalse(HousekeeperCourtyardRules.IsInCourtyard(new Vector3(94.6f, 10.6f, -62.4f))); // Bên trong Nhà Hale
        }

        [Test]
        public void DoorInteractable_OldSaveDoesNotUnlockBoundaryDoor()
        {
            var go = new GameObject("TestBoundaryDoor");
            try
            {
                var door = go.AddComponent<DoorInteractable>();
                door.Configure("Door_V2_104_-75", true, "", "prompt.locked", "");
                door.SetKeepLockedOnLoad(true);

                var oldSave = new SaveData();
                oldSave.unlockedDoors.Add("Door_V2_104_-75");
                door.Restore(oldSave);

                Assert.IsTrue(door.IsLocked);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PeakeAgent_CannotCatchBotInsideHaleDoorBuffer()
        {
            var rlCfg = ScriptableObject.CreateInstance<RLConfig>();
            var hkCfg = ScriptableObject.CreateInstance<HousekeeperConfig>();
            var peakeGo = new GameObject("TestPeakeAgent");
            var botGo = new GameObject("TestRunnerBot");
            try
            {
                rlCfg.housekeeperConfig = hkCfg;
                rlCfg.haleSafeCenter = SafeCenter;
                rlCfg.haleSafeSize = new Vector3(46.0f, 6.5f, 32.0f);
                rlCfg.killRange = 2.0f;
                hkCfg.haleSafeCenter = SafeCenter;
                hkCfg.haleSafeSize = SafeSize;
                hkCfg.haleDoorPosition = DoorPos;
                hkCfg.haleDoorBufferRadius = DoorBuffer;

                peakeGo.AddComponent<NavMeshAgent>();
                botGo.AddComponent<NavMeshAgent>();
                var agent = peakeGo.AddComponent<PeakeAgent>();
                var bot = botGo.AddComponent<RunnerBot>();
                agent.Bind(rlCfg, bot);
                bot.Bind(rlCfg, agent);
                agent.Initialize();

                // Bot ở ngoài hộp RLConfig nhưng nằm trong vùng đệm 3 m trước cửa Nhà Hale (cách cửa 2.2 m)
                botGo.transform.position = new Vector3(89.6f, 10.5f, -56.9f);
                // Peake đứng ngay sát ngoài mép đệm 3 m, cách bot chỉ 1.2 m (< killRange) và có tầm nhìn thẳng
                peakeGo.transform.position = new Vector3(89.6f, 10.5f, -55.7f);

                Assert.IsFalse(bot.InHaleSafeZone, "Vị trí đệm nằm ngoài hộp RLConfig");
                Assert.IsFalse(agent.CanCatchBotNow(), "Không được bắt bot trong vùng đệm 3 m trước cửa Nhà Hale");
            }
            finally
            {
                Object.DestroyImmediate(peakeGo);
                Object.DestroyImmediate(botGo);
                Object.DestroyImmediate(rlCfg);
                Object.DestroyImmediate(hkCfg);
            }
        }

        [Test]
        public void FillText_PreservesExistingExternalKeysLikeDayHeader()
        {
            var table = ScriptableObject.CreateInstance<TextTable>();
            try
            {
                table.Set("story.hud.day_header", "NGÀY {0}/{1}", "DAY {0}/{1}");
                table.Set("net.lobby_title", "CHƠI CÙNG BẠN", "CO-OP LOBBY");

                BlackwoodDataBuilder.FillText(table);

                Assert.IsTrue(table.Has("story.hud.day_header"));
                Assert.IsTrue(table.Has("net.lobby_title"));
                Assert.IsTrue(table.Has("prompt.locked_gate"));
            }
            finally
            {
                Object.DestroyImmediate(table);
            }
        }
    }
}
