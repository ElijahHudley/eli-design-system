// Depends on: nothing beyond the foundation.
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;

namespace StudioEli;

/// <summary>
/// One local rule on a FormField (maui/11-FORMS.md, Local rules). Returns the error message, or null when the value
/// passes. Messages are data the person reads, so keep them short and say what failed.
/// </summary>
public interface IFieldValidator
{
    string? Validate(object? value);
}

/// <summary>A rule that has to wait for an answer, such as a server check. Debounced and cancellable.</summary>
public interface IAsyncFieldValidator
{
    /// <summary>The wait after the last change before the check runs while typing.</summary>
    TimeSpan Debounce { get; }

    Task<string?> ValidateAsync(object? value, CancellationToken cancellationToken);
}

/// <summary>The value checks shared by the rules: what counts as empty and how a value reads as text.</summary>
public static class FieldValue
{
    /// <summary>Null, blank text, false, or an empty collection.</summary>
    public static bool IsEmpty(object? value) => value switch
    {
        null => true,
        string s => string.IsNullOrWhiteSpace(s),
        bool b => !b,
        ICollection c => c.Count == 0,
        IEnumerable e => !e.Cast<object?>().Any(),
        _ => false,
    };

    public static string Text(object? value) => value switch
    {
        null => "",
        string s => s,
        IFormattable f => f.ToString(null, CultureInfo.CurrentCulture),
        _ => value.ToString() ?? "",
    };

    public static double? Number(object? value) => value switch
    {
        double d => d,
        float f => f,
        int i => i,
        long l => l,
        decimal m => (double)m,
        string s when double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out var parsed) => parsed,
        _ => null,
    };
}

/// <summary>The value must not be empty. FormField.IsRequired adds this rule first by itself.</summary>
public sealed class RequiredRule(string message = "Required") : IFieldValidator
{
    public string Message { get; init; } = message;
    public string? Validate(object? value) => FieldValue.IsEmpty(value) ? Message : null;
}

/// <summary>At least <see cref="Length"/> characters. An empty value passes; pair with Required.</summary>
public sealed class MinLengthRule(int length, string? message = null) : IFieldValidator
{
    public int Length { get; } = length;
    public string Message { get; init; } = message ?? $"Min {length} characters";
    public string? Validate(object? value) => FieldValue.IsEmpty(value) || FieldValue.Text(value).Length >= Length ? null : Message;
}

/// <summary>At most <see cref="Length"/> characters.</summary>
public sealed class MaxLengthRule(int length, string? message = null) : IFieldValidator
{
    public int Length { get; } = length;
    public string Message { get; init; } = message ?? $"Max {length} characters";
    public string? Validate(object? value) => FieldValue.Text(value).Length <= Length ? null : Message;
}

/// <summary>The whole value must match a regular expression. An empty value passes.</summary>
public sealed class PatternRule(string pattern, string message = "Invalid format") : IFieldValidator
{
    readonly Regex _regex = new($"^(?:{pattern})$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(250));
    public string Message { get; init; } = message;
    public string? Validate(object? value) => FieldValue.IsEmpty(value) || _regex.IsMatch(FieldValue.Text(value)) ? null : Message;
}

/// <summary>A number between Min and Max, both included. An empty value passes; text that is not a number fails.</summary>
public sealed class RangeRule(double min, double max, string? message = null) : IFieldValidator
{
    public double Min { get; } = min;
    public double Max { get; } = max;
    public string Message { get; init; } = message ?? $"{min.ToString(CultureInfo.CurrentCulture)} to {max.ToString(CultureInfo.CurrentCulture)}";
    public string? Validate(object? value)
    {
        if (FieldValue.IsEmpty(value)) return null;
        return FieldValue.Number(value) is { } n && n >= Min && n <= Max ? null : Message;
    }
}

/// <summary>An email address of the form name@domain.tld. An empty value passes.</summary>
public sealed class EmailRule(string message = "Invalid email") : IFieldValidator
{
    static readonly Regex Shape = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(250));
    public string Message { get; init; } = message;
    public string? Validate(object? value) => FieldValue.IsEmpty(value) || Shape.IsMatch(FieldValue.Text(value)) ? null : Message;
}

/// <summary>A rule written as a delegate.</summary>
public sealed class CustomRule(Func<object?, string?> rule) : IFieldValidator
{
    public string? Validate(object? value) => rule(value);
}

/// <summary>An asynchronous rule written as a delegate. Runs after the synchronous rules pass.</summary>
public sealed class AsyncCustomRule(Func<object?, CancellationToken, Task<string?>> rule) : IAsyncFieldValidator
{
    public TimeSpan Debounce { get; init; } = TimeSpan.FromMilliseconds(400);
    public Task<string?> ValidateAsync(object? value, CancellationToken cancellationToken) => rule(value, cancellationToken);
}
