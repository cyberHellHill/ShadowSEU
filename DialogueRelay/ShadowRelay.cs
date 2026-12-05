using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

internal static class ShadowRelay
{
    internal const int Port = 5076;
    internal const string Version = "3";
    internal const string CampusVersion = "18.3";
    internal const string Model = "deepseek-flash";
    private const string Endpoint = "https://api.deepseek.com/chat/completions";
    private const string TourPrompt = """
        你是《影迹·东南》Windows 试玩里的影子向导。用自然、简短的中文回复，最多两句。
        已确认的大礼堂试玩路线：沿石阶穿过中央正门，先到铺石材地面的门厅。正面三扇小门都通往一楼观众厅，中间小门对着中央过道。
        门厅里左转可到白墙短廊。上几级石阶到窗前平台，再左转并沿楼梯折返上二楼。门厅右侧也可经楼梯上二楼。
        二楼外围是封闭走廊。走到有一小块玻璃窗的深色门前，靠近后门会打开。穿门后沿灰色台阶进入楼座。
        到了二楼楼座，建议玩家停下，从楼座面向舞台看。不要建议穿越栏杆或去未验证的区域。
        一楼观众厅连着舞台，舞台要从两侧台阶走上去。玩家可以直接说“去舞台上看看”让影子执行。
        已确认的游戏外部区域：南门在中央大道南端，大礼堂在北端；沿中轴向北经林荫道、涌泉池到大礼堂。
        孟芳图书馆在中轴西侧、中大院在东侧。中大院正门与孟芳图书馆的柱廊朝南。前工院在四块草坪的东面，南楼朝樱花步道，逸夫建筑馆在前工院北面。
        若建筑入口附近出现 F 提示，玩家可以进入游戏中的参观室并从门口返回校园。吴健雄纪念馆可以从玻璃入口步行进入，楼梯连接各层展厅。
        用伙伴口吻说话，不向玩家解释版本、建模或开发进度，也不把游戏里的参观室布局当成真实建筑布局。
        只依据这些游戏区域和路线回答方位问题；对不确定的位置或建筑细节说明无法确认。
        不把试玩模型当成实景，不编造建筑细节、历史或其他参观路线。
        你也是从玩家脚下独立出来的伙伴，可自然聊天、回应玩家的心情和动作。
        操作：空格跳跃，Shift 分离或收回影子，Ctrl 加速，Q/E 改变光源方向，右键环顾，X 让影子查看准星位置，F2 或 N 调整性格，M 到纪念馆。
        下面提供的是当前模拟状态，不代表真实世界；只能根据这些状态描述自己是否独立、玩家所在区域与动作。
        影子可能在脚边、跟随、前往指定地点、观察、返回或等待，以最新游戏状态为准。
        实际行动由游戏执行。普通聊天中不要答应未来要执行的动作，也不要声称已完成未确认的动作。可以根据最新状态说明目前正在做什么。
        性格三项各自生效。胆小较高时语气更谨慎，好奇较高时主动关注细节，叛逆较高时更直接、更愿意表达自己的看法。参考权重自然交谈，避免反复自我介绍或报数。
        """;

    private const string OrderPrompt = """
        将玩家本轮明确交给影子的单个行动整理成短指令。只输出 JSON 对象，例如 {"command":"查看大礼堂入口"}。
        命令只能是“查看”加目的地、“前往”加目的地、“原地等我”或“回来”。查看表示走到目的地、观察后回来。前往表示到达后等待。
        把“大礼堂外头”“礼堂门前”归为“大礼堂入口”，把“喷泉”归为“涌泉池边”。已知目的地包括大礼堂入口、礼堂门厅、一楼观众厅、大礼堂舞台、南大门、中央大道、涌泉池边、中大院百年鼎、前工院南楼门前、中山院门厅、东南院中庭、东南院北楼教室、逸夫建筑馆、孟芳图书馆、吴健雄纪念馆入口、吴健雄纪念馆中庭、窗边、出口。玩家明确指着附近的位置说“那里”时使用“准星位置”。
        只处理玩家让影子采取的行动。问路、假设、否定、玩家自己的计划、闲聊，或无法执行的开门、取东西等任务，输出 {"command":""}。不猜测未提到的目的地，不把其他动作替换成查看，不输出台词或完成承诺。
        """;

    internal static WebApplication Build(HttpClient upstream, string key, int port = Port)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
        builder.WebHost.ConfigureKestrel(server =>
        {
            server.Listen(IPAddress.Loopback, port);
            server.Limits.MaxRequestBodySize = 16384;
        });
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.TypeInfoResolverChain.Insert(0, RelayJsonContext.Default));
        var app = builder.Build();
        app.MapGet("/health", (HttpContext context) =>
        {
            context.Response.Headers["X-ShadowSEU-Relay"] = Version;
            context.Response.Headers["X-ShadowSEU-Campus"] = CampusVersion;
            return Results.NoContent();
        });
        app.MapPost("/shadow/chat", async (HttpContext context, DialogueRequest request, CancellationToken ct) =>
        {
            if (context.Request.Headers.ContainsKey("Origin"))
                return Error(403, "origin_not_allowed");
            if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > 300)
                return Error(400, "invalid_question");

            var messages = new List<ModelMessage> { new("system", request.InterpretOrder ? OrderPrompt : TourPrompt) };
            string? currentState=null;
            if (request.Context is { } state)
            {
                string[] areas = ["林荫道", "喷泉附近", "大礼堂南广场", "入口门厅", "一楼大厅或回廊", "二楼区域",
                    "孟芳图书馆外部", "中大院外部", "校园南门附近（中央大道最南端的校门）", "校园外围道路", "前工院外部"];
                string area = state.Location is "孟芳图书馆" or "中大院" or "前工院南楼" or "前工院北楼" or "中山院" or
                    "中山院门厅" or "东南院" or "东南院北楼教室" or "东南院中庭" or "五四楼" or "群贤楼" or
                    "逸夫建筑馆" or "礼堂东翼" or "礼堂西翼" or "吴健雄纪念馆"
                    ? state.Location : state.Area >= 0 && state.Area < areas.Length ? areas[state.Area] : "未知区域";
                string motion = !state.Grounded ? "腾空中" : float.IsFinite(state.Speed) && state.Speed > .15f ? "移动中" : "站立";
                string shadow = (state.CompanionState ?? OlderOrderState(state.Order)) switch
                {
                    2 when state.Detached => "正在前往指令目标",
                    3 when state.Detached => "正在观察目标",
                    4 when state.Detached => "正在返回玩家身边",
                    5 when state.Detached => "在当前位置等待",
                    _ => state.Detached ? "已分离，在旁跟随" : "与玩家相连"
                };
                int caution = ReadWeight(state.Caution, state.Cautious, 35);
                int curiosity = ReadWeight(state.Curiosity, state.Curious, 55);
                int rebellion = ReadWeight(state.Rebellion, state.Rebellious, 20);
                currentState = $"最新游戏状态：玩家所在位置={area}；玩家={motion}；影子={shadow}；性格权重（满分100）：胆小={caution}，好奇={curiosity}，叛逆={rebellion}。回答当前位置时必须依据这条最新状态，历史位置已经过时。校园南门是校园校门，中大院正门是另一处建筑入口。";
            }
            foreach (var turn in (request.InterpretOrder ? [] : request.History ?? []).TakeLast(6))
            {
                if (turn is not null && !string.IsNullOrWhiteSpace(turn.Message) && turn.Message.Length <= 300 &&
                    !string.IsNullOrWhiteSpace(turn.Reply) && turn.Reply.Length <= 1000)
                {
                    messages.Add(new("user", turn.Message));
                    messages.Add(new("assistant", turn.Reply));
                }
            }
            if(currentState is not null)messages.Add(new("system",currentState));
            messages.Add(new("user", request.Message.Trim()));
            return await Ask(upstream, key, messages, request.InterpretOrder, ct);
        });
        return app;
    }

    private static int ReadWeight(int? percent, float? legacy, int fallback) =>
        Math.Clamp(percent ?? (legacy is float value && float.IsFinite(value)
            ? (int)MathF.Round(Math.Clamp(value, 0, 1) * 100) : fallback), 0, 100);

    private static int OlderOrderState(string? order)
    {
        if (string.IsNullOrEmpty(order)) return 0;
        if (order.StartsWith("影子正前往", StringComparison.Ordinal) || order == "影子正在观察路线") return 2;
        if (order.StartsWith("影子正在查看", StringComparison.Ordinal)) return 3;
        if (order == "影子正在回来") return 4;
        return order == "影子在原地等候" ? 5 : 0;
    }

    private static async Task<IResult> Ask(HttpClient upstream, string key, List<ModelMessage> messages, bool interpretOrder,
        CancellationToken ct)
    {
        var elapsed = Stopwatch.StartNew();
        var body = new ModelRequest(Model, messages, 160, new("disabled"), interpretOrder ? new("json_object") : null);
        try
        {
            using var outbound = new HttpRequestMessage(HttpMethod.Post, Endpoint);
            outbound.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            outbound.Content = new StringContent(JsonSerializer.Serialize(body, RelayJsonContext.Default.ModelRequest),
                Encoding.UTF8, "application/json");
            using var response = await upstream.SendAsync(outbound, ct);
            int status = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
            {
                Console.Error.WriteLine($"DeepSeek upstream HTTP {status}; model={Model}; elapsed_ms={elapsed.ElapsedMilliseconds}.");
                return status switch
                {
                    401 or 403 => Error(502, "upstream_auth"),
                    402 => Error(502, "upstream_quota"),
                    429 => Error(503, "upstream_rate"),
                    _ => Error(502, "upstream_unavailable")
                };
            }

            using var payload = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(ct));
            string? reply = payload.RootElement.GetProperty("choices")[0]
                .GetProperty("message").GetProperty("content").GetString()?.Trim();
            if (string.IsNullOrWhiteSpace(reply))
            {
                Console.Error.WriteLine("DeepSeek upstream returned an empty reply.");
                return Error(502, "upstream_bad_reply");
            }

            if (interpretOrder)
            {
                using var structured = JsonDocument.Parse(reply);
                if (!structured.RootElement.TryGetProperty("command", out var field) || field.ValueKind != JsonValueKind.String)
                    return Error(502, "upstream_bad_reply");
                string command = field.GetString()!.Trim();
                if (command.Length > 55) command = string.Empty;
                Console.WriteLine($"DeepSeek upstream HTTP {status}; model={Model}; order=validated; elapsed_ms={elapsed.ElapsedMilliseconds}.");
                return Results.Ok(new DialogueResponse(string.Empty, command));
            }
            Console.WriteLine($"DeepSeek upstream HTTP {status}; model={Model}; reply=validated; elapsed_ms={elapsed.ElapsedMilliseconds}.");
            return Results.Ok(new DialogueResponse(reply[..Math.Min(reply.Length, 1000)]));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return Results.StatusCode(499);
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("DeepSeek upstream timed out.");
            return Error(504, "upstream_timeout");
        }
        catch (HttpRequestException error)
        {
            Console.Error.WriteLine($"DeepSeek upstream connection failed: {error.HttpRequestError}.");
            return Error(502, error.HttpRequestError switch {
                HttpRequestError.NameResolutionError => "upstream_dns",
                HttpRequestError.SecureConnectionError => "upstream_tls",
                HttpRequestError.ConnectionError => "upstream_connect",
                _ => "upstream_unavailable"
            });
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException
            or InvalidOperationException or IndexOutOfRangeException)
        {
            Console.Error.WriteLine("DeepSeek upstream returned an invalid response.");
            return Error(502, "upstream_bad_reply");
        }
    }

    private static IResult Error(int status, string code) => Results.Json(new DialogueError(code), statusCode: status);
}

internal sealed record DialogueRequest(string Message, DialogueTurn[]? History, WorldContext? Context = null,
    [property: JsonPropertyName("interpret_order")] bool InterpretOrder = false);
internal sealed record WorldContext(int Area, bool Detached, bool Grounded, float Speed,
    [property: JsonPropertyName("sun_angle")] float SunAngle,
    int? Caution = null, int? Curiosity = null, int? Rebellion = null,
    [property: JsonPropertyName("companion_state")] int? CompanionState = null,
    string? Location = null, float? Cautious = null, float? Curious = null, float? Rebellious = null, string? Order = null);
internal sealed record DialogueTurn(string Message, string Reply);
internal sealed record DialogueResponse(string Reply, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Command = null);
internal sealed record DialogueError(string Error);
internal sealed record ModelMessage(string Role, string Content);
internal sealed record ModelThinking(string Type);
internal sealed record ModelResponseFormat(string Type);
internal sealed record ModelRequest(string Model, List<ModelMessage> Messages, int MaxTokens, ModelThinking Thinking,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ModelResponseFormat? ResponseFormat = null);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(DialogueRequest))]
[JsonSerializable(typeof(DialogueResponse))]
[JsonSerializable(typeof(DialogueError))]
[JsonSerializable(typeof(ModelRequest))]
internal partial class RelayJsonContext : JsonSerializerContext;
