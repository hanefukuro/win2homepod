// SPDX-License-Identifier: GPL-3.0-or-later
using System.Buffers.Binary;
using WinPlay.Core.Ptp;

namespace WinPlay.Core.Raop;

/// <summary>
/// One immutable mapping from content sample zero to the process-wide timing clock.
/// Share this instance across every receiver fed by the same audio source. Packet
/// delivery and sync-task scheduling must never change the content's presentation time.
/// </summary>
public sealed class RtpTimeline(ulong startNanoseconds)
{
    internal const int SampleRate = 44100;
    internal const int SamplesPerPacket = 352;
    private const long NanosecondsPerSecond = 1_000_000_000;

    /// <summary>Common deadline for sending the first content packet.</summary>
    public ulong StartNanoseconds { get; } = startNanoseconds;

    /// <summary>Leaves a short startup window for all prepared audio pumps to launch.</summary>
    public static RtpTimeline StartAfter(TimeSpan delay)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);
        ulong delayNanoseconds = checked((ulong)delay.Ticks * 100);
        return new(checked(MonotonicClock.NowNanoseconds + delayNanoseconds));
    }

    internal ulong PacketDeadlineNanoseconds(long packetIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(packetIndex);
        UInt128 elapsed = ((UInt128)(ulong)packetIndex * SamplesPerPacket * NanosecondsPerSecond
            + SampleRate - 1) / SampleRate;
        return checked(StartNanoseconds + (ulong)elapsed);
    }

    internal uint RtpTimestampAt(uint firstSampleTimestamp, ulong nowNanoseconds)
    {
        // Sync announcements may precede the common start. Use signed arithmetic
        // and floor towards the previous sample, including before sample zero.
        Int128 scaled = ((Int128)nowNanoseconds - StartNanoseconds) * SampleRate;
        Int128 frames = scaled / NanosecondsPerSecond;
        if (scaled % NanosecondsPerSecond < 0) frames--;
        return unchecked(firstSampleTimestamp + (uint)frames);
    }

    internal void WritePtpSyncPacket(Span<byte> packet, bool first, ulong nowNanoseconds,
        uint firstSampleTimestamp, int latencyFrames, ulong clockId)
    {
        if (packet.Length < 28) throw new ArgumentException("PTP sync requires 28 bytes", nameof(packet));
        uint timestamp = RtpTimestampAt(firstSampleTimestamp, nowNanoseconds);
        packet[0] = first ? (byte)0x90 : (byte)0x80;
        packet[1] = 0xD7;
        BinaryPrimitives.WriteUInt16BigEndian(packet[2..], 0x0006);
        BinaryPrimitives.WriteUInt32BigEndian(packet[4..], unchecked(timestamp - (uint)latencyFrames));
        BinaryPrimitives.WriteUInt64BigEndian(packet[8..], nowNanoseconds);
        // Preserve the existing negotiated-latency convention. The semantics of
        // this field at sub-250 ms settings are a separate compatibility question.
        BinaryPrimitives.WriteUInt32BigEndian(packet[16..], unchecked(timestamp - (uint)Math.Min(11025, latencyFrames)));
        BinaryPrimitives.WriteUInt64BigEndian(packet[20..], clockId);
    }
}
