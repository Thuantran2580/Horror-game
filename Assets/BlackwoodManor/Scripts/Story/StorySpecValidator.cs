using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Blackwood.Story
{
    public readonly struct StoryCheckResult
    {
        public readonly string Category;
        public readonly string Name;
        public readonly bool Passed;
        public readonly string Detail;

        public StoryCheckResult(string category, string name, bool passed, string detail = "")
        {
            Category = category;
            Name = name;
            Passed = passed;
            Detail = detail ?? string.Empty;
        }
    }

    /// <summary>
    /// Bộ kiểm tra toàn bộ quy tắc logic kịch bản v11 (chuyển từ Tools/Story/kb7..kb11_checks.py sang C# thuần).
    /// </summary>
    public static class StorySpecValidator
    {
        private static readonly string[] IndoorZones = { "tret", "lau2", "ham" };
        private static readonly string[] OutdoorZones = { "ngoai", "suong" };
        private static readonly string[] RequiredProgressionItems = { "Đèn bão", "Can dầu", "Xà beng" };
        private static readonly string[] StaleHuntingWords =
        {
            "truy sát", "các em nhanh", "em trong khu", "em vừa bắt",
            "khu săn", "đi săn", "hóa giải", "bị em bắt", "khắc chế"
        };

        public static List<StoryCheckResult> RunAll(StorySpecAsset spec)
        {
            var results = new List<StoryCheckResult>();
            if (spec == null)
            {
                results.Add(new StoryCheckResult("Core", "StorySpecAsset != null", false, "Asset rỗng"));
                return results;
            }

            CheckCoreAndFiveElements(spec, results);
            CheckCluesRelicsCountersWishes(spec, results);
            CheckPlanSchedule(spec, results);
            CheckModesAiPlatformsPackaging(spec, results);
            CheckClosedLoopJulianCoop(spec, results);
            CheckTimelineTextProductionAccessibility(spec, results);
            CheckMonstersAndNoModelKids(spec, results);
            return results;
        }

        public static List<StoryCheckResult> RunCategory(StorySpecAsset spec, string category)
        {
            var all = RunAll(spec);
            return all.Where(r => r.Category == category).ToList();
        }

        private static void Add(List<StoryCheckResult> r, string cat, string name, bool ok, string detail = "") =>
            r.Add(new StoryCheckResult(cat, name, ok, detail));

        public static void CheckCoreAndFiveElements(StorySpecAsset s, List<StoryCheckResult> r)
        {
            const string cat = "Core";
            var children = s.children;
            var byKey = children.Where(c => c != null).ToDictionary(c => c.key, c => c);
            var els = children.Select(c => c.element).ToList();
            var zones = children.Select(c => c.zone).ToList();
            var safe = new HashSet<string>(s.safeZones);

            Add(r, cat, "Năm em mang đủ 5 hành, không trùng",
                els.OrderBy(x => x).SequenceEqual(s.sinh.OrderBy(x => x)), string.Join(", ", els));
            Add(r, cat, "Thứ tự các em đúng vòng tương sinh",
                els.SequenceEqual(s.sinh), string.Join(" -> ", els));
            Add(r, cat, "Mỗi em một khu riêng", zones.Distinct().Count() == 5, string.Join(", ", zones));
            Add(r, cat, "Không em nào ở khu an toàn", !zones.Any(safe.Contains));

            int firstDay = int.Parse(children[0].deathDate.Split('/')[0]);
            var deathDays = children.Select(c => int.Parse(c.deathDate.Split('/')[0])).ToList();
            var expectedDays = Enumerable.Range(firstDay, 5).ToList();
            Add(r, cat, "Ngày chết là 5 đêm liền theo thứ tự",
                deathDays.SequenceEqual(expectedDays), string.Join(", ", deathDays));

            bool savedOk = children.All(c => (byKey.ContainsKey(c.savedFor) || c.savedFor == "all") && c.savedFor != c.key);
            Add(r, cat, "Mỗi em chết vì cố cứu người khác", savedOk);

            var badCounter = children.Where(c => s.GetCounterTarget(c.counter.element) != c.element)
                .Select(c => c.shortName).ToList();
            Add(r, cat, "Vật gọi hồn thuộc đúng hành khắc em đó", badCounter.Count == 0, string.Join(", ", badCounter));

            Add(r, cat, "Vật gọi hồn hồi lại lúc bình minh",
                s.rules.counterRechargesAtDawn && s.rules.counterUsesPerNight >= 1);
            Add(r, cat, "Lối tắt của Toby không vào thẳng Sảnh Tế", !s.rules.tobyShortcutReachesRitualHall);
            Add(r, cat, "Số dấu ấn trên cửa Sảnh Tế bằng số em", s.rules.sealsOnRitualDoor == children.Count);
            Add(r, cat, "Ban ngày quái không săn", !s.rules.ghostsHuntByDay);

            if (s.rules.tobyShortcutReachesCell)
            {
                string hamteDesc = s.GetZoneName("hamte");
                Add(r, cat, "Mô tả hầm tế khớp lối tắt của Toby",
                    hamteDesc.Contains("xà lim") && hamteDesc.Contains("lối tắt") && hamteDesc.Contains("Sảnh Tế"),
                    hamteDesc);
            }
        }

        public static void CheckCluesRelicsCountersWishes(StorySpecAsset s, List<StoryCheckResult> r)
        {
            const string cat = "ChildrenItems";
            var children = s.children;
            var dayReach = new HashSet<string>(s.dayReachable);

            foreach (var c in children)
            {
                int starCount = c.clues.Count(cl => cl.star);
                Add(r, cat, $"{c.shortName}: 4 manh mối, đúng 2 ★", c.clues.Count == 4 && starCount == 2);

                var wrongZoneClues = c.clues.Where(cl => cl.zone != c.zone).Select(cl => cl.where).ToList();
                Add(r, cat, $"{c.shortName}: mọi manh mối nằm trong khu của em",
                    wrongZoneClues.Count == 0, string.Join("; ", wrongZoneClues));

                var nightStar = c.clues.Where(cl => cl.star && cl.nightOnly).Select(cl => cl.where).ToList();
                Add(r, cat, $"{c.shortName}: manh mối ★ đọc được cả ban ngày",
                    nightStar.Count == 0, string.Join("; ", nightStar));

                Add(r, cat, $"{c.shortName}: kỷ vật ({c.relic.name}) nằm trong khu của em", c.relic.zone == c.zone);
                if (c.relic.when == "day")
                    Add(r, cat, $"{c.shortName}: kỷ vật chỉ lấy ban ngày ở khu tới được ban ngày", dayReach.Contains(c.relic.zone));

                Add(r, cat, $"{c.shortName}: vật gọi hồn lấy ban ngày trước đêm cuối",
                    dayReach.Contains(c.counter.zone) && c.counter.zone != "hamte", s.GetZoneName(c.counter.zone));

                if (c.zone == "suong")
                    Add(r, cat, $"{c.shortName}: giải trói diễn ra ở nấc 2", c.action.Contains("nấc 2"), c.action);
            }

            var reqSet = new HashSet<string>(RequiredProgressionItems);
            var extraTierA = s.items.Where(it => it.tier == "A" && !reqSet.Contains(it.name)).Select(it => it.name).ToList();
            Add(r, cat, "Mọi đồ mở đường đều cần cho mạch chính", extraTierA.Count == 0, string.Join(", ", extraTierA));

            foreach (var it in s.items.Where(it => it.tier == "A"))
                Add(r, cat, $"Đồ mở đường \"{it.name}\" ở khu tới được ban ngày", dayReach.Contains(it.zone), it.zone);

            var itemNames = new HashSet<string>(s.items.Select(it => it.name));
            Add(r, cat, "Đèn bão + Can dầu + Xà beng đủ để xuống đường hầm",
                RequiredProgressionItems.All(itemNames.Contains));

            var targets = new List<string>();
            for (int i = 0; i < children.Count; i++)
            {
                var c = children[i];
                var nxt = children[(i + 1) % children.Count];
                targets.Add(nxt.key);
                Add(r, cat, $"{c.shortName}: vật nguyện vọng nằm trong khu của em", c.wish.zone == c.zone);
                Add(r, cat, $"{c.shortName}: nguyện vọng hướng tới {nxt.shortName}",
                    c.wish.toWhom.Contains(nxt.shortName) || c.wish.desire.Contains(nxt.shortName), c.wish.toWhom);
                Add(r, cat, $"{c.shortName}: có giấc mơ, giúp đỡ, trận cuối",
                    !string.IsNullOrEmpty(c.dream) && !string.IsNullOrEmpty(c.help) && !string.IsNullOrEmpty(c.finalAction));
            }

            var childKeysSorted = children.Select(c => c.key).OrderBy(x => x).ToList();
            Add(r, cat, "Vòng nguyện vọng khép kín 5 em",
                targets.OrderBy(x => x).SequenceEqual(childKeysSorted));
        }

        public static void CheckPlanSchedule(StorySpecAsset s, List<StoryCheckResult> r)
        {
            const string cat = "Plan";
            var keys = s.children.Select(c => c.key).ToList();
            var stage = keys.ToDictionary(k => k, _ => 1);
            bool stageOk = true;
            var details = new List<string>();

            foreach (var p in s.plan)
            {
                var gainMap = p.gains.ToDictionary(g => g.childKey, g => g.stage);
                foreach (var g in p.gains.OrderBy(x => x.stage))
                {
                    if (g.stage == 4)
                    {
                        int idx = keys.IndexOf(g.childKey);
                        string target = keys[(idx + 1) % keys.Count];
                        bool targetReady = stage[target] >= 3 || (gainMap.TryGetValue(target, out int tg) && tg >= 3);
                        if (!targetReady)
                        {
                            stageOk = false;
                            details.Add($"đêm {p.night}: {g.childKey} cần {target} ở giai đoạn 3");
                        }
                    }
                    stage[g.childKey] = Math.Max(stage[g.childKey], g.stage);
                }
            }

            Add(r, cat, "Lộ trình gợi ý hợp lệ (em nhận nguyện vọng đạt >= 3)", stageOk, string.Join("; ", details));
            Add(r, cat, "Lộ trình đưa cả 5 em tới giai đoạn 4", stage.Values.All(v => v >= 4));
            int lastPlanNight = s.plan.Count > 0 ? s.plan[s.plan.Count - 1].night : int.MaxValue;
            Add(r, cat, $"Phá lời nguyền kịp trước đêm cuối {s.days}", lastPlanNight <= s.days - 1, $"xong đêm {lastPlanNight}");
        }

        public static void CheckModesAiPlatformsPackaging(StorySpecAsset s, List<StoryCheckResult> r)
        {
            const string cat = "ModesAiPkg";
            var byMode = s.modes.ToDictionary(m => m.key, m => m);
            Add(r, cat, "[Chế độ] Có cả chơi đơn và co-op", byMode.ContainsKey("single") && byMode.ContainsKey("coop"));

            if (byMode.TryGetValue("single", out var single) && byMode.TryGetValue("coop", out var coop))
            {
                Add(r, cat, "[Chế độ] Co-op đúng 2 người, 2 nhân vật khác nhau",
                    coop.minPlayers == 2 && coop.maxPlayers == 2 &&
                    coop.characters.Count == 2 && coop.characters.Distinct().Count() == 2);
                Add(r, cat, "[Chế độ] Nhân vật co-op khớp nhân vật chơi đơn",
                    coop.characters.OrderBy(x => x).SequenceEqual(single.characters.OrderBy(x => x)));
                Add(r, cat, "[Chế độ] Co-op mất đêm chỉ khi cả hai bị giết",
                    coop.nightLostWhen.Contains("cả hai") && s.coop.deadPlayerWakesInBedSameNight);
                Add(r, cat, "[AI] Nhại giọng dùng giọng Julian làm sẵn ở chơi đơn",
                    single.mimicVoice.Contains("Julian"));
            }

            Add(r, cat, "[Chế độ] Co-op dùng chung lịch", s.coop.sharedCalendar);
            Add(r, cat, "[Chế độ] Co-op dùng chung lượt gọi hồn", s.coop.counterUsesShared);
            Add(r, cat, "[Chế độ] Không có việc bắt buộc 2 người", !s.coop.twoPersonTasksRequired);

            var modeKeys = new HashSet<string>(byMode.Keys);
            Add(r, cat, "[AI] Mọi tính năng gắn chế độ chơi hợp lệ", s.aiFeatures.All(f => f.modes.All(modeKeys.Contains)));
            Add(r, cat, "[AI] Không tính năng online bắt buộc", !s.aiFeatures.Any(f => f.kind == "online" && f.required));
            Add(r, cat, "[AI] Chơi đơn chạy offline hoàn toàn",
                s.packaging.offlineSingle && !s.aiFeatures.Any(f => f.modes.Contains("single") && f.kind == "online"));
            Add(r, cat, "[AI] Tính năng giọng đều hỏi đồng ý", s.aiFeatures.Where(f => f.voice).All(f => f.consent));
            Add(r, cat, "[AI] Giọng chỉ rời máy trong co-op",
                !s.aiFeatures.Any(f => f.voice && f.leavesDevice && !(f.modes.Count == 1 && f.modes[0] == "coop")));
            Add(r, cat, "[AI] Không gắn nhãn local cho tính năng gửi ra ngoài",
                !s.aiFeatures.Any(f => f.leavesDevice && f.kind == "local"));
            Add(r, cat, "[AI] Mọi tính năng runtime có fallback",
                s.aiFeatures.Where(f => f.kind != "dev").All(f => !string.IsNullOrEmpty(f.fallback)));
            Add(r, cat, "[AI] Bản build không chứa API key", !s.shipApiKeys);

            var mimic = s.aiFeatures.FirstOrDefault(f => f.key == "mimic");
            Add(r, cat, "[AI] Nhại giọng không sao chép giọng người thật", mimic != null && mimic.what.Contains("Không sao chép giọng"));
            Add(r, cat, "[AI] Tính năng co-op không làm trước pha co-op",
                !s.aiFeatures.Any(f => f.modes.Count == 1 && f.modes[0] == "coop" && f.phase < s.coopPhase));

            var sup = s.platforms.Where(p => p.supported).ToList();
            Add(r, cat, "[Nền tảng] Đủ điều khiển", sup.All(p => p.gamepad || p.kbm));
            var deck = s.platforms.FirstOrDefault(p => p.key == "deck");
            Add(r, cat, "[Nền tảng] Steam Deck hỗ trợ tay cầm", deck != null && deck.gamepad);
            Add(r, cat, "[Nền tảng] Chung một hệ mạng", sup.Select(p => p.net).Distinct().Count() == 1);
            Add(r, cat, "[Nền tảng] Windows ở pha đầu tiên", sup.OrderBy(p => p.phase).First().key == "win");

            var sl = s.tiers.Select(t => t.shadowLights).ToList();
            var dr = s.tiers.Select(t => t.draw).ToList();
            Add(r, cat, "[Đóng gói] Mức đồ họa tăng dần",
                sl.SequenceEqual(sl.OrderBy(x => x)) && dr.SequenceEqual(dr.OrderBy(x => x)));
            var tierNames = new HashSet<string>(s.tiers.Select(t => t.name));
            Add(r, cat, "[Đóng gói] Cấu hình tối thiểu & khuyến nghị trỏ đúng tier",
                tierNames.Contains(s.minSpec.tier) && tierNames.Contains(s.recSpec.tier));
            Add(r, cat, "[Đóng gói] Windows ưu tiên D3D11",
                s.packaging.windowsGfxOrder.Count > 0 && s.packaging.windowsGfxOrder[0] == "D3D11");
            Add(r, cat, "[Đóng gói] Đèn tầng hầm cũ trong ngân sách bóng đổ",
                s.packaging.oldBasementLightsMax <= (sl.Count > 0 ? sl.Max() : 0));
        }

        public static void CheckClosedLoopJulianCoop(StorySpecAsset s, List<StoryCheckResult> r)
        {
            const string cat = "ClosedLoop";
            Add(r, cat, "[Vòng] Lý trí chỉ gây hiệu ứng giác quan",
                !s.rules.fakeClues && !s.rules.fakeGhosts && s.rules.sanityEffects.Contains("giác quan"));

            var byMeta = s.meta.ToDictionary(m => m.key, m => m);
            var th = byMeta["thuong"];
            var am = byMeta["acmong"];
            var never = new HashSet<string>(s.neverCarried);

            Add(r, cat, "[Vòng] Thường mang ghi chú; Ác Mộng không mang gì", th.carry.Count > 0 && am.carry.Count == 0);
            Add(r, cat, "[Vòng] Mỗi thứ mang sang đều có carry_kind",
                th.carryKinds.Count == th.carry.Count && am.carryKinds.Count == am.carry.Count);
            Add(r, cat, "[Vòng] Không mang đồ vật, kỷ vật hay giai đoạn",
                !th.carryKinds.Concat(am.carryKinds).Any(never.Contains));
            Add(r, cat, "[Vòng] Ghi chú chỉ nói khu, không chỉ chỗ cụ thể",
                string.Join(" ", th.carry).ToLowerInvariant().Contains("không chỉ chỗ cụ thể"));
            Add(r, cat, "[Vòng] Ghi chú cũ thay tối đa 1 manh mối ★",
                th.noteCountsAsStar >= 0 && th.noteCountsAsStar <= 1 && am.noteCountsAsStar == 0);
            Add(r, cat, "[Vòng] Ác Mộng mở sau khi thắng và thua là thua hoàn toàn",
                am.unlock.Contains("thắng") && am.lose.Contains("thua hoàn toàn"));

            var henry = s.GetChild(s.endingToken.origin);
            Add(r, cat, "[Vòng] Vật chứng cuối game khớp vật nguyện vọng",
                henry != null && s.endingToken.item == henry.wish.item);
            Add(r, cat, "[Vòng] Ollie giữ và trao lại vật chứng",
                s.children.Count > 0 && s.children[0].key == "ollie" &&
                s.endingToken.how.Contains("Ollie") && henry != null && henry.wish.toWhom.Contains("Ollie"));
            Add(r, cat, "[Vòng] Giấc mơ bắt đầu ở lần ngủ đầu tiên",
                s.rules.dreamStarts.Contains("lần ngủ đầu tiên"));

            var tapeZones = new HashSet<string>(s.julianTapes.Select(t => t.zone));
            var childZones = new HashSet<string>(s.children.Select(c => c.zone));
            Add(r, cat, "[Julian] Mỗi khu các em có băng Julian", childZones.IsSubsetOf(tapeZones));
            Add(r, cat, "[Julian] Có băng ở Nhà Hale và hầm tế",
                tapeZones.Contains("hale") && tapeZones.Contains("hamte"));
            Add(r, cat, "[Julian] Giải thoát Julian cần đủ 5 em và đủ băng",
                s.julianFreedWhen.Contains("5 em") && s.julianFreedWhen.Contains(s.julianTapes.Count.ToString()));

            var dayReach = new HashSet<string>(s.dayReachable);
            Add(r, cat, $"[Ngày] Chuẩn bị tối đa {s.rules.dayZoneLimit} khu/ngày",
                s.planDayZones.All(d => d.zones.Count <= s.rules.dayZoneLimit));
            Add(r, cat, "[Ngày] Khu chuẩn bị đều tới được ban ngày",
                s.planDayZones.All(d => d.zones.All(dayReach.Contains)));
            var prepared = new HashSet<string>(s.planDayZones.SelectMany(d => d.zones));
            Add(r, cat, "[Ngày] Lộ trình chuẩn bị phủ đủ 5 khu các em", childZones.IsSubsetOf(prepared));

            int evelynClues = s.children.SelectMany(c => c.clues).Count(cl => cl.coopReader == "Evelyn");
            int alexClues = s.children.SelectMany(c => c.clues).Count(cl => cl.coopReader == "Alex");
            Add(r, cat, "[Co-op] Mỗi nhân vật có manh mối đêm riêng", evelynClues >= 1 && alexClues >= 1);
            Add(r, cat, "[Co-op] Không manh mối ★ nào khóa riêng 1 người",
                !s.children.SelectMany(c => c.clues).Any(cl => cl.star && !string.IsNullOrEmpty(cl.coopReader)));
            Add(r, cat, "[Co-op] Mọi manh mối đêm đều có coopReader",
                !s.children.SelectMany(c => c.clues).Any(cl => cl.nightOnly && string.IsNullOrEmpty(cl.coopReader)));

            var motifKeys = new HashSet<string>(s.motif.Select(m => m.title));
            string[] reqMotif = { "Mở đầu", "Giữa game", "Trận cuối", "Kết Siêu Thoát", "Kết thua", "Co-op" };
            Add(r, cat, "[Chủ đề] Đủ mạch Không ai bị bỏ lại", reqMotif.All(motifKeys.Contains));
        }

        public static void CheckTimelineTextProductionAccessibility(StorySpecAsset s, List<StoryCheckResult> r)
        {
            const string cat = "TimelineProd";
            var childKeys = s.children.Select(c => c.key).OrderBy(x => x).ToList();
            Add(r, cat, "[Thời gian] 5 ngày và lịch 5 ô do 5 em vẽ",
                s.days == 5 && s.calendar.boxes == s.days &&
                s.calendar.drawnBy.OrderBy(x => x).SequenceEqual(childKeys));
            int lastNight = s.plan.Count > 0 ? s.plan[s.plan.Count - 1].night : int.MaxValue;
            Add(r, cat, "[Thời gian] Lộ trình xong trước đêm cuối, còn đêm dự phòng",
                lastNight <= s.days - 1 && s.spareNight == s.days);

            var tl = s.dayTimeline.ToDictionary(x => x.period, x => x.hours);
            int dayMin = tl["Sáng"] + tl["Hoàng hôn"];
            int nightMin = tl["Chập tối"] + tl["Nửa đêm"] + tl["Gần sáng"];
            var normal = s.difficulty.First(d => d.name == "Thường");
            Add(r, cat, "[Thời gian] Nhịp ngày/đêm khớp độ khó Thường",
                dayMin == normal.dayMinutes && nightMin == normal.nightMinutes,
                $"ngày {dayMin}/{normal.dayMinutes}, đêm {nightMin}/{normal.nightMinutes}");
            Add(r, cat, "[Thời gian] Đêm dài hơn ngày ở mọi độ khó",
                s.difficulty.All(d => d.nightMinutes > d.dayMinutes));
            Add(r, cat, "[Thời gian] Thường mất giờ, Ác Mộng mất hết đêm",
                !s.rules.deathSkipsRestOfNight && s.rules.deathCostsGameHours > 0 && s.rules.nightmareDeathSkipsNight);
            Add(r, cat, "[Thời gian] Ngày 1 tính chuẩn bị và có planDayZones",
                s.rules.day1CountsAsPrep && s.planDayZones.Any(d => d.day == 1 && d.zones.Count > 0));

            var staleRx = new Regex(@"thứ (sáu|bảy)|7 ngày");
            bool hasSixSeven = s.julianTapes.Any(t => staleRx.IsMatch(t.title + " " + t.text)) ||
                               s.motif.Any(m => staleRx.IsMatch(m.title + " " + m.text));
            Add(r, cat, "[Thời gian] Không còn chữ nhắc ngày thứ 6/7", !hasSixSeven);

            var introKeys = new HashSet<string>(s.intro.Select(i => i.key));
            Add(r, cat, "[Chữ] Lời dẫn mở đầu cho Evelyn, Alex, coop",
                introKeys.Contains("Evelyn") && introKeys.Contains("Alex") && introKeys.Contains("coop"));

            var linesMap = s.kidLines.ToDictionary(k => k.key, k => k.lines);
            Add(r, cat, "[Chữ] Mỗi em đủ 5 câu theo 5 giai đoạn",
                s.kidStageNames.Count == 5 && childKeys.All(k => linesMap.ContainsKey(k) && linesMap[k].Count == 5));

            var diarySet = new HashSet<(string, string)>(
                s.peakeDiary.Select(e => (e.title.Split(' ')[0], e.zone)));
            var missDiary = s.children
                .Where(c => !diarySet.Contains((c.deathDate.Split(' ')[0], c.zone)))
                .Select(c => c.shortName).ToList();
            Add(r, cat, "[Chữ] Nhật ký bà Peake có trang đúng ngày/khu từng em",
                missDiary.Count == 0, string.Join(", ", missDiary));
            Add(r, cat, "[Chữ] Nhật ký mở đầu ở Nhà Hale và kết thúc ở hầm tế",
                s.peakeDiary.Count > 0 && s.peakeDiary[0].zone == "hale" && s.peakeDiary[s.peakeDiary.Count - 1].zone == "hamte");

            Add(r, cat, "[Chữ] Lời con quỷ đủ cám dỗ, Nhại giọng, Giấc mơ",
                new[] { "cám dỗ", "Nhại giọng", "Giấc mơ" }.All(tag => s.demonLines.Any(d => d.title.Contains(tag))));

            string sysTitles = string.Join(" ", s.systemTexts.Select(t => t.title));
            Add(r, cat, "[Chữ] Có SystemTexts cho Cảnh báo, micro, ghi câu nói",
                sysTitles.Contains("Cảnh báo") && sysTitles.Contains("micro") && sysTitles.Contains("ghi câu nói"));

            var assetZones = new HashSet<string>(s.assets.Select(a => a.zone));
            Add(r, cat, "[Sản xuất] Mỗi khu các em có danh sách asset",
                s.children.All(c => assetZones.Contains(c.zone)));
            string charAssets = string.Join(" ", s.assets.Where(a => a.zone == "nhan_vat").Select(a => a.name));
            Add(r, cat, "[Sản xuất] Asset nhân vật gồm 5 em và quỷ",
                charAssets.Contains("5 em") && charAssets.Contains("quỷ"));
            Add(r, cat, "[Sản xuất] Mọi hệ thống ghi rõ code",
                s.systems.All(sys => !string.IsNullOrEmpty(sys.codeStatus)));
            var coopSys = s.systems.FirstOrDefault(sys => sys.name == "Co-op");
            Add(r, cat, "[Sản xuất] Co-op ghi rõ cần duyệt package mạng",
                coopSys != null && coopSys.codeStatus.Contains("duyệt"));
            var metaSave = s.saveFields.FirstOrDefault(f => f.title.Contains("Ngoài ván"));
            Add(r, cat, "[Sản xuất] Dữ liệu lưu ngoài ván có ghi chú & Ác Mộng",
                metaSave != null && metaSave.text.Contains("ghi chú") && metaSave.text.Contains("Ác Mộng"));

            string achAll = string.Join(" ", s.achievements.Select(a => a.title + " " + a.text));
            Add(r, cat, "[Sản xuất] Đủ thành tựu cho 5 em và các kết",
                s.children.All(c => achAll.Contains(c.shortName)) && achAll.Contains("Siêu Thoát") && achAll.Contains("Tân Chủ Nhân"));
            Add(r, cat, "[Sản xuất] Milestone M0 là Ollie và có mốc JSON",
                s.milestones.Count > 0 && s.milestones[0].id == "M0" &&
                s.milestones[0].title.Contains("Ollie") && s.milestones.Any(m => m.criteria.Contains("JSON")));

            var saidPickups = new HashSet<string>(s.pickupLines.Select(p => p.itemName));
            var neededPickups = s.children.Select(c => c.relic.name)
                .Concat(s.children.Select(c => c.counter.name).Where(n => !n.Contains("Nước giếng")))
                .ToList();
            Add(r, cat, "[Chữ] Mỗi kỷ vật & vật gọi hồn có câu nhặt Evelyn/Alex",
                neededPickups.All(saidPickups.Contains) &&
                s.pickupLines.All(p => !string.IsNullOrEmpty(p.evelynLine) && !string.IsNullOrEmpty(p.alexLine)));

            Add(r, cat, "[Sản xuất] Test matrix phủ máy yếu, máy mạnh, Steam Deck, Co-op",
                new[] { "yếu", "mạnh", "Steam Deck", "Co-op" }.All(k => s.testMatrix.Any(t => t.title.Contains(k))));

            string accText = string.Join(" ", s.accessibility.Select(a => a.title + " " + a.text));
            Add(r, cat, "[Trợ năng] Có phụ đề, cường độ hù dọa, chơi không cần micro",
                accText.Contains("Phụ đề") && accText.Contains("hù dọa") && accText.Contains("không cần micro"));
            Add(r, cat, "[Nội dung] Không bạo lực/máu me trực tiếp lên trẻ em, có màn cảnh báo",
                !s.contentPolicy.childViolenceOnScreen && !s.contentPolicy.goreOnChildren && s.contentPolicy.warningScreen);
        }

        public static void CheckMonstersAndNoModelKids(StorySpecAsset s, List<StoryCheckResult> r)
        {
            const string cat = "V11Monsters";
            Add(r, cat, "[Quái] Có đúng 2 quái", s.monsters.Count == 2);

            var owners = new Dictionary<string, List<string>>();
            foreach (var m in s.monsters)
                foreach (var z in m.zones)
                {
                    if (!owners.TryGetValue(z, out var list)) owners[z] = list = new List<string>();
                    list.Add(m.key);
                }

            var shared = owners.Where(kv => kv.Value.Count > 1).Select(kv => kv.Key).ToList();
            Add(r, cat, "[Quái] Mỗi khu chỉ 1 quái giữ", shared.Count == 0, string.Join(", ", shared));
            var uncovered = s.children.Where(c => !owners.ContainsKey(c.zone)).Select(c => c.shortName).ToList();
            Add(r, cat, "[Quái] Khu của mỗi em đều có quái canh", uncovered.Count == 0, string.Join(", ", uncovered));
            var safe = new HashSet<string>(s.safeZones);
            Add(r, cat, "[Quái] Không quái nào săn trong khu an toàn",
                !owners.Keys.Any(safe.Contains) && !s.rules.monstersEnterHale);

            var pk = s.GetMonster("peake");
            var dm = s.GetMonster("demon");
            bool bothExist = pk != null && dm != null;
            var indoor = new HashSet<string>(IndoorZones);
            var outdoor = new HashSet<string>(OutdoorZones);
            Add(r, cat, "[Quái] Bà Peake trong nhà/hầm; Con quỷ ngoài trời/sương",
                bothExist && pk.zones.All(indoor.Contains) && dm.zones.All(outdoor.Contains));
            Add(r, cat, "[Quái] Hai lãnh thổ tách hẳn và đều có giới hạn/cách thoát",
                bothExist && s.monsters.All(m => !string.IsNullOrEmpty(m.limits) && !string.IsNullOrEmpty(m.escape)) &&
                !pk.zones.Intersect(dm.zones).Any());
            Add(r, cat, "[Quái] Mỗi quái đủ giác quan, thói quen, cách chống trả",
                s.monsters.All(m => !string.IsNullOrEmpty(m.senses) && !string.IsNullOrEmpty(m.habit) && !string.IsNullOrEmpty(m.defense)));
            Add(r, cat, "[Quái] Ban ngày 2 quái không săn", !s.rules.ghostsHuntByDay);
            Add(r, cat, "[Quái] Con quỷ là trùm cuối ở hầm tế", dm != null && dm.finalNightZone == "hamte");
            Add(r, cat, "[Quái] Bà Peake dùng lại HousekeeperAI",
                pk != null && pk.code.Contains("HousekeeperAI") && s.systems.Any(sys => sys.codeStatus.Contains("HousekeeperAI")));
            Add(r, cat, "[Quái] Bà Peake có lối được tha gắn 7 trang nhật ký",
                s.peakeFreedWhen.Contains("7 trang") && s.peakeDiary.Count == 7 && pk != null && pk.freed.Contains("gọi tên"));
            Add(r, cat, "[Quái] Mỗi em ghi đúng quái canh khu",
                s.children.All(c => owners.TryGetValue(c.zone, out var list) && list.Count > 0 && c.monster == list[0]));

            string speedStr = string.Join(" ", s.monsterSpeed.Select(sp => sp.title + " " + sp.text));
            Add(r, cat, "[Quái] Bảng tốc độ đủ +8%, −15%, +45% và speedCap = 0.45",
                speedStr.Contains("+8%") && speedStr.Contains("\u221215%") && speedStr.Contains("+45%") &&
                Math.Abs(s.rules.monsterSpeedCap - 0.45f) < 1e-4f);
            Add(r, cat, "[Quái] Chuông bạc chống quỷ chỉ dùng từ Annie giai đoạn 2",
                dm != null && dm.defense.Contains("giai đoạn 2"));

            Add(r, cat, "[Em] Các em không săn ai", !s.rules.kidsHunt);
            Add(r, cat, "[Em] Các em không có model người (đốm sáng)",
                !s.rules.kidsHave3dModel && s.children.All(c => c.look.Contains("đốm sáng")));
            var kidAsset = s.assets.FirstOrDefault(a => a.zone == "nhan_vat" && a.name.Contains("5 em"));
            Add(r, cat, "[Em] Asset không đòi model 3D trẻ em", kidAsset != null && kidAsset.name.Contains("không làm model"));
            Add(r, cat, "[Em] Giấc mơ ở góc nhìn thứ nhất của em",
                s.children.All(c => c.dream.StartsWith("(góc nhìn của em)")));
            Add(r, cat, "[Em] 5 màu đốm sáng khác nhau", s.children.Select(c => c.wisp).Distinct().Count() == 5);
            Add(r, cat, "[Em] Giai đoạn 1 không còn tên Truy sát", !s.kidStageNames.Contains("Truy sát"));
            Add(r, cat, "[Nội dung] Quái đáng sợ là người lớn; các em không có hình người",
                s.contentPolicy.scaryCharactersAreAdults && s.contentPolicy.kidsShownAs.Contains("không có hình người"));

            var staleHits = FindStaleHuntingWords(s);
            Add(r, cat, "[Chữ] Không còn từ cũ thời các em truy sát", staleHits.Count == 0, string.Join("; ", staleHits));
        }

        private static List<string> FindStaleHuntingWords(StorySpecAsset s)
        {
            var hits = new HashSet<string>();
            void Scan(string section, string val)
            {
                if (string.IsNullOrEmpty(val)) return;
                string low = val.ToLowerInvariant();
                foreach (var w in StaleHuntingWords)
                    if (low.Contains(w)) hits.Add($"{section}: {w}");
            }

            foreach (var c in s.children)
            {
                Scan("CHILDREN", c.trait); Scan("CHILDREN", c.death); Scan("CHILDREN", c.look);
                Scan("CHILDREN", c.dream); Scan("CHILDREN", c.action); Scan("CHILDREN", c.help);
                Scan("CHILDREN", c.finalAction); Scan("CHILDREN", c.appear);
                Scan("CHILDREN", c.relic.why); Scan("CHILDREN", c.counter.effect); Scan("CHILDREN", c.wish.desire); Scan("CHILDREN", c.wish.toWhom);
                foreach (var cl in c.clues) { Scan("CHILDREN", cl.where); Scan("CHILDREN", cl.reveals); }
                foreach (var ln in c.lines) Scan("KID_LINES", ln);
            }
            foreach (var p in s.plan) Scan("PLAN", p.summary);
            foreach (var t in s.dayTimeline) Scan("DAY_TIMELINE", t.period + " " + t.notes);
            foreach (var a in s.aiFeatures) { Scan("AI_FEATURES", a.name); Scan("AI_FEATURES", a.what); Scan("AI_FEATURES", a.fallback); }
            foreach (var sys in s.systems) { Scan("SYSTEMS", sys.name); Scan("SYSTEMS", sys.what); Scan("SYSTEMS", sys.codeStatus); }
            foreach (var a in s.assets) { Scan("ASSETS", a.name); Scan("ASSETS", a.purpose); }
            foreach (var tm in s.testMatrix) { Scan("TEST_MATRIX", tm.title); Scan("TEST_MATRIX", tm.text); }
            foreach (var x in s.aiInStory) { Scan("AI_IN_STORY", x.title); Scan("AI_IN_STORY", x.text); }
            foreach (var kl in s.kidLines) foreach (var ln in kl.lines) Scan("KID_LINES", ln);
            foreach (var x in s.motif) { Scan("MOTIF", x.title); Scan("MOTIF", x.text); }
            foreach (var j in s.julianTapes) { Scan("JULIAN_TAPES", j.title); Scan("JULIAN_TAPES", j.text); }
            foreach (var x in s.saveFields) { Scan("SAVE_FIELDS", x.title); Scan("SAVE_FIELDS", x.text); }
            foreach (var x in s.audio) { Scan("AUDIO", x.title); Scan("AUDIO", x.text); }
            foreach (var x in s.systemTexts) { Scan("SYSTEM_TEXTS", x.title); Scan("SYSTEM_TEXTS", x.text); }
            foreach (var x in s.achievements) { Scan("ACHIEVEMENTS", x.title); Scan("ACHIEVEMENTS", x.text); }
            foreach (var m in s.milestones) { Scan("MILESTONES", m.title); Scan("MILESTONES", m.criteria); }
            Scan("JULIAN_FREED_WHEN", s.julianFreedWhen);
            foreach (var it in s.items) { Scan("ITEMS", it.name); Scan("ITEMS", it.use); Scan("ITEMS", it.where); }
            foreach (var u in s.uiScreens) { Scan("UI_SCREENS", u.title); Scan("UI_SCREENS", u.text); }
            return hits.OrderBy(h => h).ToList();
        }
    }
}
