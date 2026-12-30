using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using TextPress.Benchmarks;
using Xunit;

namespace TextPress.Tests;

public class SpanTemplateTests
{
	[Fact]
	public void StateIsLocalToEachFill()
	{
		var scanner = new SpanTemplate(StringTemplateFactory.DefaultOptions);
		var values = new Dictionary<string, string> { ["a"] = "One" };
		Assert.Equal("One One", scanner.Fill("{a} {a}", values));
		values["a"] = "Two";
		Assert.Equal("Two", scanner.Fill("{a}", values));
		values.Clear();
		const string missing = "{a} {a}";
		Assert.Same(missing, scanner.Fill(missing, values));
		Assert.Same(string.Empty, scanner.Fill(string.Empty, values));
	}

	[Fact]
	public void TransitionsConsumeMatchesOnceAndInOrder()
	{
		var values = new Dictionary<string, string> { ["a"] = "A", ["b"] = "B", ["empty"] = "" };
		Check(new(), "{a}{b}{a}{missing}{empty}{b}!", values, "ABA{missing}B!");
		Check(new(), "left {empty}{a} {missing} {b} right", values, "left A {missing} B right");
		Check(new(), "{missing}{a}{missing}", values, "{missing}A{missing}");
		Check(new() { StartDelimiter = "aa", EndDelimiter = "ab" }, "aaaab", values, "aaaab");
	}

	[Fact]
	public void PreconditionsRejectInvalidOrUnsupportedOptions()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => new SpanTemplate(new() { StartDelimiter = " " }));
		Assert.Throws<ArgumentOutOfRangeException>(() => new SpanTemplate(new() { EndDelimiter = "" }));
		Assert.Throws<ArgumentOutOfRangeException>(() => new SpanTemplate(new() { EscapingStyle = (VariableEscapingStyle)255 }));
		foreach (var style in new[] { VariableEscapingStyle.StartingCharacter, VariableEscapingStyle.EndingCharacter })
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new SpanTemplate(new() { EscapingStyle = style }));
			Assert.Throws<ArgumentOutOfRangeException>(() => new SpanTemplate(new() { EscapingStyle = style, EscapeCharacter = '\0' }));
		}
		foreach (var flag in new[] { RegexOptions.IgnoreCase, RegexOptions.RightToLeft, RegexOptions.Compiled | RegexOptions.Multiline })
			Assert.Throws<NotSupportedException>(() => new SpanTemplate(new() { RegexOptions = flag }));
		foreach (string close in new[] { "]", "a-z" })
			Assert.Throws<NotSupportedException>(() => new SpanTemplate(new() { EndDelimiter = close }));
	}

	[Fact]
	public void PostconditionsPreserveLegacyEscapesAndBoundaries()
	{
		var values = new Dictionary<string, string>
		{
			["x"] = "X", ["name"] = "World", ["{name"] = "Brace", ["a*b"] = "Star", [""] = "Empty"
		};
		Check(new() { EscapingStyle = VariableEscapingStyle.DoubleDelimiters },
			"{{name}} {name}", values, "Brace} World");
		Check(new() { StartDelimiter = "*{", EndDelimiter = "}*" },
			"*{a*b}* *{name}*", values, "*{a*b}* World");
		Check(new() { EscapingStyle = VariableEscapingStyle.StartingCharacter, EscapeCharacter = '$' },
			"${name} {name} ${{name}}", values, "${name} World ${World}");
		Check(new() { EscapingStyle = VariableEscapingStyle.EndingCharacter, EscapeCharacter = '$' },
			"{name}$ {name} {name}$", values, "{name}$ World {name}$");
		Check(new(), "{}{name}{unclosed", values, "{}World{unclosed");
		Check(new() { StartDelimiter = "aa", EndDelimiter = "ab" }, "aaaxab", values, "aX");
	}

	[Fact]
	public void InvariantsRespectComparersAndLeaveInsertedValuesLiteral()
	{
		var values = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			["a"] = "{B}", ["b"] = "expanded", ["🍵"] = "$1", ["x\ny"] = "line"
		});
		Check(new(), "{A} {🍵}{x\ny} {b}", values, "{B} $1line expanded");
		Check(new(), "{a}", values, "{B}");
	}

	[Fact]
	public void LivenessFindsValidTokensAfterMalformedInput()
	{
		var scanner = new SpanTemplate(new());
		var values = new Dictionary<string, string> { ["a"] = "OK" };
		var prefix = string.Concat(Enumerable.Repeat("{}", 10_000));
		var tail = new string('{', 50_000);
		Assert.Equal(prefix + "OK" + tail, scanner.Fill(prefix + "{a}" + tail, values));
	}

	[Fact]
	public void GeneratedTemplatesAgreeWithRegex()
	{
		var random = new Random(0x5EED);
		foreach (var (open, close) in new[] { ("{", "}"), ("*{", "}*"), ("<<", ">>"), ("aa", "ab"), ("|", "|"), ("$", ".") })
		foreach (var style in Enum.GetValues<VariableEscapingStyle>())
		foreach (var flags in new[] { RegexOptions.None, RegexOptions.Compiled })
		{
			var options = new StringTemplateOptions
			{
				StartDelimiter = open, EndDelimiter = close, EscapeCharacter = '!', EscapingStyle = style, RegexOptions = flags
			};
			var regex = new StringTemplate(options);
			var scanner = new SpanTemplate(options);
			var values = new Dictionary<string, string>
			{
				["a"] = "A", ["x"] = "X", ["🍵"] = "tea", [open + "x"] = "nested", ["!"] = "!"
			};
			string token = open + "x" + close;
			string[] fragments = [open, close, open[..1], close[..1], "!", "a", "x", "🍵", "\n", token,
				open + "🍵" + close, open + token + close, "!" + token, token + "!", open + close];
			for (int i = 0; i < 250; i++)
			{
				string model = string.Concat(Enumerable.Range(0, random.Next(24))
					.Select(_ => fragments[random.Next(fragments.Length)]));
				Assert.Equal(regex.Fill(model, values), scanner.Fill(model, values));
			}
		}
	}

	private static void Check(StringTemplateOptions options, string model,
		IReadOnlyDictionary<string, string> values, string expected)
	{
		Assert.Equal(expected, new StringTemplate(options).Fill(model, values));
		Assert.Equal(expected, new SpanTemplate(options).Fill(model, values));
	}
}
