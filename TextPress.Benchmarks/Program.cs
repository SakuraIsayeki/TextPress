using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using Perfolizer.Horology;

var job = Job.Default
	.WithRuntime(CoreRuntime.Core10_0)
	.WithGcServer(false)
	.WithWarmupCount(5)
	.WithIterationCount(12)
	.WithIterationTime(TimeInterval.FromMilliseconds(200));

var results = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly)
	.Run(args, DefaultConfig.Instance.AddJob(job)).ToArray();

return results.Length > 0 && results.All(summary =>
	!summary.HasCriticalValidationErrors && summary.Reports.Length > 0 &&
	summary.Reports.All(report => report.Success)) ? 0 : 1;
