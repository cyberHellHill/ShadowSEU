using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ShadowSEU
{
    public sealed class DeepSeekShadowDialogue : IShadowDialogue, IShadowOrderInterpreter
    {
        private const int DefaultRelayPort = 5076;
        private static readonly Uri ChatEndpoint = GetChatEndpoint();
        private static readonly HttpClient Relay = new HttpClient(new HttpClientHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false
        }) { Timeout = TimeSpan.FromSeconds(30) };

        public ShadowWorldContext WorldContext { get; set; }

        public string PanelTitle => "影子大脑 · DeepSeek";
        public string Speaker => "影子";

        public async Task<string> ReplyAsync(string message, IReadOnlyList<ShadowTurn> history,
            CancellationToken cancellationToken) => (await RequestAsync(message, history, false, cancellationToken)).reply;

        internal async Task<string> InterpretOrderAsync(string message, CancellationToken cancellationToken) =>
            (await RequestAsync(message, Array.Empty<ShadowTurn>(), true, cancellationToken)).command;

        Task<string> IShadowOrderInterpreter.InterpretOrderAsync(string message, CancellationToken cancellationToken) =>
            InterpretOrderAsync(message, cancellationToken);

        private async Task<DialogueResponse> RequestAsync(string message, IReadOnlyList<ShadowTurn> history,
            bool interpretOrder, CancellationToken cancellationToken)
        {
            var turns = new DialogueTurn[history.Count];
            for (int i = 0; i < turns.Length; i++)
                turns[i] = new DialogueTurn { message = history[i].Message, reply = history[i].Reply };
            var payload = new DialogueRequest { message = message, history = turns, context = WorldContext, interpret_order = interpretOrder };

            try
            {
                using (var body = new StringContent(JsonUtility.ToJson(payload), Encoding.UTF8, "application/json"))
                using (var response = await Relay.PostAsync(ChatEndpoint, body, cancellationToken))
                {
                    string json = await response.Content.ReadAsStringAsync();
                    var result = ReadResponse(json);
                    if (!response.IsSuccessStatusCode)
                        throw new ShadowDialogueException(Explain(result?.error));
                    if (result == null || (!interpretOrder && string.IsNullOrWhiteSpace(result.reply)))
                        throw new ShadowDialogueException("没有收到有效回答，可以重试。");
                    return result;
                }
            }
            catch (HttpRequestException)
            {
                throw new ShadowDialogueException("未连接到本机转发服务。启动服务后重试，也可以返回参观。");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new ShadowDialogueException("等待超时，可以重试。");
            }
        }

        private static Uri GetChatEndpoint()
        {
            string value = Environment.GetEnvironmentVariable("SSEU_SHADOW_RELAY_PORT");
            int port = int.TryParse(value, out int requestedPort) && requestedPort > 0 && requestedPort <= 65535
                ? requestedPort : DefaultRelayPort;
            return new UriBuilder(Uri.UriSchemeHttp, "127.0.0.1", port, "/shadow/chat").Uri;
        }

        private static DialogueResponse ReadResponse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                return JsonUtility.FromJson<DialogueResponse>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static string Explain(string code)
        {
            switch (code)
            {
                case "upstream_dns": return "无法解析 DeepSeek 地址。网络恢复后可重试。";
                case "upstream_tls": return "到 DeepSeek 的安全连接失败。请检查网络节点后重试。";
                case "upstream_connect": return "无法连接 DeepSeek。请检查网络后重试。";
                case "upstream_auth": return "DeepSeek 认证未通过，请检查本机启动器的配置，再重试。";
                case "upstream_quota": return "DeepSeek 账号余额不足，处理后可重试。";
                case "upstream_rate": return "DeepSeek 暂时繁忙，请稍后重试。";
                case "upstream_timeout": return "DeepSeek 回答超时，可以重试。";
                case "upstream_bad_reply": return "DeepSeek 没有返回有效回答，可以重试。";
                case "invalid_question": return "问题不能为空，也不能超过 300 字。";
                default: return "转发服务暂未取得回答，可以重试或返回参观。";
            }
        }

        [Serializable]
        private sealed class DialogueRequest
        {
            public string message;
            public DialogueTurn[] history;
            public ShadowWorldContext context;
            public bool interpret_order;
        }

        [Serializable]
        private sealed class DialogueTurn
        {
            public string message;
            public string reply;
        }

        [Serializable]
        private sealed class DialogueResponse
        {
            public string reply = null;
            public string command = null;
            public string error = null;
        }
    }

    [Serializable]
    public sealed class ShadowWorldContext
    {
        public int area;
        public bool detached;
        public bool grounded;
        public float speed;
        public float sun_angle;
        public string location;
        public int caution = 35;
        public int curiosity = 55;
        public int rebellion = 20;
        public int companion_state;
        public float cautious = .35f;
        public float curious = .55f;
        public float rebellious = .20f;
        public string order;
    }

    internal sealed class ShadowDialogueException : Exception
    {
        public ShadowDialogueException(string message) : base(message) { }
    }
}
