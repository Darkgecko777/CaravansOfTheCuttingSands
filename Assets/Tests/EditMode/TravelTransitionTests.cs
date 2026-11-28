using NUnit.Framework;

namespace Caravans.Play.Tests
{
    public class TravelTransitionTests
    {
        [Test]
        public void ZoneArrivesFromTheRightAndEndsPastTheLeftEdge()
        {
            TravelDemoChart chart = TravelDemoChart.Load();
            chart.SetTransitionWidth(1f);
            TravelDemoChart.Span steady = chart.SpanAt(10f);
            Assert.IsFalse(steady.live);
            Assert.AreEqual("Dune Sea", steady.from);
            Assert.AreEqual(steady.from, steady.to);

            chart.BeginTransition("Badlands", 10f, 20f, 1f);
            TravelDemoChart.Span span = chart.SpanAt(10f);
            Assert.IsTrue(span.live);
            Assert.AreEqual("Dune Sea", span.from);
            Assert.AreEqual("Badlands", span.to);
            Assert.AreEqual(20f, span.startX, 0.001f);
            Assert.AreEqual(20f, span.width, 0.001f);
            Assert.AreEqual(0f, chart.WeightAt(19f), 0.001f);
            Assert.AreEqual(0f, chart.WeightAt(20f), 0.001f);
            Assert.AreEqual(0.5f, chart.WeightAt(30f), 0.001f);
            Assert.AreEqual(1f, chart.WeightAt(40f), 0.001f);

            chart.Advance(50f, 20f, 1f);
            Assert.IsTrue(chart.SpanAt(30f).live);
            Assert.IsNull(chart.TerrainOverride);

            chart.Advance(50.1f, 20f, 1f);
            Assert.IsFalse(chart.SpanAt(30f).live);
            Assert.AreEqual("Badlands", chart.TerrainOverride);
            Assert.AreEqual(0f, chart.WeightAt(30f), 0.001f);
            Assert.AreEqual("Badlands", chart.TerrainAt(30f));
        }

        [Test]
        public void ChartBoundaryIsCentredOnTheSegment()
        {
            TravelDemoChart chart = TravelDemoChart.Load();
            chart.SetTransitionWidth(1f);
            chart.SelectRoute("kharun-draven");
            chart.SetOverride(null);
            chart.Advance(76.8f, 20f, 1f);

            TravelDemoChart.Span span = chart.SpanAt(76.8f);
            Assert.IsTrue(span.live);
            Assert.AreEqual("Dry Scrub", span.from);
            Assert.AreEqual("Badlands", span.to);
            Assert.AreEqual(66.8f, span.startX, 0.05f);
            Assert.AreEqual(20f, span.width, 0.05f);
            Assert.AreEqual(0.5f, chart.WeightAt(76.8f), 0.02f);

            TravelDemoChart.Span before = chart.SpanAt(50f);
            Assert.IsFalse(before.live);
            Assert.AreEqual("Dry Scrub", before.from);
            Assert.AreEqual(before.from, before.to);

            TravelDemoChart.Span after = chart.SpanAt(90f);
            Assert.IsFalse(after.live);
            Assert.AreEqual("Badlands", after.from);
            Assert.AreEqual(after.from, after.to);
        }
    }
}
