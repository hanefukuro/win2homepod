using WinPlay.Core.Audio;
using Xunit;

namespace WinPlay.Core.Timing.Tests;

public sealed class CapturePrerollTests
{
    private const int Packet = 352 * 2;

    [Fact]
    public void DelayedCallbackDoesNotInterruptContinuousStream()
    {
        var gate = new CapturePreroll();
        int queued = 0, consumed = 0;
        // 10 ms input batches, with four batched together after a 40 ms gap.
        for (int i = 0; i < 100; i++)
        {
            int batches = i * 352 / 441 + 1;
            if (batches is >= 21 and <= 23) batches = 20;
            queued = batches * 882 - consumed;
            bool wait = gate.ShouldWait(queued, Packet);
            Assert.Equal(batches < 5, wait);
            if (wait) continue;
            Assert.True(queued >= Packet);
            consumed += Packet;
        }
    }

    [Fact]
    public void ShortSoundDrainsAndNextStreamPrimesAgain()
    {
        var gate = new CapturePreroll();
        Assert.False(gate.ShouldWait(0, Packet));
        for (int i = 0; i < 7; i++) Assert.True(gate.ShouldWait(200, Packet));
        Assert.False(gate.ShouldWait(200, Packet));
        Assert.True(gate.ShouldWait(882, Packet));
        Assert.False(gate.ShouldWait(4410, Packet));
        Assert.False(gate.ShouldWait(400, Packet));
        Assert.True(gate.ShouldWait(882, Packet));
    }
}
