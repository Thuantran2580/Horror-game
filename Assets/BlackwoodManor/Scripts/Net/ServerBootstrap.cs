using System;
using System.Globalization;
using Blackwood.Core;
using Blackwood.Horror;
using Blackwood.Story;
using Blackwood.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

namespace Blackwood.Net
{
    internal static class ServerBootstrap
    {
        internal static bool IsRequested { get; } = DetectServer();

        private static bool DetectServer()
        {
#if UNITY_SERVER
            return true;
#else
            if (Application.isEditor || !Application.isBatchMode) return false;
            return Array.Exists(Environment.GetCommandLineArgs(),
                arg => string.Equals(arg, "-nographics", StringComparison.OrdinalIgnoreCase));
#endif
        }

        internal static void PrepareScene()
        {
            SaveSystem.CurrentSlot = CoopRules.CoopSaveSlot;
            SaveSystem.PendingLoad = null;
            AudioListener.pause = true;
            AudioListener.volume = 0f;
            Disable<MainMenuController>();
            Disable<PlayerController>();
            Disable<Camera>();
            Disable<AudioListener>();
            Disable<AudioSource>();
            Disable<Canvas>();
            Disable<EventSystem>();
            Disable<AmbientScares>();
            Disable<TensionMusic>();
            Disable<HorrorPostFX>();
            Disable<Volume>();

            foreach (var particles in UnityEngine.Object.FindObjectsByType<ParticleSystem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var main = particles.main;
                main.playOnAwake = false;
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private static void Disable<T>() where T : Behaviour
        {
            foreach (var component in UnityEngine.Object.FindObjectsByType<T>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                component.enabled = false;
        }

        internal static void Start(NetworkManager manager, UnityTransport transport)
        {
            var story = M0SliceController.Instance;
            if (manager == null || transport == null || story == null ||
                story.CampaignConfig == null || story.CampaignConfig.name != "BW_StoryCampaign_B")
            {
                Fail("Thiếu NetworkManager, UnityTransport hoặc cấu hình BW_StoryCampaign_B.");
                return;
            }

            ushort port = CoopRules.DefaultPort;
            string rawPort = Environment.GetEnvironmentVariable("BW_PORT");
            if (!string.IsNullOrWhiteSpace(rawPort) &&
                (!ushort.TryParse(rawPort, NumberStyles.None, CultureInfo.InvariantCulture, out port) || port == 0))
            {
                Fail("BW_PORT phải là số từ 1 đến 65535.");
                return;
            }

            transport.SetConnectionData(CoopRules.DefaultAddress, port, "0.0.0.0");
            if (!manager.StartServer())
            {
                Fail($"Không mở được UDP {port}.");
                return;
            }

            // Nạp bản B ngay, giữ đồng hồ ở đầu ngày cho đến khi cả hai người vào.
            story.ActivateForCoop(true);
            if (ChildConversation.OllamaDisabled) ChildConversation.LogOllamaFallbackOnce("disabled");
            Debug.Log($"SERVER READY port={port}");
        }

        internal static void Fail(string message)
        {
            Debug.LogError($"[BW_Server] {message}");
            Application.Quit(1);
        }
    }
}
