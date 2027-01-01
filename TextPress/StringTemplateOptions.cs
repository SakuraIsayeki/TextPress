namespace TextPress;

/// <summary>Configures how a <see cref="StringTemplate"/> recognizes placeholders.</summary>
/// <remarks>
/// Use <c>new StringTemplateOptions()</c> to initialize the delimiters. The zero-initialized
/// <c>default(StringTemplateOptions)</c> has null delimiters and fails validation when the renderer is created.
/// Delimiter matching is ordinal and case-sensitive. Use the dictionary's comparer to control name matching.
/// </remarks>
public record struct StringTemplateOptions
{
	/// <summary>Initializes brace delimiters with no escaping.</summary>
	public StringTemplateOptions() { }

	/// <summary>Gets or initializes the literal opening delimiter. Defaults to <c>{</c>.</summary>
	/// <remarks>Both delimiters must contain at least one non-whitespace character.</remarks>
	public string StartDelimiter { get; init; } = "{";

	/// <summary>Gets or initializes the literal closing delimiter. Defaults to <c>}</c>.</summary>
	/// <remarks>
	/// Names cannot contain any character from the closing delimiter. For example, with <c>}*</c>
	/// as the delimiter, neither <c>}</c> nor <c>*</c> can appear in the name.
	/// </remarks>
	public string EndDelimiter { get; init; } = "}";

	/// <summary>Gets or initializes the prefix or suffix character. Defaults to null.</summary>
	/// <remarks>
	/// Set a non-control character for <see cref="VariableEscapingStyle.StartingCharacter"/> or
	/// <see cref="VariableEscapingStyle.EndingCharacter"/>. The other styles ignore this setting.
	/// </remarks>
	public char? EscapeCharacter { get; init; } = null;

	/// <summary>Gets or initializes the escaping rule. Defaults to <see cref="VariableEscapingStyle.None"/>.</summary>
	public VariableEscapingStyle EscapingStyle { get; init; } = VariableEscapingStyle.None;
}

/// <summary>
/// Selects how <see cref="StringTemplate.Fill"/> recognizes literal placeholders. Escape markers remain in the output.
/// </summary>
public enum VariableEscapingStyle : byte
{
	/// <summary>Recognize placeholders without checking for an escape character.</summary>
	None,

	/// <summary>
	/// Doubled delimiters keep <c>{{name}}</c> literal unless the dictionary contains the key <c>{name</c>.
	/// </summary>
	/// <remarks>
	/// To escape both openers, use <see cref="EndingCharacter"/> with the escape character
	/// immediately after the first closing delimiter.
	/// </remarks>
	DoubleDelimiters,

	/// <summary>Skip the opening delimiter immediately after <see cref="StringTemplateOptions.EscapeCharacter"/>.</summary>
	/// <remarks>
	/// With <c>$</c> as the prefix, <c>${name}</c> stays literal. In <c>${{name}}</c> the inner <c>{name}</c> can still match.
	/// </remarks>
	StartingCharacter,

	/// <summary>Skip a placeholder immediately followed by <see cref="StringTemplateOptions.EscapeCharacter"/>.</summary>
	/// <remarks>With <c>$</c> as the suffix, both <c>{name}$</c> and <c>{{name}$}</c> stay literal.</remarks>
	EndingCharacter
}
