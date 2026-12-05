using UnityEngine;

namespace ShadowSEU
{
    internal readonly struct ShadowPersonality
    {
        internal static readonly ShadowPersonality Default = new ShadowPersonality(35, 55, 20);
        private const string CautionKey = "ShadowSEU.Caution";
        private const string CuriosityKey = "ShadowSEU.Curiosity";
        private const string RebellionKey = "ShadowSEU.Rebellion";

        internal readonly int Caution;
        internal readonly int Curiosity;
        internal readonly int Rebellion;

        internal ShadowPersonality(int caution, int curiosity, int rebellion)
        {
            Caution = Mathf.Clamp(caution, 0, 100);
            Curiosity = Mathf.Clamp(curiosity, 0, 100);
            Rebellion = Mathf.Clamp(rebellion, 0, 100);
        }

        internal static ShadowPersonality Load() => new ShadowPersonality(
            Read(CautionKey, "Shadow.Cautious", Default.Caution),
            Read(CuriosityKey, "Shadow.Curious", Default.Curiosity),
            Read(RebellionKey, "Shadow.Rebellious", Default.Rebellion));

        private static int Read(string key, string previousKey, int fallback) =>
            PlayerPrefs.GetInt(key, Mathf.RoundToInt(PlayerPrefs.GetFloat(previousKey, fallback * .01f) * 100f));

        internal void Save()
        {
            PlayerPrefs.SetInt(CautionKey, Caution);
            PlayerPrefs.SetInt(CuriosityKey, Curiosity);
            PlayerPrefs.SetInt(RebellionKey, Rebellion);
            PlayerPrefs.Save();
        }

        internal float DepartureDelay(float shade) => .12f + Caution * (.0024f + shade * .0086f) + Rebellion * .003f;
        internal float WalkingPace(float shade) => Mathf.Clamp(.92f + Curiosity * .0008f - Caution * shade * .0032f, .60f, 1f);
        internal float ObservationTime => .85f + Curiosity * .025f;
        internal float ObservationArc => 24f + Curiosity * .78f;
        internal float FollowingSide => .8f + Rebellion * .006f;

        internal string Acknowledge(string place, bool inspect, float shade)
        {
            if (Rebellion >= 65) return $"好，我自己找路去{place}。";
            if (Caution >= 65 && shade >= .5f) return $"那边有点暗。我先看清脚下，再去{place}。";
            if (Curiosity >= 65 && inspect) return $"我去{place}，到那儿多看一会儿。";
            return inspect ? $"我去{place}看看。" : $"我这就去{place}。";
        }
    }
}
