namespace Kanti.Net.Tests;

public class TextSplittingTests
{
    public class SplitCases : TheoryData<string, string[]>
    {
        public SplitCases()
        {
            Add("  hello world \t", ["hello world"]);
            Add(new string('a', 200), [new string('a', 200)]);
            Add(new string('a', 201), [new string('a', 200), "a"]);
            Add("First. " + new string('a', 100) + ", " + new string('b', 100),
                ["First.", new string('a', 100) + ",", new string('b', 100)]);
            Add(new string('a', 100) + ", " + new string('b', 100),
                [new string('a', 100) + ",", new string('b', 100)]);
            Add(new string('a', 100) + " \t\n" + new string('b', 100),
                [new string('a', 100), new string('b', 100)]);
            Add("Value 1.5 " + new string('a', 195),
                ["Value 1.5", new string('a', 195)]);
            Add("\u2003" + new string('a', 199) + "\u2003" + new string('b', 10) + "\u2003",
                [new string('a', 199), new string('b', 10)]);
        }
    }

    [Theory]
    [ClassData(typeof(SplitCases))]
    public void NextPiece_PreservesSplittingRules(string text, string[] expected)
    {
        // Arrange
        var rest = text.AsSpan().Trim();
        var pieces = new List<string>();

        // Act
        while (!rest.IsEmpty)
        {
            pieces.Add(KantiTts.NextPiece(ref rest).ToString());
        }

        // Assert
        Assert.Equal(expected, pieces);
    }

    [Fact]
    public void NextPiece_DoesNotAllocateForLongText()
    {
        // Arrange
        var text = new string('a', 1_000);
        var warmup = text.AsSpan();
        while (!warmup.IsEmpty)
        {
            KantiTts.NextPiece(ref warmup);
        }

        var rest = text.AsSpan();
        var pieces = 0;
        var before = GC.GetAllocatedBytesForCurrentThread();

        // Act
        while (!rest.IsEmpty)
        {
            KantiTts.NextPiece(ref rest);
            pieces++;
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(5, pieces);
        Assert.Equal(0, allocated);
    }
}