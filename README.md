# TextPress

TextPress fills named placeholders in **templates you load at runtime**. Read the wording from a file, configuration setting or database, then supply a dictionary of values. An editor can change a notification from `Hi {customer}!` to `Welcome back, {customer}.` without rebuilding your application.

## String interpolation or TextPress?

Use **C# string interpolation** when the wording lives in your source code. The values can change on every call, and the compiler checks the expressions inside `{...}`. Use **TextPress** when the wording and placement of the fields can also change at runtime.

Imagine that `model` came from a settings file. Interpolating `model` inserts the string as written. TextPress looks up the names inside it.

```csharp
using System;
using System.Collections.Generic;
using TextPress;

string customer = "Ada";
string model = "Hi {customer}!";

Console.WriteLine($"Hi {customer}!");  // Hi Ada!
Console.WriteLine($"{model}");         // Hi {customer}!

var fields = new Dictionary<string, string> { ["customer"] = customer };
Console.WriteLine(StringTemplate.Default.Fill(model, fields)); // Hi Ada!
```

You can combine both approaches. In the [receipt sample](#guides-and-working-example), C# interpolation formats each line item. The template author decides where to place `{items}` or whether to omit the list entirely.

## Get started

TextPress targets .NET 10 and has no runtime package dependencies. This source version supports Native AOT. If you are upgrading an existing application, see [Migrating from the regex engine](#migrating-from-the-regex-engine).

To try the [NuGet package](https://www.nuget.org/packages/TextPress) in an existing .NET 10 project, run `dotnet add package TextPress`. To start from an empty directory, run the following commands with the .NET 10 SDK.

```sh
dotnet new console -n TextPressDemo -f net10.0
cd TextPressDemo
dotnet add package TextPress
```

To try the exact version in this checkout, create `TextPressDemo` next to the repository directory. In place of the package command, run `dotnet add reference ../TextPress/TextPress/TextPress.csproj` from `TextPressDemo`, adjusting the repository path if needed.

Replace `Program.cs` with this example. It accepts a template as a command-line argument and supplies a default when you omit it.

```csharp
using System;
using System.Collections.Generic;
using TextPress;

string model = args.Length > 0 ? args[0] : "Hi {customer}, order #{order} is ready!";
var values = new Dictionary<string, string>
{
    ["customer"] = "Ada",
    ["order"] = "1042"
};

Console.WriteLine(StringTemplate.Default.Fill(model, values));
```

Run the app twice. The second command passes a different template to the same compiled program.

```sh
dotnet run
dotnet run --no-build -- "Order #{order} is ready for {customer}."
```

The two runs print these messages in order.

```text
Hi Ada, order #1042 is ready!
Order #1042 is ready for Ada.
```

`Fill(model, values)` returns a string. The `model` is the text to fill. Put the **names without braces** in the dictionary. TextPress replaces every occurrence of a known name and leaves missing placeholders visible. For example, `"{customer} chose {delivery}"` with the same values becomes `"Ada chose {delivery}"`.

## Choose a renderer

A `StringTemplate` holds the rules for recognizing placeholders. You can reuse it with different text and values on each call.

| What you need | What to use |
| --- | --- |
| Ordinary `{name}` placeholders | `StringTemplate.Default` |
| One custom syntax or escape character | Create a `StringTemplate` once with `new StringTemplateOptions()` and reuse it. |
| Several named configurations | Use `StringTemplateFactory.GetTemplate`. The first call for each name sets its options. |

## Delimiters and escaping

If the original text already contains braces, give TextPress a different pair of delimiters. This example continues with `values` from above.

```csharp
var angles = new StringTemplate(new StringTemplateOptions
{
    StartDelimiter = "<<",
    EndDelimiter = ">>"
});

Console.WriteLine(angles.Fill("Order #<<order>> for <<customer>>. Keep {draft}.", values));
// Order #1042 for Ada. Keep {draft}.
```

To keep selected placeholders literal, set `EscapingStyle` and `EscapeCharacter` together. With `VariableEscapingStyle.StartingCharacter` and `'!'`, `!{customer}` keeps its marker and braces. With `EndingCharacter`, write `{customer}!`. See the [escaping examples](https://github.com/SakuraIsayeki/TextPress/blob/develop/docs/template-syntax.md#keep-a-placeholder-literal) for doubled delimiters and nested openers.

TextPress inserts values literally in one pass. Format dates, numbers and lists in your application, and use the appropriate encoding for the output format. A value containing `{customer}` stays that way. There is no expression evaluation, automatic HTML encoding or recursive expansion.

## Migrating from the regex engine

**Breaking API change.** The span-based renderer scans from left to right and compares delimiters literally using ordinal, case-sensitive matching. Rebuild consumers after upgrading.

- Remove `StringTemplateOptions.RegexOptions` from initializers, including `RegexOptions.Compiled`. Right-to-left scanning and case-insensitive delimiter matching have no equivalent.
- Replace uses of the protected `TemplateRegex` property and the protected internal `BuildTemplateRegex` method in subclasses. Use `Fill` for substitution. TextPress no longer exposes match objects or a pattern builder.
- For case-insensitive **names**, create your dictionary with `StringComparer.OrdinalIgnoreCase`. The comparer applies only to dictionary keys.
- Review custom delimiters. Characters such as `]` and `-` are literal, so `[[order]]` works with `[[` and `]]`. Each character in the closing delimiter still ends a candidate name.

## Guides and working example

- [Template syntax and options](https://github.com/SakuraIsayeki/TextPress/blob/develop/docs/template-syntax.md) covers key matching, missing values, custom delimiters, escaping and configuration errors.
- [Application integration](https://github.com/SakuraIsayeki/TextPress/blob/develop/docs/integration.md) shows how to load and update templates, prepare values, reuse named configurations, inject a renderer into ASP.NET Core and test your output.
- [Receipt sample](https://github.com/SakuraIsayeki/TextPress/tree/develop/samples/Receipt) turns a text file and a list of purchases into a receipt. It references the library project directly.

In a source checkout, the guides are in `docs/`. Run the following commands from the repository root to try both receipt layouts with one build.

```sh
dotnet run --project samples/Receipt
dotnet run --project samples/Receipt --no-build -- samples/Receipt/Templates/Summary.txt
```

## Verify and measure

The Native AOT smoke test requires the [platform's native build tools](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/). The example targets Linux x64. For Windows ARM64, use `win-arm64` and run `artifacts/native/NativeAot.exe`.

```sh
dotnet test TextPress.slnx -c Release
dotnet publish verify/NativeAot -c Release -r linux-x64 -o artifacts/native
./artifacts/native/NativeAot
dotnet run -c Release --project TextPress.Benchmarks -- --filter "*"
```

The benchmarks measure template construction separately from repeated calls to `Fill`. Scenarios include adjacent matches, misses, escapes, malformed tokens and long dense and sparse inputs.

## License

TextPress is distributed under the [ISC license](https://github.com/SakuraIsayeki/TextPress/blob/main/LICENSE).
