using System.Buffers.Binary;
using WinPlay.Core.Raop;
using Xunit;

namespace WinPlay.Core.Timing.Tests;

public sealed class RtpTimelineTests
{
    private const ulong Second = 1_000_000_000;
    private const double SampleNanoseconds = 1e9 / 44100;
    private const ulong ClockId = 0x123456789ABCDEF0;

    [Theory]
    [InlineData(100)]
    [InlineData(150)]
    [InlineData(250)]
    [InlineData(500)]
    [InlineData(2000)]
    public void DifferentReceiverOriginsAndNoticePhasesPreserveTheSameContentTime(int latencyMs)
    {
        var timeline = new RtpTimeline(10 * Second);
        uint[] origins = [0xFFFFFE00, 17, 0x76543210];
        int latencyFrames = 44100 * latencyMs / 1000;
        // These sync notices have different phases and delayed wake-ups. All
        // must still place the same content sample on the original timeline.
        ulong[] notices = [9 * Second + 980_000_000, 11 * Second + 1_000_000,
            11 * Second + 5_000_000, 17 * Second + 23_456_789];
        foreach (uint origin in origins)
        foreach (ulong notice in notices)
        {
            byte[] packet = Sync(timeline, origin, notice, latencyFrames);
            // Receiver-style extrapolation, decoded independently from wire bytes.
            uint contentSample = unchecked(origin + 44100U * 20);
            double predicted = ContentTime(packet, contentSample);
            double expected = 30 * (double)Second + latencyMs * 1e6;
            Assert.InRange(predicted - expected, 0, SampleNanoseconds + 1);
        }
    }

    [Fact]
    public void RepeatedOneSecondNoticesDoNotCreatePacketSizedAnchorSteps()
    {
        var timeline = new RtpTimeline(Second);
        const uint origin = 0xEDCBA987;
        const int latency = 4410;
        for (ulong second = 1; second <= 88; second++)
        {
            byte[] a = Sync(timeline, origin, (second + 1) * Second + 1_000_000, latency);
            byte[] b = Sync(timeline, origin, (second + 1) * Second + 5_000_000, latency);
            // Test the content sample near the notices to avoid signed RTP ambiguity.
            uint sample = unchecked(origin + (uint)(second * 44100));
            double expected = (second + 1) * (double)Second + 100_000_000;
            Assert.InRange(Math.Abs(ContentTime(a, sample) - expected), 0, SampleNanoseconds + 1);
            Assert.InRange(Math.Abs(ContentTime(b, sample) - expected), 0, SampleNanoseconds + 1);
            Assert.InRange(Math.Abs(ContentTime(a, sample) - ContentTime(b, sample)), 0, SampleNanoseconds + 1);
        }
    }

    [Fact]
    public void SyncPositionAdvancesAtSampleRateInsteadOfPacketRate()
    {
        var timeline = new RtpTimeline(5 * Second);
        const uint origin = 123;
        Assert.Equal(unchecked(origin + 44100), timeline.RtpTimestampAt(origin, 6 * Second));
        Assert.Equal(unchecked(origin + 44101), timeline.RtpTimestampAt(origin, 6 * Second + 22_676));
        Assert.Equal(unchecked(origin - 1), timeline.RtpTimestampAt(origin, 5 * Second - 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(125)]
    [InlineData(126)]
    [InlineData(1000000)]
    [InlineData(1000000000)]
    public void LatePumpLaunchDoesNotChangeAbsolutePacketDeadlines(long packetIndex)
    {
        var timeline = new RtpTimeline(20 * Second);
        // Independent decimal calculation also covers durations that overflow
        // 64-bit intermediate nanosecond products in a naive implementation.
        decimal expected = 20 * (decimal)Second + decimal.Ceiling(packetIndex * 352m * Second / 44100);
        ulong deadline = timeline.PacketDeadlineNanoseconds(packetIndex);
        Assert.Equal((ulong)expected, deadline);
        uint frame = timeline.RtpTimestampAt(0xFFFFFF00, deadline);
        Assert.Equal(unchecked(0xFFFFFF00 + (uint)(packetIndex * 352)), frame);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(150)]
    [InlineData(200)]
    [InlineData(250)]
    [InlineData(350)]
    [InlineData(500)]
    [InlineData(1000)]
    [InlineData(2000)]
    public void ExistingPtpWireFieldsAndLatencyConventionArePreserved(int latencyMs)
    {
        var timeline = new RtpTimeline(2 * Second);
        const uint origin = 0x12345678;
        int frames = latencyMs * 44100 / 1000;
        var packet = new byte[28];
        timeline.WritePtpSyncPacket(packet, true, 3 * Second, origin, frames, ClockId);
        Assert.Equal(0x90, packet[0]);
        Assert.Equal(0xD7, packet[1]);
        Assert.Equal(6, BinaryPrimitives.ReadUInt16BigEndian(packet.AsSpan(2)));
        Assert.Equal(3 * Second, BinaryPrimitives.ReadUInt64BigEndian(packet.AsSpan(8)));
        Assert.Equal(ClockId, BinaryPrimitives.ReadUInt64BigEndian(packet.AsSpan(20)));
        uint first = BinaryPrimitives.ReadUInt32BigEndian(packet.AsSpan(4));
        uint second = BinaryPrimitives.ReadUInt32BigEndian(packet.AsSpan(16));
        Assert.Equal(unchecked(origin + 44100U - (uint)frames), first);
        Assert.Equal((uint)Math.Max(0, frames - 11025), unchecked(second - first));
        timeline.WritePtpSyncPacket(packet, false, 3 * Second, origin, frames, ClockId);
        Assert.Equal(0x80, packet[0]);
    }

    [Fact]
    public void MultipleRtpWrapsDoNotOverflowClockArithmetic()
    {
        var timeline = new RtpTimeline(Second);
        ulong elapsed = 100_000 * Second + 123_456_789;
        ulong sampleOffset = (ulong)decimal.Floor(elapsed * 44100m / Second);
        Assert.True(sampleOffset > uint.MaxValue);
        Assert.Equal(unchecked(0xFFFFFF00 + (uint)sampleOffset),
            timeline.RtpTimestampAt(0xFFFFFF00, Second + elapsed));
    }

    [Fact]
    public void InvalidPacketIndexOrStartupDelayFailsExplicitly()
    {
        var timeline = new RtpTimeline(Second);
        Assert.Throws<ArgumentOutOfRangeException>(() => timeline.PacketDeadlineNanoseconds(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => RtpTimeline.StartAfter(TimeSpan.FromTicks(-1)));
    }

    private static byte[] Sync(RtpTimeline timeline, uint origin, ulong notice, int latencyFrames)
    {
        var packet = new byte[28];
        timeline.WritePtpSyncPacket(packet, false, notice, origin, latencyFrames, ClockId);
        return packet;
    }

    private static double ContentTime(byte[] packet, uint contentSample)
    {
        uint frame = BinaryPrimitives.ReadUInt32BigEndian(packet.AsSpan(4));
        ulong time = BinaryPrimitives.ReadUInt64BigEndian(packet.AsSpan(8));
        int frameOffset = unchecked((int)(contentSample - frame));
        return time + frameOffset * (1e9 / 44100);
    }
}
