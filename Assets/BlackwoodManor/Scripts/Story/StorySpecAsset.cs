using System.Collections.Generic;
using UnityEngine;

namespace Blackwood.Story
{
    /// <summary>
    /// Toàn bộ thông số kịch bản Blackwood Manor v11 được nhập từ Docs/Blackwood/story_data_v11.json.
    /// </summary>
    [CreateAssetMenu(menuName = "Blackwood/Story/Story Spec v11", fileName = "BW_StorySpec_v11")]
    public class StorySpecAsset : ScriptableObject
    {
        public string schema;
        public string source;

        [Header("Ngũ Hành & Khu Vực")]
        public List<string> sinh = new List<string>();
        public List<StoryStringPair> khac = new List<StoryStringPair>();
        public List<StoryStringPair> zones = new List<StoryStringPair>();
        public List<string> safeZones = new List<string>();
        public List<string> dayReachable = new List<string>();

        [Header("Nhân Vật & Quái")]
        public List<StoryChildAsset> children = new List<StoryChildAsset>();
        public List<StoryMonsterDef> monsters = new List<StoryMonsterDef>();
        public List<StoryTextPair> monsterSpeed = new List<StoryTextPair>();
        public List<string> kidStageNames = new List<string>();
        public List<StoryStringPair> kidWispColor = new List<StoryStringPair>();

        [Header("Vật Phẩm & Lộ Trình 5 Ngày")]
        public int days = 5;
        public int spareNight = 5;
        public List<StoryItemDef> items = new List<StoryItemDef>();
        public List<StoryPlanNightDef> plan = new List<StoryPlanNightDef>();
        public List<StoryDayZoneDef> planDayZones = new List<StoryDayZoneDef>();
        public List<StoryTimelineDef> dayTimeline = new List<StoryTimelineDef>();
        public List<StoryDifficultyDef> difficulty = new List<StoryDifficultyDef>();

        [Header("Luật & Vòng Khép Kín")]
        public StoryRulesDef rules = new StoryRulesDef();
        public StoryCalendarDef calendar = new StoryCalendarDef();
        public List<StoryMetaModeDef> meta = new List<StoryMetaModeDef>();
        public List<string> neverCarried = new List<string>();
        public StoryEndingTokenDef endingToken = new StoryEndingTokenDef();
        public StoryVerticalSliceDef verticalSlice = new StoryVerticalSliceDef();
        public string julianFreedWhen;
        public string peakeFreedWhen;
        public string newMasterNext;

        [Header("Chế Độ Chơi, AI & Đóng Gói")]
        public List<StoryModeDef> modes = new List<StoryModeDef>();
        public StoryCoopDef coop = new StoryCoopDef();
        public int coopPhase = 3;
        public List<StoryAiFeatureDef> aiFeatures = new List<StoryAiFeatureDef>();
        public bool shipApiKeys;
        public List<StoryPlatformDef> platforms = new List<StoryPlatformDef>();
        public List<StoryGraphicsTierDef> tiers = new List<StoryGraphicsTierDef>();
        public StoryHwSpecDef minSpec = new StoryHwSpecDef();
        public StoryHwSpecDef recSpec = new StoryHwSpecDef();
        public StoryPackagingDef packaging = new StoryPackagingDef();

        [Header("Nội Dung Chữ & Sản Xuất")]
        public List<StoryKeyLinesDef> intro = new List<StoryKeyLinesDef>();
        public List<StoryTaggedTextDef> peakeDiary = new List<StoryTaggedTextDef>();
        public List<StoryKeyLinesDef> kidLines = new List<StoryKeyLinesDef>();
        public List<StoryTextPair> demonLines = new List<StoryTextPair>();
        public List<StoryTextPair> peakeLines = new List<StoryTextPair>();
        public List<StoryPickupLineDef> pickupLines = new List<StoryPickupLineDef>();
        public List<StoryTaggedTextDef> julianTapes = new List<StoryTaggedTextDef>();
        public List<StoryTextPair> systemTexts = new List<StoryTextPair>();
        public List<StoryAssetSpecDef> assets = new List<StoryAssetSpecDef>();
        public List<StoryTextPair> audio = new List<StoryTextPair>();
        public List<StoryTextPair> uiScreens = new List<StoryTextPair>();
        public List<StorySystemSpecDef> systems = new List<StorySystemSpecDef>();
        public List<StoryTextPair> saveFields = new List<StoryTextPair>();
        public List<StoryTextPair> achievements = new List<StoryTextPair>();
        public List<StoryTextPair> accessibility = new List<StoryTextPair>();
        public StoryContentPolicyDef contentPolicy = new StoryContentPolicyDef();
        public List<StoryMilestoneDef> milestones = new List<StoryMilestoneDef>();
        public List<StoryTextPair> aiInStory = new List<StoryTextPair>();
        public List<StoryTextPair> testMatrix = new List<StoryTextPair>();
        public List<StoryTextPair> motif = new List<StoryTextPair>();
        public List<StoryRoundDef> rounds = new List<StoryRoundDef>();

        public StoryChildAsset GetChild(string key)
        {
            for (int i = 0; i < children.Count; i++)
                if (children[i] != null && children[i].key == key)
                    return children[i];
            return null;
        }

        public StoryMonsterDef GetMonster(string key)
        {
            for (int i = 0; i < monsters.Count; i++)
                if (monsters[i] != null && monsters[i].key == key)
                    return monsters[i];
            return null;
        }

        public string GetZoneName(string zoneKey)
        {
            for (int i = 0; i < zones.Count; i++)
                if (zones[i] != null && zones[i].key == zoneKey)
                    return zones[i].value;
            return zoneKey;
        }

        public string GetCounterTarget(string counterElement)
        {
            for (int i = 0; i < khac.Count; i++)
                if (khac[i] != null && khac[i].key == counterElement)
                    return khac[i].value;
            return null;
        }

        public StorySpecAsset CloneInMemory()
        {
            var clone = CreateInstance<StorySpecAsset>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(this), clone);
            clone.name = name;
            clone.children = new List<StoryChildAsset>(children.Count);
            for (int i = 0; i < children.Count; i++)
                clone.children.Add(children[i] != null ? children[i].CloneInMemory() : null);
            return clone;
        }
    }
}
