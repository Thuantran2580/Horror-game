using System;
using System.Collections.Generic;

namespace Blackwood.Story
{
    [Serializable]
    public class StoryStringPair
    {
        public string key;
        public string value;
    }

    [Serializable]
    public class StoryTextPair
    {
        public string title;
        public string text;
    }

    [Serializable]
    public class StoryClueDef
    {
        public string where;
        public string zone;
        public bool star;
        public bool nightOnly;
        public string reveals;
        public string coopReader;
    }

    [Serializable]
    public class StoryRelicDef
    {
        public string name;
        public string where;
        public string zone;
        public string when;
        public string why;
    }

    [Serializable]
    public class StoryCounterDef
    {
        public string name;
        public string element;
        public string where;
        public string zone;
        public string effect;
    }

    [Serializable]
    public class StoryWishDef
    {
        public string desire;
        public string item;
        public string where;
        public string zone;
        public string toWhom;
    }

    [Serializable]
    public class StoryItemDef
    {
        public string name;
        public string tier;
        public string who;
        public string use;
        public string qty;
        public string where;
        public string zone;
    }

    [Serializable]
    public class StoryMonsterDef
    {
        public string key;
        public string name;
        public string shortName;
        public List<string> zones = new List<string>();
        public string finalNightZone;
        public string territory;
        public string who;
        public string look;
        public string senses;
        public string habit;
        public string limits;
        public string defense;
        public string escape;
        public string freed;
        public string code;
    }

    [Serializable]
    public class StoryStageGain
    {
        public string childKey;
        public int stage;
    }

    [Serializable]
    public class StoryPlanNightDef
    {
        public int night;
        public string summary;
        public List<StoryStageGain> gains = new List<StoryStageGain>();
    }

    [Serializable]
    public class StoryDayZoneDef
    {
        public int day;
        public List<string> zones = new List<string>();
    }

    [Serializable]
    public class StoryRulesDef
    {
        public int counterUsesPerNight;
        public bool counterRechargesAtDawn;
        public int sealsOnRitualDoor;
        public bool tobyShortcutReachesRitualHall;
        public bool tobyShortcutReachesCell;
        public string calendarAppears;
        public bool ghostsHuntByDay;
        public bool deathSkipsRestOfNight;
        public string loseAt;
        public string sanityEffects;
        public bool fakeClues;
        public bool fakeGhosts;
        public string dreamStarts;
        public int dayZoneLimit;
        public int deathCostsGameHours;
        public bool nightmareDeathSkipsNight;
        public bool day1CountsAsPrep;
        public bool kidsHunt;
        public bool kidsHave3dModel;
        public bool monstersEnterHale;
        public float monsterSpeedCap;
        public float freedZoneSlow;
    }

    [Serializable]
    public class StoryModeDef
    {
        public string key;
        public string name;
        public int minPlayers;
        public int maxPlayers;
        public List<string> characters = new List<string>();
        public string pick;
        public string nightLostWhen;
        public string mimicVoice;
    }

    [Serializable]
    public class StoryCoopDef
    {
        public bool sharedCalendar;
        public bool deadPlayerWakesInBedSameNight;
        public bool counterUsesShared;
        public string saveOwner;
        public bool twoPersonTasksRequired;
        public float monsterSpeedBonus;
    }

    [Serializable]
    public class StoryAiFeatureDef
    {
        public string key;
        public string name;
        public List<string> modes = new List<string>();
        public string kind;
        public bool consent;
        public bool voice;
        public bool leavesDevice;
        public bool required;
        public int phase;
        public string what;
        public string fallback;
    }

    [Serializable]
    public class StoryPlatformDef
    {
        public string key;
        public string name;
        public int phase;
        public bool supported;
        public bool gamepad;
        public bool kbm;
        public string mic;
        public string gfx;
        public string net;
        public string why;
    }

    [Serializable]
    public class StoryGraphicsTierDef
    {
        public string name;
        public float scale;
        public int shadowLights;
        public string fog;
        public int draw;
        public string post;
        public int fps;
    }

    [Serializable]
    public class StoryHwSpecDef
    {
        public string os;
        public string cpu;
        public string ram;
        public string gpu;
        public string disk;
        public string tier;
        public int fps;
    }

    [Serializable]
    public class StoryPackagingDef
    {
        public string scripting;
        public List<string> windowsGfxOrder = new List<string>();
        public bool offlineSingle;
        public string coopNeeds;
        public string saveDir;
        public int oldBasementLightsMax;
        public int buildSizeTargetGb;
    }

    [Serializable]
    public class StoryTimelineDef
    {
        public string period;
        public string clockRange;
        public int hours;
        public string notes;
    }

    [Serializable]
    public class StoryDifficultyDef
    {
        public string name;
        public int dayMinutes;
        public int nightMinutes;
        public string monsterSpeedLabel;
        public string deathPenalty;
        public string nightmareCarry;
    }

    [Serializable]
    public class StoryCalendarDef
    {
        public int boxes;
        public List<string> drawnBy = new List<string>();
        public string text;
        public string lastBox;
    }

    [Serializable]
    public class StoryContentPolicyDef
    {
        public bool childViolenceOnScreen;
        public string deathsShown;
        public bool goreOnChildren;
        public string targetRating;
        public bool warningScreen;
        public string kidsShownAs;
        public bool scaryCharactersAreAdults;
    }

    [Serializable]
    public class StoryMetaModeDef
    {
        public string key;
        public string name;
        public string unlock;
        public List<string> carry = new List<string>();
        public List<string> carryKinds = new List<string>();
        public string lose;
        public int noteCountsAsStar;
        public float monsterSpeedBonus;
    }

    [Serializable]
    public class StoryEndingTokenDef
    {
        public string item;
        public string origin;
        public string how;
    }

    [Serializable]
    public class StoryVerticalSliceDef
    {
        public string child;
        public string monster;
        public List<string> measure = new List<string>();
    }

    [Serializable]
    public class StoryTaggedTextDef
    {
        public string title;
        public string zone;
        public string text;
    }

    [Serializable]
    public class StoryAssetSpecDef
    {
        public string zone;
        public string name;
        public string purpose;
        public string status;
    }

    [Serializable]
    public class StorySystemSpecDef
    {
        public string name;
        public string what;
        public string codeStatus;
    }

    [Serializable]
    public class StoryMilestoneDef
    {
        public string id;
        public string title;
        public string criteria;
    }

    [Serializable]
    public class StoryPickupLineDef
    {
        public string itemName;
        public string evelynLine;
        public string alexLine;
    }

    [Serializable]
    public class StoryRoundDef
    {
        public string round;
        public string issue;
        public string resolution;
    }

    [Serializable]
    public class StoryKeyLinesDef
    {
        public string key;
        public List<string> lines = new List<string>();
    }
}
