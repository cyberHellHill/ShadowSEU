using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ShadowSEU
{
    public interface IShadowDialogue
    {
        string PanelTitle { get; }
        string Speaker { get; }

        Task<string> ReplyAsync(string message, IReadOnlyList<ShadowTurn> history,
            CancellationToken cancellationToken);
    }

    internal interface IShadowOrderInterpreter
    {
        Task<string> InterpretOrderAsync(string message, CancellationToken cancellationToken);
    }

    public readonly struct ShadowTurn
    {
        public ShadowTurn(string message, string reply)
        {
            Message = message;
            Reply = reply;
        }

        public string Message { get; }
        public string Reply { get; }
    }

    public sealed class LocalShadowPreview : IShadowDialogue
    {
        internal ShadowPersonality Personality { get; set; } = ShadowPersonality.Default;
        public string PanelTitle => "影子大脑 · 离线示例";
        public string Speaker => "示例台词";

        public Task<string> ReplyAsync(string message, IReadOnlyList<ShadowTurn> history,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Personality.Rebellion >= 65) return Task.FromResult("我也有自己的主意。走到岔路口再商量。" );
            if (Personality.Caution >= 65) return Task.FromResult("先慢一点，等我看清脚下。" );
            if (Personality.Curiosity >= 65) return Task.FromResult("刚才路过的那边，我们要不要再多看一眼？" );
            return Task.FromResult("灯光变了，我还在你脚边。");
        }
    }
}
