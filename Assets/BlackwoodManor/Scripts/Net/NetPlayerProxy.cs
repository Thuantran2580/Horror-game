using System.Collections.Generic;
using Blackwood.Core;
using Blackwood.Inventory;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.Rendering;

namespace Blackwood.Net
{
    /// <summary>
    /// Đại diện mạng của một người chơi co-op (NetworkObject + NetworkTransform owner authority).
    /// Trên máy chủ sở hữu: bám theo Player cục bộ (vị trí, hướng nhìn, tốc độ đi, trạng thái đèn pin chỉ-đọc) và ẩn thân proxy.
    /// Trên máy người chơi còn lại: hiện thân Evelyn/Alex có sẵn + đèn Spot riêng phản ánh đèn pin + animation đi/đứng.
    /// Không chỉnh sửa Player hiện có, FlashlightItem hay PlayerArmIK.
    /// </summary>
    public partial class NetPlayerProxy : NetworkBehaviour
    {
        public static readonly List<NetPlayerProxy> ActiveProxies = new List<NetPlayerProxy>();

        [Header("Cấu trúc hiển thị (gán bởi BlackwoodNetBuilder)")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Animator proxyAnimator;
        [SerializeField] private Transform flashlightMount;
        [SerializeField] private Light proxySpotLight;
        [SerializeField] private Renderer flashlightLensRenderer;

        [Header("Ngoại hình Evelyn / Alex")]
        [SerializeField] private Renderer[] evelynOnlyRenderers = new Renderer[0];
        [SerializeField] private Renderer[] alexOnlyRenderers = new Renderer[0];
        [SerializeField] private Renderer[] bodyMaterialRenderers = new Renderer[0];
        [SerializeField] private int[] bodyMaterialSlots = new int[0];
        [SerializeField] private Renderer[] skinMaterialRenderers = new Renderer[0];
        [SerializeField] private int[] skinMaterialSlots = new int[0];
        [SerializeField] private Material evelynBodyMaterial;
        [SerializeField] private Material alexBodyMaterial;
        [SerializeField] private Material evelynSkinMaterial;
        [SerializeField] private Material alexSkinMaterial;

        private readonly NetworkVariable<byte> characterId = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<bool> flashlightOn = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<float> cameraPitch = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<float> moveSpeed = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private PlayerController localPlayer;
        private FlashlightItem localFlashlight;
        private NetworkTransform netTransform;
        private float nextFlashlightSearchTime;
        private Vector3 lastRemotePos;
        private float smoothedRemoteSpeed;
        private Material lensMatInstance;

        public PlayerCharacter Character => (PlayerCharacter)characterId.Value;
        public bool IsFlashlightLit => flashlightOn.Value;
        public Light ProxySpotLight => proxySpotLight;
        public GameObject VisualRoot => visualRoot;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (!ActiveProxies.Contains(this)) ActiveProxies.Add(this);
            StartPeakeSignals();
            netTransform = GetComponent<NetworkTransform>();

            if (ServerBootstrap.IsRequested)
            {
                if (visualRoot != null) visualRoot.SetActive(false);
                if (proxySpotLight != null) proxySpotLight.enabled = false;
                CoopSessionManager.NotifyProxySpawned(this);
                return;
            }

            characterId.OnValueChanged += OnCharacterChanged;
            flashlightOn.OnValueChanged += OnFlashlightChanged;

            if (flashlightLensRenderer != null)
                lensMatInstance = flashlightLensRenderer.material;

            if (IsOwner)
            {
                if (visualRoot != null) visualRoot.SetActive(false);
                if (proxySpotLight != null) proxySpotLight.enabled = false;
                if (flashlightLensRenderer != null) flashlightLensRenderer.enabled = false;

                PlayerCharacter myChar = GameManager.Instance != null
                    ? GameManager.Instance.Character
                    : CoopRules.CharacterForClient(OwnerClientId, NetworkManager.ServerClientId);
                characterId.Value = (byte)myChar;

                GameManager.CharacterApplied -= OnLocalCharacterApplied;
                GameManager.CharacterApplied += OnLocalCharacterApplied;

                CacheLocalPlayer();
                SyncFromLocalPlayer(force: true);
            }
            else
            {
                if (visualRoot != null) visualRoot.SetActive(true);
                EnsureRemoteMeshesVisible();
                ApplyAppearance((PlayerCharacter)characterId.Value);
                ApplyFlashlight(flashlightOn.Value);
                ApplyPitch(cameraPitch.Value);
                lastRemotePos = transform.position;
            }

            CoopSessionManager.NotifyProxySpawned(this);
        }

        public override void OnNetworkDespawn()
        {
            ClearDeathNotice();
            ActiveProxies.Remove(this);
            StopPeakeSignals();
            characterId.OnValueChanged -= OnCharacterChanged;
            flashlightOn.OnValueChanged -= OnFlashlightChanged;
            GameManager.CharacterApplied -= OnLocalCharacterApplied;
            if (lensMatInstance != null)
            {
                Destroy(lensMatInstance);
                lensMatInstance = null;
            }
            base.OnNetworkDespawn();
        }

        private void OnLocalCharacterApplied(PlayerCharacter c)
        {
            if (IsSpawned && IsOwner)
                characterId.Value = (byte)c;
        }

        private void OnCharacterChanged(byte prev, byte next)
        {
            if (!IsOwner)
                ApplyAppearance((PlayerCharacter)next);
        }

        private void OnFlashlightChanged(bool prev, bool next)
        {
            if (!IsOwner)
                ApplyFlashlight(next);
        }

        private void LateUpdate()
        {
            if (!IsSpawned || ServerBootstrap.IsRequested) return;

            if (IsOwner)
            {
                UpdateDeathPresentation();
                SyncFromLocalPlayer(force: false);
            }
            else
            {
                UpdateRemoteVisuals();
            }
        }

        private void CacheLocalPlayer()
        {
            if (localPlayer == null)
                localPlayer = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (localFlashlight == null && Time.unscaledTime >= nextFlashlightSearchTime)
            {
                nextFlashlightSearchTime = Time.unscaledTime + 0.5f;
                localFlashlight = FindFirstObjectByType<FlashlightItem>(FindObjectsInactive.Include);
            }
        }

        private void SyncFromLocalPlayer(bool force)
        {
            CacheLocalPlayer();
            if (localPlayer == null) return;
            SyncPeakeSignals();

            Vector3 targetPos = localPlayer.transform.position;
            Quaternion targetRot = Quaternion.Euler(0f, localPlayer.transform.eulerAngles.y, 0f);
            if (netTransform != null && (force || (transform.position - targetPos).sqrMagnitude > 25f))
                netTransform.Teleport(targetPos, targetRot, transform.localScale);
            else
                transform.SetPositionAndRotation(targetPos, targetRot);

            // Đọc chỉ-đọc trạng thái bật đèn pin của người chơi cục bộ
            bool isLit = localFlashlight != null && localFlashlight.isActiveAndEnabled &&
                localFlashlight.IsEquipped && localFlashlight.IsOn;
            if (force || flashlightOn.Value != isLit)
                flashlightOn.Value = isLit;

            float pitch = 0f;
            if (localPlayer.playerCamera != null)
                pitch = CoopRules.NormalizePitch(localPlayer.playerCamera.localEulerAngles.x);
            if (force || Mathf.Abs(cameraPitch.Value - pitch) > 1.2f)
                cameraPitch.Value = pitch;

            float spd = localPlayer.HorizontalSpeed;
            if (spd < 0.05f) spd = 0f;
            if (force || Mathf.Abs(moveSpeed.Value - spd) > 0.12f || (spd == 0f && moveSpeed.Value != 0f))
                moveSpeed.Value = spd;

            if (GameManager.Instance != null)
            {
                byte expectedChar = (byte)GameManager.Instance.Character;
                if (characterId.Value != expectedChar)
                    characterId.Value = expectedChar;
            }
        }

        private void UpdateRemoteVisuals()
        {
            ApplyPitch(cameraPitch.Value);
            ApplyFlashlight(flashlightOn.Value);

            float dt = Mathf.Max(Time.deltaTime, 0.001f);
            Vector3 delta = transform.position - lastRemotePos;
            delta.y = 0f;
            float estSpeed = delta.magnitude / dt;
            lastRemotePos = transform.position;

            float targetSpeed = Mathf.Max(moveSpeed.Value, estSpeed > 0.15f ? estSpeed : 0f);
            smoothedRemoteSpeed = Mathf.MoveTowards(smoothedRemoteSpeed, targetSpeed, dt * 10f);
            if (proxyAnimator != null && proxyAnimator.isActiveAndEnabled)
                proxyAnimator.SetFloat("Speed", smoothedRemoteSpeed);
        }

        private void EnsureRemoteMeshesVisible()
        {
            if (visualRoot == null) return;
            var renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                    renderers[i].shadowCastingMode = ShadowCastingMode.On;
            }
        }

        public void ApplyAppearance(PlayerCharacter c)
        {
            bool isAlex = c == PlayerCharacter.Alex;
            SwapMaterial(bodyMaterialRenderers, bodyMaterialSlots, isAlex ? alexBodyMaterial : evelynBodyMaterial);
            SwapMaterial(skinMaterialRenderers, skinMaterialSlots, isAlex ? alexSkinMaterial : evelynSkinMaterial);

            if (alexOnlyRenderers != null)
                for (int i = 0; i < alexOnlyRenderers.Length; i++)
                    if (alexOnlyRenderers[i] != null) alexOnlyRenderers[i].enabled = isAlex;

            if (evelynOnlyRenderers != null)
                for (int i = 0; i < evelynOnlyRenderers.Length; i++)
                    if (evelynOnlyRenderers[i] != null) evelynOnlyRenderers[i].enabled = !isAlex;
        }

        private static void SwapMaterial(Renderer[] renderers, int[] slots, Material mat)
        {
            if (renderers == null || slots == null || mat == null) return;
            int n = Mathf.Min(renderers.Length, slots.Length);
            for (int i = 0; i < n; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var mats = r.sharedMaterials;
                int s = slots[i];
                if (s < 0 || s >= mats.Length || mats[s] == mat) continue;
                mats[s] = mat;
                r.sharedMaterials = mats;
            }
        }

        private void ApplyFlashlight(bool lit)
        {
            if (proxySpotLight != null)
                proxySpotLight.enabled = lit;
            if (flashlightLensRenderer != null)
                flashlightLensRenderer.enabled = lit;
            if (lensMatInstance != null && lensMatInstance.HasProperty("_EmissionColor"))
                lensMatInstance.SetColor("_EmissionColor", lit ? new Color(2.5f, 2.35f, 1.9f) : Color.black);
        }

        private void ApplyPitch(float pitch)
        {
            if (flashlightMount != null)
                flashlightMount.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
