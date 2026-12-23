using System.Globalization;
using System.Text;
using System.Text.Json;

namespace NshmCalculator.Shared.Localization;

public class LocalizationService : ILocalizationService
{
    private readonly Dictionary<string, string> _entries;
    private readonly Dictionary<string, IReadOnlyDictionary<string, string>> _sections;

    public IReadOnlyDictionary<string, string> AllEntries => _entries;

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Sections => _sections;

    public LocalizationService()
    {
        _entries = new Dictionary<string, string>(StringComparer.Ordinal);
        _sections = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
    }

    public LocalizationService(Dictionary<string, Dictionary<string, string>> groupedEntries)
    {
        _entries = new Dictionary<string, string>(StringComparer.Ordinal);
        _sections = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);

        foreach (var (sectionName, sectionMap) in groupedEntries)
        {
            var sectionCopy = new Dictionary<string, string>(sectionMap, StringComparer.Ordinal);
            _sections[sectionName] = sectionCopy;
            foreach (var (key, value) in sectionCopy)
            {
                _entries[key] = value;
            }
        }
    }

    /// <summary>
    /// Nạp từ điển từ nội dung JSON phân nhóm (không dùng reflection, an toàn khi Blazor Trim).
    /// </summary>
    public static LocalizationService LoadFromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new LocalizationService();
        }

        var grouped = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return new LocalizationService();
        }

        foreach (var sectionProp in document.RootElement.EnumerateObject())
        {
            if (sectionProp.Value.ValueKind == JsonValueKind.Object)
            {
                var map = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var entryProp in sectionProp.Value.EnumerateObject())
                {
                    if (entryProp.Value.ValueKind == JsonValueKind.String)
                    {
                        map[entryProp.Name] = entryProp.Value.GetString() ?? string.Empty;
                    }
                }

                grouped[sectionProp.Name] = map;
            }
            else if (sectionProp.Value.ValueKind == JsonValueKind.String)
            {
                if (!grouped.TryGetValue("root", out var rootMap))
                {
                    rootMap = new Dictionary<string, string>(StringComparer.Ordinal);
                    grouped["root"] = rootMap;
                }

                rootMap[sectionProp.Name] = sectionProp.Value.GetString() ?? string.Empty;
            }
        }

        return new LocalizationService(grouped);
    }

    public string T(string? keyOrChinese)
    {
        if (string.IsNullOrEmpty(keyOrChinese))
        {
            return string.Empty;
        }

        return _entries.TryGetValue(keyOrChinese, out var translated) && !string.IsNullOrEmpty(translated)
            ? translated
            : keyOrChinese;
    }

    public string T(string keyOrChinese, params object[] args)
    {
        string template = T(keyOrChinese);
        if (args == null || args.Length == 0)
        {
            return template;
        }

        try
        {
            return string.Format(CultureInfo.CurrentCulture, template, args);
        }
        catch (FormatException)
        {
            return template;
        }
    }

    public bool ContainsKey(string keyOrChinese)
    {
        return !string.IsNullOrEmpty(keyOrChinese) && _entries.ContainsKey(keyOrChinese);
    }

    public bool MatchesSearch(string? keyOrChinese, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(keyOrChinese))
        {
            return false;
        }

        string trimmedQuery = query.Trim();

        // 1. Khớp trực tiếp chuỗi gốc (tiếng Trung / khóa)
        if (keyOrChinese.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // 2. Khớp bản dịch tiếng Việt có dấu
        string translated = T(keyOrChinese);
        if (translated.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // 3. Khớp bản dịch tiếng Việt không dấu
        string normalizedTranslated = RemoveVietnameseDiacritics(translated);
        string normalizedQuery = RemoveVietnameseDiacritics(trimmedQuery);
        return normalizedTranslated.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase);
    }

    public static string RemoveVietnameseDiacritics(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        string normalized = input.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);

        foreach (char c in normalized)
        {
            if (c == 'đ')
            {
                sb.Append('d');
            }
            else if (c == 'Đ')
            {
                sb.Append('D');
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
