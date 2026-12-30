using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace TextPress.Benchmarks;

/// <summary>Experimental ordinal matcher for the subset of TextPress options used here.</summary>
internal sealed class SpanTemplate
{
	private readonly StringTemplateOptions _options;

	public SpanTemplate(StringTemplateOptions options)
	{
		if (string.IsNullOrWhiteSpace(options.StartDelimiter))
			throw new ArgumentOutOfRangeException(nameof(options.StartDelimiter));
		if (string.IsNullOrWhiteSpace(options.EndDelimiter))
			throw new ArgumentOutOfRangeException(nameof(options.EndDelimiter));

		// In the original regex these characters can change the structure of the negated class.
		if (options.EndDelimiter.AsSpan().ContainsAny(']', '-') ||
			options.RegexOptions is not (RegexOptions.None or RegexOptions.Compiled))
			throw new NotSupportedException("This configuration requires the regex implementation.");

		switch (options.EscapingStyle)
		{
			case VariableEscapingStyle.None or VariableEscapingStyle.DoubleDelimiters:
				break;
			case VariableEscapingStyle.StartingCharacter or VariableEscapingStyle.EndingCharacter:
				if (options.EscapeCharacter is not char escape || char.IsControl(escape))
					throw new ArgumentOutOfRangeException(nameof(options.EscapeCharacter));
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(options.EscapingStyle));
		}

		_options = options;
	}

	public string Fill(string model, IReadOnlyDictionary<string, string> values)
	{
		ArgumentNullException.ThrowIfNull(model);
		ReadOnlySpan<char> text = model;
		ReadOnlySpan<char> open = _options.StartDelimiter;
		ReadOnlySpan<char> close = _options.EndDelimiter;
		int search = 0, copied = 0, firstStart = 0;
		string? firstValue = null;
		DefaultInterpolatedStringHandler output = default;
		bool buffered = false;

		while (search < text.Length)
		{
			int offset = text[search..].IndexOf(open);
			if (offset < 0)
				break;

			int start = search + offset;
			if (_options.EscapingStyle == VariableEscapingStyle.StartingCharacter &&
				start > 0 && text[start - 1] == _options.EscapeCharacter)
			{
				search = start + 1;
				continue;
			}

			// The regex excludes every character of the closing delimiter from a name.
			// Even in DoubleDelimiters, "{{name}}" can therefore match the key "{name".
			int nameStart = start + open.Length;
			int length = text[nameStart..].IndexOfAny(close);
			if (length < 0)
				break;

			int end = nameStart + length;
			if (length == 0 || !text[end..].StartsWith(close) ||
				(_options.EscapingStyle == VariableEscapingStyle.EndingCharacter &&
				 end + close.Length < text.Length && text[end + close.Length] == _options.EscapeCharacter))
			{
				// Later names starting at or before this boundary would fail at the same place.
				// Keep possible opening delimiters that overlap it.
				search = start + length + 1;
				continue;
			}

			search = end + close.Length;
			if (!values.TryGetValue(text.Slice(nameStart, length).ToString(), out string? value))
				continue;

			// Delay buffering until the second hit. Most short templates only need one concat.
			if (firstValue is null)
			{
				firstStart = start;
				firstValue = value ?? string.Empty;
			}
			else
			{
				if (!buffered)
				{
					// Rent a reusable character buffer for multi-hit templates, including sparse ones.
					output = new DefaultInterpolatedStringHandler(model.Length, 0);
					output.AppendFormatted(text[..firstStart]);
					output.AppendLiteral(firstValue);
					buffered = true;
				}
				output.AppendFormatted(text[copied..start]);
				output.AppendLiteral(value ?? string.Empty);
			}
			copied = search;
		}

		if (firstValue is null)
			return model;

		if (!buffered)
			return string.Concat(text[..firstStart], firstValue, text[copied..]);

		output.AppendFormatted(text[copied..]);
		return output.ToStringAndClear();
	}
}
