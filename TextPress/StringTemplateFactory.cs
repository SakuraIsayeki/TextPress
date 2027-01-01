namespace TextPress;

/// <summary>
/// Caches reusable <see cref="StringTemplate"/> instances by name.
/// </summary>
/// <remarks>
/// Each factory keeps its own cache with no eviction. Use a fixed set of names for known configurations.
/// For concurrent callers, populate the cache at startup before sharing it, or synchronize all access
/// while adding entries.
/// </remarks>
/// <example>
/// <code>
/// var factory = new StringTemplateFactory();
/// var angles = factory.GetTemplate("angles", new StringTemplateOptions
/// {
///     StartDelimiter = "&lt;&lt;",
///     EndDelimiter = "&gt;&gt;"
/// });
/// var sameInstance = factory.GetTemplate("angles");
/// </code>
/// </example>
public class StringTemplateFactory
{
	/// <summary>
	/// Gets this factory's case-sensitive map of names to template instances.
	/// </summary>
	protected IDictionary<string, StringTemplate?> Templates { get; } = new Dictionary<string, StringTemplate?>();

	/// <summary>
	/// Gets the options used for new names when no options are supplied.
	/// These match the options of <see cref="StringTemplate.Default"/>.
	/// </summary>
	public static StringTemplateOptions DefaultOptions { get; } = new();
	
	/// <summary>
	/// Creates a factory with an empty cache.
	/// </summary>
	public StringTemplateFactory() { }

	/// <summary>
	/// Returns the template cached for a name, creating it on first use.
	/// </summary>
	/// <param name="name">A case-sensitive cache key. A null name and an empty string share one entry.</param>
	/// <param name="options">
	/// The complete configuration for a new entry, or null to use <see cref="DefaultOptions"/>.
	/// Options are ignored when the name is already cached.
	/// </param>
	/// <returns>The same <see cref="StringTemplate"/> instance for every request for this name within the factory.</returns>
	/// <exception cref="ArgumentOutOfRangeException">The options for a new entry contain invalid values.</exception>
	public StringTemplate GetTemplate(string? name, StringTemplateOptions? options = null)
	{
		name ??= "";
		
		if (!Templates.TryGetValue(name, out StringTemplate? template))
		{
			// Initialize a new StringTemplate instance and add it to the known templates.
			// If no options are provided, use the default options.
			
			template = new(options ?? DefaultOptions);
			Templates.Add(name, template);
		}

		return template!;
	}
}
