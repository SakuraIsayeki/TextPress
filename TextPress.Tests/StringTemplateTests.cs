using System.Collections.ObjectModel;
using System.Collections.Generic;
using Xunit;

namespace TextPress.Tests;

public class StringTemplateTests
{
	[Fact]
	public void TestSimpleTemplate()
	{
		const string template = "Hello, {name}!";
		const string expected = "Hello, World!";

		string result = StringTemplate.Default.Fill(template, new Dictionary<string, string> { { "name", "World" } });
		Assert.Equal(expected, result);
	}
	
	[Fact]
	public void TestSimpleTemplateWithMultipleValues()
	{
		const string template = "Hello, {name}! You are {age} years old.";
		const string expected = "Hello, World! You are 42 years old.";

		string result = StringTemplate.Default.Fill(template, new Dictionary<string, string> { { "name", "World" }, { "age", "42" } });
		Assert.Equal(expected, result);
	}

	[Fact]
	public void TestUnusedVariables()
	{
		const string template = "Hello, {name}!";
		const string expected = "Hello, World!";

		StringTemplate templateEngine = new(new());
		
		Assert.Equal(expected, templateEngine.Fill(template, new Dictionary<string, string> { { "name", "World" }, { "age", "42" } }));
	}
	
	[Fact]
	public void TestWrongVariables()
	{
		const string template = "Hello, {name}!";
		const string expected = "Hello, {name}!";

		StringTemplate templateEngine = new(new() { EscapingStyle = VariableEscapingStyle.DoubleDelimiters });
		Assert.Equal(expected, templateEngine.Fill(template, new Dictionary<string, string> { { "age", "42" } }));
	}
	
	[Fact]
	public void TestRepeatedVariables()
	{
		const string template = "Hello, {name}! Hello, {name}!";
		const string expected = "Hello, World! Hello, World!";

		StringTemplate templateEngine = new(new() { EscapingStyle = VariableEscapingStyle.DoubleDelimiters });
		Assert.Equal(expected, templateEngine.Fill(template, new Dictionary<string, string> { { "name", "World" } }));
	}
	
	[Fact]
	public void TestInvalidTemplateOptions()
	{
		// Invalid delimiters
		Assert.Throws<ArgumentOutOfRangeException>(() => new StringTemplate(new() { StartDelimiter = "" }));
		Assert.Throws<ArgumentOutOfRangeException>(() => new StringTemplate(new() { EndDelimiter = "" }));
		
		// Invalid escape character
		Assert.Throws<ArgumentOutOfRangeException>(() => new StringTemplate(new() { EscapingStyle = VariableEscapingStyle.StartingCharacter, EscapeCharacter = '\0' }));
		
		// No escape character specified for escaping styles that require it
		Assert.Throws<ArgumentOutOfRangeException>(() => new StringTemplate(new() { EscapingStyle = VariableEscapingStyle.StartingCharacter }));
		Assert.Throws<ArgumentOutOfRangeException>(() => new StringTemplate(new() { EscapingStyle = VariableEscapingStyle.EndingCharacter }));
	}

	[Fact]
	public void FillReadsCurrentValuesWithoutRetainingState()
	{
		var template = StringTemplate.Default;
		var values = new Dictionary<string, string> { ["a"] = "One" };
		Assert.Equal("One One", template.Fill("{a} {a}", values));
		values["a"] = "Two";
		Assert.Equal("Two", template.Fill("{a}", values));
		values.Clear();
		const string missing = "{a} {a}";
		Assert.Same(missing, template.Fill(missing, values));
		Assert.Same(string.Empty, template.Fill(string.Empty, values));
	}

	[Theory]
	[InlineData("{a}{b}{a}{missing}{empty}{b}!", "ABA{missing}B!")]
	[InlineData("left {empty}{a} {missing} {b} right", "left A {missing} B right")]
	[InlineData("{missing}{a}{missing}", "{missing}A{missing}")]
	[InlineData("{empty}{empty}", "")]
	[InlineData("{}{a}{unclosed", "{}A{unclosed")]
	public void FillConsumesMatchesOnceInOrder(string model, string expected)
	{
		var values = new Dictionary<string, string> { ["a"] = "A", ["b"] = "B", ["empty"] = "", [""] = "unused" };
		Assert.Equal(expected, StringTemplate.Default.Fill(model, values));
	}

	[Fact]
	public void FillRespectsComparersAndLeavesInsertedValuesLiteral()
	{
		var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			["a"] = "{B}", ["b"] = "expanded", ["🍵"] = "$1", ["x\ny"] = "line"
		};
		const string model = "{A} {🍵}{x\ny} {b}";
		const string expected = "{B} $1line expanded";
		Assert.Equal(expected, StringTemplate.Default.Fill(model, values));
		Assert.Equal(expected, StringTemplate.Default.Fill(model, new ReadOnlyDictionary<string, string>(values)));
	}

	[Fact]
	public void FillSupportsCustomComparersWithoutSpanLookup()
	{
		var comparer = EqualityComparer<string>.Create(
			(x, y) => string.Equals(x, y, StringComparison.OrdinalIgnoreCase),
			key => StringComparer.OrdinalIgnoreCase.GetHashCode(key));
		var values = new Dictionary<string, string>(comparer) { ["a"] = "A" };

		Assert.Equal("A{missing}", StringTemplate.Default.Fill("{A}{missing}", values));
	}

	[Fact]
	public void FillHonorsReimplementedDictionaryLookup()
	{
		Assert.Equal("custom", StringTemplate.Default.Fill("{name}", new CustomDictionary()));
	}

	private sealed class CustomDictionary : Dictionary<string, string>, IReadOnlyDictionary<string, string>
	{
		bool IReadOnlyDictionary<string, string>.TryGetValue(string key, out string value)
		{
			value = "custom";
			return true;
		}
	}

	[Fact]
	public void FillRecoversAfterMalformedTokens()
	{
		var prefix = string.Concat(Enumerable.Repeat("{}", 10_000));
		var tail = new string('{', 50_000);
		var values = new Dictionary<string, string> { ["a"] = "OK" };
		Assert.Equal(prefix + "OK" + tail, StringTemplate.Default.Fill(prefix + "{a}" + tail, values));
	}

	[Fact]
	public void LargeNamesCanShrinkToAnEmptyResult()
	{
		string name = new('x', 100_000);
		var values = new Dictionary<string, string> { [name] = "" };
		string placeholder = "{" + name + "}";
		Assert.Equal(string.Empty, StringTemplate.Default.Fill(placeholder + placeholder, values));
	}

	[Fact]
	public void FillRejectsNullArguments()
	{
		Assert.Throws<ArgumentNullException>(() => StringTemplate.Default.Fill(null!, new Dictionary<string, string>()));
		Assert.Throws<ArgumentNullException>(() => StringTemplate.Default.Fill("text", null!));
	}
}
