using Xunit;

namespace TextPress.Tests;

public class StringTemplateFactoryTests
{
	[Fact]
	public void TestFactoryReturnsNewTemplate()
	{
		StringTemplateFactory factory = new();
		StringTemplate template = factory.GetTemplate("");

		Assert.IsType<StringTemplate>(template);
	}
	
	[Fact]
	public void TestFactoryReturnsSameNamedTemplate()
	{
		StringTemplateFactory factory = new();
		StringTemplate template = factory.GetTemplate("something");
		StringTemplate template2 = factory.GetTemplate("something");

		Assert.Same(template, template2);
	}
	
	[Fact]
	public void TestFactoryReturnsDifferentNamedTemplates()
	{
		StringTemplateFactory factory = new();
		StringTemplate template = factory.GetTemplate("something");
		StringTemplate template2 = factory.GetTemplate("something else");

		Assert.NotSame(template, template2);
	}

	[Fact]
	public void NamedTemplatesKeepTheirOriginalMatchingRules()
	{
		var factory = new StringTemplateFactory();
		var values = new Dictionary<string, string> { ["name"] = "Ada" };
		var template = factory.GetTemplate("brackets", new() { StartDelimiter = "[[", EndDelimiter = "]]" });

		Assert.Same(template, factory.GetTemplate("brackets", new StringTemplateOptions()));
		Assert.Equal("Ada {name}", factory.GetTemplate("brackets").Fill("[[name]] {name}", values));
		Assert.Equal("[[name]] Ada", factory.GetTemplate(null).Fill("[[name]] {name}", values));
		Assert.Equal(StringTemplate.Default.Options, StringTemplateFactory.DefaultOptions);
	}
}
