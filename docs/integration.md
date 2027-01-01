# Integrating TextPress into an application

[Quick start](../README.md#get-started) · [Template syntax](template-syntax.md) · [ASP.NET Core example](#use-aspnet-core-configuration) · [Testing](#test-the-rendered-text)

A dynamic template lets the person writing the message choose the wording and placement of fields. Your application decides which fields exist and how to format them. For example, a store can offer detailed receipts and short payment confirmations using the same order data.

| Where does the wording come from? | How to render it |
| --- | --- |
| A C# source file, with values known only at runtime | Use interpolation such as `$"Order #{order.Id}"`. The compiler checks the member access. |
| A file, database row, configuration value or translation selected at runtime | Pass the loaded string and a dictionary to `Fill`. The template can change without recompiling. |
| A mix of fixed and editable text | Use interpolation for each calculated value or row, then put the result in a named field. |

A runtime model containing `{order.Id}` asks TextPress to look up the literal key `order.Id`. It never evaluates C# expressions. Publish simple names such as `order` and `total` to your template authors so that refactoring an application class doesn't break saved templates.

## Render two files with the same code

Run these commands from the repository root with the .NET 10 SDK. The sample uses a project reference, so you can run it without installing the TextPress package separately.

```sh
dotnet run --project samples/Receipt
dotnet run --project samples/Receipt --no-build -- samples/Receipt/Templates/Summary.txt
```

The first command reads [Receipt.txt](../samples/Receipt/Templates/Receipt.txt) and prints a detailed receipt.

```text
Hi Ada,

Thanks for order #1042!

- 2 x Notebook (9.00 USD)
- 3 x Pen (3.75 USD)

You paid 12.75 USD.
```

The second reads [Summary.txt](../samples/Receipt/Templates/Summary.txt). It rearranges the same fields and omits the item list.

```text
Thanks, Ada! We received 12.75 USD for order #1042.
```

Try saving `{customer} paid {total} for order #{order}.` as `custom.txt` in the repository root. Run `dotnet run --project samples/Receipt --no-build -- custom.txt`. Edit the sentence and rerun the same command to see the new wording.

### Load the model

[Program.cs](../samples/Receipt/Program.cs) reads an explicit file path when you provide one. Otherwise, it finds its bundled template relative to `AppContext.BaseDirectory`. This keeps the default path independent of the directory you launch the application from.

For a console app, place your text files in `Templates` and add this item group inside the `Project` element of the [project file](../samples/Receipt/Receipt.csproj).

```xml
<ItemGroup>
  <None Update="Templates/*.txt"
        CopyToOutputDirectory="PreserveNewest"
        CopyToPublishDirectory="PreserveNewest" />
</ItemGroup>
```

The bundled files are copies. If you edit a source file after building, rebuild to refresh the copy or pass the edited path directly as shown above.

For a long-running application, decide **when new wording takes effect**.

- For fixed text bundled with a release, load it once at startup.
- For an editable database template, load the current version by message name and locale. If you cache it, refresh that entry when a new version is published.
- For a configuration setting, read the current value at render time. The [web example](#use-aspnet-core-configuration) follows this approach.

TextPress accepts a string from any of these sources. The application handles loading, access to the source, missing files and refreshes. Changing the wording requires only a new `model` argument. Changing the placeholder syntax requires a different `StringTemplate`.

## Prepare the values

The receipt's [C# code](../samples/Receipt/Program.cs) exposes four fields. They form the contract between the application and the author of the text file.

| Placeholder | Supplied value | Preparation |
| --- | --- | --- |
| `{customer}` | `Ada` | Display name |
| `{order}` | `1042` | Identifier preserved as a string |
| `{items}` | One line per purchase | Interpolate the quantity, item name and line total, then join the rows with newlines. |
| `{total}` | `12.75 USD` | Sum decimal amounts and format with two fractional digits and a currency code. |

Use an explicit culture when formatting amounts and dates. The sample uses `CultureInfo.InvariantCulture` for predictable output. For localized receipts, select the translated model and format its values with the recipient's culture. Keep the keys stable across languages.

Check required fields before rendering. An absent key leaves its placeholder visible, while an empty string removes it. For optional text, decide whether to supply a fallback, an empty string or a different model. Include only fields the template author is allowed to display.

### Match the output format

TextPress inserts strings literally. The receipt and web examples both produce plain text. For HTML text inside an element, encode the values with `System.Text.Encodings.Web.HtmlEncoder.Default.Encode` before substitution into trusted markup. Other contexts, such as URLs, need their own encoding. See [ASP.NET Core's output encoding guidance](https://learn.microsoft.com/en-us/aspnet/core/security/cross-site-scripting?view=aspnetcore-10.0). For JSON, pass the rendered message to a serializer as a string property.

## Reuse named configurations

If every message uses `{name}` syntax, reuse `StringTemplate.Default`. For a single alternative syntax, construct [a custom renderer](template-syntax.md#change-the-delimiters) once. A `StringTemplateFactory` is useful when multiple sources follow different conventions.

This complete console example uses names for two **syntax configurations**. The first renderer handles both a receipt and a reminder. The factory stores neither message.

```csharp
using System;
using System.Collections.Generic;
using TextPress;

var factory = new StringTemplateFactory();
var standard = factory.GetTemplate("standard");
var partner = factory.GetTemplate("partner", StringTemplateFactory.DefaultOptions with
{
    StartDelimiter = "<<",
    EndDelimiter = ">>"
});

var values = new Dictionary<string, string> { ["order"] = "1042" };
Console.WriteLine(standard.Fill("Receipt for #{order}", values));
Console.WriteLine(standard.Fill("Reminder for #{order}", values));
Console.WriteLine(partner.Fill("Shipment <<order>>", values));
Console.WriteLine(ReferenceEquals(partner, factory.GetTemplate("partner")));
```

```text
Receipt for #1042
Reminder for #1042
Shipment 1042
True
```

The cache belongs to one factory instance. Names are case-sensitive, and `null` and `""` refer to the same entry. The first call for a name sets its options. Later calls return the original renderer even if you pass different options. A new name without options uses `StringTemplateFactory.DefaultOptions`.

Create a fixed set of renderers at startup. The factory uses a dictionary without eviction, so using one name per order or per revision grows the cache indefinitely. If entries can be added concurrently, synchronize every access to the factory. A simpler approach is to give request handlers the already constructed renderers. Build a fresh values dictionary per request and keep it unchanged during `Fill`.

## Use ASP.NET Core configuration

This minimal API serves an editable pickup notice. The renderer is shared. Each request reads the current message from configuration and supplies its own values.

In an empty directory, create a web project and add TextPress.

```sh
dotnet new web -n NoticeApi -f net10.0
cd NoticeApi
dotnet add package TextPress
```

For this demo, replace `appsettings.json` with the following content.

```json
{
  "Messages": {
    "Ready": "Hi {customer}, order #{order} is ready!"
  }
}
```

Replace `Program.cs` with the following code. The web project supplies ASP.NET Core and its default implicit imports.

```csharp
using TextPress;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(StringTemplate.Default);
builder.Services.AddSingleton<OrderMessages>();

var app = builder.Build();

app.MapGet("/orders/{order}/notice",
    (string order, string customer, IConfiguration config, OrderMessages messages) =>
    {
        if (string.IsNullOrWhiteSpace(order) || string.IsNullOrWhiteSpace(customer))
            return Results.BadRequest("Supply both an order and a customer.");

        string model = config["Messages:Ready"]
            ?? throw new InvalidOperationException("Missing Messages:Ready setting.");

        return Results.Text(messages.Ready(model, order, customer), "text/plain");
    });

app.Run();

public sealed class OrderMessages(StringTemplate renderer)
{
    public string Ready(string model, string order, string customer)
    {
        return renderer.Fill(model, new Dictionary<string, string>
        {
            ["order"] = order,
            ["customer"] = customer
        });
    }
}
```

Run `dotnet run --no-launch-profile -- --urls http://127.0.0.1:5080`. Open [the notice for order 1042](http://127.0.0.1:5080/orders/1042/notice?customer=Ada) or request it from a second terminal.

```sh
curl "http://127.0.0.1:5080/orders/1042/notice?customer=Ada"
```

The response is `Hi Ada, order #1042 is ready!`. Change `Messages:Ready` in `appsettings.json` to `Order #{order} is ready for {customer}.` and save it. Repeat the request after configuration reloads. You should now see `Order #1042 is ready for Ada.`

ASP.NET Core reloads the setting. TextPress receives the new string on the next call to `Fill`. If your environment disables configuration reload, restart the app with `dotnet run --no-build --no-launch-profile -- --urls http://127.0.0.1:5080` to pick up the new text.

## Test the rendered text

A typo such as `{costumer}` survives substitution. Test each saved model with representative values and compare the entire output. Checking only for leftover braces can give false positives when a value contains literal braces.

This xUnit test can go in a test project that references `NoticeApi`. It exercises two versions of the message with the same service and data, without starting a web server.

```csharp
using TextPress;
using Xunit;

public class OrderMessagesTests
{
    [Theory]
    [InlineData("Hi {customer}, order #{order} is ready!", "Hi Ada, order #1042 is ready!")]
    [InlineData("Order #{order} is ready for {customer}.", "Order #1042 is ready for Ada.")]
    public void RendersTheSelectedModel(string model, string expected)
    {
        var messages = new OrderMessages(StringTemplate.Default);

        Assert.Equal(expected, messages.Ready(model, "1042", "Ada"));
    }
}
```

For a file or database source, also test the actual published text to catch edits that introduce unsupported field names. Include at least one case for optional values and any [escaping rules](template-syntax.md#keep-a-placeholder-literal) you use.
