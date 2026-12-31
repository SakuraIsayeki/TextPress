# TextPress

TextPress fills named variables in a single pass over a string. It targets .NET 10 and supports Native AOT.

```csharp
using TextPress;

var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    ["name"] = "Ada"
};

string message = StringTemplate.Default.Fill("Hello, {Name}! {missing}", values);
// Hello, Ada! {missing}
```

A template can be reused with different dictionaries. Matching is ordinal and case-sensitive for delimiters. The dictionary determines how names compare. Missing variables, empty tokens and unclosed tokens remain in the text. Replacements are inserted literally, even if they contain more placeholders.

## Migrating from the regex engine

**Breaking API change.** Rebuild consumers after upgrading. Remove `StringTemplateOptions.RegexOptions` from object initializers, including `RegexOptions.Compiled`. Subclasses must replace uses of the protected `TemplateRegex` property and the protected internal `BuildTemplateRegex` method. Use `Fill` for substitution. TextPress no longer exposes match objects or a pattern builder.

Scanning proceeds left to right with literal delimiters. Options such as right-to-left matching and case-insensitive delimiter matching have no equivalent. For case-insensitive **names**, use a dictionary with `StringComparer.OrdinalIgnoreCase` as shown above. Characters such as `]` and `-` in a delimiter are now literal.

## Delimiters and escaping

```csharp
var brackets = new StringTemplate(new StringTemplateOptions
{
    StartDelimiter = "[[",
    EndDelimiter = "]]",
    EscapingStyle = VariableEscapingStyle.StartingCharacter,
    EscapeCharacter = '!'
});

string result = brackets.Fill("![[name]] and [[name]]", values);
// ![[name]] and Ada
```

With the default braces and the dictionary above, escape markers remain in the result.

| Style | Input | Result |
| --- | --- | --- |
| `None` | `{name}` | `Ada` |
| `StartingCharacter` with `!` | `!{name}` | `!{name}` |
| `EndingCharacter` with `!` | `{name}!` | `{name}!` |
| `DoubleDelimiters` | `{{name}}` | `{{name}}` |

Two existing boundary rules matter when choosing delimiters and keys.

- A name cannot contain any character from the closing delimiter. With `}*` as the closer, a name containing an isolated `*` cannot match.
- A doubled opener contributes to the key. If a dictionary contains the unusual key `{name` with value `X`, `{{name}}` renders as `X}`. A prefix skips only the first opener, so `!{{name}}` can still render as `!{Ada}`. To protect both openers, use `EndingCharacter` and place the marker immediately after the first closer, as in `{{name}!}`.

## Verify and measure

Run these commands from the repository root. The Native AOT smoke test requires the [platform's native build tools](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/). The example targets Linux x64. For Windows ARM64, use `win-arm64` and run `artifacts/native/NativeAot.exe`.

```sh
dotnet test TextPress.slnx -c Release
dotnet publish verify/NativeAot -c Release -r linux-x64 -o artifacts/native
./artifacts/native/NativeAot
dotnet run -c Release --project TextPress.Benchmarks -- --filter "*"
```

The benchmarks measure the production library. Template construction is timed separately from repeated calls to `Fill`. The rendering scenarios include adjacent matches, misses, escapes, malformed tokens and long dense and sparse inputs.
