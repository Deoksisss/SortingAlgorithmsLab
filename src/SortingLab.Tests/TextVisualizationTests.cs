using SortingLab.Core.Algorithms.Text;
using SortingLab.Core.Models;

namespace SortingLab.Tests;

public sealed class TextVisualizationTests
{
    [Fact]
    public void QuickSort_EmitsFullVisualizationTrace()
    {
        var steps = new List<TextSortStep>();
        var input = Enumerable.Range(0, 24)
            .Select(index => $"word{(index * 17) % 23:D2}")
            .ToArray();
        var result = new QuickSort().Sort(input, stepSink: steps.Add);

        Assert.NotEmpty(steps);
        Assert.True(steps[0].IsInitial);
        Assert.Contains(steps, step => step.Kind == TextStepKind.Range);
        Assert.Contains(steps, step => step.Kind == TextStepKind.Pivot);
        Assert.Contains(steps, step => step.Kind == TextStepKind.Compare);
        Assert.Contains(steps, step => step.Kind == TextStepKind.Swap || step.Kind == TextStepKind.SetValue);
        Assert.Contains(steps, step => step.Kind == TextStepKind.InsertionSort);
        Assert.True(steps[^1].IsCompleted);
        Assert.Equal(result, steps[^1].Snapshot);
        Assert.Equal(steps.Count, steps[^1].Number);
        Assert.True(steps[^1].ElapsedMilliseconds >= 0);
    }

    [Fact]
    public void RadixSort_EmitsPassesBucketsAndPlacements()
    {
        var steps = new List<TextSortStep>();
        var words = new[] { "delta", "alpha", "charlie", "bravo", "alpha" };
        var result = new RadixSort().Sort(words, stepSink: steps.Add);

        Assert.Contains(steps, step => step.Kind == TextStepKind.RadixPass);
        Assert.Contains(steps, step => step.Kind == TextStepKind.RadixPlace);
        Assert.Contains(steps, step => step.Kind == TextStepKind.RadixPassComplete);
        Assert.True(steps[^1].IsCompleted);
        Assert.Equal(result, steps[^1].Snapshot);
        Assert.All(
            steps.Where(step => step.Kind == TextStepKind.RadixPass),
            step => Assert.NotEmpty(step.Buckets ?? Array.Empty<TextBucketInfo>()));

        var firstPass = steps.First(step => step.Kind == TextStepKind.RadixPass);
        var bucketWords = firstPass.Buckets!
            .SelectMany(bucket => bucket.Words ?? Array.Empty<string>())
            .ToArray();
        Assert.Equal(words.Length, bucketWords.Length);
        Assert.Equal(
            words.OrderBy(word => word, StringComparer.Ordinal),
            bucketWords.OrderBy(word => word, StringComparer.Ordinal));
        Assert.All(
            firstPass.Buckets!,
            bucket => Assert.Equal(bucket.Count, bucket.Words?.Count ?? 0));
    }

    [Fact]
    public void QuickSort_PivotLabelFollowsPivotThroughSwaps()
    {
        var input = new[]
        {
            "mike", "alpha", "zulu", "echo", "bravo", "yankee", "charlie", "xray",
            "delta", "whiskey", "foxtrot", "victor", "golf", "uniform", "hotel",
            "tango", "india", "sierra", "juliet", "romeo", "kilo", "quebec", "lima", "papa"
        };
        var steps = new List<TextSortStep>();
        new QuickSort().Sort(input, stepSink: steps.Add);

        var current = input.ToArray();
        string? pivotValue = null;
        foreach (var step in steps)
        {
            switch (step.Kind)
            {
                case TextStepKind.Initial:
                    current = step.Snapshot!.ToArray();
                    pivotValue = null;
                    break;
                case TextStepKind.Range:
                case TextStepKind.InsertionSort:
                case TextStepKind.HeapSort:
                    pivotValue = null;
                    break;
                case TextStepKind.Pivot:
                    pivotValue = step.PivotValue;
                    break;
                case TextStepKind.Swap when step.Indices.Count >= 2:
                    (current[step.Indices[0]], current[step.Indices[1]]) =
                        (current[step.Indices[1]], current[step.Indices[0]]);
                    if (step.PivotIndex is { } pivotIndex && pivotValue is not null)
                    {
                        Assert.Equal(pivotValue, current[pivotIndex]);
                    }

                    break;
                case TextStepKind.SetValue when step.Indices.Count > 0 && step.Values.Count > 0:
                    current[step.Indices[0]] = step.Values[0];
                    break;
            }
        }
    }

    [Fact]
    public void RadixTrace_CanRebuildSortedResult()
    {
        var words = new[] { "delta", "alpha", "charlie", "bravo", "alpha" };
        var steps = new List<TextSortStep>();
        var result = new RadixSort().Sort(words, stepSink: steps.Add);
        var current = words.ToArray();
        string[]? buffer = null;

        foreach (var step in steps)
        {
            switch (step.Kind)
            {
                case TextStepKind.RadixPass:
                    buffer = new string[current.Length];
                    break;
                case TextStepKind.RadixPlace when buffer is not null:
                    buffer[step.OutputIndex!.Value] = step.Values[0];
                    break;
                case TextStepKind.RadixPassComplete when buffer is not null:
                    current = buffer;
                    buffer = null;
                    break;
            }
        }

        Assert.Equal(result, current);
    }
}
