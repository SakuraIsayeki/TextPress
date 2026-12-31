using System.Runtime.CompilerServices;

namespace TextPress;

/// <summary>Substitutes named variables in text using literal, case-sensitive delimiters.</summary>
public class StringTemplate
{
	public StringTemplateOptions Options { get; }

	public static StringTemplate Default { get; } = new(new());

	/// <exception cref="ArgumentOutOfRangeException">A delimiter or escape setting is invalid.</exception>
	public StringTemplate(StringTemplateOptions options)
	{
		if (string.IsNullOrWhiteSpace(options.StartDelimiter))
			throw new ArgumentOutOfRangeException(nameof(options.StartDelimiter), "The opening delimiter must contain a non-whitespace character.");
		if (string.IsNullOrWhiteSpace(options.EndDelimiter))
			throw new ArgumentOutOfRangeException(nameof(options.EndDelimiter), "The closing delimiter must contain a non-whitespace character.");

		switch (options.EscapingStyle)
		{
			case VariableEscapingStyle.None or VariableEscapingStyle.DoubleDelimiters:
				break;
			case VariableEscapingStyle.StartingCharacter or VariableEscapingStyle.EndingCharacter:
				if (options.EscapeCharacter is not char escape || char.IsControl(escape))
					throw new ArgumentOutOfRangeException(nameof(options.EscapeCharacter),
						"Prefix and suffix escaping require a non-control escape character.");
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(options.EscapingStyle), options.EscapingStyle,
					"Choose a defined VariableEscapingStyle value.");
		}

		Options = options;
	}

	/// <summary>Replaces known variables once, leaving unknown and escaped text untouched.</summary>
	/// <remarks>Variable names are compared by <paramref name="values"/>. Inserted values are never rescanned.</remarks>
	public string Fill(string model, IReadOnlyDictionary<string, string> values)
	{
		ArgumentNullException.ThrowIfNull(model);
		ArgumentNullException.ThrowIfNull(values);

		var matches = new Matcher(model, Options, values);
		if (!matches.TryNext(out int first, out string firstValue))
			return model;

		int copied = matches.Position;
		if (!matches.TryNext(out int start, out string value))
			return string.Concat(model.AsSpan(0, first), firstValue, model.AsSpan(copied));

		// Only multi-replacement templates need a buffer. Return it even if a later lookup throws.
		int literalLength = first + (start - copied);
		var output = new DefaultInterpolatedStringHandler(literalLength, 2);
		try
		{
			output.AppendFormatted(model.AsSpan(0, first));
			output.AppendLiteral(firstValue);
			do
			{
				output.AppendFormatted(model.AsSpan(copied, start - copied));
				output.AppendLiteral(value);
				copied = matches.Position;
			}
			while (matches.TryNext(out start, out value));

			output.AppendFormatted(model.AsSpan(copied));
			return output.ToString();
		}
		finally
		{
			output.Clear();
		}
	}

	private ref struct Matcher
	{
		private readonly ReadOnlySpan<char> _text;
		private readonly StringTemplateOptions _options;
		private readonly IReadOnlyDictionary<string, string> _values;
		private readonly Dictionary<string, string>.AlternateLookup<ReadOnlySpan<char>> _lookup;

		public int Position { get; private set; }

		public Matcher(ReadOnlySpan<char> text, StringTemplateOptions options, IReadOnlyDictionary<string, string> values)
		{
			_text = text;
			_options = options;
			_values = values;

			// A subclass can reimplement IReadOnlyDictionary. Preserve its lookup semantics.
			if (values.GetType() == typeof(Dictionary<string, string>))
				((Dictionary<string, string>)values).TryGetAlternateLookup(out _lookup);
		}

		public bool TryNext(out int start, out string value)
		{
			ReadOnlySpan<char> open = _options.StartDelimiter;
			ReadOnlySpan<char> close = _options.EndDelimiter;
			while (Position < _text.Length)
			{
				int offset = _text[Position..].IndexOf(open);
				if (offset < 0)
					break;

				start = Position + offset;
				if (_options.EscapingStyle == VariableEscapingStyle.StartingCharacter &&
					start > 0 && _text[start - 1] == _options.EscapeCharacter)
				{
					Position = start + 1;
					continue;
				}

				// For compatibility, any character in the closing delimiter ends a candidate name.
				// Doubled openers leave the second opener in the name, e.g. "{{x}}" looks up "{x".
				int nameStart = start + open.Length;
				int length = _text[nameStart..].IndexOfAny(close);
				if (length < 0)
					break;

				int end = nameStart + length;
				if (length == 0 || !_text[end..].StartsWith(close) ||
					(_options.EscapingStyle == VariableEscapingStyle.EndingCharacter &&
					 end + close.Length < _text.Length && _text[end + close.Length] == _options.EscapeCharacter))
				{
					// Skip names that would fail at the same boundary, keeping overlapping openers.
					Position = start + length + 1;
					continue;
				}

				Position = end + close.Length;
				var name = _text.Slice(nameStart, length);
				bool found = _lookup.Dictionary is not null
					? _lookup.TryGetValue(name, out string? replacement)
					: _values.TryGetValue(name.ToString(), out replacement);
				if (found)
				{
					value = replacement ?? string.Empty;
					return true;
				}
			}

			start = 0;
			value = string.Empty;
			return false;
		}
	}
}
