using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using TextPress;

if (RuntimeFeature.IsDynamicCodeSupported)
	throw new InvalidOperationException("Run the published Native AOT executable.");

var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
	["name"] = "Ada",
	["other"] = "{name}"
};

Check("Ada {name} {missing}", StringTemplate.Default.Fill("{NAME} {other} {missing}", values));

var factory = new StringTemplateFactory();
var doubled = factory.GetTemplate("doubled", new() { EscapingStyle = VariableEscapingStyle.DoubleDelimiters });
Check("{{name}} Ada", doubled.Fill("{{name}} {name}", values));

var options = new StringTemplateOptions
{
	StartDelimiter = "[[", EndDelimiter = "]]", EscapeCharacter = '!',
	EscapingStyle = VariableEscapingStyle.StartingCharacter
};
var wrapped = new ReadOnlyDictionary<string, string>(values);
Check("![[name]] Ada", factory.GetTemplate("prefix", options).Fill("![[name]] [[name]]", wrapped));
var suffix = factory.GetTemplate("suffix", options with { EscapingStyle = VariableEscapingStyle.EndingCharacter });
Check("[[name]]! Ada", suffix.Fill("[[name]]! [[name]]", wrapped));

Console.WriteLine("Native AOT passed for all four escape modes.");

static void Check(string expected, string actual)
{
	if (actual != expected)
		throw new InvalidOperationException($"Expected '{expected}', got '{actual}'.");
}
