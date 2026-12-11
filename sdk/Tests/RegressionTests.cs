using Xunit;
using SfAutoClicker;
[assembly: CollectionBehavior(DisableTestParallelization = true)]
public class RegressionTests {
 [Fact] public void ExistingEngineRegressionSuite() { Assert.Equal(0, EngineTests.Main(new string[0])); }
 [Theory]
 [InlineData(0.5, 2)] [InlineData(0.95, 4)] [InlineData(0.99, 4)]
 public void NearestRankQuantile(double percentile, double expected) { Assert.Equal(expected, BenchmarkIntervals.Quantile(new double[]{1,2,3,4},percentile)); }
 [Fact] public void NoIntervalsAreNotReportedAsZero() { Assert.True(double.IsNaN(BenchmarkIntervals.Quantile(new double[0],0.99))); }
}
