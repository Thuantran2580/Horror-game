using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Blackwood.AI;
using Blackwood.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Công cụ đặt toàn bộ đạo cụ v11 (R1/R1b: 14 đối tượng + bàn kê phụ trợ; R2: Đường Hầm Thợ Xây của Toby)
    /// vào scene BW_Main theo kịch bản và xuất báo cáo máy đọc được tại Temp/Blackwood/v11/placement_report.json.
    /// Chạy lại an toàn (idempotent): xóa BW_V11_Props cũ rồi dựng lại toàn bộ.
    /// </summary>
    public static class BlackwoodV11Placement
    {
        public const string RootName = "BW_V11_Props";
        public const string PrefabDir = "Assets/BlackwoodManor/Prefabs/V11Props";
        public const string DerivedDir = "Assets/BlackwoodManor/Prefabs/V11Props/Derived";
        public const string BrokenLanternSingleMeshPath = DerivedDir + "/BW_V11_BrokenLantern_Single.asset";
        public const string BrokenLanternSinglePrefabPath = DerivedDir + "/BW_V11_BrokenLantern_Single.prefab";
        public const string ReportPath = "Temp/Blackwood/v11/placement_report.json";

        private const string BrokenLanternSourcePrefabPath = PrefabDir + "/BW_V11_BrokenLantern.prefab";
        private const string DungeonKitSourcePrefabPath = PrefabDir + "/BW_V11_DungeonKit.prefab";
        private const string SupportTablePrefabPath = "Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_SmallTable_B.prefab";
        private const string TunnelBoardsPrefabPath = "Assets/ThirdParty/Flooded_Grounds/Prefabs/Buildings/Structures1/Struct_WoodBoard_A.prefab";
        private const string TunnelBoardsMaterialPath = "Assets/BlackwoodManor/Materials/V11Props/M_BW_V11_TunnelBoards.mat";
        private const string TunnelBoardsWoodAlbedoPath = "Assets/BlackwoodManor/Textures/Props/T_Prop_BW_Oak_A.png";
        private const string TunnelBoardsWoodNormalPath = "Assets/BlackwoodManor/Textures/Props/T_Prop_wood_N.png";
        private const string TunnelDirtMaterialPath = "Assets/BlackwoodManor/Materials/V11Props/M_BW_V11_TunnelDirt.mat";
        private const string TunnelDirtAlbedoPath = "Assets/ThirdParty/BlackwoodV11/DungeonKit/textures/plane_divided_DefaultMaterial_BaseColor.png";
        private const string TunnelDirtNormalPath = "Assets/ThirdParty/BlackwoodV11/DungeonKit/textures/plane_divided_DefaultMaterial_Normal.png";
        private const string SkeletonHandSourcePrefabPath = PrefabDir + "/BW_V11_SkeletonHand.prefab";
        private const string SkeletonHandNoBaseMeshPath = DerivedDir + "/BW_V11_SkeletonHand_NoBase.asset";
        private const string SkeletonHandNoBasePrefabPath = DerivedDir + "/BW_V11_SkeletonHand_NoBase.prefab";
        private const string SkeletonHandMaterialPath = "Assets/BlackwoodManor/Materials/V11Props/M_BW_V11_SkeletonHandBone.mat";
        private const string SkeletonHandAlbedoPath = "Assets/ThirdParty/BlackwoodV11/SkeletonHand/textures/material_0_baseColor.jpeg";
        private const string SealedMachineRoomDoorPath = "Map/MapDuoiLongDat/Basement/MachineRoom/Door_V3 (2)/Door";
        private const float BrokenLanternTargetHeight = 0.35f; // nằm giữa khoảng yêu cầu 0.30-0.40 m
        private const float ParentBoundsInset = 0.01f;         // co bounds vật cha vào 0.01 m mỗi phía (D2)
        private const int BottleYawSeed = 192411;
        private const int CollapseJitterSeed = 20261202;

        private static readonly string[] GroupNames =
        {
            "Floor2", "Ground", "Courtyard", "HaleBack", "FogEdge", "Basement", "Tunnel"
        };

        /// <summary>Định nghĩa một mảnh dẫn xuất cần tách từ BW_V11_DungeonKit (R2).</summary>
        private struct DungeonDerivedSpec
        {
            public string SourceChildName;
            public string AssetBaseName;
        }

        private static readonly DungeonDerivedSpec[] DungeonDerivedSpecs =
        {
            new DungeonDerivedSpec { SourceChildName = "Brick_wall", AssetBaseName = "BW_V11_DK_BrickWall" },
            new DungeonDerivedSpec { SourceChildName = "Brick_wall_corner", AssetBaseName = "BW_V11_DK_BrickCorner" },
            new DungeonDerivedSpec { SourceChildName = "Tile_floor", AssetBaseName = "BW_V11_DK_TileSlab" },
            new DungeonDerivedSpec { SourceChildName = "Dirt_ground", AssetBaseName = "BW_V11_DK_DirtMound" }
        };

        /// <summary>Định nghĩa từng mảnh đất/gạch vỡ/phiến đá trong đống hầm sập #15 V11_TunnelCollapse (R2b).</summary>
        private struct CollapsePieceSpec
        {
            public string Name;
            public string DerivedPrefabName;
            public Vector3 LocalPosition;
            public Vector3 LocalEuler;
            public Vector3 LocalScale;
            public Vector3 JitterEulerMax; // biên độ xoay lệch ngẫu nhiên theo seed cố định (yaw/pitch/roll tối đa ±25°)
            public bool ClampBottomToZero;
        }

        // Bảng tĩnh các mảnh ghép đống đổ nát #15 V11_TunnelCollapse (R2b):
        // Trộn 5 loại mảnh từ BW_V11_DungeonKit với BW_V11_DK_DirtMound (đã điêu khắc gò đất 3D) làm chủ đạo,
        // xen gạch vỡ rời (BW_V11_DK_BrickRubble, BW_V11_DK_LooseBrick), góc/tường gạch đổ phía sau và phiến đá nhỏ nghiêng lệch.
        // Mọi mảnh đều cộng xoay lệch theo seed cố định CollapseJitterSeed (±25°) và giữ gọn trong tiết diện ngõ (rộng ~3.55 m, cao ~2.9 m, không lọt lên tầng 1 hay chạm cửa MachineRoom).
        private static readonly CollapsePieceSpec[] CollapseSpecs =
        {
            // --- Lớp 1 (chủ đạo): 6 gò đất 3D rộng, gồ ghề tự nhiên; gò trước giữa áp phẳng sát sàn bọc kín cổ tay #16 ---
            new CollapsePieceSpec
            {
                Name = "Collapse_DirtFrontCenter",
                DerivedPrefabName = "BW_V11_DK_DirtMound",
                LocalPosition = new Vector3(0.00f, 0.00f, -0.95f),
                LocalEuler = new Vector3(0f, 0f, 0f),
                LocalScale = new Vector3(0.76f, 0.76f, 0.70f),
                JitterEulerMax = new Vector3(0f, 0f, 0f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_DirtFrontWest",
                DerivedPrefabName = "BW_V11_DK_DirtMound",
                LocalPosition = new Vector3(-0.84f, 0.00f, -0.58f),
                LocalEuler = new Vector3(-4f, -14f, 4f),
                LocalScale = new Vector3(0.68f, 0.90f, 0.66f),
                JitterEulerMax = new Vector3(3f, 18f, 4f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_DirtFrontEast",
                DerivedPrefabName = "BW_V11_DK_DirtMound",
                LocalPosition = new Vector3(0.84f, 0.00f, -0.54f),
                LocalEuler = new Vector3(-4f, 16f, -4f),
                LocalScale = new Vector3(0.68f, 0.95f, 0.66f),
                JitterEulerMax = new Vector3(3f, 18f, 4f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_DirtMidLeft",
                DerivedPrefabName = "BW_V11_DK_DirtMound",
                LocalPosition = new Vector3(-0.56f, 0.42f, -0.08f),
                LocalEuler = new Vector3(-32f, 12f, 8f),
                LocalScale = new Vector3(0.74f, 1.05f, 0.66f),
                JitterEulerMax = new Vector3(12f, 22f, 14f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_DirtMidRight",
                DerivedPrefabName = "BW_V11_DK_DirtMound",
                LocalPosition = new Vector3(0.58f, 0.48f, -0.04f),
                LocalEuler = new Vector3(-34f, -18f, -10f),
                LocalScale = new Vector3(0.74f, 1.12f, 0.66f),
                JitterEulerMax = new Vector3(12f, 22f, 14f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_DirtUpperCrest",
                DerivedPrefabName = "BW_V11_DK_DirtMound",
                LocalPosition = new Vector3(0.02f, 0.92f, 0.36f),
                LocalEuler = new Vector3(-44f, -8f, 5f),
                LocalScale = new Vector3(0.92f, 1.15f, 0.66f),
                JitterEulerMax = new Vector3(10f, 20f, 12f),
                ClampBottomToZero = true
            },
            // --- Lớp 2: Khối gạch vỡ gồ ghề (BW_V11_DK_BrickRubble) nhô rõ ra mặt trước đống đất sập ---
            new CollapsePieceSpec
            {
                Name = "Collapse_RubbleWestLow",
                DerivedPrefabName = "BW_V11_DK_BrickRubble",
                LocalPosition = new Vector3(-0.96f, 0.04f, -1.16f),
                LocalEuler = new Vector3(18f, 32f, -22f),
                LocalScale = new Vector3(0.84f, 0.78f, 0.84f),
                JitterEulerMax = new Vector3(25f, 25f, 25f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_RubbleEastLow",
                DerivedPrefabName = "BW_V11_DK_BrickRubble",
                LocalPosition = new Vector3(0.94f, 0.04f, -1.08f),
                LocalEuler = new Vector3(-14f, -40f, 18f),
                LocalScale = new Vector3(0.86f, 0.80f, 0.84f),
                JitterEulerMax = new Vector3(25f, 25f, 25f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_RubbleCenterMid",
                DerivedPrefabName = "BW_V11_DK_BrickRubble",
                LocalPosition = new Vector3(-0.18f, 0.56f, -0.78f),
                LocalEuler = new Vector3(24f, 145f, -16f),
                LocalScale = new Vector3(0.96f, 0.82f, 0.90f),
                JitterEulerMax = new Vector3(25f, 25f, 25f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_RubbleEastHigh",
                DerivedPrefabName = "BW_V11_DK_BrickRubble",
                LocalPosition = new Vector3(0.66f, 0.96f, -0.32f),
                LocalEuler = new Vector3(-20f, -110f, 24f),
                LocalScale = new Vector3(0.92f, 0.86f, 0.88f),
                JitterEulerMax = new Vector3(25f, 25f, 25f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_RubbleWestHigh",
                DerivedPrefabName = "BW_V11_DK_BrickRubble",
                LocalPosition = new Vector3(-0.78f, 1.06f, -0.22f),
                LocalEuler = new Vector3(16f, 75f, -20f),
                LocalScale = new Vector3(0.90f, 0.86f, 0.86f),
                JitterEulerMax = new Vector3(25f, 25f, 25f),
                ClampBottomToZero = true
            },
            // --- Lớp 3: Phiến đá vỡ kích thước nhỏ (BW_V11_DK_TileSlab) cắm xiên lộ rõ trên sườn đất ---
            new CollapsePieceSpec
            {
                Name = "Collapse_StoneSlabWest",
                DerivedPrefabName = "BW_V11_DK_TileSlab",
                LocalPosition = new Vector3(-0.74f, 0.72f, -0.92f),
                LocalEuler = new Vector3(-36f, -26f, 18f),
                LocalScale = new Vector3(0.36f, 1.50f, 0.30f),
                JitterEulerMax = new Vector3(14f, 24f, 18f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_StoneSlabEast",
                DerivedPrefabName = "BW_V11_DK_TileSlab",
                LocalPosition = new Vector3(0.58f, 0.66f, -0.96f),
                LocalEuler = new Vector3(-30f, 32f, -16f),
                LocalScale = new Vector3(0.34f, 1.45f, 0.28f),
                JitterEulerMax = new Vector3(14f, 24f, 18f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_StoneSlabCrest",
                DerivedPrefabName = "BW_V11_DK_TileSlab",
                LocalPosition = new Vector3(0.08f, 1.38f, -0.28f),
                LocalEuler = new Vector3(-46f, 18f, -22f),
                LocalScale = new Vector3(0.38f, 1.55f, 0.30f),
                JitterEulerMax = new Vector3(14f, 25f, 22f),
                ClampBottomToZero = true
            },
            // --- Lớp 4: Tường/góc gạch đổ phía sau lấp kín khoảng trần cao ~2.8-3.0 m, chắn tuyệt đối bề ngang ngõ ---
            new CollapsePieceSpec
            {
                Name = "Collapse_WallBackWest",
                DerivedPrefabName = "BW_V11_DK_BrickWall",
                LocalPosition = new Vector3(-0.70f, 0.00f, 0.32f),
                LocalEuler = new Vector3(10f, 84f, 22f),
                LocalScale = new Vector3(0.64f, 0.76f, 0.68f),
                JitterEulerMax = new Vector3(6f, 8f, 8f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_WallBackEast",
                DerivedPrefabName = "BW_V11_DK_BrickWall",
                LocalPosition = new Vector3(0.70f, 0.00f, 0.30f),
                LocalEuler = new Vector3(-10f, 96f, 24f),
                LocalScale = new Vector3(0.64f, 0.78f, 0.68f),
                JitterEulerMax = new Vector3(6f, 8f, 8f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_WallBackCenter",
                DerivedPrefabName = "BW_V11_DK_BrickWall",
                LocalPosition = new Vector3(0.00f, 0.00f, 0.44f),
                LocalEuler = new Vector3(2f, 90f, 18f),
                LocalScale = new Vector3(0.66f, 0.84f, 0.88f),
                JitterEulerMax = new Vector3(4f, 6f, 6f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_CornerFlankWest",
                DerivedPrefabName = "BW_V11_DK_BrickCorner",
                LocalPosition = new Vector3(-0.92f, 0.00f, -0.08f),
                LocalEuler = new Vector3(132f, -18f, 12f),
                LocalScale = new Vector3(0.48f, 0.46f, 0.48f),
                JitterEulerMax = new Vector3(10f, 16f, 12f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_CornerFlankEast",
                DerivedPrefabName = "BW_V11_DK_BrickCorner",
                LocalPosition = new Vector3(0.92f, 0.00f, -0.06f),
                LocalEuler = new Vector3(136f, 18f, -14f),
                LocalScale = new Vector3(0.48f, 0.48f, 0.48f),
                JitterEulerMax = new Vector3(10f, 16f, 12f),
                ClampBottomToZero = true
            },
            // --- Lớp 5: Vài viên gạch lẻ nằm phẳng trên chân dốc đất (giữ gọn sau Z = -94.80) ---
            new CollapsePieceSpec
            {
                Name = "Collapse_SlopeBrick_1",
                DerivedPrefabName = "BW_V11_DK_LooseBrick",
                LocalPosition = new Vector3(-0.42f, 0.04f, -1.42f),
                LocalEuler = new Vector3(8f, 28f, -10f),
                LocalScale = new Vector3(0.75f, 0.80f, 0.72f),
                JitterEulerMax = new Vector3(12f, 25f, 12f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_SlopeBrick_2",
                DerivedPrefabName = "BW_V11_DK_LooseBrick",
                LocalPosition = new Vector3(0.38f, 0.04f, -1.38f),
                LocalEuler = new Vector3(-8f, -48f, 10f),
                LocalScale = new Vector3(0.80f, 0.85f, 0.74f),
                JitterEulerMax = new Vector3(12f, 25f, 12f),
                ClampBottomToZero = true
            },
            new CollapsePieceSpec
            {
                Name = "Collapse_SlopeBrick_3",
                DerivedPrefabName = "BW_V11_DK_LooseBrick",
                LocalPosition = new Vector3(0.24f, 0.28f, -1.06f),
                LocalEuler = new Vector3(18f, 70f, -14f),
                LocalScale = new Vector3(0.72f, 0.78f, 0.76f),
                JitterEulerMax = new Vector3(16f, 25f, 16f),
                ClampBottomToZero = true
            }
        };

        /// <summary>Các mảnh gạch nhỏ văng ra sàn trước đống đổ #15 trong bán kính 1.5 m (R2b, nhóm trang trí không chặn collider #15).</summary>
        private static readonly CollapsePieceSpec[] CollapseDebrisSpecs =
        {
            new CollapsePieceSpec { Name = "Debris_Brick_01", DerivedPrefabName = "BW_V11_DK_LooseBrick", LocalPosition = new Vector3(-0.62f, 0f, -1.96f), LocalEuler = new Vector3(3f, 36f, -4f), LocalScale = new Vector3(0.76f, 0.78f, 0.74f), JitterEulerMax = new Vector3(6f, 25f, 6f), ClampBottomToZero = true },
            new CollapsePieceSpec { Name = "Debris_Brick_02", DerivedPrefabName = "BW_V11_DK_LooseBrick", LocalPosition = new Vector3(0.54f, 0f, -2.04f), LocalEuler = new Vector3(-4f, 118f, 5f), LocalScale = new Vector3(0.70f, 0.72f, 0.78f), JitterEulerMax = new Vector3(6f, 25f, 6f), ClampBottomToZero = true },
            new CollapsePieceSpec { Name = "Debris_Brick_03", DerivedPrefabName = "BW_V11_DK_LooseBrick", LocalPosition = new Vector3(-1.02f, 0f, -2.22f), LocalEuler = new Vector3(4f, -54f, 3f), LocalScale = new Vector3(0.82f, 0.85f, 0.72f), JitterEulerMax = new Vector3(6f, 25f, 6f), ClampBottomToZero = true },
            new CollapsePieceSpec { Name = "Debris_Brick_04", DerivedPrefabName = "BW_V11_DK_LooseBrick", LocalPosition = new Vector3(0.92f, 0f, -2.32f), LocalEuler = new Vector3(-3f, 72f, -4f), LocalScale = new Vector3(0.68f, 0.70f, 0.76f), JitterEulerMax = new Vector3(6f, 25f, 6f), ClampBottomToZero = true },
            new CollapsePieceSpec { Name = "Debris_Brick_05", DerivedPrefabName = "BW_V11_DK_LooseBrick", LocalPosition = new Vector3(-0.12f, 0f, -2.44f), LocalEuler = new Vector3(2f, 152f, 3f), LocalScale = new Vector3(0.62f, 0.65f, 0.68f), JitterEulerMax = new Vector3(5f, 25f, 5f), ClampBottomToZero = true },
            new CollapsePieceSpec { Name = "Debris_Brick_06", DerivedPrefabName = "BW_V11_DK_LooseBrick", LocalPosition = new Vector3(0.40f, 0f, -2.68f), LocalEuler = new Vector3(-3f, -22f, 4f), LocalScale = new Vector3(0.60f, 0.62f, 0.64f), JitterEulerMax = new Vector3(5f, 25f, 5f), ClampBottomToZero = true },
            new CollapsePieceSpec { Name = "Debris_Brick_07", DerivedPrefabName = "BW_V11_DK_LooseBrick", LocalPosition = new Vector3(-0.80f, 0f, -2.92f), LocalEuler = new Vector3(3f, 64f, -3f), LocalScale = new Vector3(0.58f, 0.60f, 0.62f), JitterEulerMax = new Vector3(5f, 25f, 5f), ClampBottomToZero = true },
            new CollapsePieceSpec { Name = "Debris_Brick_08", DerivedPrefabName = "BW_V11_DK_LooseBrick", LocalPosition = new Vector3(0.76f, 0f, -1.78f), LocalEuler = new Vector3(5f, -110f, 6f), LocalScale = new Vector3(0.78f, 0.80f, 0.74f), JitterEulerMax = new Vector3(8f, 25f, 8f), ClampBottomToZero = true },
            new CollapsePieceSpec { Name = "Debris_Brick_09", DerivedPrefabName = "BW_V11_DK_LooseBrick", LocalPosition = new Vector3(-0.36f, 0f, -2.14f), LocalEuler = new Vector3(-4f, 12f, -5f), LocalScale = new Vector3(0.58f, 0.60f, 0.58f), JitterEulerMax = new Vector3(6f, 25f, 6f), ClampBottomToZero = true }
        };

        /// <summary>Định nghĩa một vật thể cần đặt trong bảng dữ liệu tĩnh.</summary>
        private struct PlacementSpec
        {
            public string Name;
            public string Prefab;
            public string PrefabFullPath; // nếu để trống sẽ tìm trong PrefabDir/<Prefab>.prefab
            public Vector3 SuggestedPosition;
            public float Yaw;
            public bool UseSeededYaw;
            public Vector3 TiltEuler;
            public float UniformScale;    // <= 0 nghĩa là dùng Vector3.one
            public Vector3 CustomScale;   // khác Vector3.zero thì ưu tiên dùng thay UniformScale
            public string Group;
            public string ParentObjectName;
            public bool SnapToSurface;
            public bool IsLarge;
            public bool IsStatic;
            public bool StartActive;
            public bool IsSupportProp;
            public bool UseCollapsePieces;       // dựng composite từ CollapseSpecs (#15)
            public bool IgnoreCollapseInRaycast; // bỏ qua collider #15 khi raycast bám sàn (#16)
            public bool ReportLength;            // ghi lengthMeters vào báo cáo (#16, #17)
            public string MaterialOverridePath;  // vật liệu URP thay thế trong Assets/BlackwoodManor/Materials/ (không sửa ThirdParty)
            public string NavMeshExemptReason;   // null nếu bắt buộc navMeshDistance <= 2 m
            public string StoryNoteVi;
        }

        // Bảng phụ trợ tĩnh riêng cho vật kê (D3): dựng bởi Build() trước Specs, đưa vào placement_report.json
        private static readonly PlacementSpec[] SupportSpecs =
        {
            new PlacementSpec
            {
                Name = "Support_ChildRoomTable",
                Prefab = "Prop_SmallTable_B",
                PrefabFullPath = SupportTablePrefabPath,
                SuggestedPosition = new Vector3(68.20f, 18.00f, 20.60f),
                Yaw = 0f,
                Group = "Floor2",
                SnapToSurface = true,
                IsLarge = true,
                IsStatic = true,
                StartActive = true,
                IsSupportProp = true,
                NavMeshExemptReason = null,
                StoryNoteVi = "Bàn gỗ thấp phụ trợ trong Phòng Trẻ Em (Room_TreEm) làm mặt đỡ cho V11_MusicBox (D3)."
            }
        };

        // Bảng dữ liệu tĩnh duy nhất cho toàn bộ 14 đối tượng v11 (R1 / R1b)
        private static readonly PlacementSpec[] Specs =
        {
            new PlacementSpec
            {
                Name = "V11_GrandfatherClock",
                Prefab = "BW_V11_GrandfatherClock",
                SuggestedPosition = new Vector3(79.30f, 18.00f, 21.50f),
                Yaw = 90f,
                Group = "Floor2",
                SnapToSurface = true,
                IsLarge = true,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = null,
                StoryNoteVi = "Đồng hồ quả lắc lớn ở hành lang tầng 2 (Henry), lưng áp tường tây, mặt hướng ra hành lang."
            },
            new PlacementSpec
            {
                Name = "V11_PocketWatch",
                Prefab = "BW_V11_PocketWatch",
                SuggestedPosition = new Vector3(0.00f, 1.00f, 0.04f), // tọa độ cục bộ trong thân đồng hồ lớn
                Yaw = 0f,
                Group = "Floor2",
                ParentObjectName = "V11_GrandfatherClock",
                SnapToSurface = false,
                IsLarge = false,
                IsStatic = false,
                StartActive = true,
                NavMeshExemptReason = "Đồ nằm bên trong V11_GrandfatherClock (D2)",
                StoryNoteVi = "Đồng hồ bỏ túi bạc của Henry kẹt khoảng giữa thân đồng hồ lớn."
            },
            new PlacementSpec
            {
                Name = "V11_ConchShell",
                Prefab = "BW_V11_ConchShell",
                SuggestedPosition = new Vector3(0.00f, 0.05f, 0.04f), // nâng +0.05 m cục bộ để nằm trọn trong bounds đồng hồ co vào 0.01 m (D2)
                Yaw = 20f,
                Group = "Floor2",
                ParentObjectName = "V11_GrandfatherClock",
                SnapToSurface = false,
                IsLarge = false,
                IsStatic = false,
                StartActive = false,
                NavMeshExemptReason = "Đồ nằm bên trong V11_GrandfatherClock (D2)",
                StoryNoteVi = "Vỏ ốc biển phần thưởng Henry (tắt sẵn, chỉ hiện khi sự kiện mở ở vòng sau)."
            },
            new PlacementSpec
            {
                Name = "V11_MusicBox",
                Prefab = "BW_V11_MusicBox",
                SuggestedPosition = new Vector3(68.20f, 18.70f, 20.60f),
                Yaw = 40f,
                Group = "Floor2",
                SnapToSurface = true,
                IsLarge = false,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = null,
                StoryNoteVi = "Hộp nhạc gỗ gọi hồn của Toby đặt trên bàn gỗ thấp trong Phòng Trẻ Em tầng 2."
            },
            new PlacementSpec
            {
                Name = "V11_WishingWell",
                Prefab = "BW_V11_WishingWell",
                SuggestedPosition = new Vector3(88.20f, 10.00f, -23.00f),
                Yaw = -25f,
                Group = "Courtyard",
                SnapToSurface = true,
                IsLarge = true,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = "Đồ ngoài trời - ngoài vùng BW_NavMesh hiện tại",
                StoryNoteVi = "Giếng ước giữa sân (Rosie), gần mốc sân (83.25, -24), chừa rộng lối từ cổng vào dinh thự và cổng Nam."
            },
            new PlacementSpec
            {
                Name = "V11_GlassBottle_1",
                Prefab = "BW_V11_GlassBottle",
                SuggestedPosition = new Vector3(93.50f, 10.00f, -20.50f),
                UseSeededYaw = true,
                Group = "Courtyard",
                SnapToSurface = true,
                IsLarge = false,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = "Đồ ngoài trời - ngoài vùng BW_NavMesh hiện tại",
                StoryNoteVi = "Chai thủy tinh rỗng #1 quanh sân (cách giếng ~5.9 m) để múc nước giếng cho Rosie."
            },
            new PlacementSpec
            {
                Name = "V11_GlassBottle_2",
                Prefab = "BW_V11_GlassBottle",
                SuggestedPosition = new Vector3(91.00f, 10.00f, -30.50f),
                UseSeededYaw = true,
                Group = "Courtyard",
                SnapToSurface = true,
                IsLarge = false,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = "Đồ ngoài trời - ngoài vùng BW_NavMesh hiện tại",
                StoryNoteVi = "Chai thủy tinh rỗng #2 quanh sân phía nam giếng (cách giếng ~8.0 m)."
            },
            new PlacementSpec
            {
                Name = "V11_GlassBottle_3",
                Prefab = "BW_V11_GlassBottle",
                SuggestedPosition = new Vector3(79.00f, 10.00f, -27.50f),
                UseSeededYaw = true,
                TiltEuler = new Vector3(90f, 0f, 0f), // chai nằm nghiêng trên nền sân
                Group = "Courtyard",
                SnapToSurface = true,
                IsLarge = false,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = "Đồ ngoài trời - ngoài vùng BW_NavMesh hiện tại",
                StoryNoteVi = "Chai thủy tinh rỗng #3 nằm nghiêng phía tây nam giếng (cách giếng ~10.2 m)."
            },
            new PlacementSpec
            {
                Name = "V11_AshPile",
                Prefab = "BW_V11_Campfire",
                SuggestedPosition = new Vector3(96.50f, 10.00f, -89.00f),
                Yaw = 15f,
                Group = "HaleBack",
                SnapToSurface = true,
                IsLarge = true,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = "Đồ ngoài trời - ngoài vùng BW_NavMesh hiện tại",
                StoryNoteVi = "Bãi tro và đống củi cháy phía sau Nhà Hale ngoài trời — nơi Rosie bị thiêu."
            },
            new PlacementSpec
            {
                Name = "V11_BrokenLantern",
                Prefab = "BW_V11_BrokenLantern_Single",
                PrefabFullPath = BrokenLanternSinglePrefabPath,
                SuggestedPosition = new Vector3(97.60f, 10.00f, -88.50f),
                Yaw = 135f,
                Group = "HaleBack",
                SnapToSurface = true,
                IsLarge = false,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = "Đồ ngoài trời - ngoài vùng BW_NavMesh hiện tại",
                StoryNoteVi = "Chiếc đèn lồng vỡ đơn của Rosie (đã tách từ cụm 3 đèn, cao 0.35 m) đặt trên nền đất cạnh bãi tro (cách tâm ~1.21 m)."
            },
            new PlacementSpec
            {
                Name = "V11_WoodenSwing",
                Prefab = "BW_V11_WoodenSwing",
                SuggestedPosition = new Vector3(49.00f, 10.00f, -43.50f),
                Yaw = 65f,
                Group = "FogEdge",
                SnapToSurface = true,
                IsLarge = true,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = "Đồ ngoài trời - ngoài vùng BW_NavMesh hiện tại",
                StoryNoteVi = "Xích đu gỗ của Annie ở mép sương phía tây, trong vùng Bound_*, dưới tán cây chết lớn."
            },
            new PlacementSpec
            {
                Name = "V11_FlowerCrown",
                Prefab = "BW_V11_FlowerCrown",
                SuggestedPosition = new Vector3(49.254f, 10.26f, -43.382f), // chính giữa mặt ghế xích đu #11
                Yaw = 18f,
                Group = "FogEdge",
                SnapToSurface = true,
                IsLarge = false,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = "Đồ đặt trên ghế xích đu ngoài trời",
                StoryNoteVi = "Vòng hoa dại Annie kết, đặt trên mặt ghế xích đu gỗ (#11)."
            },
            new PlacementSpec
            {
                Name = "V11_LeatherPouch",
                Prefab = "BW_V11_LeatherPouch",
                SuggestedPosition = new Vector3(85.12f, 11.00f, 10.25f),
                Yaw = -32f,
                Group = "Ground",
                SnapToSurface = true,
                IsLarge = false,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = null,
                StoryNoteVi = "Túi đất mộ mẹ của Ollie đặt trên sàn Tiền Sảnh ngay sát va li M0 (~0.52 m)."
            },
            new PlacementSpec
            {
                Name = "V11_HurricaneLantern",
                Prefab = "BW_V11_Lantern",
                SuggestedPosition = new Vector3(74.20f, 10.50f, -90.40f),
                Yaw = -35f,
                Group = "Basement",
                SnapToSurface = true,
                IsLarge = false,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = "R2 - ngoài vùng BW_NavMesh",
                StoryNoteVi = "Đèn bão đặt trên sàn ngay đầu lối xuống tầng hầm cũ MapDuoiLongDat, sát tường nam hành lang vào cửa Villa1_Door_B_4."
            },
            // ---- R2: Đường Hầm Thợ Xây (đạo cụ của Toby trong ngõ cụt nhánh Đông HallUnderground) ----
            new PlacementSpec
            {
                Name = "V11_TunnelCollapse",
                Prefab = "BW_V11_DungeonKit",
                SuggestedPosition = new Vector3(93.30f, -2.94f, -93.10f),
                Yaw = 0f,
                Group = "Tunnel",
                SnapToSurface = true,
                IsLarge = true,
                IsStatic = true,
                StartActive = true,
                UseCollapsePieces = true,
                NavMeshExemptReason = "R3 - ngoài vùng BW_NavMesh",
                StoryNoteVi = "Đoạn hầm sập của Toby (ghép từ mảnh tường gạch, góc tường, phiến sàn và mô đất của BW_V11_DungeonKit) chắn kín ngõ cụt nhánh Đông HallUnderground."
            },
            new PlacementSpec
            {
                Name = "V11_SkeletonHand",
                Prefab = "BW_V11_SkeletonHand_NoBase",
                PrefabFullPath = SkeletonHandNoBasePrefabPath,
                MaterialOverridePath = SkeletonHandMaterialPath,
                SuggestedPosition = new Vector3(93.30f, -2.94f, -94.925f),
                Yaw = 0f,
                TiltEuler = new Vector3(-86f, 0f, 0f), // cổ tay hướng Bắc lún vào mép gò đất (0.25-0.45), lòng bàn tay ngửa phẳng + 5 ngón xòe vươn thẳng về phía Nam hướng người chơi
                UniformScale = 0.89f,                  // dài ~0.136 m (cỡ bàn tay trẻ em 7 tuổi: 0.10-0.14 m, đã cắt đế trưng bày)
                Group = "Tunnel",
                SnapToSurface = true,
                IsLarge = false,
                IsStatic = false,
                StartActive = true,
                IgnoreCollapseInRaycast = true,
                ReportLength = true,
                NavMeshExemptReason = "R3 - ngoài vùng BW_NavMesh",
                StoryNoteVi = "Di vật của Toby: bàn tay xương nhỏ (cỡ trẻ em ~0.136 m, đã tách đế trưng bày) ngửa lòng bàn tay thò ra từ chân đống đổ nát hầm sập."
            },
            new PlacementSpec
            {
                Name = "V11_ToyShovel",
                Prefab = "BW_V11_GardenTrowel",
                SuggestedPosition = new Vector3(92.95f, -2.94f, -95.88f),
                Yaw = 148f,
                TiltEuler = new Vector3(0f, 0f, 8f),  // nằm hơi nghiêng trên sàn hầm, cách bàn tay ~1.0 m về phía người chơi tới
                UniformScale = 0.74f,                 // dài ~0.252 m (xẻng đồ chơi trẻ em: 0.20-0.30 m)
                Group = "Tunnel",
                SnapToSurface = true,
                IsLarge = false,
                IsStatic = false,
                StartActive = true,
                ReportLength = true,
                NavMeshExemptReason = "R3 - ngoài vùng BW_NavMesh",
                StoryNoteVi = "Xẻng đồ chơi nhỏ của Toby rơi trên sàn phía trước đống hầm sập (~1 m cách bàn tay xương)."
            },
            new PlacementSpec
            {
                Name = "V11_TunnelBoards",
                Prefab = "Struct_WoodBoard_A",
                PrefabFullPath = TunnelBoardsPrefabPath,
                MaterialOverridePath = TunnelBoardsMaterialPath,
                SuggestedPosition = new Vector3(93.16f, -2.94f, -97.10f),
                Yaw = 12f,
                TiltEuler = new Vector3(3f, 0f, 0f),  // ván chắn đầu hầm tựa nghiêng nhẹ sát tường Tây, đáy bám đều mặt sàn, chừa lối đi phía Đông
                CustomScale = new Vector3(0.92f, 0.78f, 1.0f),
                Group = "Tunnel",
                SnapToSurface = true,
                IsLarge = true,
                IsStatic = true,
                StartActive = true,
                NavMeshExemptReason = "R3 - ngoài vùng BW_NavMesh",
                StoryNoteVi = "Ván gỗ chắn đầu đoạn hầm dẫn vào ngõ cụt (dùng vật liệu gỗ sồi URP M_BW_V11_TunnelBoards, chắn nửa Tây, chừa lối đi rộng ~1.7 m phía Đông)."
            }
        };

        // Các đoạn đường kiểm thử đi bộ (CLAUDE.md + lối chính từ cổng vào dinh thự, vòng hành lang tầng 2 & tầng hầm MapDuoiLongDat)
        private static readonly (string Name, Vector3 A, Vector3 B)[] WalkPathSegments =
        {
            ("Walk_FrontGateToStairs", new Vector3(82.50f, 10.50f, -9.50f), new Vector3(80.75f, 10.50f, -1.00f)),
            ("Walk_StairsToFrontDoor", new Vector3(80.75f, 11.00f, -1.00f), new Vector3(80.70f, 11.50f, 11.50f)),
            ("Walk_CourtyardToSouthGate", new Vector3(83.25f, 10.50f, -24.00f), new Vector3(83.25f, 10.50f, -35.00f)),
            ("Walk_SouthGateToVilla2Portico", new Vector3(83.25f, 10.50f, -35.00f), new Vector3(89.50f, 10.50f, -50.30f)),
            ("Walk_Villa2PorticoToDoor", new Vector3(89.50f, 11.00f, -50.30f), new Vector3(89.50f, 11.00f, -59.10f)),
            ("Walk_Villa2ToBasementDoor", new Vector3(76.50f, 11.00f, -89.40f), new Vector3(72.20f, 11.00f, -87.67f)),
            ("Walk_BasementRampB1", new Vector3(72.20f, 10.50f, -87.50f), new Vector3(72.20f, 5.70f, -78.60f)),
            ("Walk_BasementRampB2", new Vector3(73.70f, 5.70f, -76.88f), new Vector3(82.68f, 1.20f, -76.88f)),
            ("Walk_AsylumMainDoorToBasementStair", new Vector3(82.80f, 1.40f, -76.88f), new Vector3(91.00f, 1.40f, -94.10f)),
            ("Walk_AsylumBasementRamp", new Vector3(89.50f, 1.00f, -94.10f), new Vector3(82.00f, -2.50f, -94.10f)),
            ("Walk_BasementDoorV1ToWestHall", new Vector3(82.00f, -2.40f, -94.10f), new Vector3(76.80f, -2.40f, -94.00f)),
            ("Walk_BasementWestHall", new Vector3(76.80f, -2.40f, -94.00f), new Vector3(76.80f, -2.40f, -99.80f)),
            ("Walk_BasementMainHallToMorgue", new Vector3(76.80f, -2.40f, -99.80f), new Vector3(91.66f, -2.40f, -101.00f)),
            ("Walk_AsylumMainStairsR", new Vector3(100.00f, 1.40f, -91.00f), new Vector3(100.00f, 4.90f, -83.00f)),
            ("Walk_AsylumMainStairsL", new Vector3(100.25f, 1.40f, -63.50f), new Vector3(100.25f, 4.90f, -71.50f)),
            ("Walk_F2LoopWest", new Vector3(80.70f, 18.50f, 9.50f), new Vector3(80.70f, 18.50f, 25.50f)),
            ("Walk_F2LoopNorth", new Vector3(80.70f, 18.50f, 25.50f), new Vector3(98.70f, 18.50f, 25.50f)),
            ("Walk_F2LoopEast", new Vector3(98.70f, 18.50f, 25.50f), new Vector3(98.70f, 18.50f, 9.50f)),
            ("Walk_F2LoopSouth", new Vector3(98.70f, 18.50f, 9.50f), new Vector3(80.70f, 18.50f, 9.50f)),
        };

        // ------------------------------------------------------------------ Menu Items

        [MenuItem("Blackwood/Build/0d. Place V11 Props")]
        public static void MenuBuild()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("BlackwoodV11Placement: Từ chối thực thi — Editor đang ở chế độ Play Mode!");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != "BW_Main")
            {
                Debug.LogError($"BlackwoodV11Placement: Từ chối thực thi — scene đang mở là '{scene.name}', yêu cầu phải là 'BW_Main'.");
                return;
            }

            var conv = GameObject.Find("BW_Conversion");
            string result = Build(conv != null ? conv.transform : null);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(result);
        }

        [MenuItem("Blackwood/Test/V11 Placement Report")]
        public static void MenuReport()
        {
            Debug.Log(Report());
        }

        // ------------------------------------------------------------------ Derived Asset (BrokenLantern Single)

        private struct MeshComponentChunk
        {
            public Material Material;
            public bool IsGlass;
            public Mesh SourceMesh;
            public Matrix4x4 ToRootMatrix;
            public List<int> Triangles;
            public Vector3 BoundsMin;
            public Vector3 BoundsMax;
        }

        private class LanternCluster
        {
            public float MinX = float.MaxValue;
            public float MaxX = float.MinValue;
            public int GlassComponentCount;
            public readonly List<MeshComponentChunk> Chunks = new List<MeshComponentChunk>();
        }

        /// <summary>
        /// Tách chiếc đèn vỡ nhất (nhiều mảnh kính vỡ nhất) từ prefab gốc BW_V11_BrokenLantern
        /// theo cụm đỉnh liên thông, chuẩn hóa tâm đáy y = 0 và chiều cao 0.35 m, lưu thành
        /// Derived/BW_V11_BrokenLantern_Single.asset + .prefab (idempotent, không sửa file gốc).
        /// </summary>
        public static GameObject EnsureSingleBrokenLanternPrefab()
        {
            var srcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrokenLanternSourcePrefabPath);
            if (srcPrefab == null)
            {
                Debug.LogError($"BlackwoodV11Placement: Không tìm thấy prefab nguồn {BrokenLanternSourcePrefabPath}");
                return null;
            }

            // 1. Tách mọi lưới đang bật trong prefab gốc thành các cụm đỉnh liên thông (Union-Find theo tam giác)
            var allChunks = new List<MeshComponentChunk>();
            Matrix4x4 rootWorldToLocal = srcPrefab.transform.worldToLocalMatrix;

            foreach (var mf in srcPrefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
                if (!IsActiveUpToRoot(srcPrefab.transform, mf.transform)) continue;

                Mesh srcMesh = mf.sharedMesh;
                Vector3[] verts = srcMesh.vertices;
                if (verts == null || verts.Length == 0) continue;

                Matrix4x4 toRoot = rootWorldToLocal * mf.transform.localToWorldMatrix;
                Material[] mats = mr.sharedMaterials;

                for (int sub = 0; sub < srcMesh.subMeshCount; sub++)
                {
                    int[] tris = srcMesh.GetTriangles(sub);
                    if (tris == null || tris.Length < 3) continue;

                    Material mat = (mats != null && sub < mats.Length && mats[sub] != null)
                        ? mats[sub]
                        : (mats != null && mats.Length > 0 ? mats[0] : null);
                    bool isGlass = mat != null && mat.name.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) >= 0;

                    int[] parent = new int[verts.Length];
                    for (int i = 0; i < parent.Length; i++) parent[i] = i;

                    int Find(int x)
                    {
                        while (parent[x] != x)
                        {
                            parent[x] = parent[parent[x]];
                            x = parent[x];
                        }
                        return x;
                    }

                    void Unite(int a, int b)
                    {
                        int ra = Find(a);
                        int rb = Find(b);
                        if (ra != rb) parent[ra] = rb;
                    }

                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        Unite(tris[i], tris[i + 1]);
                        Unite(tris[i + 1], tris[i + 2]);
                    }

                    var compTris = new Dictionary<int, List<int>>();
                    var compMin = new Dictionary<int, Vector3>();
                    var compMax = new Dictionary<int, Vector3>();

                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        int r = Find(tris[i]);
                        if (!compTris.TryGetValue(r, out var list))
                        {
                            list = new List<int>(12);
                            compTris[r] = list;
                            compMin[r] = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                            compMax[r] = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                        }

                        int i0 = tris[i];
                        int i1 = tris[i + 1];
                        int i2 = tris[i + 2];
                        list.Add(i0);
                        list.Add(i1);
                        list.Add(i2);

                        Vector3 p0 = toRoot.MultiplyPoint3x4(verts[i0]);
                        Vector3 p1 = toRoot.MultiplyPoint3x4(verts[i1]);
                        Vector3 p2 = toRoot.MultiplyPoint3x4(verts[i2]);

                        Vector3 mn = Vector3.Min(compMin[r], Vector3.Min(p0, Vector3.Min(p1, p2)));
                        Vector3 mx = Vector3.Max(compMax[r], Vector3.Max(p0, Vector3.Max(p1, p2)));
                        compMin[r] = mn;
                        compMax[r] = mx;
                    }

                    foreach (var kv in compTris)
                    {
                        allChunks.Add(new MeshComponentChunk
                        {
                            Material = mat,
                            IsGlass = isGlass,
                            SourceMesh = srcMesh,
                            ToRootMatrix = toRoot,
                            Triangles = kv.Value,
                            BoundsMin = compMin[kv.Key],
                            BoundsMax = compMax[kv.Key]
                        });
                    }
                }
            }

            if (allChunks.Count == 0)
            {
                Debug.LogError("BlackwoodV11Placement: Không tìm thấy lưới hợp lệ trong BW_V11_BrokenLantern.");
                return null;
            }

            // 2. Gom cụm các thành phần liên thông thành từng chiếc đèn riêng theo khoảng trống dọc trục X
            allChunks.Sort((a, b) => a.BoundsMin.x.CompareTo(b.BoundsMin.x));
            var clusters = new List<LanternCluster>();
            const float clusterGapThreshold = 0.02f; // trong hệ tọa độ root (đã scale ~0.03), khoảng trống giữa 3 đèn ~0.05-0.10 m

            foreach (var ch in allChunks)
            {
                if (clusters.Count == 0 || ch.BoundsMin.x > clusters[clusters.Count - 1].MaxX + clusterGapThreshold)
                {
                    var nc = new LanternCluster
                    {
                        MinX = ch.BoundsMin.x,
                        MaxX = ch.BoundsMax.x,
                        GlassComponentCount = ch.IsGlass ? 1 : 0
                    };
                    nc.Chunks.Add(ch);
                    clusters.Add(nc);
                }
                else
                {
                    var cur = clusters[clusters.Count - 1];
                    cur.MinX = Mathf.Min(cur.MinX, ch.BoundsMin.x);
                    cur.MaxX = Mathf.Max(cur.MaxX, ch.BoundsMax.x);
                    if (ch.IsGlass) cur.GlassComponentCount++;
                    cur.Chunks.Add(ch);
                }
            }

            // 3. Chọn chiếc vỡ nhất: cụm có nhiều mảnh kính liên thông nhất (kính vỡ + mảnh vụn rơi quanh đáy)
            LanternCluster bestCluster = clusters
                .OrderByDescending(c => c.GlassComponentCount)
                .ThenByDescending(c => c.Chunks.Count)
                .First();

            // 4. Tính bounds tổng (để đặt đáy y = 0 và scale chiều cao chuẩn 0.35 m) và tâm XZ thân đèn (không bị lệch theo mảnh kính văng)
            Vector3 allMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 allMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            Vector3 bodyMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 bodyMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            bool hasBody = false;

            foreach (var ch in bestCluster.Chunks)
            {
                allMin = Vector3.Min(allMin, ch.BoundsMin);
                allMax = Vector3.Max(allMax, ch.BoundsMax);
                if (!ch.IsGlass)
                {
                    bodyMin = Vector3.Min(bodyMin, ch.BoundsMin);
                    bodyMax = Vector3.Max(bodyMax, ch.BoundsMax);
                    hasBody = true;
                }
            }

            float rawHeight = Mathf.Max(0.0001f, allMax.y - allMin.y);
            float uniformScale = BrokenLanternTargetHeight / rawHeight;
            Vector3 pivotOffset = hasBody
                ? new Vector3((bodyMin.x + bodyMax.x) * 0.5f, allMin.y, (bodyMin.z + bodyMax.z) * 0.5f)
                : new Vector3((allMin.x + allMax.x) * 0.5f, allMin.y, (allMin.z + allMax.z) * 0.5f);

            // 5. Dựng lại Mesh đa submesh theo vật liệu gốc
            var matOrder = new List<Material>();
            var subMeshTris = new Dictionary<Material, List<int>>();
            var outVerts = new List<Vector3>();
            var outNormals = new List<Vector3>();
            var outUvs = new List<Vector2>();
            var outTangents = new List<Vector4>();
            bool allHaveNormals = true;
            bool allHaveUvs = true;
            bool allHaveTangents = true;

            // Gom theo (SourceMesh, Material) để tái sử dụng đỉnh trong cùng mesh nguồn
            var chunksBySource = bestCluster.Chunks.GroupBy(c => new { c.SourceMesh, c.ToRootMatrix, c.Material });
            foreach (var grp in chunksBySource)
            {
                Mesh sm = grp.Key.SourceMesh;
                Matrix4x4 toRoot = grp.Key.ToRootMatrix;
                Material mat = grp.Key.Material;

                if (!subMeshTris.TryGetValue(mat, out var triDest))
                {
                    triDest = new List<int>();
                    subMeshTris[mat] = triDest;
                    matOrder.Add(mat);
                }

                Vector3[] sVerts = sm.vertices;
                Vector3[] sNorms = sm.normals;
                Vector2[] sUvs = sm.uv;
                Vector4[] sTans = sm.tangents;

                bool hasN = sNorms != null && sNorms.Length == sVerts.Length;
                bool hasU = sUvs != null && sUvs.Length == sVerts.Length;
                bool hasT = sTans != null && sTans.Length == sVerts.Length;
                if (!hasN) allHaveNormals = false;
                if (!hasU) allHaveUvs = false;
                if (!hasT) allHaveTangents = false;

                var remap = new Dictionary<int, int>();
                foreach (var ch in grp)
                {
                    foreach (int srcIdx in ch.Triangles)
                    {
                        if (!remap.TryGetValue(srcIdx, out int dstIdx))
                        {
                            dstIdx = outVerts.Count;
                            remap[srcIdx] = dstIdx;

                            Vector3 p = (toRoot.MultiplyPoint3x4(sVerts[srcIdx]) - pivotOffset) * uniformScale;
                            outVerts.Add(p);

                            Vector3 n = hasN ? toRoot.MultiplyVector(sNorms[srcIdx]).normalized : Vector3.up;
                            outNormals.Add(n);

                            outUvs.Add(hasU ? sUvs[srcIdx] : Vector2.zero);

                            if (hasT)
                            {
                                Vector3 tDir = toRoot.MultiplyVector(new Vector3(sTans[srcIdx].x, sTans[srcIdx].y, sTans[srcIdx].z)).normalized;
                                outTangents.Add(new Vector4(tDir.x, tDir.y, tDir.z, sTans[srcIdx].w));
                            }
                            else
                            {
                                outTangents.Add(new Vector4(1f, 0f, 0f, 1f));
                            }
                        }

                        triDest.Add(dstIdx);
                    }
                }
            }

            // Đảm bảo thư mục Derived tồn tại
            if (!AssetDatabase.IsValidFolder(DerivedDir))
                AssetDatabase.CreateFolder(PrefabDir, "Derived");

            // Ghi đè Mesh asset tại chỗ (idempotent, giữ nguyên GUID, không xóa asset)
            Mesh targetMesh = AssetDatabase.LoadAssetAtPath<Mesh>(BrokenLanternSingleMeshPath);
            bool isNewMesh = targetMesh == null;
            if (isNewMesh)
                targetMesh = new Mesh();

            targetMesh.Clear();
            targetMesh.name = "BW_V11_BrokenLantern_Single";
            targetMesh.indexFormat = outVerts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            targetMesh.SetVertices(outVerts);
            if (allHaveNormals) targetMesh.SetNormals(outNormals);
            if (allHaveUvs) targetMesh.SetUVs(0, outUvs);
            if (allHaveTangents) targetMesh.SetTangents(outTangents);

            targetMesh.subMeshCount = matOrder.Count;
            for (int s = 0; s < matOrder.Count; s++)
                targetMesh.SetTriangles(subMeshTris[matOrder[s]], s, true);

            if (!allHaveNormals) targetMesh.RecalculateNormals();
            targetMesh.RecalculateBounds();

            if (isNewMesh)
                AssetDatabase.CreateAsset(targetMesh, BrokenLanternSingleMeshPath);
            else
                EditorUtility.SetDirty(targetMesh);

            AssetDatabase.SaveAssets();

            // Tạo/cập nhật Prefab trỏ tới Mesh và vật liệu gốc (SaveAsPrefabAsset ghi đè tại chỗ, giữ GUID)
            var tempGo = new GameObject("BW_V11_BrokenLantern_Single");
            try
            {
                var mf = tempGo.AddComponent<MeshFilter>();
                mf.sharedMesh = targetMesh;
                var mr = tempGo.AddComponent<MeshRenderer>();
                mr.sharedMaterials = matOrder.ToArray();

                PrefabUtility.SaveAsPrefabAsset(tempGo, BrokenLanternSinglePrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempGo);
            }

            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<GameObject>(BrokenLanternSinglePrefabPath);
        }

        // ------------------------------------------------------------------ Derived Assets (DungeonKit pieces cho R2)

        /// <summary>
        /// Tách các mảnh mô-đun cần dùng từ BW_V11_DungeonKit (tường gạch, góc tường, phiến sàn, nền đất),
        /// chuẩn hóa tâm đáy tại (0, 0, 0), giữ nguyên vật liệu gốc và lưu vào Prefabs/V11Props/Derived/ (idempotent).
        /// Không sửa file gốc trong Assets/ThirdParty/** hay BlackwoodV11ModelSetup.cs.
        /// </summary>
        public static void EnsureDungeonKitDerivedPrefabs()
        {
            var srcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonKitSourcePrefabPath);
            if (srcPrefab == null)
            {
                Debug.LogError($"BlackwoodV11Placement: Không tìm thấy prefab nguồn {DungeonKitSourcePrefabPath}");
                return;
            }

            if (!AssetDatabase.IsValidFolder(DerivedDir))
                AssetDatabase.CreateFolder(PrefabDir, "Derived");

            Matrix4x4 rootW2L = srcPrefab.transform.worldToLocalMatrix;
            var allMfs = srcPrefab.GetComponentsInChildren<MeshFilter>(true);

            foreach (var piece in DungeonDerivedSpecs)
            {
                var mf = allMfs.FirstOrDefault(x => x.name == piece.SourceChildName && x.sharedMesh != null);
                if (mf == null)
                {
                    Debug.LogWarning($"BlackwoodV11Placement: Không tìm thấy mảnh '{piece.SourceChildName}' trong BW_V11_DungeonKit.");
                    continue;
                }

                var mr = mf.GetComponent<MeshRenderer>();
                Mesh srcMesh = mf.sharedMesh;
                Matrix4x4 toRoot = rootW2L * mf.transform.localToWorldMatrix;

                Vector3[] sVerts = srcMesh.vertices;
                Vector3[] sNorms = srcMesh.normals;
                Vector2[] sUvs = srcMesh.uv;
                Vector4[] sTans = srcMesh.tangents;
                bool hasN = sNorms != null && sNorms.Length == sVerts.Length;
                bool hasU = sUvs != null && sUvs.Length == sVerts.Length;
                bool hasT = sTans != null && sTans.Length == sVerts.Length;

                var transformed = new Vector3[sVerts.Length];
                Vector3 mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                Vector3 mx = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                for (int i = 0; i < sVerts.Length; i++)
                {
                    Vector3 p = toRoot.MultiplyPoint3x4(sVerts[i]);
                    transformed[i] = p;
                    mn = Vector3.Min(mn, p);
                    mx = Vector3.Max(mx, p);
                }

                Vector3 pivot = new Vector3((mn.x + mx.x) * 0.5f, mn.y, (mn.z + mx.z) * 0.5f);
                for (int i = 0; i < transformed.Length; i++)
                    transformed[i] -= pivot;

                // R2b: Điêu khắc BW_V11_DK_DirtMound từ tấm lưới 17x17 phẳng thành gò đất hầm sập 3D lồi lõm tự nhiên
                bool sculptedDirt = piece.AssetBaseName == "BW_V11_DK_DirtMound";
                if (sculptedDirt)
                {
                    float halfX = Mathf.Max(0.1f, (mx.x - mn.x) * 0.5f);
                    float halfZ = Mathf.Max(0.1f, (mx.z - mn.z) * 0.5f);
                    float minY = float.MaxValue;
                    for (int i = 0; i < transformed.Length; i++)
                    {
                        Vector3 p = transformed[i];
                        float nx = p.x / halfX;
                        float nz = p.z / halfZ;
                        float r2 = nx * nx + nz * nz;
                        // Vòm đất rộng dẹt tự nhiên (không nhọn như hình nón), cao ~0.52 m + cục đất đá lồi lõm rõ rệt
                        float dome = Mathf.Pow(Mathf.Clamp01(1f - r2 * 0.90f), 0.72f) * 0.52f;
                        float edgeFade = Mathf.Clamp01(1f - r2 * 0.94f);
                        float lumps =
                            (Mathf.Sin(p.x * 3.5f + 0.7f) * Mathf.Cos(p.z * 3.2f - 0.5f) * 0.16f +
                             Mathf.Sin(p.x * 7.2f - p.z * 6.4f + 1.1f) * 0.08f +
                             Mathf.Cos(p.x * 11.4f + p.z * 9.8f) * 0.04f) * edgeFade;
                        p.y = Mathf.Max(0f, p.y + dome + lumps);
                        transformed[i] = p;
                        if (p.y < minY) minY = p.y;
                    }
                    if (minY > 0f && minY < 10f)
                    {
                        for (int i = 0; i < transformed.Length; i++)
                            transformed[i].y -= minY;
                    }
                    hasN = false; // tính lại pháp tuyến mượt cho gò đất 3D mới
                }

                Vector3[] outNorms = null;
                if (hasN)
                {
                    outNorms = new Vector3[sNorms.Length];
                    for (int i = 0; i < sNorms.Length; i++)
                        outNorms[i] = toRoot.MultiplyVector(sNorms[i]).normalized;
                }

                Vector4[] outTans = null;
                if (hasT)
                {
                    outTans = new Vector4[sTans.Length];
                    for (int i = 0; i < sTans.Length; i++)
                    {
                        Vector3 td = toRoot.MultiplyVector(new Vector3(sTans[i].x, sTans[i].y, sTans[i].z)).normalized;
                        outTans[i] = new Vector4(td.x, td.y, td.z, sTans[i].w);
                    }
                }

                string meshPath = $"{DerivedDir}/{piece.AssetBaseName}.asset";
                string prefabPath = $"{DerivedDir}/{piece.AssetBaseName}.prefab";

                Mesh targetMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                bool isNewMesh = targetMesh == null;
                if (isNewMesh) targetMesh = new Mesh();

                targetMesh.Clear();
                targetMesh.name = piece.AssetBaseName;
                targetMesh.indexFormat = transformed.Length > 65000
                    ? UnityEngine.Rendering.IndexFormat.UInt32
                    : UnityEngine.Rendering.IndexFormat.UInt16;
                targetMesh.SetVertices(transformed);
                if (hasN) targetMesh.SetNormals(outNorms);
                if (hasU) targetMesh.SetUVs(0, sUvs);
                if (hasT) targetMesh.SetTangents(outTans);

                targetMesh.subMeshCount = srcMesh.subMeshCount;
                for (int s = 0; s < srcMesh.subMeshCount; s++)
                    targetMesh.SetTriangles(srcMesh.GetTriangles(s), s, true);

                if (!hasN) targetMesh.RecalculateNormals();
                targetMesh.RecalculateBounds();

                if (isNewMesh) AssetDatabase.CreateAsset(targetMesh, meshPath);
                else EditorUtility.SetDirty(targetMesh);

                var tempGo = new GameObject(piece.AssetBaseName);
                try
                {
                    var dmf = tempGo.AddComponent<MeshFilter>();
                    dmf.sharedMesh = targetMesh;
                    var dmr = tempGo.AddComponent<MeshRenderer>();
                    if (sculptedDirt)
                    {
                        var dirtMat = EnsureTunnelDirtMaterial();
                        if (dirtMat != null) dmr.sharedMaterial = dirtMat;
                        else if (mr != null) dmr.sharedMaterials = mr.sharedMaterials;
                    }
                    else if (mr != null)
                    {
                        dmr.sharedMaterials = mr.sharedMaterials;
                    }
                    PrefabUtility.SaveAsPrefabAsset(tempGo, prefabPath);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tempGo);
                }
            }

            // R2b: Tách thêm cụm gạch vỡ (BW_V11_DK_BrickRubble) và viên gạch rời (BW_V11_DK_LooseBrick) từ Brick_wall_corner
            EnsureDungeonBrickRubbleDerived(srcPrefab, rootW2L, allMfs);

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Tách các viên gạch liên thông từ Brick_wall_corner trong BW_V11_DungeonKit thành 2 prefab dẫn xuất:
        /// - BW_V11_DK_BrickRubble: cụm ~16 viên gạch vỡ gồ ghề gắn lẫn trong đống đất sập.
        /// - BW_V11_DK_LooseBrick: 1 viên gạch vát cạnh rời để rải trên sườn và sàn trước đống đổ.
        /// </summary>
        private static void EnsureDungeonBrickRubbleDerived(GameObject srcPrefab, Matrix4x4 rootW2L, MeshFilter[] allMfs)
        {
            var mf = allMfs.FirstOrDefault(x => x.name == "Brick_wall_corner" && x.sharedMesh != null);
            if (mf == null) return;
            var mr = mf.GetComponent<MeshRenderer>();
            Mesh srcMesh = mf.sharedMesh;
            Matrix4x4 toRoot = rootW2L * mf.transform.localToWorldMatrix;

            Vector3[] sVerts = srcMesh.vertices;
            Vector3[] sNorms = srcMesh.normals;
            Vector2[] sUvs = srcMesh.uv;
            Vector4[] sTans = srcMesh.tangents;
            int[] sTris = srcMesh.triangles;
            bool hasN = sNorms != null && sNorms.Length == sVerts.Length;
            bool hasU = sUvs != null && sUvs.Length == sVerts.Length;
            bool hasT = sTans != null && sTans.Length == sVerts.Length;

            // Hợp nhất đỉnh trùng vị trí (sai số ~2 mm) + tam giác để tìm từng viên gạch độc lập
            int[] parent = new int[sVerts.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int x)
            {
                while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; }
                return x;
            }
            void Unite(int a, int b)
            {
                int ra = Find(a); int rb = Find(b);
                if (ra != rb) parent[ra] = rb;
            }

            var rootVerts = new Vector3[sVerts.Length];
            var posMap = new Dictionary<long, int>(sVerts.Length);
            for (int i = 0; i < sVerts.Length; i++)
            {
                Vector3 p = toRoot.MultiplyPoint3x4(sVerts[i]);
                rootVerts[i] = p;
                long key = ((long)Mathf.RoundToInt(p.x * 500f) * 73856093L)
                         ^ ((long)Mathf.RoundToInt(p.y * 500f) * 19349663L)
                         ^ ((long)Mathf.RoundToInt(p.z * 500f) * 83492791L);
                if (posMap.TryGetValue(key, out int prev)) Unite(i, prev);
                else posMap[key] = i;
            }
            for (int i = 0; i < sTris.Length; i += 3)
            {
                Unite(sTris[i], sTris[i + 1]);
                Unite(sTris[i + 1], sTris[i + 2]);
            }

            var compTris = new Dictionary<int, List<int>>();
            var compBounds = new Dictionary<int, Bounds>();
            for (int i = 0; i < sTris.Length; i += 3)
            {
                int r = Find(sTris[i]);
                if (!compTris.TryGetValue(r, out var list))
                {
                    list = new List<int>(96);
                    compTris[r] = list;
                    compBounds[r] = new Bounds(rootVerts[sTris[i]], Vector3.zero);
                }
                Bounds cb = compBounds[r];
                for (int k = 0; k < 3; k++)
                {
                    int idx = sTris[i + k];
                    list.Add(idx);
                    cb.Encapsulate(rootVerts[idx]);
                }
                compBounds[r] = cb;
            }

            // Lọc chỉ lấy các viên gạch nhỏ độc lập (loại bỏ khối tường chính cao > 1 m)
            var bricks = compTris
                .Where(kv =>
                {
                    Vector3 sz = compBounds[kv.Key].size;
                    return sz.y < 0.6f && sz.x < 0.6f && sz.z < 0.6f && kv.Value.Count >= 36;
                })
                .OrderBy(kv => compBounds[kv.Key].center.y)
                .ThenBy(kv => compBounds[kv.Key].center.x)
                .ToList();

            if (bricks.Count == 0) return;

            // 1. Viên gạch đơn đặc 6 mặt (BW_V11_DK_LooseBrick): dựng khối gạch vỡ đặc dùng vật liệu M_BW_V11_DungeonKit_BrickWalls (tránh hở mặt lưng)
            SaveSolidLooseBrickPrefab("BW_V11_DK_LooseBrick", mr != null ? mr.sharedMaterials : null);

            // 2. Cụm gạch vỡ gồ ghề (BW_V11_DK_BrickRubble): gộp 16 viên gạch dưới cùng tạo khối vỡ góc cạnh tự nhiên
            var rubbleTris = new List<int>(2048);
            int takeCount = Mathf.Min(16, bricks.Count);
            for (int i = 0; i < takeCount; i++)
                rubbleTris.AddRange(bricks[i].Value);
            SaveBrickSubsetPrefab("BW_V11_DK_BrickRubble", rubbleTris, rootVerts, sNorms, sUvs, sTans, hasN, hasU, hasT, toRoot, mr != null ? mr.sharedMaterials : null, layFlat: false);
        }

        /// <summary>
        /// Tạo prefab viên gạch vỡ đặc 6 mặt (BW_V11_DK_LooseBrick, kích thước ~0.24 x 0.09 x 0.13 m, đáy tại y = 0)
        /// dùng vật liệu M_BW_V11_DungeonKit_BrickWalls của BW_V11_DungeonKit, các cạnh vát mẻ nhẹ và kín hoàn toàn 6 mặt (không bao giờ bị rỗng do backface culling).
        /// </summary>
        private static void SaveSolidLooseBrickPrefab(string assetBaseName, Material[] materials)
        {
            // Khối gạch 8 đỉnh hơi bất đối xứng (mẻ nhẹ như gạch vỡ thật), kích thước ~0.24 x 0.085 x 0.13 m
            Vector3[] c =
            {
                new Vector3(-0.120f, 0.000f, -0.064f),
                new Vector3( 0.116f, 0.000f, -0.068f),
                new Vector3( 0.122f, 0.000f,  0.062f),
                new Vector3(-0.112f, 0.000f,  0.066f),
                new Vector3(-0.114f, 0.084f, -0.058f),
                new Vector3( 0.104f, 0.078f, -0.062f),
                new Vector3( 0.114f, 0.088f,  0.056f),
                new Vector3(-0.108f, 0.082f,  0.060f)
            };

            var verts = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            // Bản đồ UV lấy gọn vùng một viên gạch trong atlas BrickWalls
            void AddQuad(int a, int b, int d, int e, Vector2 uvMin, Vector2 uvMax)
            {
                int i = verts.Count;
                verts.Add(c[a]); verts.Add(c[b]); verts.Add(c[d]); verts.Add(c[e]);
                uvs.Add(new Vector2(uvMin.x, uvMin.y));
                uvs.Add(new Vector2(uvMax.x, uvMin.y));
                uvs.Add(new Vector2(uvMax.x, uvMax.y));
                uvs.Add(new Vector2(uvMin.x, uvMax.y));
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
                tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
            }

            Vector2 u0 = new Vector2(0.06f, 0.08f);
            Vector2 u1 = new Vector2(0.28f, 0.24f);
            // 6 mặt kín với pháp tuyến hướng ra ngoài
            AddQuad(4, 5, 6, 7, u0, u1); // trên (+Y)
            AddQuad(0, 3, 2, 1, u0, u1); // dưới (-Y)
            AddQuad(0, 1, 5, 4, u0, u1); // trước (-Z)
            AddQuad(2, 3, 7, 6, u0, u1); // sau (+Z)
            AddQuad(3, 0, 4, 7, u0, u1); // trái (-X)
            AddQuad(1, 2, 6, 5, u0, u1); // phải (+X)

            string meshPath = $"{DerivedDir}/{assetBaseName}.asset";
            string prefabPath = $"{DerivedDir}/{assetBaseName}.prefab";

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = assetBaseName;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0, true);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            if (isNew) AssetDatabase.CreateAsset(mesh, meshPath);
            else EditorUtility.SetDirty(mesh);

            var tempGo = new GameObject(assetBaseName);
            try
            {
                tempGo.AddComponent<MeshFilter>().sharedMesh = mesh;
                var dmr = tempGo.AddComponent<MeshRenderer>();
                if (materials != null && materials.Length > 0) dmr.sharedMaterial = materials[0];
                PrefabUtility.SaveAsPrefabAsset(tempGo, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempGo);
            }
        }

        private static void SaveBrickSubsetPrefab(
            string assetBaseName,
            List<int> srcIndices,
            Vector3[] rootVerts,
            Vector3[] sNorms,
            Vector2[] sUvs,
            Vector4[] sTans,
            bool hasN,
            bool hasU,
            bool hasT,
            Matrix4x4 toRoot,
            Material[] materials,
            bool layFlat = false)
        {
            var remap = new Dictionary<int, int>();
            var outV = new List<Vector3>();
            var outN = new List<Vector3>();
            var outU = new List<Vector2>();
            var outT = new List<Vector4>();
            var outTris = new List<int>(srcIndices.Count);

            Vector3 mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 mx = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            foreach (int srcIdx in srcIndices)
            {
                if (!remap.TryGetValue(srcIdx, out int dstIdx))
                {
                    dstIdx = outV.Count;
                    remap[srcIdx] = dstIdx;
                    Vector3 p = rootVerts[srcIdx];
                    outV.Add(p);
                    mn = Vector3.Min(mn, p);
                    mx = Vector3.Max(mx, p);
                    if (hasN) outN.Add(toRoot.MultiplyVector(sNorms[srcIdx]).normalized);
                    if (hasU) outU.Add(sUvs[srcIdx]);
                    if (hasT)
                    {
                        Vector3 td = toRoot.MultiplyVector(new Vector3(sTans[srcIdx].x, sTans[srcIdx].y, sTans[srcIdx].z)).normalized;
                        outT.Add(new Vector4(td.x, td.y, td.z, sTans[srcIdx].w));
                    }
                }
                outTris.Add(dstIdx);
            }

            Vector3 pivot = new Vector3((mn.x + mx.x) * 0.5f, mn.y, (mn.z + mx.z) * 0.5f);
            for (int i = 0; i < outV.Count; i++) outV[i] -= pivot;

            if (layFlat)
            {
                // Nếu trục X mảnh hơn trục Y, xoay 90° quanh Z để viên gạch nằm dẹt trên mặt rộng (không dựng cạnh)
                Vector3 sz = mx - mn;
                if (sz.x < sz.y)
                {
                    Quaternion rot = Quaternion.Euler(0f, 0f, 90f);
                    Vector3 fMn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                    Vector3 fMx = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                    for (int i = 0; i < outV.Count; i++)
                    {
                        outV[i] = rot * outV[i];
                        fMn = Vector3.Min(fMn, outV[i]);
                        fMx = Vector3.Max(fMx, outV[i]);
                        if (hasN) outN[i] = (rot * outN[i]).normalized;
                        if (hasT)
                        {
                            Vector3 td = (rot * new Vector3(outT[i].x, outT[i].y, outT[i].z)).normalized;
                            outT[i] = new Vector4(td.x, td.y, td.z, outT[i].w);
                        }
                    }
                    Vector3 fPivot = new Vector3((fMn.x + fMx.x) * 0.5f, fMn.y, (fMn.z + fMx.z) * 0.5f);
                    for (int i = 0; i < outV.Count; i++) outV[i] -= fPivot;
                }
            }

            string meshPath = $"{DerivedDir}/{assetBaseName}.asset";
            string prefabPath = $"{DerivedDir}/{assetBaseName}.prefab";

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = assetBaseName;
            mesh.SetVertices(outV);
            if (hasN) mesh.SetNormals(outN);
            if (hasU) mesh.SetUVs(0, outU);
            if (hasT) mesh.SetTangents(outT);
            mesh.SetTriangles(outTris, 0, true);
            if (!hasN) mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (isNew) AssetDatabase.CreateAsset(mesh, meshPath);
            else EditorUtility.SetDirty(mesh);

            var tempGo = new GameObject(assetBaseName);
            try
            {
                tempGo.AddComponent<MeshFilter>().sharedMesh = mesh;
                var dmr = tempGo.AddComponent<MeshRenderer>();
                if (materials != null && materials.Length > 0) dmr.sharedMaterial = materials[0];
                PrefabUtility.SaveAsPrefabAsset(tempGo, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempGo);
            }
        }

        /// <summary>
        /// Tạo/cập nhật vật liệu gỗ sồi URP riêng cho #18 V11_TunnelBoards (Assets/BlackwoodManor/Materials/V11Props/M_BW_V11_TunnelBoards.mat),
        /// không đụng vật liệu gốc BLD_Structures1 trong Assets/ThirdParty/Flooded_Grounds/.
        /// </summary>
        private static Material EnsureTunnelBoardsMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(TunnelBoardsMaterialPath);
            bool isNew = mat == null;
            if (isNew) mat = new Material(shader) { name = "M_BW_V11_TunnelBoards" };
            else mat.shader = shader;

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TunnelBoardsWoodAlbedoPath);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TunnelBoardsWoodNormalPath);

            // Struct_WoodBoard_A có khoảng UV hẹp (0.01..0.59, 0.42..0.57) nên nhân lặp (4.0, 5.0) để vân gỗ sáng rõ trên từng thanh ván
            Vector2 tiling = new Vector2(4.0f, 5.0f);
            mat.SetColor("_BaseColor", new Color(1.0f, 0.94f, 0.84f, 1.0f));
            mat.SetFloat("_Metallic", 0.0f);
            mat.SetFloat("_Smoothness", 0.16f);
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", 1.1f);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (isNew) AssetDatabase.CreateAsset(mat, TunnelBoardsMaterialPath);
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        /// <summary>
        /// Tạo/cập nhật vật liệu đất hầm nâu tối URP riêng cho BW_V11_DK_DirtMound (R2c),
        /// tránh bị chói trắng dưới đèn pin ở khoảng cách 1 m (albedo ~0.18-0.30, smoothness <= 0.2), không sửa ThirdParty.
        /// </summary>
        private static Material EnsureTunnelDirtMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(TunnelDirtMaterialPath);
            bool isNew = mat == null;
            if (isNew) mat = new Material(shader) { name = "M_BW_V11_TunnelDirt" };
            else mat.shader = shader;

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TunnelDirtAlbedoPath);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TunnelDirtNormalPath);

            // Đất nâu tối ẩm tầng hầm: _BaseColor ~ (0.24, 0.18, 0.14) (độ sáng ~0.19), smoothness 0.12 để không bị lóa trắng dưới đèn pin
            mat.SetColor("_BaseColor", new Color(0.24f, 0.18f, 0.14f, 1.0f));
            mat.SetFloat("_Metallic", 0.0f);
            mat.SetFloat("_Smoothness", 0.12f);
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", Vector2.one);
            }
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", Vector2.one);
                mat.SetFloat("_BumpScale", 1.25f);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (isNew) AssetDatabase.CreateAsset(mat, TunnelDirtMaterialPath);
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        /// <summary>
        /// Tạo/cập nhật vật liệu xương sáng URP riêng cho #16 V11_SkeletonHand (R2c) để tạo độ tương phản rõ với nền đất nâu tối.
        /// </summary>
        private static Material EnsureSkeletonHandMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(SkeletonHandMaterialPath);
            bool isNew = mat == null;
            if (isNew) mat = new Material(shader) { name = "M_BW_V11_SkeletonHandBone" };
            else mat.shader = shader;

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(SkeletonHandAlbedoPath);

            mat.SetColor("_BaseColor", new Color(1.0f, 0.97f, 0.91f, 1.0f));
            mat.SetFloat("_Metallic", 0.0f);
            mat.SetFloat("_Smoothness", 0.22f);
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", Vector2.one);
            }

            if (isNew) AssetDatabase.CreateAsset(mat, SkeletonHandMaterialPath);
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        /// <summary>
        /// Tách lưới bàn tay xương thuần (cắt bỏ phần đế trưng bày vuông Y &lt; 0.017 m) từ BW_V11_SkeletonHand.prefab,
        /// chuẩn hóa tâm đáy cổ tay tại y = 0 và lưu thành Derived/BW_V11_SkeletonHand_NoBase.asset + .prefab (idempotent, không sửa prefab gốc).
        /// </summary>
        public static GameObject EnsureSkeletonHandNoBasePrefab()
        {
            var srcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SkeletonHandSourcePrefabPath);
            if (srcPrefab == null)
            {
                Debug.LogError($"BlackwoodV11Placement: Không tìm thấy prefab nguồn {SkeletonHandSourcePrefabPath}");
                return null;
            }

            if (!AssetDatabase.IsValidFolder(DerivedDir))
                AssetDatabase.CreateFolder(PrefabDir, "Derived");

            var mf = srcPrefab.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null) return null;

            Mesh srcMesh = mf.sharedMesh;
            Matrix4x4 toRoot = srcPrefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;

            Vector3[] sVerts = srcMesh.vertices;
            Vector3[] sNorms = srcMesh.normals;
            Vector2[] sUvs = srcMesh.uv;
            Vector4[] sTans = srcMesh.tangents;
            int[] sTris = srcMesh.triangles;
            bool hasN = sNorms != null && sNorms.Length == sVerts.Length;
            bool hasU = sUvs != null && sUvs.Length == sVerts.Length;
            bool hasT = sTans != null && sTans.Length == sVerts.Length;

            var rootVerts = new Vector3[sVerts.Length];
            for (int i = 0; i < sVerts.Length; i++)
                rootVerts[i] = toRoot.MultiplyPoint3x4(sVerts[i]);

            const float baseCutoffY = 0.017f; // loại bỏ hoàn toàn tấm đế trưng bày vuông (Y = 0..0.016), giữ trọn cẳng/cổ tay + lòng bàn tay + 5 ngón
            var remap = new Dictionary<int, int>();
            var outV = new List<Vector3>();
            var outN = new List<Vector3>();
            var outU = new List<Vector2>();
            var outT = new List<Vector4>();
            var outTris = new List<int>();

            Vector3 mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 mx = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            for (int i = 0; i < sTris.Length; i += 3)
            {
                int i0 = sTris[i], i1 = sTris[i + 1], i2 = sTris[i + 2];
                if (rootVerts[i0].y < baseCutoffY || rootVerts[i1].y < baseCutoffY || rootVerts[i2].y < baseCutoffY)
                    continue;

                int[] tri = { i0, i1, i2 };
                for (int k = 0; k < 3; k++)
                {
                    int srcIdx = tri[k];
                    if (!remap.TryGetValue(srcIdx, out int dstIdx))
                    {
                        dstIdx = outV.Count;
                        remap[srcIdx] = dstIdx;
                        Vector3 p = rootVerts[srcIdx];
                        outV.Add(p);
                        mn = Vector3.Min(mn, p);
                        mx = Vector3.Max(mx, p);
                        if (hasN) outN.Add(toRoot.MultiplyVector(sNorms[srcIdx]).normalized);
                        if (hasU) outU.Add(sUvs[srcIdx]);
                        if (hasT)
                        {
                            Vector3 td = toRoot.MultiplyVector(new Vector3(sTans[srcIdx].x, sTans[srcIdx].y, sTans[srcIdx].z)).normalized;
                            outT.Add(new Vector4(td.x, td.y, td.z, sTans[srcIdx].w));
                        }
                    }
                    outTris.Add(dstIdx);
                }
            }

            Vector3 pivot = new Vector3((mn.x + mx.x) * 0.5f, mn.y, (mn.z + mx.z) * 0.5f);
            for (int i = 0; i < outV.Count; i++) outV[i] -= pivot;

            Mesh targetMesh = AssetDatabase.LoadAssetAtPath<Mesh>(SkeletonHandNoBaseMeshPath);
            bool isNew = targetMesh == null;
            if (isNew) targetMesh = new Mesh();
            targetMesh.Clear();
            targetMesh.name = "BW_V11_SkeletonHand_NoBase";
            targetMesh.indexFormat = outV.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            targetMesh.SetVertices(outV);
            if (hasN) targetMesh.SetNormals(outN);
            if (hasU) targetMesh.SetUVs(0, outU);
            if (hasT) targetMesh.SetTangents(outT);
            targetMesh.SetTriangles(outTris, 0, true);
            if (!hasN) targetMesh.RecalculateNormals();
            targetMesh.RecalculateBounds();

            if (isNew) AssetDatabase.CreateAsset(targetMesh, SkeletonHandNoBaseMeshPath);
            else EditorUtility.SetDirty(targetMesh);

            var boneMat = EnsureSkeletonHandMaterial();
            var tempGo = new GameObject("BW_V11_SkeletonHand_NoBase");
            try
            {
                tempGo.AddComponent<MeshFilter>().sharedMesh = targetMesh;
                var dmr = tempGo.AddComponent<MeshRenderer>();
                if (boneMat != null) dmr.sharedMaterial = boneMat;
                PrefabUtility.SaveAsPrefabAsset(tempGo, SkeletonHandNoBasePrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempGo);
            }

            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<GameObject>(SkeletonHandNoBasePrefabPath);
        }

        /// <summary>
        /// Khóa cứng cửa Door_V3 (2) dẫn vào MachineRoom (phòng không có nội dung gameplay, bị bịt bởi đống hầm sập #15),
        /// chỉ dùng cờ SerializedProperty sẵn có của DoorInteractable, không xóa cửa và không sửa DoorInteractable.cs.
        /// </summary>
        private static void LockSealedMachineRoomDoor()
        {
            var doorGo = GameObject.Find(SealedMachineRoomDoorPath);
            if (doorGo == null) return;
            var door = doorGo.GetComponent<DoorInteractable>();
            if (door == null) return;

            var so = new SerializedObject(door);
            so.Update();
            var pLocked = so.FindProperty("locked");
            var pKeyId = so.FindProperty("keyId");
            var pLockedText = so.FindProperty("lockedTextKey");
            if (pLocked != null) pLocked.boolValue = true;
            if (pKeyId != null) pKeyId.stringValue = "";
            if (pLockedText != null) pLockedText.stringValue = "prompt.locked";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(door);
        }

        // ------------------------------------------------------------------ Build

        /// <summary>
        /// Dựng mới toàn bộ nhóm BW_V11_Props, bàn kê phụ trợ (D3) và toàn bộ đối tượng v11 (R1/R1b + R2) dưới <paramref name="parent"/> (idempotent).
        /// </summary>
        public static string Build(Transform parent)
        {
            // Đảm bảo các prefab dẫn xuất (đèn vỡ đơn R1b + mảnh DungeonKit R2/R2b) và vật liệu URP (ván gỗ, đất tối, xương sáng) đã được sinh mới nhất
            EnsureSingleBrokenLanternPrefab();
            EnsureTunnelDirtMaterial();
            EnsureDungeonKitDerivedPrefabs();
            EnsureTunnelBoardsMaterial();
            EnsureSkeletonHandMaterial();
            EnsureSkeletonHandNoBasePrefab();

            // Xóa sạch mọi BW_V11_Props cũ để bảo đảm tính idempotent
            if (parent != null)
            {
                var oldUnderParent = parent.Find(RootName);
                if (oldUnderParent != null) UnityEngine.Object.DestroyImmediate(oldUnderParent.gameObject);
            }
            var oldGlobal = GameObject.Find(RootName);
            if (oldGlobal != null) UnityEngine.Object.DestroyImmediate(oldGlobal);

            var rootGo = new GameObject(RootName);
            if (parent != null) rootGo.transform.SetParent(parent, false);

            var groups = new Dictionary<string, Transform>();
            foreach (var gName in GroupNames)
            {
                var g = new GameObject(gName);
                g.transform.SetParent(rootGo.transform, false);
                groups[gName] = g.transform;
            }

            Physics.SyncTransforms();

            var bottleRng = new System.Random(BottleYawSeed);
            var created = new Dictionary<string, GameObject>();
            var warnings = new List<string>();
            int supportCount = 0;
            int placedCount = 0;

            // 1. Dựng các vật phụ trợ trước (ví dụ bàn kê Support_ChildRoomTable để V11_MusicBox bám lên mặt bàn)
            foreach (var sp in SupportSpecs)
            {
                if (PlaceSingleSpec(sp, groups, created, bottleRng, warnings))
                    supportCount++;
            }

            // 2. Dựng toàn bộ 14 đối tượng v11 theo bảng Specs
            foreach (var sp in Specs)
            {
                if (PlaceSingleSpec(sp, groups, created, bottleRng, warnings))
                    placedCount++;
            }

            // 3. Rải các mảnh gạch vỡ nhỏ trước chân đống đổ #15 (bán kính <= 1.5 m) thành nhóm trang trí không làm phồng BoxCollider #15
            if (created.TryGetValue("V11_TunnelCollapse", out var collapseGo))
                PlaceCollapseFloorDebris(groups["Tunnel"], collapseGo.transform.position, warnings);

            // 4. Khóa cứng cửa Door_V3 (2) vào MachineRoom (đã xác minh 0 nội dung gameplay, phòng bị bịt bởi hầm sập)
            LockSealedMachineRoomDoor();

            // Bảo đảm lần cuối cờ static của #2, #3, #16, #17 luôn là false
            foreach (var sp in Specs)
            {
                if (!sp.IsStatic && created.TryGetValue(sp.Name, out var go))
                    SetStaticRecursive(go, false);
            }

            Physics.SyncTransforms();
            EditorUtility.SetDirty(rootGo);

            string summary = $"BlackwoodV11Placement: đã đặt {placedCount}/{Specs.Length} đối tượng v11 + {supportCount}/{SupportSpecs.Length} phụ trợ trong {RootName}";
            if (warnings.Count > 0) summary += " | WARN: " + string.Join("; ", warnings);
            return summary;
        }

        private static bool PlaceSingleSpec(
            PlacementSpec sp,
            Dictionary<string, Transform> groups,
            Dictionary<string, GameObject> created,
            System.Random bottleRng,
            List<string> warnings)
        {
            Transform targetParent = groups[sp.Group];
            bool isChildOfAnotherV11 = !string.IsNullOrEmpty(sp.ParentObjectName);
            if (isChildOfAnotherV11)
            {
                if (created.TryGetValue(sp.ParentObjectName, out var parentObj))
                    targetParent = parentObj.transform;
                else
                    warnings.Add($"Không tìm thấy vật cha '{sp.ParentObjectName}' cho '{sp.Name}'");
            }

            GameObject inst;
            if (sp.UseCollapsePieces)
            {
                // Dựng đối tượng composite #15 V11_TunnelCollapse từ bảng tĩnh CollapseSpecs
                inst = new GameObject(sp.Name);
                inst.transform.SetParent(targetParent, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;

                var collapseRng = new System.Random(CollapseJitterSeed);
                foreach (var cp in CollapseSpecs)
                {
                    string piecePath = $"{DerivedDir}/{cp.DerivedPrefabName}.prefab";
                    var pieceAsset = AssetDatabase.LoadAssetAtPath<GameObject>(piecePath);
                    if (pieceAsset == null)
                    {
                        warnings.Add($"Thiếu mảnh dẫn xuất {piecePath} cho {sp.Name}");
                        continue;
                    }

                    var pieceGo = (GameObject)PrefabUtility.InstantiatePrefab(pieceAsset);
                    if (pieceGo == null) pieceGo = UnityEngine.Object.Instantiate(pieceAsset);
                    pieceGo.name = cp.Name;
                    pieceGo.transform.SetParent(inst.transform, false);
                    pieceGo.transform.localPosition = cp.LocalPosition;

                    Vector3 jitter = new Vector3(
                        ((float)collapseRng.NextDouble() * 2f - 1f) * cp.JitterEulerMax.x,
                        ((float)collapseRng.NextDouble() * 2f - 1f) * cp.JitterEulerMax.y,
                        ((float)collapseRng.NextDouble() * 2f - 1f) * cp.JitterEulerMax.z);
                    pieceGo.transform.localRotation = Quaternion.Euler(cp.LocalEuler + jitter);
                    pieceGo.transform.localScale = cp.LocalScale;

                    if (cp.ClampBottomToZero)
                    {
                        Bounds pieceLocal = ComputePieceBoundsInParent(inst.transform, pieceGo);
                        if (pieceLocal.min.y < 0f)
                            pieceGo.transform.localPosition += new Vector3(0f, -pieceLocal.min.y, 0f);
                    }
                }
            }
            else
            {
                string prefabPath = string.IsNullOrEmpty(sp.PrefabFullPath)
                    ? $"{PrefabDir}/{sp.Prefab}.prefab"
                    : sp.PrefabFullPath;

                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (asset == null)
                {
                    warnings.Add($"Thiếu prefab {prefabPath}");
                    return false;
                }

                inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                if (inst == null) inst = UnityEngine.Object.Instantiate(asset);
                inst.name = sp.Name;
                inst.transform.SetParent(targetParent, false);

                if (!string.IsNullOrEmpty(sp.MaterialOverridePath))
                {
                    var overrideMat = AssetDatabase.LoadAssetAtPath<Material>(sp.MaterialOverridePath);
                    if (overrideMat != null)
                    {
                        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                        {
                            var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                            for (int m = 0; m < mats.Length; m++) mats[m] = overrideMat;
                            r.sharedMaterials = mats;
                        }
                    }
                    else
                    {
                        warnings.Add($"Không tìm thấy vật liệu thay thế {sp.MaterialOverridePath} cho {sp.Name}");
                    }
                }
            }

            float yaw = sp.UseSeededYaw ? (float)(bottleRng.NextDouble() * 360.0) : sp.Yaw;
            Quaternion finalRot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(sp.TiltEuler);
            Vector3 finalScale = sp.CustomScale != Vector3.zero
                ? sp.CustomScale
                : (sp.UniformScale > 0f ? Vector3.one * sp.UniformScale : Vector3.one);

            // Tắt mọi collider/Rigidbody có sẵn bên trong prefab trước khi đo bounds & tạo collider chuẩn
            foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true))
                UnityEngine.Object.DestroyImmediate(rb);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(c);

            // Đo bounds cục bộ ở góc xoay & tỷ lệ đơn vị để BoxCollider/NavMeshObstacle ôm khít lưới kể cả khi vật nằm nghiêng hoặc scale
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            Bounds localBounds = ComputeLocalRendererBounds(inst);

            if (isChildOfAnotherV11)
            {
                inst.transform.localPosition = sp.SuggestedPosition;
                inst.transform.localRotation = finalRot;
                inst.transform.localScale = finalScale;
            }
            else
            {
                inst.transform.position = sp.SuggestedPosition;
                inst.transform.rotation = finalRot;
                inst.transform.localScale = finalScale;

                if (sp.SnapToSurface)
                {
                    Physics.SyncTransforms();
                    GameObject ignoreOther = null;
                    if (sp.IgnoreCollapseInRaycast)
                        created.TryGetValue("V11_TunnelCollapse", out ignoreOther);

                    if (TryFindSupportY(inst, sp.SuggestedPosition, out float hitY, out _, ignoreOther))
                    {
                        Bounds worldBounds = ComputeWorldBounds(inst);
                        float dy = hitY - worldBounds.min.y;
                        inst.transform.position += new Vector3(0f, dy, 0f);
                    }
                    else
                    {
                        warnings.Add($"Không dò thấy mặt đỡ cho {sp.Name} tại {sp.SuggestedPosition:F2}");
                    }
                }
            }

            // Gắn BoxCollider ôm bounds renderer (không trigger) + NavMeshObstacle carving cho đồ to
            var boxCol = inst.AddComponent<BoxCollider>();
            boxCol.isTrigger = false;
            boxCol.center = localBounds.center;
            boxCol.size = Vector3.Max(localBounds.size, Vector3.one * 0.02f);

            if (sp.IsLarge)
            {
                var navObs = inst.AddComponent<NavMeshObstacle>();
                navObs.shape = NavMeshObstacleShape.Box;
                navObs.center = localBounds.center;
                navObs.size = Vector3.Max(localBounds.size, Vector3.one * 0.05f);
                navObs.carving = true;
            }

            // Riêng xích đu (#11): thêm collider mặt ghế khớp đúng nan gỗ để Vòng Hoa (#12) bám chuẩn y = 0.255
            if (sp.Name == "V11_WoodenSwing")
            {
                var seatGo = new GameObject("SwingSeatSurface");
                seatGo.transform.SetParent(inst.transform, false);
                seatGo.transform.localPosition = Vector3.zero;
                seatGo.transform.localRotation = Quaternion.identity;
                var seatCol = seatGo.AddComponent<BoxCollider>();
                seatCol.isTrigger = false;
                seatCol.center = new Vector3(0.01f, 0.230f, 0.28f);
                seatCol.size = new Vector3(1.56f, 0.050f, 0.48f);
            }

            // Riêng bàn tay xương nhỏ (#16, ngón mảnh ~8 mm): tắt đổ/nhận bóng cứng để tránh bóng đen to che kín bàn tay dưới đèn pin SpotLight (shadowNormalBias 0.4)
            if (sp.Name == "V11_SkeletonHand")
            {
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }

            // Đánh cờ static theo cấu hình (đặc biệt #2 và #3 luôn tắt static dù là con của #1)
            SetStaticRecursive(inst, sp.IsStatic);

            if (!sp.StartActive)
                inst.SetActive(false);

            created[sp.Name] = inst;
            Physics.SyncTransforms();
            return true;
        }

        /// <summary>
        /// Rải các mảnh gạch vỡ nhỏ trên sàn phía trước đống hầm sập #15 (bán kính <= 1.5 m),
        /// không gắn BoxCollider/NavMeshObstacle để người chơi đứng gần xem bàn tay xương mà không bị kẹt.
        /// </summary>
        private static void PlaceCollapseFloorDebris(Transform tunnelGroup, Vector3 collapseOrigin, List<string> warnings)
        {
            var debrisRoot = new GameObject("V11_TunnelCollapse_Debris");
            debrisRoot.transform.SetParent(tunnelGroup, false);
            debrisRoot.transform.position = collapseOrigin;
            debrisRoot.transform.rotation = Quaternion.identity;

            var rng = new System.Random(CollapseJitterSeed + 99);
            foreach (var dp in CollapseDebrisSpecs)
            {
                string piecePath = $"{DerivedDir}/{dp.DerivedPrefabName}.prefab";
                var pieceAsset = AssetDatabase.LoadAssetAtPath<GameObject>(piecePath);
                if (pieceAsset == null)
                {
                    warnings.Add($"Thiếu mảnh vỡ sàn {piecePath}");
                    continue;
                }

                var pieceGo = (GameObject)PrefabUtility.InstantiatePrefab(pieceAsset);
                if (pieceGo == null) pieceGo = UnityEngine.Object.Instantiate(pieceAsset);
                pieceGo.name = dp.Name;
                pieceGo.transform.SetParent(debrisRoot.transform, false);
                pieceGo.transform.localPosition = dp.LocalPosition;

                Vector3 jitter = new Vector3(
                    ((float)rng.NextDouble() * 2f - 1f) * dp.JitterEulerMax.x,
                    ((float)rng.NextDouble() * 2f - 1f) * dp.JitterEulerMax.y,
                    ((float)rng.NextDouble() * 2f - 1f) * dp.JitterEulerMax.z);
                pieceGo.transform.localRotation = Quaternion.Euler(dp.LocalEuler + jitter);
                pieceGo.transform.localScale = dp.LocalScale;

                foreach (var rb in pieceGo.GetComponentsInChildren<Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);
                foreach (var c in pieceGo.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);

                if (TryFindSupportY(pieceGo, pieceGo.transform.position, out float hitY, out _))
                {
                    Bounds wb = ComputeWorldBounds(pieceGo);
                    pieceGo.transform.position += new Vector3(0f, hitY - wb.min.y, 0f);
                }
            }

            // Lớp đất tràn mỏng phía chân gò đất (R2c): làm mềm ranh giới gò đất với sàn gạch trắng và tạo nền đất nâu tối tương phản dưới bàn tay xương #16 (không collider, không đổi bounds #15)
            string dirtApronPath = $"{DerivedDir}/BW_V11_DK_DirtMound.prefab";
            var dirtApronAsset = AssetDatabase.LoadAssetAtPath<GameObject>(dirtApronPath);
            if (dirtApronAsset != null)
            {
                var apronGo = (GameObject)PrefabUtility.InstantiatePrefab(dirtApronAsset);
                if (apronGo == null) apronGo = UnityEngine.Object.Instantiate(dirtApronAsset);
                apronGo.name = "Debris_SpilledDirt";
                apronGo.transform.SetParent(debrisRoot.transform, false);
                apronGo.transform.localPosition = new Vector3(0.0f, 0.002f, -1.80f);
                apronGo.transform.localRotation = Quaternion.Euler(0f, 4f, 0f);
                apronGo.transform.localScale = new Vector3(0.68f, 0.010f, 0.36f);
                foreach (var rb in apronGo.GetComponentsInChildren<Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);
                foreach (var c in apronGo.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            }

            SetStaticRecursive(debrisRoot, true);
        }

        // ------------------------------------------------------------------ Report

        private class PlacementReportFile
        {
            public string generatedAt;
            public string sceneName;
            public int totalSpecs;
            public int storyPropSpecs;
            public int supportPropSpecs;
            public int foundCount;
            public List<PlacementReportEntry> items = new List<PlacementReportEntry>();
        }

        private class PlacementReportEntry
        {
            public string name;
            public string prefab;
            public string group;
            public bool isSupportProp;
            public Vector3 position;
            public float yaw;
            public Vector3 boundsSize;
            public float? groundGap;
            public string supportCollider;
            public bool? insideParentBounds;
            public bool insidePlayBounds;
            public float navMeshDistance;
            public string navMeshExempt;
            public List<string> overlapsBlocked = new List<string>();
            public bool activeSelf;
            public bool isStatic;
            public bool hasBoxCollider;
            public bool hasNavMeshObstacle;
            public float? handInsideCollapseRatio;
            public float? distanceToHand;
            public float? lengthMeters;
            public string storyNoteVi;
        }

        /// <summary>
        /// Kiểm tra toàn bộ 14 đối tượng v11 + vật phụ trợ (D3) trong scene đang mở và xuất Temp/Blackwood/v11/placement_report.json.
        /// </summary>
        public static string Report()
        {
            Physics.SyncTransforms();
            var root = GameObject.Find(RootName);
            var allSpecs = Specs.Concat(SupportSpecs).ToArray();

            var file = new PlacementReportFile
            {
                generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                sceneName = EditorSceneManager.GetActiveScene().name,
                totalSpecs = allSpecs.Length,
                storyPropSpecs = Specs.Length,
                supportPropSpecs = SupportSpecs.Length,
                foundCount = 0
            };

            if (root == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
                File.WriteAllText(ReportPath, SerializeReportJson(file), Encoding.UTF8);
                return $"BlackwoodV11Placement.Report: KHÔNG tìm thấy {RootName} trong scene.";
            }

            GetPlayBoundsXZ(out float playMinX, out float playMaxX, out float playMinZ, out float playMaxZ);
            var blockedColliders = CollectBlockedColliders(root.transform);
            var allTransforms = root.GetComponentsInChildren<Transform>(true);

            var collapseT = allTransforms.FirstOrDefault(x => x.name == "V11_TunnelCollapse");
            var handT = allTransforms.FirstOrDefault(x => x.name == "V11_SkeletonHand");
            Bounds? collapseWorldBounds = collapseT != null ? (Bounds?)ComputeWorldBounds(collapseT.gameObject) : null;
            Bounds? handWorldBounds = handT != null ? (Bounds?)ComputeWorldBounds(handT.gameObject) : null;

            foreach (var sp in allSpecs)
            {
                var t = allTransforms.FirstOrDefault(x => x.name == sp.Name);
                if (t == null)
                {
                    file.items.Add(new PlacementReportEntry
                    {
                        name = sp.Name,
                        prefab = sp.Prefab,
                        group = sp.Group,
                        isSupportProp = sp.IsSupportProp,
                        groundGap = null,
                        supportCollider = "MISSING",
                        insideParentBounds = null,
                        navMeshDistance = -1f,
                        navMeshExempt = sp.NavMeshExemptReason,
                        overlapsBlocked = new List<string> { "MISSING_IN_SCENE" },
                        storyNoteVi = sp.StoryNoteVi
                    });
                    continue;
                }

                file.foundCount++;
                var go = t.gameObject;
                Bounds wb = ComputeWorldBounds(go);

                float? groundGap;
                string supportCol;
                bool? insideParentBounds = null;

                if (!string.IsNullOrEmpty(sp.ParentObjectName))
                {
                    // D2: vật nằm bên trong vật cha (ví dụ #2, #3 trong #1 V11_GrandfatherClock) -> không áp dụng groundGap
                    groundGap = null;
                    supportCol = $"parent:{sp.ParentObjectName}";

                    var parentT = allTransforms.FirstOrDefault(x => x.name == sp.ParentObjectName);
                    if (parentT != null)
                    {
                        Bounds parentBounds = ComputeWorldBounds(parentT.gameObject);
                        Vector3 pMin = parentBounds.min + Vector3.one * ParentBoundsInset;
                        Vector3 pMax = parentBounds.max - Vector3.one * ParentBoundsInset;
                        insideParentBounds =
                            wb.min.x >= pMin.x && wb.max.x <= pMax.x &&
                            wb.min.y >= pMin.y && wb.max.y <= pMax.y &&
                            wb.min.z >= pMin.z && wb.max.z <= pMax.z;
                    }
                    else
                    {
                        insideParentBounds = false;
                    }
                }
                else
                {
                    // Raycast từ đáy vật + 1.5 m (bỏ qua collider của chính vật, trigger và #15 nếu là #16)
                    Vector3 probePos = new Vector3(wb.center.x, wb.min.y, wb.center.z);
                    GameObject ignoreOther = (sp.IgnoreCollapseInRaycast && collapseT != null) ? collapseT.gameObject : null;
                    if (TryFindSupportY(go, probePos, out float hitY, out Collider hitCol, ignoreOther))
                    {
                        groundGap = (float)Math.Round(wb.min.y - hitY, 4);
                        supportCol = hitCol != null ? hitCol.name : "UNKNOWN";
                    }
                    else
                    {
                        groundGap = -999f;
                        supportCol = "NONE";
                    }
                }

                bool insidePlay =
                    wb.min.x >= playMinX && wb.max.x <= playMaxX &&
                    wb.min.z >= playMinZ && wb.max.z <= playMaxZ;

                float navDist = SampleNavMeshDistance(new Vector3(wb.center.x, wb.min.y, wb.center.z));

                // Kiểm tra chồng lấn (mở rộng mỗi phía 0.3 m) với cửa, cầu thang/dốc, giường, tủ trốn và đường đi bộ
                Bounds expanded = wb;
                expanded.Expand(0.6f); // +0.3 m mỗi chiều
                var overlaps = new List<string>();
                foreach (var bc in blockedColliders)
                {
                    if (bc.Collider == null || bc.Collider.transform.IsChildOf(go.transform)) continue;
                    if (expanded.Intersects(bc.Collider.bounds))
                        overlaps.Add($"{bc.Category}:{bc.Collider.name}");
                }

                foreach (var seg in WalkPathSegments)
                {
                    if (SegmentIntersectsBounds(seg.A, seg.B, 0.35f, expanded))
                        overlaps.Add($"WalkPath:{seg.Name}");
                }

                var rootBox = go.GetComponent<BoxCollider>();
                var rootObs = go.GetComponent<NavMeshObstacle>();

                float? handInsideCollapseRatio = null;
                if (sp.Name == "V11_SkeletonHand" && collapseWorldBounds.HasValue)
                    handInsideCollapseRatio = (float)Math.Round(ComputeOverlapVolumeRatio(wb, collapseWorldBounds.Value), 4);

                float? distanceToHand = null;
                if (sp.Name == "V11_ToyShovel" && handWorldBounds.HasValue)
                    distanceToHand = (float)Math.Round(Vector3.Distance(wb.center, handWorldBounds.Value.center), 3);

                float? lengthMeters = null;
                if (sp.ReportLength)
                {
                    Vector3 scaledLocalSize = Vector3.Scale(ComputeLocalRendererBounds(go).size, go.transform.lossyScale);
                    lengthMeters = (float)Math.Round(Mathf.Max(Mathf.Abs(scaledLocalSize.x), Mathf.Max(Mathf.Abs(scaledLocalSize.y), Mathf.Abs(scaledLocalSize.z))), 4);
                }

                file.items.Add(new PlacementReportEntry
                {
                    name = sp.Name,
                    prefab = sp.Prefab,
                    group = sp.Group,
                    isSupportProp = sp.IsSupportProp,
                    position = RoundVec3(go.transform.position),
                    yaw = (float)Math.Round(go.transform.eulerAngles.y, 2),
                    boundsSize = RoundVec3(wb.size),
                    groundGap = groundGap,
                    supportCollider = supportCol,
                    insideParentBounds = insideParentBounds,
                    insidePlayBounds = insidePlay,
                    navMeshDistance = navDist,
                    navMeshExempt = sp.NavMeshExemptReason,
                    overlapsBlocked = overlaps,
                    activeSelf = go.activeSelf,
                    isStatic = go.isStatic,
                    hasBoxCollider = rootBox != null && !rootBox.isTrigger,
                    hasNavMeshObstacle = rootObs != null && rootObs.carving,
                    handInsideCollapseRatio = handInsideCollapseRatio,
                    distanceToHand = distanceToHand,
                    lengthMeters = lengthMeters,
                    storyNoteVi = sp.StoryNoteVi
                });
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, SerializeReportJson(file), Encoding.UTF8);

            int groundOrParentOk = file.items.Count(i =>
                i.groundGap.HasValue
                    ? (i.groundGap.Value >= -0.01f && i.groundGap.Value <= 0.02f)
                    : (i.insideParentBounds == true));
            int navOk = file.items.Count(i =>
                !string.IsNullOrEmpty(i.navMeshExempt) || (i.navMeshDistance >= 0f && i.navMeshDistance <= 2f));
            int playOk = file.items.Count(i => i.insidePlayBounds);
            int noOverlap = file.items.Count(i => i.overlapsBlocked.Count == 0);

            return $"BlackwoodV11Placement.Report: {file.foundCount}/{file.totalSpecs} đối tượng ({file.storyPropSpecs} v11 + {file.supportPropSpecs} phụ trợ) | gap/parent OK={groundOrParentOk}/{file.totalSpecs} | navOK={navOk}/{file.totalSpecs} | insidePlay={playOk}/{file.totalSpecs} | noOverlap={noOverlap}/{file.totalSpecs} -> {ReportPath}";
        }

        // ------------------------------------------------------------------ JSON Serializer (hỗ trợ null chuẩn JSON)

        private static string SerializeReportJson(PlacementReportFile file)
        {
            var sb = new StringBuilder(8192);
            sb.AppendLine("{");
            sb.AppendLine($"  \"generatedAt\": {JsonStr(file.generatedAt)},");
            sb.AppendLine($"  \"sceneName\": {JsonStr(file.sceneName)},");
            sb.AppendLine($"  \"totalSpecs\": {file.totalSpecs},");
            sb.AppendLine($"  \"storyPropSpecs\": {file.storyPropSpecs},");
            sb.AppendLine($"  \"supportPropSpecs\": {file.supportPropSpecs},");
            sb.AppendLine($"  \"foundCount\": {file.foundCount},");
            sb.AppendLine("  \"items\": [");

            for (int i = 0; i < file.items.Count; i++)
            {
                var it = file.items[i];
                sb.AppendLine("    {");
                sb.AppendLine($"      \"name\": {JsonStr(it.name)},");
                sb.AppendLine($"      \"prefab\": {JsonStr(it.prefab)},");
                sb.AppendLine($"      \"group\": {JsonStr(it.group)},");
                sb.AppendLine($"      \"isSupportProp\": {JsonBool(it.isSupportProp)},");
                sb.AppendLine($"      \"position\": {JsonVec3(it.position)},");
                sb.AppendLine($"      \"yaw\": {JsonNum(it.yaw)},");
                sb.AppendLine($"      \"boundsSize\": {JsonVec3(it.boundsSize)},");
                sb.AppendLine($"      \"groundGap\": {(it.groundGap.HasValue ? JsonNum(it.groundGap.Value) : "null")},");
                sb.AppendLine($"      \"supportCollider\": {JsonStr(it.supportCollider)},");
                sb.AppendLine($"      \"insideParentBounds\": {(it.insideParentBounds.HasValue ? JsonBool(it.insideParentBounds.Value) : "null")},");
                sb.AppendLine($"      \"insidePlayBounds\": {JsonBool(it.insidePlayBounds)},");
                sb.AppendLine($"      \"navMeshDistance\": {JsonNum(it.navMeshDistance)},");
                sb.AppendLine($"      \"navMeshExempt\": {(string.IsNullOrEmpty(it.navMeshExempt) ? "null" : JsonStr(it.navMeshExempt))},");
                sb.Append("      \"overlapsBlocked\": [");
                for (int j = 0; j < it.overlapsBlocked.Count; j++)
                {
                    if (j > 0) sb.Append(", ");
                    sb.Append(JsonStr(it.overlapsBlocked[j]));
                }
                sb.AppendLine("],");
                sb.AppendLine($"      \"activeSelf\": {JsonBool(it.activeSelf)},");
                sb.AppendLine($"      \"isStatic\": {JsonBool(it.isStatic)},");
                sb.AppendLine($"      \"hasBoxCollider\": {JsonBool(it.hasBoxCollider)},");
                sb.AppendLine($"      \"hasNavMeshObstacle\": {JsonBool(it.hasNavMeshObstacle)},");
                if (it.handInsideCollapseRatio.HasValue)
                    sb.AppendLine($"      \"handInsideCollapseRatio\": {JsonNum(it.handInsideCollapseRatio.Value)},");
                if (it.distanceToHand.HasValue)
                    sb.AppendLine($"      \"distanceToHand\": {JsonNum(it.distanceToHand.Value)},");
                if (it.lengthMeters.HasValue)
                    sb.AppendLine($"      \"lengthMeters\": {JsonNum(it.lengthMeters.Value)},");
                sb.AppendLine($"      \"storyNoteVi\": {JsonStr(it.storyNoteVi)}");
                sb.Append("    }");
                sb.AppendLine(i < file.items.Count - 1 ? "," : "");
            }

            sb.AppendLine("  ]");
            sb.Append("}");
            return sb.ToString();
        }

        private static string JsonBool(bool v) => v ? "true" : "false";

        private static string JsonNum(float v) =>
            float.IsNaN(v) || float.IsInfinity(v)
                ? "null"
                : v.ToString("0.####", CultureInfo.InvariantCulture);

        private static string JsonVec3(Vector3 v) =>
            $"{{ \"x\": {JsonNum(v.x)}, \"y\": {JsonNum(v.y)}, \"z\": {JsonNum(v.z)} }}";

        private static string JsonStr(string s)
        {
            if (s == null) return "null";
            var sb = new StringBuilder(s.Length + 2);
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append($"\\u{(int)c:x4}");
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        // ------------------------------------------------------------------ Helpers

        private struct BlockedColliderInfo
        {
            public string Category;
            public Collider Collider;
        }

        private static List<BlockedColliderInfo> CollectBlockedColliders(Transform v11Root)
        {
            var result = new List<BlockedColliderInfo>();
            var added = new HashSet<Collider>();

            void Add(string cat, Collider c)
            {
                if (c == null || c.isTrigger || !c.enabled || !c.gameObject.activeInHierarchy) return;
                if (v11Root != null && c.transform.IsChildOf(v11Root)) return;
                if (added.Add(c)) result.Add(new BlockedColliderInfo { Category = cat, Collider = c });
            }

            // 1. Cửa (DoorInteractable)
            foreach (var d in UnityEngine.Object.FindObjectsByType<DoorInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                foreach (var c in d.GetComponentsInChildren<Collider>(false))
                    Add("Door", c);

            // 2. Tủ trốn / chỗ trốn (HidingSpot)
            foreach (var h in UnityEngine.Object.FindObjectsByType<HidingSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                foreach (var c in h.GetComponentsInChildren<Collider>(false))
                    Add("HidingSpot", c);

            // 3. Cầu thang / dốc / giường / tủ trốn theo tên
            foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (c.isTrigger || !c.enabled) continue;
                string full = GetHierarchyHint(c.transform);

                if (full.IndexOf("StairPatchTile", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                bool isRealStairName =
                    full.IndexOf("Stairs", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    full.IndexOf("StairRamp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    full.IndexOf("StairGuardRail", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    full.IndexOf("BW_StairRamps", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    full.IndexOf("Ramp", StringComparison.OrdinalIgnoreCase) >= 0;

                if (isRealStairName)
                {
                    Add("StairOrRamp", c);
                }
                else if (full.IndexOf("Bed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         full.IndexOf("Giuong", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Add("Bed", c);
                }
                else if (full.IndexOf("HidingSpot", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Add("HidingSpot", c);
                }
            }

            return result;
        }

        private static string GetHierarchyHint(Transform t)
        {
            string s = t.name;
            if (t.parent != null) s = t.parent.name + "/" + s;
            if (t.parent != null && t.parent.parent != null) s = t.parent.parent.name + "/" + s;
            return s;
        }

        private static void GetPlayBoundsXZ(out float minX, out float maxX, out float minZ, out float maxZ)
        {
            minX = 42.5f; maxX = 123.5f; minZ = -97.5f; maxZ = 49.5f;
            var blockers = GameObject.Find("BW_ExteriorBlockers");
            if (blockers == null) return;

            var bw = blockers.transform.Find("Bound_W")?.GetComponent<Collider>();
            var be = blockers.transform.Find("Bound_E")?.GetComponent<Collider>();
            var bn = blockers.transform.Find("Bound_N")?.GetComponent<Collider>();
            var bs = blockers.transform.Find("Bound_S")?.GetComponent<Collider>();

            if (bw != null) minX = bw.bounds.max.x;
            if (be != null) maxX = be.bounds.min.x;
            if (bs != null) minZ = bs.bounds.max.z;
            if (bn != null) maxZ = bn.bounds.min.z;
        }

        /// <summary>
        /// Raycast xuống từ vị trí gợi ý + 1.5 m, bỏ qua collider của chính vật, vật ngoại lệ (nếu có) và trigger.
        /// Chọn mặt đỡ cao nhất nằm tại hoặc dưới (originY) mà không vượt quá tâm đứng quá nhiều.
        /// </summary>
        private static bool TryFindSupportY(GameObject self, Vector3 suggestedPos, out float bestY, out Collider bestCol, GameObject ignoreOther = null)
        {
            bestY = float.MinValue;
            bestCol = null;

            Vector3 origin = new Vector3(suggestedPos.x, suggestedPos.y + 1.5f, suggestedPos.z);
            var hits = Physics.RaycastAll(origin, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                if (self != null && h.collider.transform.IsChildOf(self.transform)) continue;
                if (ignoreOther != null && h.collider.transform.IsChildOf(ignoreOther.transform)) continue;
                // Chọn bề mặt đỡ hợp lệ gần vị trí gợi ý nhất ở phía dưới (tránh trúng mái/tầng trên)
                if (h.point.y <= suggestedPos.y + 0.35f && h.point.y > bestY)
                {
                    bestY = h.point.y;
                    bestCol = h.collider;
                }
            }

            return bestCol != null;
        }

        /// <summary>Tính tỷ lệ thể tích của <paramref name="a"/> nằm bên trong <paramref name="b"/> (0..1).</summary>
        private static float ComputeOverlapVolumeRatio(Bounds a, Bounds b)
        {
            float volA = Mathf.Max(0f, a.size.x) * Mathf.Max(0f, a.size.y) * Mathf.Max(0f, a.size.z);
            if (volA <= 1e-9f) return 0f;

            float ox = Mathf.Max(0f, Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x));
            float oy = Mathf.Max(0f, Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y));
            float oz = Mathf.Max(0f, Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z));
            return (ox * oy * oz) / volA;
        }

        private static Bounds ComputePieceBoundsInParent(Transform parent, GameObject piece)
        {
            bool any = false;
            Bounds b = default;
            Matrix4x4 invParent = parent.worldToLocalMatrix;
            foreach (var mf in piece.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf.sharedMesh == null) continue;
                EncapsulateTransformedBounds(ref b, ref any, mf.sharedMesh.bounds, invParent * mf.transform.localToWorldMatrix);
            }
            return any ? b : new Bounds(Vector3.zero, Vector3.zero);
        }

        private static Bounds ComputeLocalRendererBounds(GameObject root)
        {
            bool any = false;
            Bounds b = default;
            Matrix4x4 invRoot = root.transform.worldToLocalMatrix;

            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf.sharedMesh == null) continue;
                var r = mf.GetComponent<Renderer>();
                if (r != null && !r.enabled) continue;
                EncapsulateTransformedBounds(ref b, ref any, mf.sharedMesh.bounds, invRoot * mf.transform.localToWorldMatrix);
            }

            if (!any)
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(false))
                {
                    if (!r.enabled || r is ParticleSystemRenderer) continue;
                    EncapsulateTransformedBounds(ref b, ref any, r.bounds, invRoot);
                }
            }

            return any ? b : new Bounds(Vector3.zero, Vector3.one * 0.1f);
        }

        private static Bounds ComputeWorldBounds(GameObject root)
        {
            bool any = false;
            Bounds b = default;

            if (root.activeInHierarchy)
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(false))
                {
                    if (!r.enabled || r is ParticleSystemRenderer) continue;
                    // Không gộp bounds của đối tượng V11 con (#2, #3) vào bounds vật cha (#1)
                    if (IsSeparateV11Child(root.transform, r.transform)) continue;
                    if (!any) { b = r.bounds; any = true; }
                    else b.Encapsulate(r.bounds);
                }
            }

            if (!any)
            {
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    if (IsSeparateV11Child(root.transform, mf.transform)) continue;
                    if (mf.gameObject != root && !mf.gameObject.activeSelf) continue;
                    EncapsulateTransformedBounds(ref b, ref any, mf.sharedMesh.bounds, mf.transform.localToWorldMatrix);
                }
            }

            return any ? b : new Bounds(root.transform.position, Vector3.one * 0.05f);
        }

        private static bool IsSeparateV11Child(Transform root, Transform child)
        {
            Transform cur = child;
            while (cur != null && cur != root)
            {
                if (cur.name.StartsWith("V11_", StringComparison.Ordinal)) return true;
                cur = cur.parent;
            }
            return false;
        }

        private static bool IsActiveUpToRoot(Transform root, Transform node)
        {
            Transform cur = node;
            while (cur != null)
            {
                if (!cur.gameObject.activeSelf) return false;
                if (cur == root) break;
                cur = cur.parent;
            }
            return true;
        }

        private static void EncapsulateTransformedBounds(ref Bounds target, ref bool any, Bounds src, Matrix4x4 matrix)
        {
            Vector3 c = src.center;
            Vector3 e = src.extents;
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                    for (int iz = -1; iz <= 1; iz += 2)
                    {
                        Vector3 p = matrix.MultiplyPoint3x4(new Vector3(c.x + e.x * ix, c.y + e.y * iy, c.z + e.z * iz));
                        if (!any) { target = new Bounds(p, Vector3.zero); any = true; }
                        else target.Encapsulate(p);
                    }
        }

        private static void SetStaticRecursive(GameObject go, bool isStatic)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (isStatic)
                {
                    t.gameObject.isStatic = true;
                }
                else
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    t.gameObject.isStatic = false;
                }
            }
        }

        private static bool SegmentIntersectsBounds(Vector3 a, Vector3 b, float radius, Bounds bounds)
        {
            Bounds inflated = bounds;
            inflated.Expand(radius * 2f);
            // Lấy mẫu dọc đoạn thẳng (bước <= 0.25 m) để kiểm tra giao với hộp
            float len = Vector3.Distance(a, b);
            int steps = Mathf.Max(2, Mathf.CeilToInt(len / 0.25f));
            for (int i = 0; i <= steps; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)steps);
                if (inflated.Contains(p)) return true;
            }
            return false;
        }

        private static float SampleNavMeshDistance(Vector3 probe)
        {
            // Lấy mẫu tăng dần bán kính (2 m -> 5 m -> 100 m) để tránh NavMesh tầng trệt hút điểm tầng 2 khi bán kính quá lớn
            foreach (float rad in new[] { 2.0f, 5.0f, 100.0f })
            {
                if (NavMesh.SamplePosition(probe, out NavMeshHit hit, rad, NavMesh.AllAreas))
                    return (float)Math.Round(Vector3.Distance(probe, hit.position), 3);
            }
            return -1f;
        }

        private static Vector3 RoundVec3(Vector3 v) =>
            new Vector3((float)Math.Round(v.x, 3), (float)Math.Round(v.y, 3), (float)Math.Round(v.z, 3));
    }
}
