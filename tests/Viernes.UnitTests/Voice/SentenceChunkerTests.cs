using Viernes.Application.Voice;

namespace Viernes.UnitTests.Voice;

public sealed class SentenceChunkerTests
{
    [Fact]
    public void Append_ReturnsSentencesAsSoonAsTheyEnd()
    {
        var chunker = new SentenceChunker();

        Assert.Empty(chunker.Append("Hola, soy Vier"));
        Assert.Empty(chunker.Append("nes y estoy aquí."));
        Assert.Equal(["Hola, soy Viernes y estoy aquí."], chunker.Append(" ¿En qué"));
        Assert.Equal("¿En qué", chunker.Flush());
    }

    [Fact]
    public void Append_JoinsVeryShortSentencesWithTheNextOne()
    {
        var chunker = new SentenceChunker();

        var sentences = chunker.Append("Sí. Claro que puedo ayudarte. Ok");

        Assert.Equal(["Sí. Claro que puedo ayudarte."], sentences);
    }

    [Fact]
    public void Append_DoesNotSplitNumbersOrVersions()
    {
        var chunker = new SentenceChunker();

        var sentences = chunker.Append("La versión 3.5 cuesta 1.200 pesos en total. ");

        Assert.Equal(["La versión 3.5 cuesta 1.200 pesos en total."], sentences);
    }

    [Fact]
    public void Append_RemovesMarkdownBeforeSpeaking()
    {
        var chunker = new SentenceChunker();

        var sentences = chunker.Append("**Importante**: revisa [la guía](https://example.com) hoy mismo.\n- Primer paso");

        Assert.Equal(["Importante:", "revisa la guía hoy mismo."], sentences);
        Assert.Equal("Primer paso", chunker.Flush());
    }

    [Fact]
    public void Flush_WhenNothingIsLeft_ReturnsEmpty()
    {
        var chunker = new SentenceChunker();
        chunker.Append("Una frase completa y suficientemente larga. ");

        Assert.Equal(string.Empty, chunker.Flush());
    }
}
