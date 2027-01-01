# Template syntax and options

[Quick start](../README.md#get-started) · [Application integration](integration.md) · [Troubleshooting](#troubleshooting)

A template has two inputs. The **model** is a string such as `"Hello, {name}!"`. The **values** are an `IReadOnlyDictionary<string, string>` such as a `Dictionary<string, string>` with a `name` key. `StringTemplate.Fill` returns the rendered string, leaving both inputs unchanged.

Each C# example on this page can replace `Program.cs` in the [quick start project](../README.md#get-started).

## How names match

`Fill` scans the model once from left to right. With `StringTemplate.Default`, a placeholder starts with `{` and ends at the next `}`. The name must contain at least one character. TextPress looks up the text between the delimiters, including whitespace, dots and punctuation.

Suppose the dictionary contains only `name` = `Ada`, `label` = `{name}` and `note` = `""`, with case-sensitive lookup.

| Model | Result | Reason |
| --- | --- | --- |
| `{name} + {name}` | `Ada + Ada` | Every occurrence is filled. |
| `{name} from {city}` | `Ada from {city}` | A missing key leaves the original placeholder in place. |
| `A{note}B` | `AB` | An empty string replaces the entire placeholder. |
| `{Name} / { name }` | `{Name} / { name }` | Neither spelling matches the key. |
| `{label}` | `{name}` | TextPress scans the model once. Inserted text is never scanned during that call. |
| `{user.name}` | `{user.name}` | This requires a literal `user.name` key. There is no property traversal. |
| `{price:F2}` | `{price:F2}` | This looks up `price:F2`. Format the value first and use `{price}`. |
| `{}` | `{}` | Empty placeholders do not match. |
| `{name}{note}{open` | `Ada{open` | Adjacent placeholders work, and the unclosed one stays visible. |

Extra dictionary entries have no effect. TextPress also treats replacement text such as `$1` and `$&` literally. A model can span several lines, and so can a value. Avoid nesting placeholders. An opening brace inside a placeholder can become part of the key.

### Case-insensitive keys

The dictionary decides whether `name` and `NAME` are the same key. This choice applies to names only. TextPress always compares delimiters literally, using ordinal, case-sensitive matching.

```csharp
using System;
using System.Collections.Generic;
using TextPress;

var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    ["name"] = "Ada"
};

Console.WriteLine(StringTemplate.Default.Fill("{NAME} / {Name} / { name }", values));
// Ada / Ada / { name }
```

## Configure a renderer

A `StringTemplate` validates the options at construction and exposes them through `Options`. Each call to `Fill` reads the supplied model and current dictionary values. You can change the wording, the values or both without creating another renderer.

| `StringTemplateOptions` property | Value from `new StringTemplateOptions()` | Purpose |
| --- | --- | --- |
| `StartDelimiter` | `"{"` | Text that opens a placeholder. |
| `EndDelimiter` | `"}"` | Text that closes it. |
| `EscapingStyle` | `VariableEscapingStyle.None` | Rule for leaving a placeholder literal. |
| `EscapeCharacter` | `null` | A single `char` for the two character-based styles. |

`StringTemplate.Default.Options` and `StringTemplateFactory.DefaultOptions` both equal `new StringTemplateOptions()`. The type is a record struct, so `default(StringTemplateOptions)` bypasses the initializer and gives you null delimiters.

### Change the delimiters

If another system uses `{name}`, choose a distinct syntax for the fields that TextPress should handle. In this example, a later step can still fill `{carrier}`.

```csharp
using System;
using System.Collections.Generic;
using TextPress;

var options = StringTemplateFactory.DefaultOptions with
{
    StartDelimiter = "<<",
    EndDelimiter = ">>"
};
var renderer = new StringTemplate(options);
var values = new Dictionary<string, string>
{
    ["order"] = "1042",
    ["carrier"] = "Courier"
};

Console.WriteLine(renderer.Fill("Order <<order>> ships via {carrier}.", values));
// Order 1042 ships via {carrier}.
```

Pass the delimiter strings exactly as they appear in your text. Both must contain at least one non-whitespace character. Characters such as `]` and `-` have no special meaning. For example, `[[` and `]]` match `[[order]]`.

Every character in the closing delimiter marks a possible end of the name. The full delimiter must start there. With `<%` and `%>`, `<%order%>` matches the key `order`. The text `<%order%id%>` stays unchanged even if you supply `order%id`, because the first `%` is followed by `i`.

## Keep a placeholder literal

For prefix or suffix escaping, set both `EscapingStyle` and `EscapeCharacter`. The character must touch the correct delimiter in the original model. The marker stays in the output.

```csharp
using System;
using System.Collections.Generic;
using TextPress;

var renderer = new StringTemplate(new StringTemplateOptions
{
    EscapingStyle = VariableEscapingStyle.StartingCharacter,
    EscapeCharacter = '$'
});
var values = new Dictionary<string, string> { ["name"] = "Ada" };

Console.WriteLine(renderer.Fill("Hello, {name}! Keep ${name} for later.", values));
// Hello, Ada! Keep ${name} for later.
```

For the single entry `name` = `Ada` and the default brace delimiters, the four `VariableEscapingStyle` values behave as follows.

| Style | `EscapeCharacter` | Model | Result |
| --- | --- | --- | --- |
| `None` | Ignored | `{name} / ${name}` | `Ada / $Ada` |
| `StartingCharacter` | `'$'` | `{name} / ${name}` | `Ada / ${name}` |
| `EndingCharacter` | `'$'` | `{name} / {name}$` | `Ada / {name}$` |
| `DoubleDelimiters` | Ignored | `{name} / {{name}}` | `Ada / {{name}}` |

### Escaping doubled braces

With `DoubleDelimiters` or `None`, `{{name}}` looks up the key `{name` and leaves the final `}` outside the match. If that unusual key holds `Ada`, the result is `Ada}`. Avoid opening delimiters in your keys.

With `name` = `Ada` and `$` as the marker, the marker's position matters.

- `StartingCharacter` skips only the next opener. In `${{name}}` the inner `{name}` can still match, giving `${Ada}`.
- `EndingCharacter` can protect both openers. Put the marker immediately after the first closer, as in `{{name}$}`. The result remains `{{name}$}`.

To produce exactly `{name}` without any escape marker, put `"{name}"` in the dictionary under another key such as `literal` and write `{literal}` in the model. The single pass preserves the braces.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| A field is still visible | Compare the exact key, including spaces and case. Check the renderer's `Options` and any adjacent escape character. |
| A new syntax is ignored | If you use a [factory](integration.md#reuse-named-configurations), check which options you supplied when the name was first requested. |
| C# reports an unknown variable in the model | An interpolated string such as `$"Hello {name}"` invokes C# interpolation first. Use an ordinary string such as `"Hello {name}"`. |
| Construction throws `ArgumentOutOfRangeException` | Check both delimiters and the enum value. `StartingCharacter` and `EndingCharacter` require a non-null, non-control escape character. |
| `Fill` throws `ArgumentNullException` | Supply both `model` and `values`. An empty string and an empty dictionary are valid. |
| A value needs formatting or a required field is missing | Handle that when [preparing the values](integration.md#prepare-the-values). `Fill` has no strict mode or formatting step. |
