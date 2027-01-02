using System.Buffers.Binary;
using NAudio.Wave;

namespace Kanti.Net.Tests;

public class WavSynthesisTests
{
    public class SpeechSpeeds : TheoryData<float, double>
    {
        public SpeechSpeeds()
        {
            Add(0.5f, 4.64);
            Add(1f, 2.32);
            Add(2f, 1.16);
        }
    }

    [Theory]
    [ClassData(typeof(SpeechSpeeds))]
    public void SynthesizeWav_ProducesValidHeaderAndExpectedDuration(float speed, double expectedSeconds)
    {
        // Arrange
        const string text = "Your tea is ready and lunch is served.";
        const double toleranceSeconds = 0.1;

        // Act
        using var wav = KantiTts.SynthesizeWav(text, speed: speed);
        using var stream = new MemoryStream(wav.Segment.Array!, wav.Segment.Offset, wav.Segment.Count, writable: false);
        using var reader = new WaveFileReader(stream);
        var format = reader.WaveFormat;

        // Assert
        Assert.True(wav.Span[..4].SequenceEqual("RIFF"u8));
        Assert.Equal(wav.Length - 8, BinaryPrimitives.ReadInt32LittleEndian(wav.Span[4..]));

        Assert.Equal(WaveFormatEncoding.Pcm, format.Encoding);
        Assert.Equal(24_000, format.SampleRate);
        Assert.Equal(1, format.Channels);
        Assert.Equal(16, format.BitsPerSample);
        Assert.Equal(2, format.BlockAlign);
        Assert.Equal(48_000, format.AverageBytesPerSecond);
        Assert.True(reader.Length > 0);
        Assert.InRange(reader.TotalTime.TotalSeconds, expectedSeconds - toleranceSeconds, expectedSeconds + toleranceSeconds);
    }

    [Fact]
    public async Task SynthesizeWav_ConcurrentCallsWithDifferentSpeeds_DoNotAffectEachOther()
    {
        // Arrange
        // Long enough to be spoken in multiple pieces.
        var text = string.Join(' ', Enumerable.Repeat("Your tea is ready and lunch is served.", 5));
        using var expectedSlow = KantiTts.SynthesizeWav(text, speed: 0.5f);
        using var expectedFast = KantiTts.SynthesizeWav(text, speed: 2f);

        // Act
        var results = await Task.WhenAll(
            Task.Run(() => KantiTts.SynthesizeWav(text, speed: 0.5f)),
            Task.Run(() => KantiTts.SynthesizeWav(text, speed: 2f)));
        using var slow = results[0];
        using var fast = results[1];

        // Assert
        Assert.True(slow.Length > fast.Length);
        Assert.True(expectedSlow.Span.SequenceEqual(slow.Span));
        Assert.True(expectedFast.Span.SequenceEqual(fast.Span));
    }
}