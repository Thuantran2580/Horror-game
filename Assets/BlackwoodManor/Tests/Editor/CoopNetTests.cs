using Blackwood.Core;
using Blackwood.EditorTools;
using Blackwood.Interaction;
using Blackwood.Net;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackwood.Tests
{
    /// <summary>
    /// EditMode tests cho vòng N1 (Co-op nền tảng): CoopRules, khóa chữ vi+en trong BW_TextTable,
    /// cấu hình prefab BW_NetPlayerProxy (owner authority, không chạm slot 0/1).
    /// </summary>
    [TestFixture]
    public class CoopNetTests
    {
        private static readonly char[] ForbiddenGlyphs = { '▮', '■', '█', '●', '→', '□' };

        [Test]
        public void CoopRules_ApprovalEnforcesMaxTwoPlayers()
        {
            Assert.IsTrue(CoopRules.ValidateApproval(0, CoopRules.MaxPlayers, out var r0));
            Assert.IsEmpty(r0);

            Assert.IsTrue(CoopRules.ValidateApproval(1, CoopRules.MaxPlayers, out var r1));
            Assert.IsEmpty(r1);

            Assert.IsFalse(CoopRules.ValidateApproval(2, CoopRules.MaxPlayers, out var r2));
            Assert.AreEqual(CoopRules.DisconnectReasonFull, r2);
        }

        [Test]
        public void CoopRules_CharacterMapping_HostIsEvelynClientIsAlex()
        {
            Assert.AreEqual(PlayerCharacter.Evelyn, CoopRules.CharacterForClient(0UL, 0UL));
            Assert.AreEqual(PlayerCharacter.Alex, CoopRules.CharacterForClient(1UL, 0UL));
            Assert.AreEqual(PlayerCharacter.Alex, CoopRules.CharacterForClient(99UL, 0UL));
        }

        [Test]
        public void CoopRules_NormalizeIp_HandlesDefaultsAndValidation()
        {
            Assert.IsTrue(CoopRules.NormalizeIp("", out var ip1, out var err1));
            Assert.AreEqual("127.0.0.1", ip1);
            Assert.IsNull(err1);

            Assert.IsTrue(CoopRules.NormalizeIp("  localhost ", out var ip2, out var err2));
            Assert.AreEqual("127.0.0.1", ip2);
            Assert.IsNull(err2);

            Assert.IsTrue(CoopRules.NormalizeIp("192.168.1.42", out var ip3, out var err3));
            Assert.AreEqual("192.168.1.42", ip3);
            Assert.IsNull(err3);

            Assert.IsFalse(CoopRules.NormalizeIp("not-an-ip", out _, out var err4));
            Assert.AreEqual("net.error_invalid_ip", err4);
        }

        [Test]
        public void CoopRules_SpawnPose_PlacesPeersFacingEachOther()
        {
            var basePos = new Vector3(94.6f, 10.6f, -62.4f);
            CoopRules.ComputeCoopSpawnPose(basePos, true, out var hostPos, out var hostRot, out _);
            CoopRules.ComputeCoopSpawnPose(basePos, false, out var clientPos, out var clientRot, out _);

            float dist = Vector3.Distance(hostPos, clientPos);
            Assert.AreEqual(CoopRules.PeerSpawnSeparation, dist, 0.01f);

            Vector3 hostToClient = (clientPos - hostPos).normalized;
            Assert.Greater(Vector3.Dot(hostRot * Vector3.forward, hostToClient), 0.95f, "Host phải quay mặt về phía Client");
            Assert.Greater(Vector3.Dot(clientRot * Vector3.forward, -hostToClient), 0.95f, "Client phải quay mặt về phía Host");
        }

        [TestCase(true, true, true, true)]
        [TestCase(false, true, true, false)]
        [TestCase(true, false, true, false)]
        [TestCase(true, true, false, false)]
        public void CoopRules_OnlySpawnedServerDuringPlayCanAct(bool isServer, bool spawned, bool playing, bool expected)
        {
            Assert.AreEqual(expected, CoopRules.CanActOnServer(isServer, spawned, playing));
        }

        [TestCase(true, true, true, true, true)]
        [TestCase(false, true, true, true, false)]
        [TestCase(true, false, true, true, false)]
        [TestCase(true, true, false, true, false)]
        [TestCase(true, true, true, false, false)]
        public void CoopRules_SleepVoteExpiresWithEligibilityPeriodOrReach(bool eligible, bool sameDay,
            bool samePeriod, bool inRange, bool expected)
        {
            Assert.AreEqual(expected, CoopRules.IsSleepVoteValid(eligible, sameDay, samePeriod, inRange));
        }

        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, true)]
        public void CoopRules_SleepRequiresTwoDistinctEligibleVotes(int votes, bool expected)
        {
            Assert.AreEqual(expected, CoopRules.HasSleepConsensus(votes));
        }

        [Test]
        public void CoopRules_DisconnectReasonMapping_AndSafeSaveSlot()
        {
            Assert.AreEqual(2, CoopRules.CoopSaveSlot, "Co-op không được ghi lên slot 0 hoặc 1");
            Assert.AreEqual(7777, CoopRules.DefaultPort);

            Assert.AreEqual("net.toast.left", CoopRules.MapDisconnectReasonToTextKey("", true, false));
            Assert.AreEqual("net.toast.transport_error", CoopRules.MapDisconnectReasonToTextKey("", false, true));
            Assert.AreEqual("net.toast.room_full", CoopRules.MapDisconnectReasonToTextKey(CoopRules.DisconnectReasonFull, false, false));
            Assert.AreEqual("net.toast.disconnected", CoopRules.MapDisconnectReasonToTextKey("", false, false));
        }

        [Test]
        public void SceneInteractionId_ResolvesSameComponentInEitherPeerScene()
        {
            var server = EditorSceneManager.NewPreviewScene();
            var client = EditorSceneManager.NewPreviewScene();
            try
            {
                var original = MakeInteractionTarget(server);
                var replica = MakeInteractionTarget(client);
                string id = SceneInteractionId.For(original);
                Assert.AreEqual(id, SceneInteractionId.For(replica));
                Assert.AreSame(replica, SceneInteractionId.Resolve(id, client));
                Assert.IsNull(SceneInteractionId.Resolve(id + "/0:missing", server));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(client);
                EditorSceneManager.ClosePreviewScene(server);
            }
        }

        private static InfoInteractable MakeInteractionTarget(Scene scene)
        {
            var root = new GameObject("Room:1");
            SceneManager.MoveGameObjectToScene(root, scene);
            var first = new GameObject("Note/Clue");
            SceneManager.MoveGameObjectToScene(first, scene);
            first.transform.SetParent(root.transform);
            first.AddComponent<InfoInteractable>();
            var second = new GameObject("Note/Clue");
            SceneManager.MoveGameObjectToScene(second, scene);
            second.transform.SetParent(root.transform);
            second.SetActive(false);
            second.AddComponent<InfoInteractable>();
            return second.AddComponent<InfoInteractable>();
        }

        [Test]
        public void CoopTextKeys_ExistInTextTableViAndEn_NoForbiddenGlyphs()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(BlackwoodNetBuilder.TextTablePath);
            Assert.NotNull(table, "Thiếu BW_TextTable.asset");

            string[] keys =
            {
                "ui.coop", "net.lobby_title", "net.lobby_roles", "net.ip_label",
                "net.host_btn", "net.join_btn", "net.cancel_btn",
                "net.status_idle", "net.status_hosting", "net.status_connecting", "net.status_connected",
                "net.toast.left", "net.toast.disconnected", "net.toast.peer_left", "net.toast.room_full"
            };

            foreach (var k in keys)
            {
                Assert.IsTrue(table.Has(k), "Thiếu khóa chữ: " + k);
                string vi = table.Get(k, Language.Vi);
                string en = table.Get(k, Language.En);
                Assert.IsFalse(string.IsNullOrWhiteSpace(vi), "Bản vi rỗng: " + k);
                Assert.IsFalse(string.IsNullOrWhiteSpace(en), "Bản en rỗng: " + k);
                foreach (var ch in ForbiddenGlyphs)
                {
                    Assert.Less(vi.IndexOf(ch), 0, $"Khóa {k} (vi) chứa ký tự cấm '{ch}'");
                    Assert.Less(en.IndexOf(ch), 0, $"Khóa {k} (en) chứa ký tự cấm '{ch}'");
                }
            }
        }

        [Test]
        public void NetPlayerProxyPrefab_HasOwnerAuthorityAndFlashlightLight()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlackwoodNetBuilder.ProxyPrefabPath);
            Assert.NotNull(prefab, "Chưa dựng prefab " + BlackwoodNetBuilder.ProxyPrefabPath);

            Assert.NotNull(prefab.GetComponent<NetworkObject>(), "Thiếu NetworkObject");
            var nt = prefab.GetComponent<NetworkTransform>();
            Assert.NotNull(nt, "Thiếu NetworkTransform");
            Assert.AreEqual(NetworkTransform.AuthorityModes.Owner, nt.AuthorityMode, "NetworkTransform phải là Owner authority");

            var proxy = prefab.GetComponent<NetPlayerProxy>();
            Assert.NotNull(proxy, "Thiếu NetPlayerProxy");
            Assert.NotNull(proxy.VisualRoot, "Thiếu visualRoot");
            Assert.NotNull(proxy.ProxySpotLight, "Thiếu đèn spot riêng trên proxy");
            Assert.AreEqual(LightType.Spot, proxy.ProxySpotLight.type);
        }
    }
}
