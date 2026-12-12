using System.Net;
using System.Net.Sockets;
using System.Globalization;
using Blackwood.Core;
using UnityEngine;

namespace Blackwood.Net
{
    /// <summary>
    /// Luật thuần cho phiên co-op 2 người (không phụ thuộc MonoBehaviour để kiểm thử được trong EditMode):
    /// giới hạn 2 người, phân vai Evelyn (Host) / Alex (Client), chuẩn hóa IP, vị trí sinh cạnh nhau trong Nhà Hale.
    /// </summary>
    public static class CoopRules
    {
        public const ushort DefaultPort = 7777;
        public const string DefaultAddress = "127.0.0.1";
        public const int MaxPlayers = 2;

        public static bool CanActOnServer(bool isServer, bool isSpawned, bool isPlaying) =>
            isServer && isSpawned && isPlaying;

        public static bool IsSleepVoteValid(bool eligible, bool sameDay, bool samePeriod, bool inRange) =>
            eligible && sameDay && samePeriod && inRange;

        public static bool HasSleepConsensus(int voteCount) => voteCount == MaxPlayers;
        /// <summary>Ô lưu riêng cho co-op — tuyệt đối không ghi đè slot 0/1 của người dùng.</summary>
        public const int CoopSaveSlot = 2;
        public const string DisconnectReasonFull = "room_full";

        /// <summary>Khoảng cách giữa Host và Client khi cùng xuất hiện trong Nhà Hale (mét).</summary>
        public const float PeerSpawnSeparation = 2.2f;

        /// <summary>Kiểm tra phê duyệt kết nối tối đa <see cref="MaxPlayers"/> người.</summary>
        public static bool ValidateApproval(int currentConnectedCount, int maxPlayers, out string rejectReason)
        {
            if (currentConnectedCount < 0) currentConnectedCount = 0;
            if (maxPlayers < 1) maxPlayers = MaxPlayers;
            if (currentConnectedCount >= maxPlayers)
            {
                rejectReason = DisconnectReasonFull;
                return false;
            }
            rejectReason = string.Empty;
            return true;
        }

        /// <summary>Host luôn là Evelyn, người vào phòng là Alex.</summary>
        public static PlayerCharacter CharacterForClient(ulong clientId, ulong hostClientId)
        {
            return clientId == hostClientId ? PlayerCharacter.Evelyn : PlayerCharacter.Alex;
        }

        /// <summary>Chuẩn hóa chuỗi IP nhập từ sảnh; rỗng hoặc localhost sẽ trả về 127.0.0.1.</summary>
        public static bool NormalizeIp(string rawIp, out string normalized, out string errorKey)
        {
            errorKey = null;
            if (string.IsNullOrWhiteSpace(rawIp))
            {
                normalized = DefaultAddress;
                return true;
            }

            string trimmed = rawIp.Trim();
            if (string.Equals(trimmed, "localhost", System.StringComparison.OrdinalIgnoreCase))
            {
                normalized = DefaultAddress;
                return true;
            }

            if (IPAddress.TryParse(trimmed, out var ip) && ip.AddressFamily == AddressFamily.InterNetwork)
            {
                normalized = ip.ToString();
                return true;
            }

            normalized = DefaultAddress;
            errorKey = "net.error_invalid_ip";
            return false;
        }

        public static bool NormalizeEndpoint(string rawEndpoint, ushort defaultPort, out string address,
            out ushort port, out string errorKey)
        {
            string endpoint = rawEndpoint?.Trim() ?? string.Empty;
            int separator = endpoint.IndexOf(':');
            port = defaultPort;
            if (separator < 0) return NormalizeIp(endpoint, out address, out errorKey);

            if (separator > 0 &&
                ushort.TryParse(endpoint.Substring(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture, out port) &&
                port != 0)
                return NormalizeIp(endpoint.Substring(0, separator), out address, out errorKey);

            address = DefaultAddress;
            errorKey = "net.error_invalid_ip";
            return false;
        }

        /// <summary>
        /// Tính vị trí xuất hiện trong Nhà Hale để Host (Evelyn) và Client (Alex) đứng đối diện nhau,
        /// cách nhau 2.2 m, không chạm giường hay tường.
        /// </summary>
        public static void ComputeCoopSpawnPose(Vector3 haleBasePos, bool isHost, out Vector3 pos, out Quaternion rot, out float pitch)
        {
            pitch = 4f;
            if (isHost)
            {
                pos = haleBasePos;
                // Nhìn sang hướng Nam (-Z) trong cùng phòng Nhà Hale nơi Alex đứng (tránh trụ cửa)
                rot = Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                pos = haleBasePos + new Vector3(0f, 0f, -PeerSpawnSeparation);
                // Nhìn sang hướng Bắc (+Z) nơi Evelyn đứng
                rot = Quaternion.Euler(0f, 0f, 0f);
            }
        }

        /// <summary>Chuẩn hóa góc pitch của camera từ [0..360) sang [-85..85] độ.</summary>
        public static float NormalizePitch(float rawEulerX)
        {
            float p = rawEulerX % 360f;
            if (p > 180f) p -= 360f;
            if (p < -180f) p += 360f;
            return Mathf.Clamp(p, -85f, 85f);
        }

        /// <summary>Ánh xạ lý do ngắt kết nối sang khóa chữ trong BW_TextTable.</summary>
        public static string MapDisconnectReasonToTextKey(string disconnectReason, bool localInitiated, bool transportFailure)
        {
            if (localInitiated) return "net.toast.left";
            if (transportFailure) return "net.toast.transport_error";
            if (string.Equals(disconnectReason, DisconnectReasonFull, System.StringComparison.Ordinal))
                return "net.toast.room_full";
            return "net.toast.disconnected";
        }
    }
}
