using BenchmarkDotNet.Configs;
using BenchmarkDotNet.ConsoleArguments;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;
using Perfolizer.Horology;
using TextPress.Benchmarks;

if (args.Contains("--check") && args.Length != 1)
{
	Console.Error.WriteLine("Run --check by itself to compare all inputs. Use --filter with benchmarks or --list.");
	return 1;
}

if (args is ["--check"])
{
	foreach (var input in Enum.GetValues<StringTemplateBenchmarks.Scenario>())
	{
		var benchmark = new StringTemplateBenchmarks { Input = input };
		try
		{
			benchmark.Setup();
		}
		catch (InvalidOperationException failure)
		{
			Console.Error.WriteLine(failure.Message);
			return 1;
		}
		Console.WriteLine($"{input,-12}  All three renderers agree");
	}
	return 0;
}

if (args is ["--help"])
	Console.WriteLine("  --check    Run by itself to compare all three renderers on every input without timing them.\n");

var job = Job.Default
	.WithRuntime(CoreRuntime.Core10_0)
	.WithGcServer(false)
	.WithWarmupCount(5)
	.WithIterationCount(12)
	.WithIterationTime(TimeInterval.FromMilliseconds(200));

var results = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly)
	.Run(args, DefaultConfig.Instance.AddJob(job)).ToArray();

if (results.Length == 0)
{
	if (args is ["--help" or "--version"])
		return 0;

	// The switcher returns no summaries for both successful discovery and invalid arguments.
	return args.Contains("--list") && ConfigParser.Parse(args, NullLogger.Instance).Item1 ? 0 : 1;
}

return results.All(summary =>
	!summary.HasCriticalValidationErrors && summary.Reports.Length > 0 &&
	summary.Reports.All(report => report.Success)) ? 0 : 1;
