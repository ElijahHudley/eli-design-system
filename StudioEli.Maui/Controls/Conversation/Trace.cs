// Depends on: Controls/Display/Progress.cs (Spinner), Controls/Display/Disclosure.cs, Controls/Display/CodeBlock.cs
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace StudioEli;

public enum TraceState
{
    Pending,
    Running,
    Done,
    Failed,
}

/// <summary>One step in a Trace. Change State or Detail while it runs; the row follows.</summary>
public sealed class TraceStep : INotifyPropertyChanged
{
    string _label = "";
    TraceState _state;
    string? _meta, _detail;

    public string Label { get => _label; set => Set(ref _label, value); }
    public TraceState State { get => _state; set => Set(ref _state, value); }
    /// <summary>A short trailing value: 1.2 S, 3 FILES.</summary>
    public string? Meta { get => _meta; set => Set(ref _meta, value); }
    /// <summary>Text behind the disclosure, shown in a CodeBlock.</summary>
    public string? Detail { get => _detail; set => Set(ref _detail, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

/// <summary>
/// Trace lists the steps taken inside a turn (shared/04b): each row a square status marker, a one-line label and
/// an optional disclosure with the detail in a CodeBlock. A running step shows the spinner; a failed step is
/// announced.
/// </summary>
public class Trace : ThemedView
{
    public ObservableCollection<TraceStep> Steps { get; } = [];

    readonly VerticalStackLayout _stack = new();
    readonly Dictionary<TraceStep, Row> _rows = new(ReferenceEqualityComparer.Instance);

    public Trace()
    {
        Steps.CollectionChanged += OnSteps;
        Content = _stack;
        Ready();
    }

    void OnSteps(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var gone in _rows.Keys.Where(k => !Steps.Contains(k)).ToList())
        {
            gone.PropertyChanged -= OnStep;
            _rows.Remove(gone);
        }
        _stack.Clear();
        foreach (var step in Steps)
        {
            if (!_rows.TryGetValue(step, out var row))
            {
                row = new Row(step);
                _rows[step] = row;
                step.PropertyChanged += OnStep;
            }
            _stack.Add(row);
            row.Update();
        }
    }

    void OnStep(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not TraceStep step || !_rows.TryGetValue(step, out var row)) return;
        var wasFailed = row.Shown == TraceState.Failed;
        row.Update();
        if (step.State == TraceState.Failed && !wasFailed) SemanticScreenReader.Default.Announce(step.Label);
    }

    protected override void Restyle()
    {
        foreach (var row in _rows.Values) row.Update();
    }

    sealed class Row : ContentView
    {
        const double MarkerSize = 8;

        readonly TraceStep _step;
        readonly Panel _mark = new() { WidthRequest = MarkerSize, HeightRequest = MarkerSize, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center };
        readonly Spinner _spinner = new() { Size = 12, VerticalOptions = LayoutOptions.Center };
        readonly TextBlock _label = new(Tokens.Text.BodyS, Tokens.Key.Ink) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1, VerticalOptions = LayoutOptions.Center };
        readonly TextBlock _meta = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
        readonly Grid _plain = new() { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = Tokens.Space.S8 };
        readonly Disclosure _disclosure = new();
        readonly CodeBlock _code = new() { ShowsLineNumbers = false };

        public TraceState Shown { get; private set; }

        public Row(TraceStep step)
        {
            _step = step;
            _plain.Add(_label, 0);
            _plain.Add(_meta, 1);
            _plain.MinimumHeightRequest = Tokens.Dens.RowCompact;
            _disclosure.Child = _code;
            var markCell = new Grid { WidthRequest = 12, VerticalOptions = LayoutOptions.Start, HeightRequest = Tokens.Dens.RowCompact, Children = { _mark, _spinner } };
            AutomationProperties.SetIsInAccessibleTree(markCell, false);
            var grid = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = Tokens.Space.S10 };
            grid.Add(markCell, 0);
            grid.Add(new Grid { Children = { _plain, _disclosure } }, 1);
            Content = grid;
        }

        public void Update()
        {
            var s = _step;
            Shown = s.State;
            var running = s.State == TraceState.Running;
            _spinner.IsVisible = _spinner.IsRunning = running;
            _mark.IsVisible = !running;
            (_mark.StrokeInk, _mark.FillInk) = s.State switch
            {
                TraceState.Done => (Tokens.Key.StatusLive, Tokens.Key.StatusLive),
                TraceState.Failed => (Tokens.Key.StatusError, Tokens.Key.StatusError),
                _ => (Tokens.Key.InkFaint, (string?)null),
            };
            var hasDetail = !string.IsNullOrEmpty(s.Detail);
            _plain.IsVisible = !hasDetail;
            _disclosure.IsVisible = hasDetail;
            _label.Text = s.Label;
            _label.Ink = s.State switch
            {
                TraceState.Pending => Tokens.Key.InkMuted,
                TraceState.Failed => Tokens.Key.StatusErrorText,
                _ => Tokens.Key.Ink,
            };
            _meta.Text = s.Meta;
            _meta.IsVisible = !string.IsNullOrEmpty(s.Meta);
            if (hasDetail)
            {
                _disclosure.Title = s.Label;
                _disclosure.Meta = s.Meta;
                _code.Code = s.Detail;
            }
            var state = s.State.ToString().ToLowerInvariant();
            SemanticProperties.SetDescription(_label, $"{s.Label}, {state}");
        }
    }
}
