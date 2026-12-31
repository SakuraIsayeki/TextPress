using System.Collections.Generic;
using Xunit;

namespace TextPress.Tests;

public class StringTemplateOptionsTests
{
	[Fact]
	public void TestTemplateOptionsRetention()
	{
		StringTemplateOptions options = new() { StartDelimiter = "<<", EndDelimiter = ">>" };
		StringTemplate template = new(options);
		
		Assert.Equal(options, template.Options);
	}
	
	[Fact]
	public void TestDoubleEscapedTemplate()
	{
		const string template = "Hello, {name}! Hello {{name}}!";
		const string expected = "Hello, world! Hello {{name}}!";

		StringTemplate templateEngine = new(new() { EscapingStyle = VariableEscapingStyle.DoubleDelimiters });
		Assert.Equal(expected, templateEngine.Fill(template, new Dictionary<string, string> { { "name", "world" } }));
	}
	
	[Fact]
	public void TestStartEscapedTemplate()
	{
		const string template = "Hello, {name}! Hello ${name}!";
		const string expected = "Hello, world! Hello ${name}!";

		StringTemplate templateEngine = new(new()
		{
			EscapingStyle = VariableEscapingStyle.StartingCharacter, 
			EscapeCharacter = '$'
		});
		
		Assert.Equal(VariableEscapingStyle.StartingCharacter, templateEngine.Options.EscapingStyle);
		Assert.Equal('$', templateEngine.Options.EscapeCharacter);
		Assert.Equal(expected, templateEngine.Fill(template, new Dictionary<string, string> { { "name", "world" } }));
	}
	
	[Fact]
	public void TestEndEscapedTemplate()
	{
		const string template = "Hello, {name}! Hello {name}$!";
		const string expected = "Hello, world! Hello {name}$!";

		StringTemplate templateEngine = new(new()
		{
			EscapingStyle = VariableEscapingStyle.EndingCharacter, 
			EscapeCharacter = '$'
		});
		
		Assert.Equal(VariableEscapingStyle.EndingCharacter, templateEngine.Options.EscapingStyle);
		Assert.Equal('$', templateEngine.Options.EscapeCharacter);
		Assert.Equal(expected, templateEngine.Fill(template, new Dictionary<string, string> { { "name", "world" } }));
	}
	
	[Fact]
	public void TestMulticharDelimitersTemplate()
	{
		const string template = "Hello, *{name}*! Hello {name}!";
		const string expected = "Hello, world! Hello {name}!";

		StringTemplate templateEngine = new(new()
		{
			EscapingStyle = VariableEscapingStyle.DoubleDelimiters, 
			StartDelimiter = "*{",
			EndDelimiter = "}*"
		});
		
		Assert.Equal(VariableEscapingStyle.DoubleDelimiters, templateEngine.Options.EscapingStyle);
		Assert.Equal("*{", templateEngine.Options.StartDelimiter);
		Assert.Equal("}*", templateEngine.Options.EndDelimiter);
		Assert.Equal(expected, templateEngine.Fill(template, new Dictionary<string, string> { { "name", "world" } }));
	}

	[Theory]
	[InlineData("*{", "}*", "*{a*b}* *{name}*", "*{a*b}* World")]
	[InlineData("aa", "ab", "aaaxab", "aX")]
	[InlineData("[[", "]]", "[[name]][[x]]", "WorldX")]
	[InlineData("(", "-", "(name-", "World")]
	[InlineData("|", "|", "|x||name|", "XWorld")]
	public void FillPreservesDelimiterBoundaries(string open, string close, string model, string expected)
	{
		var template = new StringTemplate(new() { StartDelimiter = open, EndDelimiter = close });
		var values = new Dictionary<string, string> { ["x"] = "X", ["name"] = "World", ["a*b"] = "Star" };
		Assert.Equal(expected, template.Fill(model, values));
	}

	[Fact]
	public void DoubleDelimitersPreserveNamesBeginningWithAnOpener()
	{
		var template = new StringTemplate(new() { EscapingStyle = VariableEscapingStyle.DoubleDelimiters });
		var values = new Dictionary<string, string> { ["name"] = "World", ["{name"] = "Brace" };
		Assert.Equal("Brace} World", template.Fill("{{name}} {name}", values));
	}

	[Theory]
	[InlineData(VariableEscapingStyle.StartingCharacter, "${name} {name} ${{name}}", "${name} World ${World}")]
	[InlineData(VariableEscapingStyle.EndingCharacter, "{name}$ {name} {{name}$} {name}$", "{name}$ World {{name}$} {name}$")]
	public void FillChecksEscapesOnOriginalText(VariableEscapingStyle style, string model, string expected)
	{
		var template = new StringTemplate(new() { EscapingStyle = style, EscapeCharacter = '$' });
		Assert.Equal(expected, template.Fill(model, new Dictionary<string, string> { ["name"] = "World", ["{name"] = "Brace" }));
	}

	[Fact]
	public void InvalidSettingsAreRejectedAtConstruction()
	{
		Assert.Throws<ArgumentOutOfRangeException>("StartDelimiter", () => new StringTemplate(default));
		Assert.Throws<ArgumentOutOfRangeException>("EndDelimiter", () => new StringTemplate(new() { EndDelimiter = " " }));
		Assert.Throws<ArgumentOutOfRangeException>("EscapingStyle", () => new StringTemplate(new() { EscapingStyle = (VariableEscapingStyle)255 }));
		var error = Assert.Throws<ArgumentOutOfRangeException>("EscapeCharacter", () => new StringTemplate(new()
		{
			EscapingStyle = VariableEscapingStyle.EndingCharacter, EscapeCharacter = '\n'
		}));
		Assert.Contains("non-control", error.Message);
	}
}
