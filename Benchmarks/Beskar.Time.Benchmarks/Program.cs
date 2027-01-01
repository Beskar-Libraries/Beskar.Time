using BenchmarkDotNet.Running;
using Beskar.Time.Benchmarks;

BenchmarkSwitcher.FromAssembly(typeof(TimeCoreBenchmarks).Assembly).Run(args);
