using System;
using UnityEditor;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Tạo vật liệu URP Lit & Prefab chuẩn kích thước (tâm đáy y = 0) trong Assets/BlackwoodManor/
    /// cho toàn bộ 15 model bên thứ ba đã nhập vào Assets/ThirdParty/BlackwoodV11/. Chạy lại an toàn (idempotent).
    /// </summary>
    public static class BlackwoodV11ModelSetup
    {
        public const string SrcRoot = "Assets/ThirdParty/BlackwoodV11";
        public const string MatDir = "Assets/BlackwoodManor/Materials/V11Props";
        public const string PrefabDir = "Assets/BlackwoodManor/Prefabs/V11Props";

        private struct SlotMatSpec
        {
            public string MatchHint;
            public string Suffix;
            public string BaseTex;
            public string NormalTex;
            public string MetallicTex;
            public Color FallbackColor;
            public float Smoothness;
        }

        private struct ModelSpec
        {
            public string PrefabName;
            public string Folder;
            public string ModelFile;
            public string BaseTex;
            public string NormalTex;
            public string MetallicTex;
            public float TargetSize;
            public bool ScaleByMaxDim;
            public Vector3 RotationEuler;
            public bool TransparentGlass;
            public Color FallbackColor;
            public float Smoothness;
            public string GlassSlotHint;
            public Color GlassEmissiveColor;
            public float GlassEmissiveIntensity;
            public string SecondaryChildHint;
            public string SecondaryBaseTex;
            public string ExcludeChildHint;
            public SlotMatSpec[] SlotMats;
        }

        private static readonly ModelSpec[] Specs =
        {
            new ModelSpec
            {
                PrefabName = "BW_V11_Lantern",
                Folder = "Lantern_01",
                ModelFile = "Lantern_01_1k.fbx",
                BaseTex = "textures/Lantern_01_brass_diff_1k.png",
                NormalTex = "textures/Lantern_01_brass_nor_gl_1k.png",
                MetallicTex = "textures/Lantern_01_brass_metallic_1k.png",
                TargetSize = 0.36f,
                FallbackColor = new Color(0.55f, 0.45f, 0.25f),
                Smoothness = 0.55f,
                GlassSlotHint = "glass",
                GlassEmissiveColor = new Color(1.0f, 0.72f, 0.32f),
                GlassEmissiveIntensity = 2.2f,
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_GrandfatherClock",
                Folder = "GrandfatherClock",
                ModelFile = "vintage_grandfather_clock_01_1k.fbx",
                BaseTex = "textures/vintage_grandfather_clock_01_diff_1k.jpg",
                NormalTex = "textures/vintage_grandfather_clock_01_nor_gl_1k.exr",
                MetallicTex = "textures/vintage_grandfather_clock_01_metal_1k.exr",
                TargetSize = 2.15f,
                FallbackColor = new Color(0.32f, 0.20f, 0.12f),
                Smoothness = 0.40f,
                GlassSlotHint = "glass",
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_WoodenSwing",
                Folder = "WoodenSwing",
                ModelFile = "Wooden swing.fbx",
                BaseTex = "textures/01_DefaultMaterial_BaseColor.png",
                NormalTex = "textures/01_DefaultMaterial_Normal.png",
                MetallicTex = "textures/01_DefaultMaterial_Metallic.png",
                TargetSize = 2.40f,
                FallbackColor = new Color(0.38f, 0.26f, 0.16f),
                Smoothness = 0.28f,
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_GlassBottle",
                Folder = "GlassBottle",
                ModelFile = "bottle.fbx",
                TargetSize = 0.27f,
                RotationEuler = new Vector3(-90f, 0f, 0f),
                TransparentGlass = true,
                FallbackColor = new Color(0.28f, 0.44f, 0.32f, 0.52f),
                Smoothness = 0.92f,
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_LeatherPouch",
                Folder = "LeatherPouch",
                ModelFile = "Bag.fbx",
                BaseTex = "textures/Bag_LP_Albedo.tga.png",
                NormalTex = "textures/Bag_LP_Normals.tga.png",
                TargetSize = 0.18f,
                RotationEuler = new Vector3(-90f, 0f, 0f),
                FallbackColor = new Color(0.38f, 0.24f, 0.14f),
                Smoothness = 0.30f,
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_GardenTrowel",
                Folder = "GardenTrowel",
                ModelFile = "4755f06b2cc1620f80f563eac8ba0fdc.fbx",
                BaseTex = "textures/texture_pbr_20250901.png",
                NormalTex = "textures/texture_pbr_20250901_normal.png",
                MetallicTex = "textures/texture_pbr_20250901_metallic.png",
                TargetSize = 0.34f,
                ScaleByMaxDim = true,
                FallbackColor = new Color(0.45f, 0.34f, 0.24f),
                Smoothness = 0.42f,
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_PocketWatch",
                Folder = "PocketWatch",
                ModelFile = "PocketWatch.obj",
                BaseTex = "textures/Metal007_2K-JPG_Color_1.jpeg",
                NormalTex = "textures/Metal007_2K-JPG_NormalDX_0.jpeg",
                TargetSize = 0.18f,
                FallbackColor = new Color(0.76f, 0.78f, 0.80f),
                Smoothness = 0.82f,
                SecondaryChildHint = "mesh_3_0",
                SecondaryBaseTex = "textures/PocketReference_3.jpeg",
            },
            // --- Batch 2 (8 models) ---
            new ModelSpec
            {
                PrefabName = "BW_V11_WishingWell",
                Folder = "WishingWell",
                ModelFile = "WishingWell.obj",
                BaseTex = "textures/tripo_material_d1acd51b-5828-4001-ba93-23676371a057_baseColor.jpeg",
                TargetSize = 2.60f,
                FallbackColor = new Color(0.42f, 0.38f, 0.32f),
                Smoothness = 0.22f,
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_SkeletonHand",
                Folder = "SkeletonHand",
                ModelFile = "SkeletonHand.obj",
                BaseTex = "textures/material_0_baseColor.jpeg",
                TargetSize = 0.17f,
                FallbackColor = new Color(0.78f, 0.73f, 0.62f),
                Smoothness = 0.25f,
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_BrokenLantern",
                Folder = "BrokenLantern",
                ModelFile = "BrokenLantern.obj",
                TargetSize = 0.42f,
                ScaleByMaxDim = true,
                FallbackColor = new Color(0.16f, 0.14f, 0.15f),
                Smoothness = 0.48f,
                GlassSlotHint = "glass",
                ExcludeChildHint = "Material.007",
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_MusicBox",
                Folder = "MusicBox",
                ModelFile = "MusicBox.obj",
                BaseTex = "textures/Material_0_baseColor.jpeg",
                TargetSize = 0.24f,
                FallbackColor = new Color(0.32f, 0.16f, 0.11f),
                Smoothness = 0.48f,
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_FlowerCrown",
                Folder = "FlowerCrown",
                ModelFile = "FlowerCrown.obj",
                TargetSize = 0.22f,
                ScaleByMaxDim = true,
                FallbackColor = new Color(0.68f, 0.62f, 0.44f),
                Smoothness = 0.18f,
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_ConchShell",
                Folder = "ConchShell",
                ModelFile = "conch.obj",
                BaseTex = "textures/conch_diffuse.jpg",
                NormalTex = "textures/conch_normal.jpg",
                TargetSize = 0.19f,
                ScaleByMaxDim = true,
                FallbackColor = new Color(0.84f, 0.72f, 0.62f),
                Smoothness = 0.45f,
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_Campfire",
                Folder = "Campfire",
                ModelFile = "Ccampfire.fbx",
                TargetSize = 1.65f,
                ScaleByMaxDim = true,
                RotationEuler = new Vector3(-90f, 0f, 0f),
                FallbackColor = new Color(0.24f, 0.20f, 0.17f),
                Smoothness = 0.22f,
                SlotMats = new[]
                {
                    new SlotMatSpec
                    {
                        MatchHint = "25",
                        Suffix = "Ash",
                        BaseTex = "textures/cxv_Base_Cojlor.png",
                        NormalTex = "textures/cxv_Normal_O4penGL.jpg",
                        FallbackColor = new Color(0.18f, 0.17f, 0.16f),
                        Smoothness = 0.15f,
                    },
                    new SlotMatSpec
                    {
                        MatchHint = "26",
                        Suffix = "Stones",
                        BaseTex = "textures/sdfgbbbb_Base_Color.png",
                        NormalTex = "textures/sdfgbbbb_Normal_OpenGL.png",
                        MetallicTex = "textures/sdfgbbbb_Metallic.png",
                        FallbackColor = new Color(0.32f, 0.30f, 0.28f),
                        Smoothness = 0.25f,
                    },
                    new SlotMatSpec
                    {
                        MatchHint = "27",
                        Suffix = "Logs",
                        BaseTex = "textures/sdsd1_Base_Color.png",
                        NormalTex = "textures/sdsd1_Normal_OpenGL.png",
                        MetallicTex = "textures/sdsd1_Metallic.png",
                        FallbackColor = new Color(0.22f, 0.14f, 0.09f),
                        Smoothness = 0.20f,
                    },
                },
            },
            new ModelSpec
            {
                PrefabName = "BW_V11_DungeonKit",
                Folder = "DungeonKit",
                ModelFile = "Assets.fbx",
                TargetSize = 3.20f,
                FallbackColor = new Color(0.30f, 0.28f, 0.26f),
                Smoothness = 0.25f,
                SlotMats = new[]
                {
                    new SlotMatSpec
                    {
                        MatchHint = "BRICKWALLS",
                        Suffix = "BrickWalls",
                        BaseTex = "textures/Assets for texturing_Brick_Walls_BaseColor.png",
                        NormalTex = "textures/Assets for texturing_Brick_Walls_Normal.png",
                        MetallicTex = "textures/Assets for texturing_Brick_Walls_Metallic.png",
                        FallbackColor = new Color(0.32f, 0.28f, 0.25f),
                        Smoothness = 0.22f,
                    },
                    new SlotMatSpec
                    {
                        MatchHint = "Tile_Floor",
                        Suffix = "TileFloor",
                        BaseTex = "textures/Assets for texturing_Tile_Floor_BaseColor.png",
                        NormalTex = "textures/Assets for texturing_Tile_Floor_Normal.png",
                        MetallicTex = "textures/Assets for texturing_Tile_Floor_Metallic.png",
                        FallbackColor = new Color(0.28f, 0.27f, 0.26f),
                        Smoothness = 0.28f,
                    },
                    new SlotMatSpec
                    {
                        MatchHint = "TORCHCHEST",
                        Suffix = "TorchChest",
                        BaseTex = "textures/Assets for texturing_Chest_and_Torch_BaseColor.png",
                        MetallicTex = "textures/Assets for texturing_Chest_and_Torch_Metallic.png",
                        FallbackColor = new Color(0.35f, 0.25f, 0.16f),
                        Smoothness = 0.40f,
                    },
                    new SlotMatSpec
                    {
                        MatchHint = "Trim_Sheet",
                        Suffix = "TrimSheet",
                        BaseTex = "textures/Trim_Sheet_Template_standardSurface1_BaseC.png",
                        NormalTex = "textures/Trim_Sheet_Template_standardSurface1_Norma.png",
                        MetallicTex = "textures/Trim_Sheet_Template_standardSurface1_Metal.png",
                        FallbackColor = new Color(0.34f, 0.32f, 0.30f),
                        Smoothness = 0.30f,
                    },
                    new SlotMatSpec
                    {
                        MatchHint = "Sand",
                        Suffix = "FloorDirt",
                        BaseTex = "textures/plane_divided_DefaultMaterial_BaseColor.png",
                        NormalTex = "textures/plane_divided_DefaultMaterial_Normal.png",
                        MetallicTex = "textures/plane_divided_DefaultMaterial_Metallic.png",
                        FallbackColor = new Color(0.28f, 0.24f, 0.19f),
                        Smoothness = 0.18f,
                    },
                },
            },
        };

        [MenuItem("Blackwood/Build/0c. Setup V11 ThirdParty Prefabs")]
        public static void BuildAllMenu()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("BlackwoodV11ModelSetup: Dừng Play Mode trước khi tạo prefab!");
                return;
            }
            Debug.Log(BuildAll());
        }

        public static string BuildAll()
        {
            BlackwoodDataBuilder.EnsureFolder(MatDir);
            BlackwoodDataBuilder.EnsureFolder(PrefabDir);

            int ok = 0;
            var sb = new System.Text.StringBuilder();
            foreach (var sp in Specs)
            {
                string modelPath = $"{SrcRoot}/{sp.Folder}/{sp.ModelFile}";
                var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (modelAsset == null)
                {
                    sb.AppendLine($"MISSING: {modelPath}");
                    continue;
                }

                var mat = BuildUrpMaterial(
                    $"{MatDir}/M_{sp.PrefabName}.mat",
                    sp.Folder, sp.BaseTex, sp.NormalTex, sp.MetallicTex,
                    sp.FallbackColor, sp.Smoothness, sp.TransparentGlass);
                Material glassMat = !string.IsNullOrEmpty(sp.GlassSlotHint) ? BuildGlassMaterial(sp) : null;
                Material secMat = !string.IsNullOrEmpty(sp.SecondaryChildHint) ? BuildSecondaryMaterial(sp) : null;

                Material[] slotMats = null;
                if (sp.SlotMats != null && sp.SlotMats.Length > 0)
                {
                    slotMats = new Material[sp.SlotMats.Length];
                    for (int i = 0; i < sp.SlotMats.Length; i++)
                    {
                        var sm = sp.SlotMats[i];
                        slotMats[i] = BuildUrpMaterial(
                            $"{MatDir}/M_{sp.PrefabName}_{sm.Suffix}.mat",
                            sp.Folder, sm.BaseTex, sm.NormalTex, sm.MetallicTex,
                            sm.FallbackColor, sm.Smoothness, transparentGlass: false);
                    }
                }

                var prefab = BuildNormalizedPrefab(sp, modelAsset, mat, glassMat, secMat, slotMats, out Vector3 finalSize);
                if (prefab != null)
                {
                    ok++;
                    sb.AppendLine($"OK {sp.PrefabName}: size={finalSize.ToString("F3")} mat={mat.name}");
                }
            }
            AssetDatabase.SaveAssets();
            sb.Insert(0, $"BlackwoodV11ModelSetup: {ok}/{Specs.Length} prefabs built\n");
            return sb.ToString();
        }

        private static Material BuildUrpMaterial(
            string matPath, string folder,
            string baseTexRel, string normalTexRel, string metalTexRel,
            Color fallbackColor, float smoothness, bool transparentGlass)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, matPath);
            }

            Texture2D baseTex = LoadTex(folder, baseTexRel, isNormal: false);
            Texture2D normTex = LoadTex(folder, normalTexRel, isNormal: true);
            Texture2D metalTex = LoadTex(folder, metalTexRel, isNormal: false);

            Color col = baseTex != null ? Color.white : fallbackColor;
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseTex);
            if (mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normTex);
                if (normTex != null) mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_MetallicGlossMap") && metalTex != null)
            {
                mat.SetTexture("_MetallicGlossMap", metalTex);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (transparentGlass)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            }

            BlackwoodMaterialUtil.Validate(mat);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static Material BuildGlassMaterial(ModelSpec sp)
        {
            string matPath = $"{MatDir}/M_{sp.PrefabName}_Glass.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (sp.GlassEmissiveIntensity > 0f)
            {
                var baseCol = sp.GlassEmissiveColor;
                mat.color = baseCol;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
                BlackwoodMaterialUtil.Emissive(mat, sp.GlassEmissiveColor * sp.GlassEmissiveIntensity);
            }
            else
            {
                var glassTint = new Color(0.78f, 0.86f, 0.90f, 0.32f);
                mat.color = glassTint;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", glassTint);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.95f);
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            }
            BlackwoodMaterialUtil.Validate(mat);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static Material BuildSecondaryMaterial(ModelSpec sp)
        {
            string matPath = $"{MatDir}/M_{sp.PrefabName}_Dial.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            Texture2D baseTex = LoadTex(sp.Folder, sp.SecondaryBaseTex, isNormal: false);
            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseTex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.65f);
            BlackwoodMaterialUtil.Validate(mat);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static Texture2D LoadTex(string folder, string relPath, bool isNormal)
        {
            if (string.IsNullOrEmpty(relPath)) return null;
            string full = $"{SrcRoot}/{folder}/{relPath}";
            if (isNormal)
            {
                var imp = AssetImporter.GetAtPath(full) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    imp.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(full);
        }

        private static GameObject BuildNormalizedPrefab(
            ModelSpec sp, GameObject modelAsset, Material urpMat, Material glassMat, Material secMat,
            Material[] slotMats, out Vector3 finalSize)
        {
            finalSize = Vector3.zero;
            var root = new GameObject(sp.PrefabName);
            try
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                if (visual == null) visual = UnityEngine.Object.Instantiate(modelAsset);
                visual.name = "Mesh";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.Euler(sp.RotationEuler);
                visual.transform.localScale = Vector3.one;

                // Ẩn/loại bỏ sub-object thừa (ví dụ mặt sàn trưng bày Material.007 của BrokenLantern)
                if (!string.IsNullOrEmpty(sp.ExcludeChildHint))
                {
                    foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.name.IndexOf(sp.ExcludeChildHint, StringComparison.OrdinalIgnoreCase) >= 0)
                            r.gameObject.SetActive(false);
                    }
                }

                foreach (var r in visual.GetComponentsInChildren<Renderer>(false))
                {
                    var origMats = r.sharedMaterials;
                    var mats = new Material[origMats.Length];
                    bool childIsGlass = glassMat != null && !string.IsNullOrEmpty(sp.GlassSlotHint) &&
                                        r.name.IndexOf(sp.GlassSlotHint, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool childIsSec = secMat != null && !string.IsNullOrEmpty(sp.SecondaryChildHint) &&
                                      r.name.IndexOf(sp.SecondaryChildHint, StringComparison.OrdinalIgnoreCase) >= 0;

                    for (int i = 0; i < mats.Length; i++)
                    {
                        string origName = origMats[i] != null ? origMats[i].name : string.Empty;
                        Material matchedSlot = null;
                        if (slotMats != null && sp.SlotMats != null)
                        {
                            for (int s = 0; s < sp.SlotMats.Length; s++)
                            {
                                string hint = sp.SlotMats[s].MatchHint;
                                if (!string.IsNullOrEmpty(hint) &&
                                    (origName.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     r.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0))
                                {
                                    matchedSlot = slotMats[s];
                                    break;
                                }
                            }
                        }

                        bool slotIsGlass = glassMat != null && !string.IsNullOrEmpty(sp.GlassSlotHint) &&
                                           origName.IndexOf(sp.GlassSlotHint, StringComparison.OrdinalIgnoreCase) >= 0;

                        if (matchedSlot != null) mats[i] = matchedSlot;
                        else if (childIsGlass || slotIsGlass) mats[i] = glassMat;
                        else if (childIsSec) mats[i] = secMat;
                        else mats[i] = urpMat;
                    }
                    r.sharedMaterials = mats;
                }

                // Đo bounding box thật trên các renderer đang bật, co về đúng kích thước mục tiêu, đặt đáy sát y = 0
                var renderers = visual.GetComponentsInChildren<Renderer>(false);
                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                    float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    float refDim = sp.ScaleByMaxDim ? maxDim : (b.size.y > 1e-4f ? b.size.y : maxDim);
                    float scale = refDim > 1e-4f ? sp.TargetSize / refDim : 1f;
                    visual.transform.localScale = Vector3.one * scale;

                    b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                    visual.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);

                    b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                    finalSize = b.size;
                }

                string prefabPath = $"{PrefabDir}/{sp.PrefabName}.prefab";
                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
