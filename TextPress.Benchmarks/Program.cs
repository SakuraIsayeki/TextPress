using BenchmarkDotNet.Configs;
using BenchmarkDotNet.ConsoleArguments;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;
using Perfolizer.Horology;

var job = Job.Default
	.WithGcServer(false)
	.WithWarmupCount(5)
	.WithIterationCount(12)
	.WithIterationTime(TimeInterval.FromMilliseconds(200));

var results = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly)
	.Run(args.Length == 0 ? ["--filter", "*"] : args, DefaultConfig.Instance.AddJob(job)).ToArray();

if (results.Length == 0)
{
	// An invalid filter also produces no summaries. Only informational requests may do so.
	if (args is ["--help" or "--version"])
		return 0;

	return args.Contains("--list") && ConfigParser.Parse(args, NullLogger.Instance).Item1 ? 0 : 1;
}

return results.All(summary => !summary.HasCriticalValidationErrors && summary.Reports.Length > 0 &&
	summary.Reports.All(report => report.Success)) ? 0 : 1;
