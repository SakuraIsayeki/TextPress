using BenchmarkDotNet.Attributes;

namespace TextPress.Benchmarks;

[MemoryDiagnoser]
public class StringTemplateBenchmarks
{
	public enum Scenario
	{
		Single, Multiple, Adjacent, Missing, Plain, Double, Prefix, Suffix, Custom, Long, Sparse, Malformed
	}

	[ParamsAllValues]
	public Scenario Input { get; set; }

	private readonly IReadOnlyDictionary<string, string> _values = new Dictionary<string, string>
	{
		["name"] = "World",
		["age"] = "42"
	};

	private string _model = null!;
	private StringTemplate _original = null!;
	private SingleLookupTemplate _control = null!;
	private SpanTemplate _scanner = null!;

	[GlobalSetup]
	public void Setup()
	{
		var defaults = StringTemplateFactory.DefaultOptions;
		(_model, StringTemplateOptions options) = Input switch
		{
			Scenario.Single => ("Hello, {name}!", defaults),
			Scenario.Multiple => ("Hello, {name}! You are {age} years old.", defaults),
			Scenario.Adjacent => ("{name}{name}{age}{name}", defaults),
			Scenario.Missing => ("Hello, {missing}!", defaults),
			Scenario.Plain => ("Hello, World!", defaults),
			Scenario.Double => ("Hello, {{name}} and {name}!", defaults with
			{
				EscapingStyle = VariableEscapingStyle.DoubleDelimiters
			}),
			Scenario.Prefix => ("Hello, ${name} and {name}!", defaults with
			{
				EscapingStyle = VariableEscapingStyle.StartingCharacter, EscapeCharacter = '$'
			}),
			Scenario.Suffix => ("Hello, {name}$ and {name}!", defaults with
			{
				EscapingStyle = VariableEscapingStyle.EndingCharacter, EscapeCharacter = '$'
			}),
			Scenario.Custom => ("Hello, !${name}* and ${name}*!", defaults with
			{
				StartDelimiter = "${", EndDelimiter = "}*",
				EscapingStyle = VariableEscapingStyle.StartingCharacter, EscapeCharacter = '!'
			}),
			Scenario.Long => (string.Concat(Enumerable.Repeat("{name} ({age}) {missing}\n", 128)), defaults),
			Scenario.Sparse => ("{name}" + new string('x', 8192) + "{age}", defaults),
			Scenario.Malformed => ("{}" + new string('{', 512), defaults),
			_ => throw new ArgumentOutOfRangeException(nameof(Input))
		};

		_original = new(options);
		_control = new(options);
		_scanner = new(options);

		string expected = Original();
		if (SingleLookup() != expected)
			throw new InvalidOperationException($"Output mismatch for {Input} in the single-lookup regex control.");
		if (Span() != expected)
			throw new InvalidOperationException($"Output mismatch for {Input} in the span matcher.");
	}

	[Benchmark(Baseline = true)] public string Original() => _original.Fill(_model, _values);
	[Benchmark] public string SingleLookup() => _control.Render(_model, _values);
	[Benchmark] public string Span() => _scanner.Fill(_model, _values);

	// Reuse the production pattern and change only the dictionary lookup.
	private sealed class SingleLookupTemplate(StringTemplateOptions options) : StringTemplate(options)
	{
		public string Render(string model, IReadOnlyDictionary<string, string> values) =>
			TemplateRegex.Replace(model, match =>
				values.TryGetValue(match.Groups["variable"].Value, out var value) ? value : match.Value);
	}
}

[MemoryDiagnoser]
public class ConstructionBenchmarks
{
	private static readonly StringTemplateOptions Options = StringTemplateFactory.DefaultOptions;

	[Benchmark(Baseline = true)] public object CompiledRegex() => new StringTemplate(Options);
	[Benchmark] public object Span() => new SpanTemplate(Options);
}
