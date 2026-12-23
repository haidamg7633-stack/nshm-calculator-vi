namespace NshmCalculator.Shared.Localization;

public interface ILocalizationService
{
    /// <summary>
    /// Tra cứu bản dịch tiếng Việt từ khóa logic hoặc chuỗi tiếng Trung gốc.
    /// Không bao giờ ném ngoại lệ; trả về chuỗi gốc nếu chưa có trong từ điển.
    /// </summary>
    string T(string? keyOrChinese);

    /// <summary>
    /// Tra cứu bản dịch có tham số định dạng.
    /// </summary>
    string T(string keyOrChinese, params object[] args);

    /// <summary>
    /// Kiểm tra khóa có tồn tại trong từ điển hay không.
    /// </summary>
    bool ContainsKey(string keyOrChinese);

    /// <summary>
    /// Hỗ trợ tìm kiếm bằng tiếng Việt có dấu, không dấu hoặc tên gốc tiếng Trung.
    /// </summary>
    bool MatchesSearch(string? keyOrChinese, string? query);

    /// <summary>
    /// Toàn bộ cặp khóa → bản dịch phẳng.
    /// </summary>
    IReadOnlyDictionary<string, string> AllEntries { get; }

    /// <summary>
    /// Toàn bộ từ điển phân theo nhóm (ui, stats, classes, dummies, ...).
    /// </summary>
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Sections { get; }
}
