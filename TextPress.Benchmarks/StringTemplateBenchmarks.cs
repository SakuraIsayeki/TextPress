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

	private readonly Dictionary<string, string> _values = new()
	{
		["name"] = "World",
		["age"] = "42"
	};

	private string _model = null!;
	private StringTemplate _template = null!;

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

		_template = new(options);
	}

	[Benchmark]
	public string Fill() => _template.Fill(_model, _values);
}

[MemoryDiagnoser]
public class ConstructionBenchmarks
{
	[Benchmark]
	public StringTemplate Create() => new(StringTemplateFactory.DefaultOptions);
}
