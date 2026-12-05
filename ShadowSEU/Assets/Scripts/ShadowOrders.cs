using System.Text.RegularExpressions;
using UnityEngine;

namespace ShadowSEU
{
    internal static class ShadowOrders
    {
        private static readonly Regex PolitePrefix = new Regex(
            @"^(?:我想让你|我让你|我叫你|你能不能|你可以|你能|能不能|可不可以|能帮我|可以|麻烦你|麻烦|请你|请|帮我|替我|你)+");
        private static readonly Regex GoOnStage = new Regex(@"^(?:走上|上)(?:大礼堂的?|礼堂的?)?(?:舞台|台)(?:去)?");
        private static readonly Regex StageTarget = new Regex(@"^(?:(?:大礼堂|礼堂)的?)?(?:舞台(?:上面|上|中央|中间)?|台上|台面)$");
        private static readonly Regex Motion = new Regex(@"^(?<action>前往|过去|走去|走到|到|去|查看|看看|看一看|检查|观察|探查)(?<target>.+)$");
        private static readonly Regex InspectionTail = new Regex(@"(?:那边|那里|那儿|这边|这里|这儿)?(?:看一看|看看|看一下|查看|观察|检查|探查)(?:一下)?$");
        private static readonly Regex CommandStart = new Regex(@"^(?:去|走|跑去|沿|从|绕|前往|到|上台|上楼|下楼|查看|看看|看一看|看下|检查|观察|探查|回来|回到|跟上|跟我|跟随|停下|原地|等我|在.+等|帮我|替我|把|打开|关上|拿|捡|巡)");
        private const string Clarify = "这个位置我认不出来，还没出发。可以说“去大礼堂入口看看”，也可以对准目标按 X。";

        private readonly struct Landmark
        {
            internal readonly string Name;
            internal readonly string[] Aliases;
            internal readonly Vector3 Stand, Face;

            internal Landmark(string name, Vector3 stand, Vector3 face, params string[] aliases)
            { Name = name; Stand = stand; Face = face; Aliases = aliases; }
        }

        private static readonly Landmark[] Landmarks = {
            new Landmark("南大门", new Vector3(SummerCampus.AxisX, .07f, SummerCampus.GateZ - 7f),
                Vector3.forward, "南大门", "南门", "学校正门", "校门", "校园南门"),
            new Landmark("中央大道", SummerCampus.AvenueStart, Vector3.forward, "中央大道", "大道", "林荫道"),
            new Landmark("涌泉池边", new Vector3(SummerCampus.AxisX, .08f, SummerCampus.PoolZ - 19f),
                Vector3.forward, "涌泉池", "涌泉池边", "喷泉", "喷泉边", "喷泉池", "环岛"),
            new Landmark("中大院百年鼎", new Vector3(48.6f, .12f, -192.5f), Vector3.right,
                "中大院鼎区", "鼎区", "四块草坪", "大鼎", "百年鼎", "铜鼎"),
            new Landmark("前工院南楼门前", new Vector3(123.5f, .06f, -214.5f),
                Vector3.forward, "前工院", "前工院门口", "前工院南楼", "樱花教室", "前工院南楼门前"),
            new Landmark("中山院北门前", new Vector3(56.2f, .11f, -234f), Vector3.back, "中山院", "中山院门口", "中山院北门"),
            new Landmark("东南院北门前", new Vector3(121.3f, .08f, -237f), Vector3.back, "东南院", "东南院门口", "东南院北门"),
            new Landmark("逸夫建筑馆南侧", new Vector3(123f, .07f, -128f), Vector3.forward, "逸夫建筑馆", "逸夫馆")
        };

        private static string Prepare(string message)
        {
            string text = Regex.Replace(message, @"\s+", "");
            text = Regex.Replace(text, "^(?:我想让|我让|让)?影子[，,、]?(?:同学)?", "");
            text = PolitePrefix.Replace(text, "").TrimEnd('。', '！', '!', '？', '?', '～', '~');
            return Regex.Replace(text.TrimStart('，', ',', '、'), "^(?:先|自己|独自|单独)+", "");
        }

        internal static bool MightBeOrder(string message)
        {
            string text = Prepare(message);
            if (Regex.IsMatch(text, "^(?:不要|不许|别|如果|假如|假设|我)") ||
                Regex.IsMatch(text, "怎么(?:走|去|上|到)|(?:如何|怎样)(?:前往|到达|去|走)|(?:在|是)哪(?:里|儿|边)?[吗呢]?$")) return false;
            return CommandStart.IsMatch(text);
        }

        internal static bool TryExecute(string message, ShadowCompanion companion, Ray aim, out string reply, CampusVisits visits = null,
            bool clarifyUnknown = true)
        {
            reply = null;
            string text = Prepare(message);
            text = Regex.Replace(text, "(?:好不好|行不行|可以吗|行吗|好吗|吧|吗)$", "");
            text = Regex.Replace(text, "[，,、]?(?:然后|再|之后)回来(?:告诉我|汇报|跟我说)(?:一下)?$", "");
            if (Regex.IsMatch(text, "^(?:先)?(?:原地等我|原地等待|在这等我|在这里等|原地等|等我一下|等等我|等我|等一下|停在这里|停下|别走|暂停)$"))
            {
                reply = companion.WaitHere();
                return true;
            }
            if (Regex.IsMatch(text, "^(?:先)?(?:回来|回来找我|到我身边来|回我身边|回到我身边|跟上我|跟着我|跟我走|过来|回到我这里|取消(?:指令|查看|行动)?)$"))
            {
                reply = companion.FollowPlayer();
                return true;
            }

            // Leave information requests such as “去南门怎么走” in the conversation.
            if (Regex.IsMatch(text, "怎么|如何|为什么|要多久|有多远|在哪|有没有|能看到什么")) return false;
            text = GoOnStage.Replace(text, "去舞台上");
            text = Regex.Replace(text, "^(?:(?:过去|去)?(?:看一看|看下|看一下|看看|查看|观察|检查|探查)|去看)(?:一下)?", "查看");
            var command = Motion.Match(text);
            if (!command.Success) return false;
            string action = command.Groups["action"].Value;
            string target = command.Groups["target"].Value;
            bool inspect = action == "查看" || InspectionTail.IsMatch(target);
            if (Regex.IsMatch(target, "^(?:那儿|那里|那边|这儿|这里|这边|那块地方|那个位置|我指的地方|我指的位置)(?:看看|看一看|看一下|查看|一下)?$"))
            {
                reply = companion.InspectPoint(aim, inspect);
                return true;
            }

            target = InspectionTail.Replace(target, "");
            target = Regex.Replace(target, "(?:一趟|边上|旁边|附近|方向|那边|那里|那儿)$", "");
            target = Regex.Replace(target, "(?:[，,、]?在那里)?(?:等我|等候|待命)$", "");
            if (TryStartAt(target, companion, visits, inspect, out reply)) return true;
            if (clarifyUnknown) reply = UnknownTarget(visits);
            return clarifyUnknown;
        }

        internal static bool TryExecuteProposal(string command, ShadowCompanion companion, Ray aim, CampusVisits visits, out string reply)
        {
            reply = null;
            if (string.IsNullOrWhiteSpace(command)) return false;
            if (command == "原地等我" || command == "回来") return TryExecute(command, companion, aim, out reply, visits);
            if (!command.StartsWith("查看", System.StringComparison.Ordinal) &&
                !command.StartsWith("前往", System.StringComparison.Ordinal)) return false;
            string target = command.Substring(2);
            bool inspect = command[0] == '查';
            if (target == "准星位置") { reply = companion.InspectPoint(aim, inspect); return true; }
            return TryStartAt(target, companion, visits, inspect, out reply);
        }

        internal static string UnknownTarget(CampusVisits visits) => visits?.ActiveName == null ? Clarify :
            "这间屋里可以叫我去窗边或出口，也可以对准位置按 X。";

        private static bool TryStartAt(string target, ShadowCompanion companion, CampusVisits visits, bool inspect, out string reply)
        {
            reply = null;
            if (visits?.ActiveName != null)
            {
                if (target != "门口" && target != "出口" && target != "窗边" && target != "展台" && target != "里面" &&
                    target != "教室" && target != visits.ActiveName + "里面") return false;
                if (!visits.Resolve(target, out Vector3 point, out string roomPlace, out _)) return false;
                reply = companion.StartOrder(point, roomPlace, inspect, Vector3.zero);
                return true;
            }
            if (target == "大礼堂" || target == "礼堂" || target == "大礼堂门口" || target == "礼堂门口" ||
                target == "大礼堂正门" || target == "礼堂正门" || target == "大礼堂入口" || target == "礼堂入口")
            {
                reply = companion.StartOrder(AuditoriumPhotoDetails.EntranceLanding, "大礼堂入口", inspect, Vector3.forward);
                return true;
            }

            if (CampusReconstruction.Ready && StageTarget.IsMatch(target))
            {
                reply = companion.GoToStage(inspect);
                return true;
            }

            if (CampusReconstruction.Ready && (target == "门厅" || target == "礼堂门厅" || target == "大礼堂门厅" ||
                target == "观众厅" || target == "礼堂观众厅" || target == "一楼大厅" || target == "一楼观众厅"))
            {
                bool foyer = target.Contains("门厅");
                var at = new Vector3(0, 2.05f, foyer ? -20.15f : -13.35f);
                string name = foyer ? "大礼堂门厅" : "一楼观众厅";
                reply = Physics.Raycast(at, Vector3.down, out var floor, 2.25f, 1, QueryTriggerInteraction.Ignore)
                    ? companion.StartOrder(floor.point, name, inspect, Vector3.forward)
                    : $"我找不到{name}可以站稳的位置。";
                return true;
            }

            if (CampusReconstruction.Ready)
                foreach (Landmark place in Landmarks)
                    if (System.Array.IndexOf(place.Aliases, target) >= 0)
                    {
                        reply = companion.StartOrder(SummerCampus.ToWorld(place.Stand), place.Name, inspect, place.Face);
                        return true;
                    }

            if (visits != null && KnownVisit(target, visits) && visits.Resolve(target, out Vector3 entrance, out string building, out _))
            {
                reply = companion.StartOrder(entrance, building, inspect, Vector3.zero);
                return true;
            }
            return false;
        }

        private static bool KnownVisit(string target, CampusVisits visits)
        {
            switch (target)
            {
                case "纪念馆": case "图书馆":
                case "吴健雄纪念馆中庭": case "吴健雄纪念馆里面": case "吴健雄纪念馆一楼":
                case "纪念馆中庭": case "纪念馆里面": case "纪念馆一楼":
                case "中山院门厅": case "中山院里面": case "中山院大厅":
                case "东南院中庭": case "东南院里面": case "东南院内院": case "东南院北楼教室":
                    return true;
            }
            foreach (var visit in visits.Places)
                if (target == visit.Name || target == visit.Name + "入口" || target == visit.Name + "门口") return true;
            return false;
        }
    }
}
