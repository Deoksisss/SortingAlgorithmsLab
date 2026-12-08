namespace SortingLab.App.ViewModels.Common;

public enum WordTileState
{
    Normal,
    Comparing,
    Active,
    Pivot,
    Sorted,
    Inactive
}

public sealed record WordTileViewModel(int Index, string Word, WordTileState State)
{
    public string DisplayWord => Word.Length <= 14 ? Word : Word[..13] + "…";

    public bool IsComparing => State == WordTileState.Comparing;

    public bool IsActive => State == WordTileState.Active;

    public bool IsPivot => State == WordTileState.Pivot;

    public bool IsSorted => State == WordTileState.Sorted;

    public bool IsInactive => State == WordTileState.Inactive;
}

public sealed record BucketItemViewModel(
    string Label,
    int Count,
    bool IsActive,
    IReadOnlyList<string>? Words = null,
    bool ShowAllWords = false)
{
    public string CountText => Count.ToString("N0");

    public bool HasWords => Words is { Count: > 0 };

    public string WordsText
    {
        get
        {
            if (Words is not { Count: > 0 })
            {
                return string.Empty;
            }

            const int previewSize = 8;
            var limit = ShowAllWords ? Words.Count : Math.Min(previewSize, Words.Count);
            var preview = string.Join(", ", Words.Take(limit));
            return limit < Words.Count
                ? $"{preview} … (+{Words.Count - limit})"
                : preview;
        }
    }
}
