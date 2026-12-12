using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Blackwood.Story;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Công cụ Editor đọc Docs/Blackwood/story_data_v11.json tạo ScriptableObject (mốc M0b).
    /// Chạy lại an toàn (idempotent, giữ nguyên GUID của asset).
    /// </summary>
    public static class BlackwoodStoryImporter
    {
        public const string DefaultJsonPath = "Docs/Blackwood/story_data_v11.json";
        public const string StoryDataDir = BlackwoodDataBuilder.DataDir + "/Story";
        public const string ChildrenDataDir = StoryDataDir + "/Children";
        public const string DefaultSpecAssetPath = StoryDataDir + "/BW_StorySpec_v11.asset";

        [MenuItem("Blackwood/Build/0. Import Story Spec (v11 JSON)")]
        public static void ImportMenu()
        {
            var spec = ImportFromJson();
            var checks = StorySpecValidator.RunAll(spec);
            int passed = checks.Count(c => c.Passed);
            Debug.Log($"BlackwoodStoryImporter: Đã nhập {DefaultJsonPath} -> {DefaultSpecAssetPath} ({passed}/{checks.Count} kiểm tra đạt).");
            foreach (var c in checks.Where(c => !c.Passed))
                Debug.LogError($"[StorySpec] LỖI {c.Name}: {c.Detail}");
        }

        public static StorySpecAsset ImportFromJson(
            string jsonPath = DefaultJsonPath,
            string outputAssetPath = DefaultSpecAssetPath)
        {
            string fullJson = Path.GetFullPath(jsonPath);
            if (!File.Exists(fullJson))
                throw new FileNotFoundException("Không thấy file kịch bản JSON: " + fullJson);

            BlackwoodDataBuilder.EnsureFolder(StoryDataDir);
            BlackwoodDataBuilder.EnsureFolder(ChildrenDataDir);

            string json = File.ReadAllText(fullJson, System.Text.Encoding.UTF8);
            var spec = BlackwoodDataBuilder.LoadOrCreate<StorySpecAsset>(outputAssetPath);

            ParseJsonIntoAsset(json, spec, key =>
            {
                var child = BlackwoodDataBuilder.LoadOrCreate<StoryChildAsset>($"{ChildrenDataDir}/Child_{key}.asset");
                return child;
            });

            EditorUtility.SetDirty(spec);
            foreach (var c in spec.children)
                if (c != null) EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            return spec;
        }

        public static void ParseJsonIntoAsset(
            string json,
            StorySpecAsset s,
            Func<string, StoryChildAsset> childResolver)
        {
            var root = JObject.Parse(json);

            s.schema = Str(root["schema"]);
            s.source = Str(root["source"]);
            s.days = Int(root["DAYS"]);
            s.spareNight = Int(root["SPARE_NIGHT"]);
            s.coopPhase = Int(root["COOP_PHASE"]);
            s.shipApiKeys = Bool(root["SHIP_API_KEYS"]);
            s.julianFreedWhen = Str(root["JULIAN_FREED_WHEN"]);
            s.peakeFreedWhen = Str(root["PEAKE_FREED_WHEN"]);
            s.newMasterNext = Str(root["NEW_MASTER_NEXT"]);

            s.sinh = StrList(root["SINH"]);
            s.khac = PairList(root["KHAC"]);
            s.zones = PairList(root["ZONES"]);
            s.safeZones = StrList(root["SAFE_ZONES"]);
            s.dayReachable = StrList(root["DAY_REACHABLE"]);
            s.neverCarried = StrList(root["NEVER_CARRIED"]);
            s.kidStageNames = StrList(root["KID_STAGE_NAMES"]);
            s.kidWispColor = PairList(root["KID_WISP_COLOR"]);

            ParseKidLines(root["KID_LINES"], s.kidLines);
            var linesByKey = s.kidLines.ToDictionary(k => k.key, k => k.lines);
            ParseChildren(root["CHILDREN"] as JArray, s, childResolver, linesByKey);
            ParseMonsters(root["MONSTERS"] as JArray, s);
            ParseItems(root["ITEMS"] as JArray, s);
            ParsePlan(root["PLAN"] as JArray, s);
            ParsePlanDayZones(root["PLAN_DAY_ZONES"] as JObject, s);
            ParseRules(root["RULES"] as JObject, s.rules);
            ParseCalendar(root["CALENDAR"] as JObject, s.calendar);
            ParseModes(root["MODES"] as JObject, s.modes);
            ParseCoop(root["COOP"] as JObject, s.coop);
            ParseAiFeatures(root["AI_FEATURES"] as JArray, s.aiFeatures);
            ParsePlatforms(root["PLATFORMS"] as JArray, s.platforms);
            ParseTiers(root["TIERS"] as JArray, s.tiers);
            ParseHwSpec(root["MIN_SPEC"] as JObject, s.minSpec);
            ParseHwSpec(root["REC_SPEC"] as JObject, s.recSpec);
            ParsePackaging(root["PACKAGING"] as JObject, s.packaging);
            ParseTimeline(root["DAY_TIMELINE"] as JArray, s.dayTimeline);
            ParseDifficulty(root["DIFFICULTY"] as JArray, s.difficulty);
            ParseMeta(root["META"] as JObject, s.meta);
            ParseEndingToken(root["ENDING_TOKEN"] as JObject, s.endingToken);
            ParseVerticalSlice(root["VERTICAL_SLICE"] as JObject, s.verticalSlice);
            ParseContentPolicy(root["CONTENT_POLICY"] as JObject, s.contentPolicy);

            ParseKidLines(root["INTRO"], s.intro);
            s.peakeDiary = TaggedTextList(root["PEAKE_DIARY"] as JArray);
            s.julianTapes = TaggedTextList(root["JULIAN_TAPES"] as JArray);
            s.demonLines = TextPairList(root["DEMON_LINES"] as JArray);
            s.peakeLines = TextPairList(root["PEAKE_LINES"] as JArray);
            s.systemTexts = TextPairList(root["SYSTEM_TEXTS"] as JArray);
            s.audio = TextPairList(root["AUDIO"] as JArray);
            s.uiScreens = TextPairList(root["UI_SCREENS"] as JArray);
            s.saveFields = TextPairList(root["SAVE_FIELDS"] as JArray);
            s.achievements = TextPairList(root["ACHIEVEMENTS"] as JArray);
            s.accessibility = TextPairList(root["ACCESSIBILITY"] as JArray);
            s.aiInStory = TextPairList(root["AI_IN_STORY"] as JArray);
            s.testMatrix = TextPairList(root["TEST_MATRIX"] as JArray);
            s.motif = TextPairList(root["MOTIF"] as JArray);
            s.monsterSpeed = TextPairList(root["MONSTER_SPEED"] as JArray);

            s.assets = ParseAssets(root["ASSETS"] as JArray);
            s.systems = ParseSystems(root["SYSTEMS"] as JArray);
            s.milestones = ParseMilestones(root["MILESTONES"] as JArray);
            s.pickupLines = ParsePickupLines(root["PICKUP_LINES"] as JArray);
            s.rounds = ParseRounds(root["ROUNDS"] as JArray);
        }

        private static void ParseChildren(
            JArray arr,
            StorySpecAsset s,
            Func<string, StoryChildAsset> resolver,
            Dictionary<string, List<string>> linesByKey)
        {
            s.children.Clear();
            if (arr == null) return;
            foreach (var tok in arr.OfType<JObject>())
            {
                string key = Str(tok["key"]);
                var c = resolver(key);
                c.key = key;
                c.fullName = Str(tok["name"]);
                c.shortName = Str(tok["short"]);
                c.element = Str(tok["el"]);
                c.zone = Str(tok["zone"]);
                c.age = Int(tok["age"]);
                c.trait = Str(tok["trait"]);
                c.deathDate = Str(tok["death_date"]);
                c.death = Str(tok["death"]);
                c.savedFor = Str(tok["saved_for"]);
                c.look = Str(tok["look"]);
                c.dream = Str(tok["dream"]);
                c.action = Str(tok["action"]);
                c.help = Str(tok["help"]);
                c.finalAction = Str(tok["final"]);
                c.appear = Str(tok["appear"]);
                c.wisp = Str(tok["wisp"]);
                c.monster = Str(tok["monster"]);

                c.clues = new List<StoryClueDef>();
                if (tok["clues"] is JArray clArr)
                {
                    foreach (var cl in clArr.OfType<JObject>())
                    {
                        c.clues.Add(new StoryClueDef
                        {
                            where = Str(cl["where"]),
                            zone = Str(cl["zone"]),
                            star = Bool(cl["star"]),
                            nightOnly = Bool(cl["night_only"]),
                            reveals = Str(cl["reveals"]),
                            coopReader = Str(cl["coop_reader"]),
                        });
                    }
                }

                var rel = tok["relic"] as JArray;
                c.relic = new StoryRelicDef
                {
                    name = ArrStr(rel, 0),
                    where = ArrStr(rel, 1),
                    zone = ArrStr(rel, 2),
                    when = ArrStr(rel, 3),
                    why = ArrStr(rel, 4),
                };

                var cnt = tok["counter"] as JArray;
                c.counter = new StoryCounterDef
                {
                    name = ArrStr(cnt, 0),
                    element = ArrStr(cnt, 1),
                    where = ArrStr(cnt, 2),
                    zone = ArrStr(cnt, 3),
                    effect = ArrStr(cnt, 4),
                };

                var wsh = tok["wish"] as JArray;
                c.wish = new StoryWishDef
                {
                    desire = ArrStr(wsh, 0),
                    item = ArrStr(wsh, 1),
                    where = ArrStr(wsh, 2),
                    zone = ArrStr(wsh, 3),
                    toWhom = ArrStr(wsh, 4),
                };

                c.lines = linesByKey.TryGetValue(key, out var ln) ? new List<string>(ln) : new List<string>();
                s.children.Add(c);
            }
        }

        private static void ParseMonsters(JArray arr, StorySpecAsset s)
        {
            s.monsters.Clear();
            if (arr == null) return;
            foreach (var tok in arr.OfType<JObject>())
            {
                s.monsters.Add(new StoryMonsterDef
                {
                    key = Str(tok["key"]),
                    name = Str(tok["name"]),
                    shortName = Str(tok["short"]),
                    zones = StrList(tok["zones"]),
                    finalNightZone = Str(tok["final_night_zone"]),
                    territory = Str(tok["territory"]),
                    who = Str(tok["who"]),
                    look = Str(tok["look"]),
                    senses = Str(tok["senses"]),
                    habit = Str(tok["habit"]),
                    limits = Str(tok["limits"]),
                    defense = Str(tok["defense"]),
                    escape = Str(tok["escape"]),
                    freed = Str(tok["freed"]),
                    code = Str(tok["code"]),
                });
            }
        }

        private static void ParseItems(JArray arr, StorySpecAsset s)
        {
            s.items.Clear();
            if (arr == null) return;
            foreach (var row in arr.OfType<JArray>())
            {
                s.items.Add(new StoryItemDef
                {
                    name = ArrStr(row, 0),
                    tier = ArrStr(row, 1),
                    who = ArrStr(row, 2),
                    use = ArrStr(row, 3),
                    qty = ArrStr(row, 4),
                    where = ArrStr(row, 5),
                    zone = ArrStr(row, 6),
                });
            }
        }

        private static void ParsePlan(JArray arr, StorySpecAsset s)
        {
            s.plan.Clear();
            if (arr == null) return;
            foreach (var row in arr.OfType<JArray>())
            {
                var p = new StoryPlanNightDef
                {
                    night = Int(row[0]),
                    summary = ArrStr(row, 1),
                };
                if (row.Count > 2 && row[2] is JObject gainsObj)
                {
                    foreach (var prop in gainsObj.Properties())
                        p.gains.Add(new StoryStageGain { childKey = prop.Name, stage = Int(prop.Value) });
                }
                s.plan.Add(p);
            }
        }

        private static void ParsePlanDayZones(JObject obj, StorySpecAsset s)
        {
            s.planDayZones.Clear();
            if (obj == null) return;
            foreach (var prop in obj.Properties())
            {
                s.planDayZones.Add(new StoryDayZoneDef
                {
                    day = int.TryParse(prop.Name, out int d) ? d : 0,
                    zones = StrList(prop.Value),
                });
            }
        }

        private static void ParseRules(JObject obj, StoryRulesDef r)
        {
            if (obj == null) return;
            r.counterUsesPerNight = Int(obj["counter_uses_per_night"]);
            r.counterRechargesAtDawn = Bool(obj["counter_recharges_at_dawn"]);
            r.sealsOnRitualDoor = Int(obj["seals_on_ritual_door"]);
            r.tobyShortcutReachesRitualHall = Bool(obj["toby_shortcut_reaches_ritual_hall"]);
            r.tobyShortcutReachesCell = Bool(obj["toby_shortcut_reaches_cell"]);
            r.calendarAppears = Str(obj["calendar_appears"]);
            r.ghostsHuntByDay = Bool(obj["ghosts_hunt_by_day"]);
            r.deathSkipsRestOfNight = Bool(obj["death_skips_rest_of_night"]);
            r.loseAt = Str(obj["lose_at"]);
            r.sanityEffects = Str(obj["sanity_effects"]);
            r.fakeClues = Bool(obj["fake_clues"]);
            r.fakeGhosts = Bool(obj["fake_ghosts"]);
            r.dreamStarts = Str(obj["dream_starts"]);
            r.dayZoneLimit = Int(obj["day_zone_limit"]);
            r.deathCostsGameHours = Int(obj["death_costs_game_hours"]);
            r.nightmareDeathSkipsNight = Bool(obj["nightmare_death_skips_night"]);
            r.day1CountsAsPrep = Bool(obj["day1_counts_as_prep"]);
            r.kidsHunt = Bool(obj["kids_hunt"]);
            r.kidsHave3dModel = Bool(obj["kids_have_3d_model"]);
            r.monstersEnterHale = Bool(obj["monsters_enter_hale"]);
            r.monsterSpeedCap = Float(obj["monster_speed_cap"]);
            r.freedZoneSlow = Float(obj["freed_zone_slow"]);
        }

        private static void ParseCalendar(JObject obj, StoryCalendarDef c)
        {
            if (obj == null) return;
            c.boxes = Int(obj["boxes"]);
            c.drawnBy = StrList(obj["drawn_by"]);
            c.text = Str(obj["text"]);
            c.lastBox = Str(obj["last_box"]);
        }

        private static void ParseModes(JObject obj, List<StoryModeDef> dst)
        {
            dst.Clear();
            if (obj == null) return;
            foreach (var prop in obj.Properties())
            {
                if (!(prop.Value is JObject m)) continue;
                var pl = m["players"] as JArray;
                dst.Add(new StoryModeDef
                {
                    key = prop.Name,
                    name = Str(m["name"]),
                    minPlayers = pl != null && pl.Count > 0 ? Int(pl[0]) : 0,
                    maxPlayers = pl != null && pl.Count > 1 ? Int(pl[1]) : 0,
                    characters = StrList(m["characters"]),
                    pick = Str(m["pick"]),
                    nightLostWhen = Str(m["night_lost_when"]),
                    mimicVoice = Str(m["mimic_voice"]),
                });
            }
        }

        private static void ParseCoop(JObject obj, StoryCoopDef c)
        {
            if (obj == null) return;
            c.sharedCalendar = Bool(obj["shared_calendar"]);
            c.deadPlayerWakesInBedSameNight = Bool(obj["dead_player_wakes_in_bed_same_night"]);
            c.counterUsesShared = Bool(obj["counter_uses_shared"]);
            c.saveOwner = Str(obj["save_owner"]);
            c.twoPersonTasksRequired = Bool(obj["two_person_tasks_required"]);
            c.monsterSpeedBonus = Float(obj["monster_speed_bonus"]);
        }

        private static void ParseAiFeatures(JArray arr, List<StoryAiFeatureDef> dst)
        {
            dst.Clear();
            if (arr == null) return;
            foreach (var tok in arr.OfType<JObject>())
            {
                dst.Add(new StoryAiFeatureDef
                {
                    key = Str(tok["key"]),
                    name = Str(tok["name"]),
                    modes = StrList(tok["modes"]),
                    kind = Str(tok["kind"]),
                    consent = Bool(tok["consent"]),
                    voice = Bool(tok["voice"]),
                    leavesDevice = Bool(tok["leaves_device"]),
                    required = Bool(tok["required"]),
                    phase = Int(tok["phase"]),
                    what = Str(tok["what"]),
                    fallback = Str(tok["fallback"]),
                });
            }
        }

        private static void ParsePlatforms(JArray arr, List<StoryPlatformDef> dst)
        {
            dst.Clear();
            if (arr == null) return;
            foreach (var tok in arr.OfType<JObject>())
            {
                dst.Add(new StoryPlatformDef
                {
                    key = Str(tok["key"]),
                    name = Str(tok["name"]),
                    phase = Int(tok["phase"]),
                    supported = Bool(tok["supported"]),
                    gamepad = Bool(tok["gamepad"]),
                    kbm = Bool(tok["kbm"]),
                    mic = Str(tok["mic"]),
                    gfx = Str(tok["gfx"]),
                    net = Str(tok["net"]),
                    why = Str(tok["why"]),
                });
            }
        }

        private static void ParseTiers(JArray arr, List<StoryGraphicsTierDef> dst)
        {
            dst.Clear();
            if (arr == null) return;
            foreach (var tok in arr.OfType<JObject>())
            {
                dst.Add(new StoryGraphicsTierDef
                {
                    name = Str(tok["name"]),
                    scale = Float(tok["scale"]),
                    shadowLights = Int(tok["shadow_lights"]),
                    fog = Str(tok["fog"]),
                    draw = Int(tok["draw"]),
                    post = Str(tok["post"]),
                    fps = Int(tok["fps"]),
                });
            }
        }

        private static void ParseHwSpec(JObject obj, StoryHwSpecDef spec)
        {
            if (obj == null) return;
            spec.os = Str(obj["os"]);
            spec.cpu = Str(obj["cpu"]);
            spec.ram = Str(obj["ram"]);
            spec.gpu = Str(obj["gpu"]);
            spec.disk = Str(obj["disk"]);
            spec.tier = Str(obj["tier"]);
            spec.fps = Int(obj["fps"]);
        }

        private static void ParsePackaging(JObject obj, StoryPackagingDef p)
        {
            if (obj == null) return;
            p.scripting = Str(obj["scripting"]);
            p.windowsGfxOrder = StrList(obj["windows_gfx_order"]);
            p.offlineSingle = Bool(obj["offline_single"]);
            p.coopNeeds = Str(obj["coop_needs"]);
            p.saveDir = Str(obj["save_dir"]);
            p.oldBasementLightsMax = Int(obj["old_basement_lights_max"]);
            p.buildSizeTargetGb = Int(obj["build_size_target_gb"]);
        }

        private static void ParseTimeline(JArray arr, List<StoryTimelineDef> dst)
        {
            dst.Clear();
            if (arr == null) return;
            foreach (var row in arr.OfType<JArray>())
            {
                dst.Add(new StoryTimelineDef
                {
                    period = ArrStr(row, 0),
                    clockRange = ArrStr(row, 1),
                    hours = row.Count > 2 ? Int(row[2]) : 0,
                    notes = ArrStr(row, 3),
                });
            }
        }

        private static void ParseDifficulty(JArray arr, List<StoryDifficultyDef> dst)
        {
            dst.Clear();
            if (arr == null) return;
            foreach (var row in arr.OfType<JArray>())
            {
                dst.Add(new StoryDifficultyDef
                {
                    name = ArrStr(row, 0),
                    dayMinutes = row.Count > 1 ? Int(row[1]) : 0,
                    nightMinutes = row.Count > 2 ? Int(row[2]) : 0,
                    monsterSpeedLabel = ArrStr(row, 3),
                    deathPenalty = ArrStr(row, 4),
                    nightmareCarry = ArrStr(row, 5),
                });
            }
        }

        private static void ParseMeta(JObject obj, List<StoryMetaModeDef> dst)
        {
            dst.Clear();
            if (obj == null) return;
            foreach (var prop in obj.Properties())
            {
                if (!(prop.Value is JObject m)) continue;
                dst.Add(new StoryMetaModeDef
                {
                    key = prop.Name,
                    name = Str(m["name"]),
                    unlock = Str(m["unlock"]),
                    carry = StrList(m["carry"]),
                    carryKinds = StrList(m["carry_kinds"]),
                    lose = Str(m["lose"]),
                    noteCountsAsStar = Int(m["note_counts_as_star"]),
                    monsterSpeedBonus = Float(m["monster_speed_bonus"]),
                });
            }
        }

        private static void ParseEndingToken(JObject obj, StoryEndingTokenDef e)
        {
            if (obj == null) return;
            e.item = Str(obj["item"]);
            e.origin = Str(obj["origin"]);
            e.how = Str(obj["how"]);
        }

        private static void ParseVerticalSlice(JObject obj, StoryVerticalSliceDef v)
        {
            if (obj == null) return;
            v.child = Str(obj["child"]);
            v.monster = Str(obj["monster"]);
            v.measure = StrList(obj["measure"]);
        }

        private static void ParseContentPolicy(JObject obj, StoryContentPolicyDef p)
        {
            if (obj == null) return;
            p.childViolenceOnScreen = Bool(obj["child_violence_on_screen"]);
            p.deathsShown = Str(obj["deaths_shown"]);
            p.goreOnChildren = Bool(obj["gore_on_children"]);
            p.targetRating = Str(obj["target_rating"]);
            p.warningScreen = Bool(obj["warning_screen"]);
            p.kidsShownAs = Str(obj["kids_shown_as"]);
            p.scaryCharactersAreAdults = Bool(obj["scary_characters_are_adults"]);
        }

        private static void ParseKidLines(JToken tok, List<StoryKeyLinesDef> dst)
        {
            dst.Clear();
            if (!(tok is JObject obj)) return;
            foreach (var prop in obj.Properties())
                dst.Add(new StoryKeyLinesDef { key = prop.Name, lines = StrList(prop.Value) });
        }

        private static List<StoryAssetSpecDef> ParseAssets(JArray arr)
        {
            var dst = new List<StoryAssetSpecDef>();
            if (arr == null) return dst;
            foreach (var row in arr.OfType<JArray>())
                dst.Add(new StoryAssetSpecDef { zone = ArrStr(row, 0), name = ArrStr(row, 1), purpose = ArrStr(row, 2), status = ArrStr(row, 3) });
            return dst;
        }

        private static List<StorySystemSpecDef> ParseSystems(JArray arr)
        {
            var dst = new List<StorySystemSpecDef>();
            if (arr == null) return dst;
            foreach (var row in arr.OfType<JArray>())
                dst.Add(new StorySystemSpecDef { name = ArrStr(row, 0), what = ArrStr(row, 1), codeStatus = ArrStr(row, 2) });
            return dst;
        }

        private static List<StoryMilestoneDef> ParseMilestones(JArray arr)
        {
            var dst = new List<StoryMilestoneDef>();
            if (arr == null) return dst;
            foreach (var row in arr.OfType<JArray>())
                dst.Add(new StoryMilestoneDef { id = ArrStr(row, 0), title = ArrStr(row, 1), criteria = ArrStr(row, 2) });
            return dst;
        }

        private static List<StoryPickupLineDef> ParsePickupLines(JArray arr)
        {
            var dst = new List<StoryPickupLineDef>();
            if (arr == null) return dst;
            foreach (var row in arr.OfType<JArray>())
                dst.Add(new StoryPickupLineDef { itemName = ArrStr(row, 0), evelynLine = ArrStr(row, 1), alexLine = ArrStr(row, 2) });
            return dst;
        }

        private static List<StoryRoundDef> ParseRounds(JArray arr)
        {
            var dst = new List<StoryRoundDef>();
            if (arr == null) return dst;
            foreach (var row in arr.OfType<JArray>())
                dst.Add(new StoryRoundDef { round = ArrStr(row, 0), issue = ArrStr(row, 1), resolution = ArrStr(row, 2) });
            return dst;
        }

        private static List<StoryTaggedTextDef> TaggedTextList(JArray arr)
        {
            var dst = new List<StoryTaggedTextDef>();
            if (arr == null) return dst;
            foreach (var row in arr.OfType<JArray>())
                dst.Add(new StoryTaggedTextDef { title = ArrStr(row, 0), zone = ArrStr(row, 1), text = ArrStr(row, 2) });
            return dst;
        }

        private static List<StoryTextPair> TextPairList(JArray arr)
        {
            var dst = new List<StoryTextPair>();
            if (arr == null) return dst;
            foreach (var row in arr.OfType<JArray>())
                dst.Add(new StoryTextPair { title = ArrStr(row, 0), text = ArrStr(row, 1) });
            return dst;
        }

        private static List<StoryStringPair> PairList(JToken tok)
        {
            var dst = new List<StoryStringPair>();
            if (!(tok is JObject obj)) return dst;
            foreach (var prop in obj.Properties())
                dst.Add(new StoryStringPair { key = prop.Name, value = Str(prop.Value) });
            return dst;
        }

        private static List<string> StrList(JToken tok)
        {
            var dst = new List<string>();
            if (!(tok is JArray arr)) return dst;
            foreach (var x in arr) dst.Add(Str(x));
            return dst;
        }

        private static string ArrStr(JArray arr, int idx) =>
            arr != null && idx >= 0 && idx < arr.Count ? Str(arr[idx]) : string.Empty;

        private static string Str(JToken tok) =>
            tok == null || tok.Type == JTokenType.Null ? string.Empty : tok.ToString();

        private static int Int(JToken tok) =>
            tok == null || tok.Type == JTokenType.Null ? 0 : tok.Value<int>();

        private static float Float(JToken tok) =>
            tok == null || tok.Type == JTokenType.Null ? 0f : tok.Value<float>();

        private static bool Bool(JToken tok) =>
            tok != null && tok.Type != JTokenType.Null && tok.Value<bool>();
    }
}
