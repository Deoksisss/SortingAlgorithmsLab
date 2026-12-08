using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using SortingLab.App.ViewModels.Common;

namespace SortingLab.App.Views.Controls;

/// <summary>
/// Ленты внешней сортировки с анимацией перехода записей между файлами.
/// Записи (чипы) ищутся по визуальному дереву и сопоставляются по RecordId.
/// </summary>
public sealed class TapeItemsControl : ItemsControl
{
    public static readonly StyledProperty<double> MoveDurationMsProperty =
        AvaloniaProperty.Register<TapeItemsControl, double>(nameof(MoveDurationMs), 250);

    private readonly Dictionary<(string Lane, string Key), Point> _previous = new();
    private readonly Dictionary<string, Point> _copies = new();
    private readonly List<(TranslateTransform Transform, Vector Offset)> _moves = new();
    private long _started;
    private double _duration;
    private bool _framePending;

    protected override Type StyleKeyOverride => typeof(ItemsControl);

    public double MoveDurationMs
    {
        get => GetValue(MoveDurationMsProperty);
        set => SetValue(MoveDurationMsProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == ItemsSourceProperty && MoveDurationMs > 0)
        {
            LayoutUpdated -= AnimateLayout;
            _previous.Clear();
            _copies.Clear();
            foreach (var (chip, lane, key, _) in Cells())
            {
                if (chip.TranslatePoint(default, this) is { } point)
                {
                    _previous[(lane, key)] = point;
                    _copies[key] = point;
                }
            }

            FinishMoves();
            _started = Stopwatch.GetTimestamp();
            _duration = MoveDurationMs;
            LayoutUpdated += AnimateLayout;
        }

        base.OnPropertyChanged(change);

        if (change.Property == MoveDurationMsProperty && MoveDurationMs <= 0)
        {
            LayoutUpdated -= AnimateLayout;
            FinishMoves();
        }
    }

    private IEnumerable<(Control Chip, string Lane, string Key, bool Enter)> Cells()
    {
        foreach (var chip in this.GetVisualDescendants().OfType<Border>())
        {
            if (chip.DataContext is not TapeChipViewModel row || row.RecordId <= 0)
            {
                continue;
            }

            var lane = chip.GetVisualAncestors()
                .OfType<Control>()
                .Select(control => control.DataContext)
                .OfType<ExternalTapeViewModel>()
                .FirstOrDefault();
            if (lane is null)
            {
                continue;
            }

            yield return (chip, lane.Name, row.RecordId.ToString(), row.IsMoved);
        }
    }

    private void AnimateLayout(object? sender, EventArgs args)
    {
        LayoutUpdated -= AnimateLayout;
        if (Stopwatch.GetElapsedTime(_started).TotalMilliseconds >= _duration)
        {
            return;
        }

        foreach (var (chip, lane, key, enter) in Cells())
        {
            if (chip.TranslatePoint(default, this) is not { } target)
            {
                continue;
            }

            if (!_previous.TryGetValue((lane, key), out var origin) &&
                !_copies.TryGetValue(key, out origin))
            {
                if (!enter)
                {
                    continue;
                }

                origin = target - new Point(0, 12);
            }

            var offset = new Vector(origin.X - target.X, origin.Y - target.Y);
            if (offset.Length < 0.5)
            {
                continue;
            }

            var transform = new TranslateTransform(offset.X, offset.Y);
            chip.RenderTransform = transform;
            _moves.Add((transform, offset));
        }

        RequestFrame();
    }

    private void FinishMoves()
    {
        foreach (var (transform, _) in _moves)
        {
            transform.X = 0;
            transform.Y = 0;
        }

        _moves.Clear();
    }

    private void RequestFrame()
    {
        if (_framePending || _moves.Count == 0 || TopLevel.GetTopLevel(this) is not { } window)
        {
            return;
        }

        _framePending = true;
        window.RequestAnimationFrame(_ =>
        {
            _framePending = false;
            if (_moves.Count == 0)
            {
                return;
            }

            var ratio = Stopwatch.GetElapsedTime(_started).TotalMilliseconds / _duration;
            if (ratio >= 1)
            {
                FinishMoves();
                return;
            }

            var remaining = 1 - ratio * ratio * (3 - 2 * ratio);
            foreach (var (transform, offset) in _moves)
            {
                transform.X = offset.X * remaining;
                transform.Y = offset.Y * remaining;
            }

            RequestFrame();
        });
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        LayoutUpdated -= AnimateLayout;
        FinishMoves();
        base.OnDetachedFromVisualTree(e);
    }
}
