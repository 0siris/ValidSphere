using System.Runtime.CompilerServices;
using System.Text;

namespace ValidSphere;

/// <summary>
///     Builds an interpolated failure message only when the asserted condition is <see langword="false" />.
/// </summary>
/// <remarks>
///     When the condition holds, the compiler skips every interpolation hole, so its arguments are never evaluated.
///     The append methods accept the same holes as a regular interpolated <see cref="string" />, so a call that
///     compiled against a <see cref="string" /> message overload also compiles against this handler.
/// </remarks>
[InterpolatedStringHandler]
public ref struct FailureMessageHandler {
    private readonly StringBuilder? builder;

    public FailureMessageHandler(int literalLength, int formattedCount, bool condition, out bool shouldAppend) {
        shouldAppend = !condition;
        if (shouldAppend)
            builder = new(literalLength);
    }

    public void AppendLiteral(string value) => builder?.Append(value);

    public void AppendFormatted<TValue>(TValue value, int alignment = 0, string? format = null) {
        if (builder is null)
            return;

        var text = value is IFormattable formattable ? formattable.ToString(format, null) : value?.ToString();
        AppendFormatted(text.AsSpan(), alignment);
    }

    public void AppendFormatted(object? value, int alignment = 0, string? format = null)
        => AppendFormatted<object?>(value, alignment, format);

    public void AppendFormatted(string? value, int alignment = 0, string? format = null)
        => AppendFormatted(value.AsSpan(), alignment);

    public void AppendFormatted(ReadOnlySpan<char> value, int alignment = 0, string? format = null) {
        if (builder is null)
            return;

        // A positive alignment pads on the left, a negative alignment on the right.
        var padding = Math.Abs(alignment) - value.Length;
        if (alignment > 0 && padding > 0)
            builder.Append(' ', padding);
        builder.Append(value);
        if (alignment < 0 && padding > 0)
            builder.Append(' ', padding);
    }

    public override string ToString() => builder?.ToString() ?? string.Empty;
}

/// <summary>
///     Builds an interpolated failure message only when the asserted Boolean value is <see langword="true" />.
/// </summary>
/// <remarks>
///     Used by <c>False()</c>. It inverts the value and delegates to <see cref="FailureMessageHandler" />.
/// </remarks>
[InterpolatedStringHandler]
public ref struct UnexpectedTrueMessageHandler {
    private FailureMessageHandler message;

    public UnexpectedTrueMessageHandler(int literalLength, int formattedCount, bool value, out bool shouldAppend)
        => message = new(literalLength, formattedCount, !value, out shouldAppend);

    public void AppendLiteral(string value) => message.AppendLiteral(value);

    public void AppendFormatted<TValue>(TValue value, int alignment = 0, string? format = null)
        => message.AppendFormatted(value, alignment, format);

    public void AppendFormatted(object? value, int alignment = 0, string? format = null)
        => message.AppendFormatted(value, alignment, format);

    public void AppendFormatted(string? value, int alignment = 0, string? format = null)
        => message.AppendFormatted(value, alignment, format);

    public void AppendFormatted(ReadOnlySpan<char> value, int alignment = 0, string? format = null)
        => message.AppendFormatted(value, alignment, format);

    public override string ToString() => message.ToString();
}
