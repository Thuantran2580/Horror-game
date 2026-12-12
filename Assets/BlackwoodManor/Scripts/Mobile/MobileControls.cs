using System.Collections.Generic;
using Blackwood.AI;
using Blackwood.Core;
using Blackwood.Story;
using Blackwood.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace Blackwood.Mobile
{
    public sealed class MobileControls : MonoBehaviour
    {
        public enum Action { Interact, Use, Cycle, Run, Breath, Pause, Notebook, Calendar, Reload, MindMap }

        public static bool Enabled => UnityEngine.Device.Application.isMobilePlatform;
        public static bool Tapped => Enabled && Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true;
        public static Vector2 Move => instance != null && instance.stick.control is Vector2Control move
            ? move.ReadValue() : Vector2.zero;
        public static bool Pressed(Action action) => ButtonFor(action)?.wasPressedThisFrame == true;
        public static bool Held(Action action) => ButtonFor(action)?.isPressed == true;
        public static Vector2 TakeLook() => instance != null ? instance.look.Consume() : Vector2.zero;

        private static MobileControls instance;
        private readonly Dictionary<Action, OnScreenButton> buttons = new();
        private readonly Dictionary<TextMeshProUGUI, string> labels = new();
        private Canvas canvas;
        private RectTransform controls;
        private OnScreenStick stick;
        private TouchLookArea look;

        private static ButtonControl ButtonFor(Action action) =>
            instance != null && instance.controls.gameObject.activeSelf && GameFlow.IsPlaying && !ModalUI.IsAnyOpen
                && instance.buttons.TryGetValue(action, out var button) ? button.control as ButtonControl : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (!Enabled || scene.name != "BW_Main" || Net.ServerBootstrap.IsRequested) return;
            var host = new GameObject("BW_MobileControls");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<MobileControls>();
        }

        private void Start()
        {
            canvas = UIFactory.Canvas("BW_TouchCanvas", 30);
            canvas.transform.SetParent(transform, false);
            controls = UIFactory.Stretch("TouchControls", canvas.transform);
            controls.gameObject.SetActive(false);

            var pad = UIFactory.Panel("Look", controls, Color.clear,
                new Vector2(0.5f, 0f), Vector2.one, Vector2.zero, Vector2.zero);
            look = pad.gameObject.AddComponent<TouchLookArea>();
            look.Canvas = canvas;

            var baseImage = UIFactory.Panel("MoveBase", controls, UIKit.PanelSoft, Vector2.zero, Vector2.zero,
                new Vector2(65f, 210f), new Vector2(325f, 470f));
            baseImage.sprite = UIKit.CircleSprite;
            baseImage.raycastTarget = false;
            var handle = UIFactory.Panel("Move", baseImage.transform, UIKit.Gold,
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * -65f, Vector2.one * 65f);
            handle.sprite = UIKit.CircleRingSprite;
            stick = handle.gameObject.AddComponent<OnScreenStick>();
            stick.controlPath = "<Gamepad>/leftStick";
            stick.movementRange = 80f;

            Add(Action.Interact, "mobile.interact", "buttonSouth", 28, 188, 170);
            Add(Action.Use, "mobile.use", "buttonWest", 210, 188, 170);
            Add(Action.Cycle, "mobile.cycle", "buttonNorth", 392, 188);
            Add(Action.Run, "mobile.run", "rightShoulder", 28, 320);
            Add(Action.Breath, "mobile.breath", "leftShoulder", 162, 320, 145);
            Add(Action.Reload, "mobile.reload", "buttonEast", 319, 320);
            Add(Action.Pause, "mobile.pause", "start", 28, 458);
            Add(Action.Notebook, "mobile.notebook", "select", 162, 458);
            Add(Action.Calendar, "mobile.calendar", "rightStickPress", 296, 458);
            Add(Action.MindMap, "mobile.mind_map", "leftStickPress", 430, 458);
            buttons[Action.MindMap].gameObject.SetActive(false);
            Loc.Changed += RefreshLabels;
            instance = this;
        }

        private void OnDestroy()
        {
            Loc.Changed -= RefreshLabels;
            if (instance == this) instance = null;
        }

        private void RefreshLabels()
        {
            foreach (var entry in labels) entry.Key.text = T.Get(entry.Value);
        }

        public static RectTransform ModalButton(Transform parent, string textKey, System.Action onClick,
            Vector2 anchor, Vector2 position, bool primary = false)
        {
            var rect = (RectTransform)UIKit.ActionButton(parent, T.Get(textKey), onClick,
                primary, width: 220f, height: 120f, goName: textKey).transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            return rect;
        }

        private void Add(Action action, string textKey, string control, float right, float bottom, float width = 122f)
        {
            var rt = UIKit.Card(controls, action.ToString(), Vector2.right, Vector2.right,
                new Vector2(-right - width, bottom), new Vector2(-right, bottom + 120f), UIKit.PanelSoft, UIKit.Border);
            rt.GetComponent<Image>().raycastTarget = true;
            var label = UIKit.Label(rt, T.Get(textKey), 23f, UIKit.Ink, TextAlignmentOptions.Center, bold: true);
            labels.Add(label, textKey);
            var button = rt.gameObject.AddComponent<OnScreenButton>();
            button.controlPath = "<Gamepad>/" + control;
            buttons.Add(action, button);
        }

        private void Update()
        {
            bool visible = GameFlow.IsPlaying && !ModalUI.IsAnyOpen && Time.timeScale > 0f
                && M0SliceController.Instance?.IsCampaignEnded != true;
            if (controls.gameObject.activeSelf != visible) controls.gameObject.SetActive(visible);
            if (!visible) return;

            bool hiding = PlayerState.IsHiding;
            stick.transform.parent.gameObject.SetActive(!hiding);
            buttons[Action.Run].gameObject.SetActive(!hiding);
            buttons[Action.Use].gameObject.SetActive(!hiding);
            buttons[Action.Cycle].gameObject.SetActive(!hiding);
            buttons[Action.Reload].gameObject.SetActive(!hiding);
            buttons[Action.Notebook].gameObject.SetActive(!hiding);
            buttons[Action.MindMap].gameObject.SetActive(!hiding && Characters.DetectiveMindMap.AvailableForCharacter);
            buttons[Action.Calendar].gameObject.SetActive(!hiding
                && M0SliceController.Instance?.Loop?.CalendarUnlocked == true);
        }
    }
}
