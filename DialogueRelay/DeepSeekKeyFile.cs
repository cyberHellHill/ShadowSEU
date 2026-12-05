internal static class DeepSeekKeyFile
{
    private const string Setting = "DEEPSEEK_API_KEY";

    internal static string Read(string path)
    {
        string? namedKey = null;
        string? standaloneKey = null;
        int standaloneCount = 0;
        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();
            if (line.StartsWith('#'))
                continue;

            int equals = line.IndexOf('=');
            if (equals >= 0 && line[..equals].Trim().Equals(Setting, StringComparison.OrdinalIgnoreCase))
            {
                var value = line[(equals + 1)..].Trim();
                if (value.Length >= 2 && (value[0] is '\'' or '"') && value[^1] == value[0])
                    value = value[1..^1];
                if (namedKey is not null || !LooksLikeKey(value))
                    throw new InvalidDataException();
                namedKey = value;
            }
            else if (LooksLikeKey(line))
            {
                standaloneKey = line;
                standaloneCount++;
            }
        }

        return namedKey ?? (standaloneCount == 1 ? standaloneKey! : throw new InvalidDataException());
    }

    private static bool LooksLikeKey(string value) =>
        value.StartsWith("sk-", StringComparison.Ordinal) && value.Length > 3 &&
        value.AsSpan(3).IndexOfAnyExcept("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_-") < 0;
}
