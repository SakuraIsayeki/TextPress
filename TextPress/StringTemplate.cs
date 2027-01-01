using System.Runtime.CompilerServices;

namespace TextPress;

/// <summary>
/// Fills named placeholders in a template supplied at runtime using values from a string dictionary.
/// </summary>
/// <remarks>
/// Use <see cref="Default"/> for <c>{name}</c> placeholders in text loaded from a file, setting or database.
/// The instance holds the matching rules. Pass new text to <see cref="Fill"/> whenever the wording changes.
/// Delimiters are literal and case-sensitive. The dictionary determines how names compare.
/// </remarks>
/// <example>
/// <code>
/// var values = new Dictionary&lt;string, string&gt; { ["name"] = "Ada" };
/// string text = StringTemplate.Default.Fill("Hello, {name}!", values);
/// // text is "Hello, Ada!"
/// </code>
/// </example>
public class StringTemplate
{
	/// <summary>Gets a copy of the validated rules used for each call to <see cref="Fill"/>.</summary>
	public StringTemplateOptions Options { get; }

	/// <summary>Gets the shared renderer for <c>{name}</c> placeholders with no escaping.</summary>
	public static StringTemplate Default { get; } = new(new());

	/// <summary>Creates a reusable renderer with the supplied matching rules.</summary>
	/// <param name="options">The delimiters and escaping settings to use.</param>
	/// <exception cref="ArgumentOutOfRangeException">
	/// A delimiter is null, empty or whitespace, the escaping style is invalid, or a required escape
	/// character is missing or is a control character.
	/// </exception>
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

	/// <summary>Replaces known placeholders in a single left-to-right pass over the model.</summary>
	/// <param name="model">The input text. Each name is a dictionary key, even if it resembles a C# expression.</param>
	/// <param name="values">Names without delimiters and their replacement strings. The dictionary controls case sensitivity.</param>
	/// <returns>
	/// The rendered text, with unknown and escaped placeholders left as written. If no key resolves,
	/// returns the original <paramref name="model"/> instance.
	/// </returns>
	/// <remarks>
	/// Names retain whitespace. Replacements are inserted literally, so a value containing <c>{other}</c>
	/// or <c>$1</c> remains unchanged. Format and encode values for their destination before calling.
	/// </remarks>
	/// <exception cref="ArgumentNullException"><paramref name="model"/> or <paramref name="values"/> is null.</exception>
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
