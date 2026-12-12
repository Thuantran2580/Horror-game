using System.Collections;
using System.Collections.Generic;
using System.IO;
using Blackwood.Core;
using Blackwood.Story;
using Blackwood.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

/// <summary>
/// Quản lý Jumpscare ảnh ma 3 giây, tiếng hét nữ thất thanh cực lớn,
/// và Màn hình BẠN ĐÃ CHẾT với 2 nút HỒI SINH / THOÁT GAME theo bộ phong cách chung UIKit.
/// </summary>
public class DeathScreenManager : MonoBehaviour
{
    public static DeathScreenManager Instance { get; private set; }

    // Các sự kiện vòng đời phục vụ hệ thống âm thanh (PlayerFootsteps, PlayerBreathing, PlayerHeartbeat)
    public static event System.Action OnPlayerDied;
    public static event System.Action OnPlayerRespawned;

    [Header("1. Cấu hình Jumpscare")]
    [Tooltip("Thời gian hiện ảnh ma jumpscare (giây)")]
    [SerializeField] private float jumpscareDuration = 3.0f;

    [Tooltip("Clip âm thanh tiếng hét nữ thất thanh")]
    [SerializeField] private AudioClip screamAudioClip;

    [Header("2. Tham chiếu Player & Ma")]
    [SerializeField] private PlayerController player;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private GhostAI ghostAI;

    [Header("3. Font UI tiếng Việt")]
    [Tooltip("Font nút HỒI SINH / THOÁT GAME (BeVietnamPro-SemiBold SDF)")]
    [SerializeField] private TMP_FontAsset buttonFont;

    // Các thành phần UI tự động quản lý
    private Canvas deathCanvas;
    private GraphicRaycaster deathRaycaster;
    private GameObject jumpscareRoot;
    private RawImage jumpscareRawImage;
    private GameObject deathScreenRoot;
    private CanvasGroup deathScreenGroup;
    private TextMeshProUGUI deathTitleText;
    private TextMeshProUGUI deathSubText;
    private TextMeshProUGUI respawnBtnLabel;
    private TextMeshProUGUI quitBtnLabel;
    private Button respawnBtn;
    private Button quitBtn;
    private AudioSource audioSource;

    private Texture2D jumpscareTexture;
    private const float DeathScreenFadeDuration = 0.5f;
    private Coroutine activeSequence;
    private Vector3 originalJumpscarePos;
    private Vector3 defaultCameraLocalPos = new Vector3(0f, 1.82f, 0.25f);
    private bool cameraLocalPosCaptured;
    private bool started;
    private bool coopDeath;
    private bool showingJumpscare;
    private bool coopJumpscareShowsImage;
    private readonly List<RaycastResult> coopPointerHits = new();
    private readonly List<RaycastResult> coopSelfHits = new();
    private readonly List<CanvasGroup> coopCanvasGroups = new();
    private ButtonControl coopPointerPress;
    private Button coopPressedButton;
    private int coopClickFrame = -1;

    internal bool CanPresentCoopDeath => started && isActiveAndEnabled &&
        deathCanvas != null && deathCanvas.isActiveAndEnabled &&
        deathRaycaster != null && deathRaycaster.isActiveAndEnabled && deathScreenGroup != null &&
        jumpscareRoot != null && jumpscareRawImage != null &&
        HasCoopDeathButton(respawnBtn) && HasCoopDeathButton(quitBtn);

    private bool HasCoopDeathButton(Button button)
    {
        if (deathScreenRoot == null || button == null || !button.enabled || !button.interactable)
            return false;

        if (!HasCoopButtonRaycastTarget(button, requireActiveInHierarchy: false) ||
            !AllowsCoopDeathRaycast(button.transform, requireManagedGroupReady: false))
            return false;

        // Lớp màn chết được ẩn trong jumpscare. Chỉ các đối tượng bên dưới lớp này phải bật.
        for (Transform current = button.transform; current != null; current = current.parent)
        {
            if (current == deathScreenRoot.transform) return true;
            if (!current.gameObject.activeSelf) return false;
        }

        return false;
    }

    private static bool HasCoopButtonRaycastTarget(Button button, bool requireActiveInHierarchy)
    {
        var graphic = button != null ? button.targetGraphic : null;
        if (graphic == null || !graphic.enabled || !graphic.raycastTarget) return false;
        return !requireActiveInHierarchy || graphic.isActiveAndEnabled;
    }

    private bool AllowsCoopDeathRaycast(Transform target, bool requireManagedGroupReady)
    {
        for (Transform current = target; current != null; current = current.parent)
        {
            coopCanvasGroups.Clear();
            current.GetComponents(coopCanvasGroups);
            bool ignoreParents = false;
            for (int i = 0; i < coopCanvasGroups.Count; i++)
            {
                CanvasGroup cg = coopCanvasGroups[i];
                if (cg == null) continue;
                if (cg == deathScreenGroup)
                {
                    if (requireManagedGroupReady && (!cg.blocksRaycasts || !cg.interactable))
                        return false;
                    if (!requireManagedGroupReady && deathScreenRoot != null && deathScreenRoot.activeInHierarchy && !cg.blocksRaycasts)
                        return false;
                }
                else if (!cg.blocksRaycasts || !cg.interactable)
                {
                    return false;
                }
                if (cg.ignoreParentGroups) ignoreParents = true;
            }
            if (ignoreParents) break;
        }
        return true;
    }

    private bool CanDeathRaycasterReachButton(Button button)
    {
        if (button == null || deathCanvas == null || deathRaycaster == null || deathScreenRoot == null)
            return false;
        if (!AllowsCoopDeathRaycast(button.transform, requireManagedGroupReady: true) ||
            !HasCoopButtonRaycastTarget(button, requireActiveInHierarchy: true))
            return false;

        var rect = button.transform as RectTransform;
        if (rect == null) return false;
        if (rect.rect.width <= 0f || rect.rect.height <= 0f)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)deathScreenRoot.transform);
            if (rect.rect.width <= 0f || rect.rect.height <= 0f) return false;
        }

        var system = EventSystem.current;
        if (system == null) return true;

        Camera cam = deathCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : deathCanvas.worldCamera;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, rect.TransformPoint(rect.rect.center));
        coopSelfHits.Clear();
        deathRaycaster.Raycast(new PointerEventData(system) { position = screenPoint }, coopSelfHits);
        for (int i = 0; i < coopSelfHits.Count; i++)
        {
            GameObject hitGo = coopSelfHits[i].gameObject;
            if (hitGo == null) continue;
            GameObject handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hitGo);
            if (handler == button.gameObject) return true;
            // Lớp phủ đặt ngoài DeathScreenLayer (vd. ngoài canvas hoặc sibling trên deathCanvas) được tôn trọng.
            if (hitGo.transform.IsChildOf(deathScreenRoot.transform)) return false;
        }
        return false;
    }

    internal bool EnsureCoopDeathUI()
    {
        if (!started || !isActiveAndEnabled) return false;
        if (!CanPresentCoopDeath || (coopDeath && !HasCoopDeathPresentation)) BuildCanvasAndUI();
        return CanPresentCoopDeath;
    }

    internal bool HasCoopDeathPresentation => coopDeath && CanPresentCoopDeath &&
        (!showingJumpscare || (jumpscareRoot.activeInHierarchy &&
            jumpscareRawImage.isActiveAndEnabled == coopJumpscareShowsImage)) &&
        (activeSequence != null || HasCoopDeathButtonsReady);

    internal float CoopJumpscareDuration => Mathf.Max(0f, jumpscareDuration);
    internal bool CoopJumpscareImageEnabled => jumpscareRawImage != null && jumpscareRawImage.enabled;

    private bool HasCoopDeathButtonsReady =>
        deathScreenRoot.activeInHierarchy && deathScreenGroup.alpha == 1f &&
        deathScreenGroup.interactable && deathScreenGroup.blocksRaycasts &&
        respawnBtn.isActiveAndEnabled && respawnBtn.IsInteractable() &&
        quitBtn.isActiveAndEnabled && quitBtn.IsInteractable() &&
        CanDeathRaycasterReachButton(respawnBtn) &&
        CanDeathRaycasterReachButton(quitBtn);

    private static bool HasUsableCursor => Cursor.lockState == CursorLockMode.None && Cursor.visible;

    internal bool CanUseCoopDeathControls => coopDeath && CanPresentCoopDeath && activeSequence == null &&
        HasCoopDeathButtonsReady && HasUsableCursor;

    internal bool MaintainCoopDeathPresentation()
    {
        if (!HasCoopDeathPresentation) return false;

        // Mất con trỏ không làm hỏng giao diện, nên không cần chạy lại jumpscare.
        if (activeSequence == null && !HasUsableCursor) ShowCursor();
        return true;
    }

    void LateUpdate()
    {
        if (!CanUseCoopDeathControls)
        {
            coopPointerPress = null;
            coopPressedButton = null;
            return;
        }

        var mouse = Mouse.current;
        if (mouse != null && mouse.enabled)
            CheckCoopPointer(mouse.leftButton, mouse.position.ReadValue(), true);

        var screen = Touchscreen.current;
        if (screen != null && screen.enabled)
        {
            var touch = screen.primaryTouch;
            CheckCoopPointer(touch.press, touch.position.ReadValue(),
                touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended);
        }
    }

    private void CheckCoopPointer(ButtonControl press, Vector2 position, bool releasedNormally)
    {
        if (press.wasPressedThisFrame && (coopPointerPress == null || !coopPointerPress.isPressed))
        {
            coopPressedButton = FindCoopPointerButton(position);
            coopPointerPress = coopPressedButton != null ? press : null;
        }

        if (coopPointerPress != press || !press.wasReleasedThisFrame) return;

        var pressedButton = coopPressedButton;
        coopPointerPress = null;
        coopPressedButton = null;

        // EventSystem đã chạy trong Update. Chỉ xử lý thao tác mà hai nút chưa nhận.
        if (!releasedNormally || coopClickFrame == Time.frameCount || !CanUseCoopDeathControls ||
            pressedButton == null || FindCoopPointerButton(position) != pressedButton) return;

        if (pressedButton == respawnBtn) OnRespawnButtonClicked();
        else OnQuitButtonClicked();
    }

    private Button FindCoopPointerButton(Vector2 position)
    {
        var system = EventSystem.current;
        if (system == null) return null;

        // RaycastAll vẫn xác định lớp nhận con trỏ khi module không gửi click.
        system.RaycastAll(new PointerEventData(system) { position = position }, coopPointerHits);
        if (coopPointerHits.Count == 0 || coopPointerHits[0].module != deathRaycaster) return null;

        var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(coopPointerHits[0].gameObject);
        if (target == respawnBtn.gameObject) return respawnBtn;
        return target == quitBtn.gameObject ? quitBtn : null;
    }

    void OnEnable()
    {
        if (Blackwood.Net.ServerBootstrap.IsRequested)
        {
            enabled = false;
            return;
        }

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (deathCanvas == null)
        {
            FindReferences();
            LoadTexturesAndAudio();
            BuildCanvasAndUI();
        }
        Loc.Changed += RefreshLocalizedTexts;
    }

    void Start()
    {
        RefreshLocalizedTexts();
        HideAllImmediate();
        started = true;
    }

    void OnDisable()
    {
        Loc.Changed -= RefreshLocalizedTexts;
        if (Instance == this) Instance = null;
        if (coopDeath) HideAllImmediate();
    }


    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        ModalUI.Close(this);
        BlackwoodHUD.PopOverlayHide(this);
    }

    private void FindReferences()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null && player.playerCamera != null && !cameraLocalPosCaptured)
        {
            defaultCameraLocalPos = player.playerCamera.localPosition;
            cameraLocalPosCaptured = true;
        }
        if (ghostAI == null) ghostAI = FindFirstObjectByType<GhostAI>();
        if (spawnPoint == null)
        {
            GameObject sp = GameObject.Find("SpawnPoint");
            if (sp != null) spawnPoint = sp.transform;
        }
    }

    private TMP_FontAsset ResolveButtonFont()
    {
        if (buttonFont != null) return buttonFont;
        var st = UIKit.Style;
        if (st != null)
        {
            if (st.sansBoldFont != null) return st.sansBoldFont;
            if (st.sansFont != null) return st.sansFont;
        }
#if UNITY_EDITOR
        var editorFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/BlackwoodManor/Fonts/BeVietnamPro-SemiBold SDF.asset");
        if (editorFont != null) return editorFont;
#endif
        return null;
    }

    private TMP_FontAsset ResolveSerifFont(bool bold)
    {
        var st = UIKit.Style;
        if (st != null)
        {
            if (bold && st.serifBoldFont != null) return st.serifBoldFont;
            if (st.serifFont != null) return st.serifFont;
        }
#if UNITY_EDITOR
        string path = bold
            ? "Assets/BlackwoodManor/Fonts/NotoSerif-Bold SDF.asset"
            : "Assets/BlackwoodManor/Fonts/NotoSerif-Regular SDF.asset";
        var editorFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (editorFont != null) return editorFont;
#endif
        return ResolveButtonFont();
    }

    /// <summary>
    /// Tải trực tiếp texture và audio từ Resources hoặc AssetDatabase/File
    /// </summary>
    public void LoadTexturesAndAudio()
    {
        // 1. Tải ảnh ma kinh dị anh-ma-kinh-di-30
        jumpscareTexture = LoadTextureSafely("anh-ma-kinh-di-30", "anh-ma-kinh-di-30.jpg");

        // 2. Tải âm thanh tiếng hét nữ thất thanh
#if UNITY_EDITOR
        if (screamAudioClip == null)
        {
            screamAudioClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BlackwoodManor/Audio/Ghost/jumpscare_scream.wav");
        }
#endif
        if (screamAudioClip == null)
        {
            screamAudioClip = Resources.Load<AudioClip>("jumpscare_scream");
        }

        // Tạo AudioSource riêng phát 2D âm lượng tối đa 1.0 (to nhất thẳng vào tai người chơi)
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0.0f; // 2D Sound
        audioSource.playOnAwake = false;
        audioSource.volume = 1.0f;
    }

    private Texture2D LoadTextureSafely(string resourceName, string fileName)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourceName);
        if (tex != null) return tex;

        string diskPath = Path.Combine(Application.dataPath, "BlackwoodManor/Textures/Ghost", fileName);
        if (File.Exists(diskPath))
        {
            byte[] bytes = File.ReadAllBytes(diskPath);
            Texture2D diskTex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (diskTex.LoadImage(bytes)) return diskTex;
        }

        string resDiskPath = Path.Combine(Application.dataPath, "BlackwoodManor/Resources", fileName);
        if (File.Exists(resDiskPath))
        {
            byte[] bytes = File.ReadAllBytes(resDiskPath);
            Texture2D diskTex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (diskTex.LoadImage(bytes)) return diskTex;
        }

        return null;
    }

    /// <summary>
    /// Dựng Canvas độc lập (sortingOrder = 32767) theo bộ phong cách chung UIKit:
    /// tiêu đề Noto Serif Bold, đường kẻ mảnh và 2 nút HỒI SINH / THOÁT GAME bo góc đồng bộ.
    /// </summary>
    public void BuildCanvasAndUI()
    {
        if (coopDeath) ResetPresentation(stopCoopAudio: false);
        // 1. Luôn hủy bỏ canvas cũ nếu có để tránh lưu vết RectTransform sai lệch trước đó
        Transform existing = transform.Find("DeathJumpscareCanvas");
        if (existing != null)
        {
            if (Application.isPlaying)
            {
                existing.gameObject.SetActive(false);
                Destroy(existing.gameObject);
            }
            else
            {
                DestroyImmediate(existing.gameObject);
            }
        }

        GameObject canvasObj = new GameObject("DeathJumpscareCanvas");
        canvasObj.transform.SetParent(transform, false);

        deathCanvas = canvasObj.AddComponent<Canvas>();
        deathCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        deathCanvas.sortingOrder = 32767; // Luôn hiển thị đè lên trên tất cả UI khác

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        deathRaycaster = canvasObj.AddComponent<GraphicRaycaster>();

        // 2. Layer Jumpscare (giữ cấu trúc để JumpscareFX vẫn tắt được mặt ma cũ)
        jumpscareRoot = new GameObject("JumpscareLayer");
        jumpscareRoot.transform.SetParent(canvasObj.transform, false);

        RectTransform jRt = jumpscareRoot.AddComponent<RectTransform>();
        jRt.anchorMin = Vector2.zero;
        jRt.anchorMax = Vector2.one;
        jRt.offsetMin = Vector2.zero;
        jRt.offsetMax = Vector2.zero;

        jumpscareRawImage = jumpscareRoot.AddComponent<RawImage>();
        jumpscareRawImage.color = Color.white;
        if (jumpscareTexture != null)
        {
            jumpscareRawImage.texture = jumpscareTexture;
        }
        originalJumpscarePos = jumpscareRawImage.transform.localPosition;
        jumpscareRoot.SetActive(false);

        // 3. Layer Death Screen theo phong cách thống nhất UIKit
        deathScreenRoot = new GameObject("DeathScreenLayer");
        deathScreenRoot.transform.SetParent(canvasObj.transform, false);

        RectTransform dRt = deathScreenRoot.AddComponent<RectTransform>();
        dRt.anchorMin = Vector2.zero;
        dRt.anchorMax = Vector2.one;
        dRt.offsetMin = Vector2.zero;
        dRt.offsetMax = Vector2.zero;

        // Nền tối sâu đồng bộ bảng màu UIKit
        Image blackBg = deathScreenRoot.AddComponent<Image>();
        blackBg.color = new Color(0.018f, 0.012f, 0.014f, 0.96f);
        blackBg.raycastTarget = true;

        deathScreenGroup = deathScreenRoot.AddComponent<CanvasGroup>();
        deathScreenGroup.alpha = 0f;
        deathScreenGroup.interactable = false;
        deathScreenGroup.blocksRaycasts = false;

        // Khung trung tâm bo góc mờ có viền đỏ máu kiểu UIKit
        RectTransform card = UIKit.Card(
            deathScreenRoot.transform,
            "DeathCard",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-430f, -210f),
            new Vector2(430f, 210f),
            new Color(0.045f, 0.032f, 0.035f, 0.94f),
            UIKit.BorderBlood
        );

        UIKit.Divider(card, "TopRule", UIKit.Blood, new Vector2(0.10f, 1f), new Vector2(0.90f, 1f), new Vector2(0f, -54f), new Vector2(0f, -51f));

        // Tiêu đề "BẠN ĐÃ CHẾT" (giữ tên BW_DeathTitle để JumpscareFX.RefreshDeathTexts đồng bộ ngôn ngữ)
        deathTitleText = UIKit.Label(card, "BẠN ĐÃ CHẾT", 74f, UIKit.Blood, TextAlignmentOptions.Center, true, true);
        deathTitleText.name = "BW_DeathTitle";
        deathTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
        deathTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
        deathTitleText.rectTransform.offsetMin = new Vector2(32f, -180f);
        deathTitleText.rectTransform.offsetMax = new Vector2(-32f, -68f);
        deathTitleText.characterSpacing = 10f;
        var serifBold = ResolveSerifFont(true);
        if (serifBold != null) deathTitleText.font = serifBold;

        // Dòng mô tả phụ (Noto Serif nghiêng)
        deathSubText = UIKit.Label(card, "", 21f, UIKit.Dim, TextAlignmentOptions.Center, true, false);
        deathSubText.name = "DeathSubtitle";
        deathSubText.fontStyle = FontStyles.Italic;
        deathSubText.rectTransform.anchorMin = new Vector2(0f, 1f);
        deathSubText.rectTransform.anchorMax = new Vector2(1f, 1f);
        deathSubText.rectTransform.offsetMin = new Vector2(48f, -238f);
        deathSubText.rectTransform.offsetMax = new Vector2(-48f, -184f);
        var serifReg = ResolveSerifFont(false);
        if (serifReg != null) deathSubText.font = serifReg;

        UIKit.Divider(card, "BottomRule", new Color(UIKit.Blood.r, UIKit.Blood.g, UIKit.Blood.b, 0.45f), new Vector2(0.14f, 0f), new Vector2(0.86f, 0f), new Vector2(0f, 134f), new Vector2(0f, 136f));

        // 4. Cụm 2 nút bấm UIKit đặt cân xứng bên dưới tiêu đề
        RectTransform btnRow = UIFactory.Rect("ButtonContainer", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-300f, 44f), new Vector2(300f, 108f));
        var hl = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 28f;
        hl.childAlignment = TextAnchor.MiddleCenter;
        hl.childControlWidth = false;
        hl.childControlHeight = false;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;

        respawnBtn = UIKit.ActionButton(btnRow, "HỒI SINH", OnRespawnButtonClicked, primary: true, width: 272f, height: 58f, goName: "RespawnButton");
        respawnBtnLabel = respawnBtn.GetComponentInChildren<TextMeshProUGUI>(true);

        quitBtn = UIKit.ActionButton(btnRow, "THOÁT GAME", OnQuitButtonClicked, primary: false, width: 272f, height: 58f, goName: "QuitButton");
        quitBtnLabel = quitBtn.GetComponentInChildren<TextMeshProUGUI>(true);

        RefreshLocalizedTexts();
        deathScreenRoot.SetActive(false);
    }

    private void RefreshLocalizedTexts()
    {
        var btnFont = ResolveButtonFont();
        var serifBold = ResolveSerifFont(true);
        var serifReg = ResolveSerifFont(false);

        if (deathTitleText != null)
        {
            if (serifBold != null) deathTitleText.font = serifBold;
            deathTitleText.text = T.Table != null && T.Table.Has("ui.you_died") ? T.Get("ui.you_died") : "BẠN ĐÃ CHẾT";
        }
        if (deathSubText != null)
        {
            if (serifReg != null) deathSubText.font = serifReg;
            var m0 = M0SliceController.Instance;
            bool isStoryBNight = GameFlow.VerticalSliceM0 && m0 != null && m0.Active && m0.Loop != null && m0.Loop.IsNight;
            string subKey = isStoryBNight ? "ui.death_sub_night" : "ui.death_sub";
            deathSubText.text = T.Table != null && T.Table.Has(subKey) ? T.Get(subKey) : "";
        }
        if (respawnBtnLabel != null)
        {
            if (btnFont != null) respawnBtnLabel.font = btnFont;
            respawnBtnLabel.text = T.Table != null && T.Table.Has("ui.respawn") ? T.Get("ui.respawn") : "HỒI SINH";
        }
        if (quitBtnLabel != null)
        {
            if (btnFont != null) quitBtnLabel.font = btnFont;
            quitBtnLabel.text = T.Table != null && T.Table.Has("ui.quit_game") ? T.Get("ui.quit_game") : "THOÁT GAME";
        }
    }

    /// <summary>
    /// Kích hoạt chuỗi Jumpscare 3 giây kèm tiếng hét nữ thất thanh cực lớn,
    /// sau đó hiện màn hình BẠN ĐÃ CHẾT và 2 nút bấm ngay chính giữa màn hình.
    /// </summary>
    public void TriggerJumpscareSequence() => StartDeathSequence(true);

    internal void BeginCoopDeath(double startedAt, float duration, bool showImage, bool playEffect)
    {
        coopDeath = true;
        coopJumpscareShowsImage = showImage;
        if (jumpscareRawImage != null) jumpscareRawImage.enabled = showImage;
        StartDeathSequence(playEffect, startedAt, duration);
    }

    private void StartDeathSequence(bool playEffect, double? startedAt = null, float duration = 0f)
    {
        if (!startedAt.HasValue && ((M0SliceController.Instance != null && M0SliceController.Instance.IsCampaignEnded)
            || (Blackwood.Narrative.EndingDirector.Instance != null && Blackwood.Narrative.EndingDirector.Instance.Running)))
            return;
        if (playEffect) OnPlayerDied?.Invoke();

        if (playEffect && (jumpscareTexture == null || screamAudioClip == null))
        {
            LoadTexturesAndAudio();
            if (jumpscareRawImage != null && jumpscareTexture != null) jumpscareRawImage.texture = jumpscareTexture;
        }

        RefreshLocalizedTexts();

        if (activeSequence != null) StopCoroutine(activeSequence);
        activeSequence = null;
        float elapsed = startedAt.HasValue ? (float)(Time.timeAsDouble - startedAt.Value) : 0f;
        float scareDuration = startedAt.HasValue ? duration : jumpscareDuration;
        if (startedAt.HasValue && elapsed >= scareDuration + DeathScreenFadeDuration)
        {
            ShowDeathPanel();
            EnableDeathScreenControls();
            return;
        }

        activeSequence = StartCoroutine(JumpscareAndDeathRoutine(playEffect, startedAt, scareDuration, elapsed));
    }

    private IEnumerator JumpscareAndDeathRoutine(bool playEffect, double? startedAt, float duration, float elapsed)
    {
        // 1. Khóa ngay điều khiển Player
        if (player != null)
        {
            player.SetControlEnabled(false);
        }

        // 2. Bật ảnh ma kinh dị full màn hình
        showingJumpscare = elapsed < duration;
        if (showingJumpscare && jumpscareRoot != null)
        {
            jumpscareRoot.SetActive(true);
            jumpscareRoot.transform.SetAsLastSibling();
        }

        // 3. Phát tiếng hét nữ thất thanh cực lớn (Volume tối đa, không bị trễ)
        if (playEffect && audioSource != null && screamAudioClip != null)
        {
            audioSource.Stop();
            audioSource.clip = screamAudioClip;
            audioSource.volume = 1.0f;
            audioSource.Play();
        }

        // 4. Hiệu ứng rung giật, phóng to và chớp đỏ kinh dị trong 3 giây
        while (elapsed < duration)
        {
            if (!startedAt.HasValue) elapsed += Time.deltaTime;

            if (jumpscareRawImage != null)
            {
                // Rung lắc dữ dội
                float shakeX = Random.Range(-26f, 26f);
                float shakeY = Random.Range(-26f, 26f);
                jumpscareRawImage.transform.localPosition = originalJumpscarePos + new Vector3(shakeX, shakeY, 0f);

                // Giật kích thước co giãn
                float scale = 1.06f + Mathf.PingPong(elapsed * 10f, 0.18f);
                jumpscareRawImage.transform.localScale = new Vector3(scale, scale, 1f);

                // Chớp ánh đỏ kinh dị
                jumpscareRawImage.color = Color.Lerp(Color.white, new Color(1f, 0.2f, 0.2f, 1f), Mathf.PingPong(elapsed * 14f, 1f));
            }

            yield return null;
            if (startedAt.HasValue) elapsed = (float)(Time.timeAsDouble - startedAt.Value);
        }

        // 5. Kết thúc jumpscare, tắt ảnh ma
        showingJumpscare = false;
        if (jumpscareRoot != null)
        {
            jumpscareRoot.SetActive(false);
            if (jumpscareRawImage != null)
            {
                jumpscareRawImage.transform.localPosition = originalJumpscarePos;
                jumpscareRawImage.transform.localScale = Vector3.one;
                jumpscareRawImage.color = Color.white;
            }
        }

        // 6. Hiển thị màn hình BẠN ĐÃ CHẾT và 2 nút HỒI SINH & THOÁT GAME theo phong cách UIKit
        ShowDeathPanel();
        float fade = startedAt.HasValue ? Mathf.Max(0f, elapsed - duration) : 0f;
        while (deathScreenRoot != null && deathScreenGroup != null && fade < DeathScreenFadeDuration)
        {
            if (!startedAt.HasValue) fade += Time.deltaTime;
            deathScreenGroup.alpha = Mathf.Clamp01(fade / DeathScreenFadeDuration);
            yield return null;
            if (startedAt.HasValue) fade = (float)(Time.timeAsDouble - startedAt.Value) - duration;
        }

        EnableDeathScreenControls();
        activeSequence = null;
    }

    private void ShowDeathPanel()
    {
        if (deathScreenRoot == null) return;
        BlackwoodHUD.PushOverlayHide(this);
        RefreshLocalizedTexts();
        deathScreenRoot.SetActive(true);
        deathScreenRoot.transform.SetAsLastSibling();
        if (deathScreenGroup == null) return;
        deathScreenGroup.alpha = 0f;
        deathScreenGroup.interactable = false;
        deathScreenGroup.blocksRaycasts = true;
    }

    private void EnableDeathScreenControls()
    {
        if (deathScreenGroup != null)
        {
            deathScreenGroup.alpha = 1f;
            deathScreenGroup.interactable = true;
            deathScreenGroup.blocksRaycasts = true;
        }
        if (deathScreenRoot != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)deathScreenRoot.transform);
        ShowCursor();
    }

    private static void ShowCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>
    /// Xử lý bấm nút Hồi sinh
    /// </summary>
    public void OnRespawnButtonClicked()
    {
        if (coopDeath || Blackwood.Net.CoopSessionManager.Instance?.IsListening == true)
        {
            coopClickFrame = Time.frameCount;
            Blackwood.Net.NetStorySync.LocalPlayer?.RequestRespawn();
            return;
        }

        FindReferences();
        Vector3 respawnPos = spawnPoint != null ? spawnPoint.position : (player != null ? player.transform.position : Vector3.zero);
        Quaternion respawnRot = spawnPoint != null ? spawnPoint.rotation : (player != null ? player.transform.rotation : Quaternion.identity);
        float respawnPitch = 0f;

        var m0 = M0SliceController.Instance;
        bool isStoryB = GameFlow.VerticalSliceM0 && m0 != null && m0.Active;
        if (isStoryB && m0.TryGetHaleRespawnPose(out var halePos, out var haleRot, out var halePitch))
        {
            respawnPos = halePos;
            respawnRot = haleRot;
            respawnPitch = halePitch;
        }
        RespawnAt(respawnPos, respawnRot, respawnPitch, isStoryB);
    }

    private void RespawnAt(Vector3 respawnPos, Quaternion respawnRot, float respawnPitch, bool isStoryB)
    {
        FindReferences();
        HideAllImmediate();

        // 1. Dịch chuyển Player về vị trí hồi sinh (giường Nhà Hale ở bản B, SpawnPoint ở chế độ cũ)
        if (player != null && (isStoryB || spawnPoint != null))
        {
            PlaceForRespawn(respawnPos, respawnRot, respawnPitch);
            RestorePlayerControl();
        }

        NotifyRespawned(respawnPitch, isStoryB);

        // Hồi sinh con ma ở khoảng cách an toàn (>= 28m) ngoài tầm nhìn camera
        if (ghostAI != null && Blackwood.Net.CoopSessionManager.Instance?.IsListening != true)
        {
            Camera playerCam = player != null && player.playerCamera != null ? player.playerCamera.GetComponent<Camera>() : Camera.main;
            ghostAI.RespawnGhost(respawnPos, playerCam);
        }
    }

    internal void PlaceForRespawn(Vector3 position, Quaternion rotation, float pitch)
    {
        FindReferences();
        if (player == null) return;

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.transform.SetPositionAndRotation(position, rotation);
        SetRespawnView(pitch);
        if (cc != null) cc.enabled = true;
        Physics.SyncTransforms();
    }

    internal bool TryCompleteCoopRespawn(float pitch)
    {
        if (player == null) FindReferences();
        if (player == null) return false;

        HideAllImmediate();
        RestorePlayerControl();
        NotifyRespawned(pitch, true);
        return true;
    }

    private void RestorePlayerControl()
    {
        if (player == null) return;
        player.ResetStamina();
        player.SetControlEnabled(true);
    }

    private void NotifyRespawned(float pitch, bool isStoryB)
    {
        OnPlayerRespawned?.Invoke();
        // Áp dụng lại góc nhìn sau khi các listener (vd. JumpscareFX) reset pitch.
        if (player != null && isStoryB) SetRespawnView(pitch);
    }

    private void SetRespawnView(float pitch)
    {
        if (player.playerCamera != null)
            player.playerCamera.localPosition = defaultCameraLocalPos;
        player.SetPitch(pitch);
    }

    /// <summary>
    /// Xử lý bấm nút Thoát game
    /// </summary>
    public void OnQuitButtonClicked()
    {
        if (coopDeath) coopClickFrame = Time.frameCount;
        Debug.Log("[DeathScreenManager] Người chơi chọn Thoát game!");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void HideAllImmediate() => ResetPresentation(stopCoopAudio: true);

    private void ResetPresentation(bool stopCoopAudio)
    {
        if (stopCoopAudio && coopDeath && audioSource != null) audioSource.Stop();
        coopDeath = false;
        showingJumpscare = false;
        coopPointerPress = null;
        coopPressedButton = null;
        ModalUI.Close(this);
        if (activeSequence != null)
        {
            StopCoroutine(activeSequence);
            activeSequence = null;
        }
        BlackwoodHUD.PopOverlayHide(this);

        if (jumpscareRoot != null)
        {
            jumpscareRoot.SetActive(false);
        }

        if (deathScreenRoot != null)
        {
            if (deathScreenGroup != null)
            {
                deathScreenGroup.alpha = 0f;
                deathScreenGroup.interactable = false;
                deathScreenGroup.blocksRaycasts = false;
            }
            deathScreenRoot.SetActive(false);
        }
    }
}
