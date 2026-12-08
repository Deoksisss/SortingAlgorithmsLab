namespace SortingLab.App.ViewModels.Common;

/// <summary>
/// Одна запись на ленте: номер, ключ и признаки текущего сравнения/перемещения.
/// </summary>
public sealed record TapeChipViewModel(
    int RecordId,
    string Text,
    bool IsCompared,
    bool IsMoved);

/// <summary>
/// Лента — временный файл серии. В проекте каждая серия хранится в отдельном
/// файле, поэтому одна лента соответствует одной серии прохода.
/// </summary>
public sealed record ExternalTapeViewModel(
    string Name,
    string SeriesLabel,
    string Role,
    string Meta,
    bool IsActive,
    bool IsOutput,
    IReadOnlyList<TapeChipViewModel> Chips,
    string MoreText)
{
    public bool HasChips => Chips.Count > 0;

    public bool HasMore => !string.IsNullOrEmpty(MoreText);
}
