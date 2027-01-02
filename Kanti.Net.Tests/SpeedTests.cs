namespace Kanti.Net.Tests;

public class SpeedTests
{
    public class NonFiniteSpeeds : TheoryData<float>
    {
        public NonFiniteSpeeds()
        {
            Add(float.NaN);
            Add(float.PositiveInfinity);
            Add(float.NegativeInfinity);
        }
    }

    [Theory]
    [ClassData(typeof(NonFiniteSpeeds))]
    public void Synthesis_RejectsNonFiniteSpeed(float speed)
    {
        // Arrange
        using var stream = new MemoryStream();

        // Act
        var pcmError = Record.Exception(() => KantiTts.SynthesizePcm("Hello", speed));
        var wavError = Record.Exception(() => KantiTts.SynthesizeWav("Hello", speed));
        var streamError = Record.Exception(() => KantiTts.SynthesizeWavToStream("Hello", stream, speed));

        // Assert
        Assert.Equal("speed", Assert.IsType<ArgumentOutOfRangeException>(pcmError).ParamName);
        Assert.Equal("speed", Assert.IsType<ArgumentOutOfRangeException>(wavError).ParamName);
        Assert.Equal("speed", Assert.IsType<ArgumentOutOfRangeException>(streamError).ParamName);
        Assert.Equal(0, stream.Length);
    }
}
