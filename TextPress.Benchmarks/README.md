# TextPress · Span matching experiment

**Recommendation — introduce a span fast path in a follow-up, with regex fallback.** The library in this branch is unchanged. For a single substitution, the scanner reduced mean time from 264–279 ns to 35 ns and managed allocations from 552 to 80 bytes per call. Replacing the two dictionary lookups with one still took 251–257 ns and allocated 552 bytes.

The scanner took at least 10% less time than the original in both runs for **11 of 12** rendering inputs. It allocated fewer managed bytes on all 12. The exception to the timing threshold was a long, sparse template. Two substitutions separated by 8,192 literal characters saved 12.3% in run 1 and 6.3% in run 2. The second run's timing intervals overlap. These measurements do not establish a reliable 10% gain for that workload.

## Reproduce

From the repository root, with the .NET 10 runtime and a compatible SDK, run the tests and the quick output comparison first. Use `--check` by itself to compare all 12 cases. Filters apply only to timed benchmarks and discovery.

```sh
dotnet test TextPress.slnx -c Release
dotnet run -c Release --project TextPress.Benchmarks -- --check
```

For timings, run each command separately on an idle machine. Each takes about four minutes on the machine used here. The JSON, CSV and Markdown reports go under the corresponding artifacts directory.

```sh
dotnet run -c Release --project TextPress.Benchmarks -- --filter "*" --artifacts BenchmarkDotNet.Artifacts/run1 --exporters json
dotnet run -c Release --project TextPress.Benchmarks -- --filter "*" --artifacts BenchmarkDotNet.Artifacts/run2 --exporters json
```

## What was measured

Both runs used the benchmark implementation from `e01321e` on Windows 11 ARM64, Snapdragon X X1E80100, .NET 10.0.16, SDK 11.0.101 and BenchmarkDotNet 0.15.8. Each measurement used workstation GC, five warmup iterations and twelve measurement iterations targeting 200 ms each. BenchmarkDotNet handles pilot runs, overhead and outlier removal. These are synthetic inputs on one machine.

- **Original** calls the shipped `StringTemplate.Fill` with compiled regex. **Single lookup** uses the same protected regex with `TryGetValue`. **Span** scans with ordinal span operations and uses the same single lookup. The comparison includes each implementation's output construction.
- Each renderer reuses a template and the same two-key dictionary. Setup compares all three outputs before timing. No factory lookup, dictionary creation or assertion is timed. **Construct** measures the two distinct constructors alone and excludes first render and its JIT costs.
- The short examples cover one substitution, two substitutions, four adjacent tokens, a missing key and plain text. Double, prefix and suffix each combine escaped and live tokens. Custom uses `${` and `}*` with a leading `!` escape.
- **Long** repeats two known tokens and a missing token 128 times. **Sparse** separates two known tokens with 8,192 literal characters. **Malformed** is `{}` followed by 512 unmatched opening braces. Its large gain is specific to that input. Recovery after many empty tokens is tested separately.

## Measurements

Times are means in nanoseconds per operation ± the BenchmarkDotNet 99.9% confidence interval half-width. Percentages use unrounded means. The last column gives managed bytes per operation in the same order as the time columns. The span implementation returns unchanged input directly, concatenates a single hit and rents a character buffer for multiple hits. Warmed allocations exclude memory retained by the pool and do not measure peak usage.

### Run 1

| Input | Original | Single lookup | Span | Less time vs. original | B/op, original / control / span |
|---|---:|---:|---:|---:|---:|
| Single | 278.6 ± 6.6 | 256.8 ± 8.3 | 35.5 ± 0.7 | 87.3% | 552 / 552 / 80 |
| Multiple | 394.6 ± 21.8 | 390.6 ± 20.8 | 86.2 ± 1.9 | 78.1% | 1016 / 1016 / 160 |
| Adjacent | 695.5 ± 31.0 | 665.4 ± 10.2 | 167.4 ± 6.2 | 75.9% | 1808 / 1808 / 184 |
| Missing | 267.7 ± 4.3 | 264.3 ± 10.7 | 30.2 ± 0.8 | 88.7% | 608 / 608 / 40 |
| Plain | 29.6 ± 1.5 | 29.5 ± 0.6 | 4.8 ± 0.2 | 83.9% | 88 / 88 / 0 |
| Double | 406.3 ± 19.5 | 416.7 ± 7.6 | 61.5 ± 1.8 | 84.8% | 1040 / 1040 / 144 |
| Prefix | 303.7 ± 7.0 | 299.5 ± 11.7 | 49.5 ± 1.3 | 83.7% | 576 / 576 / 104 |
| Suffix | 306.3 ± 14.2 | 286.2 ± 20.0 | 54.9 ± 2.6 | 82.1% | 576 / 576 / 104 |
| Custom | 299.1 ± 5.4 | 291.8 ± 5.9 | 50.6 ± 2.6 | 83.1% | 584 / 584 / 112 |
| Long | 57,322 ± 2,740 | 58,318 ± 1,353 | 12,703 ± 537.0 | 77.8% | 171383 / 171383 / 18712 |
| Sparse | 1,527 ± 43.6 | 1,469 ± 75.1 | 1,340 ± 103.7 | 12.3% | 17344 / 17344 / 16488 |
| Malformed | 16,760 ± 1,030 | 17,158 ± 1,085 | 58.0 ± 2.7 | 99.7% | 88 / 88 / 0 |
| Construct | 4,453 ± 124.1 | — | 5.3 ± 0.1 | 99.9% | 10368 / — / 48 |

### Run 2

| Input | Original | Single lookup | Span | Less time vs. original | B/op, original / control / span |
|---|---:|---:|---:|---:|---:|
| Single | 263.5 ± 15.2 | 251.4 ± 12.6 | 34.6 ± 1.3 | 86.9% | 552 / 552 / 80 |
| Multiple | 413.1 ± 11.8 | 399.7 ± 14.9 | 85.6 ± 3.7 | 79.3% | 1016 / 1016 / 160 |
| Adjacent | 686.2 ± 31.2 | 652.2 ± 30.4 | 144.5 ± 4.0 | 78.9% | 1808 / 1808 / 184 |
| Missing | 275.7 ± 8.3 | 264.2 ± 16.4 | 30.6 ± 0.9 | 88.9% | 608 / 608 / 40 |
| Plain | 30.9 ± 1.3 | 28.0 ± 2.3 | 4.3 ± 0.2 | 86.0% | 88 / 88 / 0 |
| Double | 442.9 ± 40.5 | 400.2 ± 22.4 | 58.5 ± 3.2 | 86.8% | 1040 / 1040 / 144 |
| Prefix | 288.6 ± 11.7 | 286.2 ± 12.8 | 47.1 ± 1.9 | 83.7% | 576 / 576 / 104 |
| Suffix | 294.5 ± 8.0 | 301.1 ± 6.6 | 54.2 ± 1.7 | 81.6% | 576 / 576 / 104 |
| Custom | 314.9 ± 9.0 | 299.4 ± 43.2 | 50.3 ± 1.4 | 84.0% | 584 / 584 / 112 |
| Long | 52,366 ± 2,557 | 51,771 ± 2,047 | 11,634 ± 590.7 | 77.8% | 171376 / 171376 / 18712 |
| Sparse | 1,389 ± 92.2 | 1,314 ± 61.3 | 1,302 ± 23.4 | 6.3% | 17344 / 17344 / 16488 |
| Malformed | 16,637 ± 969.2 | 17,424 ± 403.6 | 58.2 ± 1.7 | 99.7% | 88 / 88 / 0 |
| Construct | 4,731 ± 120.7 | — | 6.0 ± 0.6 | 99.9% | 10368 / — / 48 |

## Compatibility and migration

The scanner is internal to the non-packable benchmark project. Tests link the same source. The suite includes 12,000 deterministic generated examples across all four escape modes, six delimiter pairs and both supported regex settings, plus targeted cases for Unicode, overlapping delimiters, malformed input, missing keys, dictionary comparers and literal replacement values.

- Use the scanner only for `RegexOptions.None` and `RegexOptions.Compiled` with supported delimiters. It rejects closing delimiters containing `]` or `-`, which can change the regex character class. The prototype explicitly rejects unsupported configurations. A production integration would route them to the existing implementation and preserve constructor validation and the protected regex members.
- Preserve the current grammar during migration. With `}*` as the closing delimiter, an isolated `*` already prevents a name from matching. With doubled braces, `{{name}}` can still replace the key `{name` and leave the last brace. Changing either rule deserves a separate compatibility decision.
- The scanner still materializes dictionary keys. These comparisons assume stable dictionaries whose `TryGetValue` agrees with `ContainsKey` and the indexer. Custom side effects, concurrent mutation, retention under load and other architectures were not measured.
- Before enabling a default fast path, repeat the comparison on x64 and representative application templates, including sparse documents. Measure a production integration separately, since retaining regex initialization for compatibility may remove the observed construction savings.
