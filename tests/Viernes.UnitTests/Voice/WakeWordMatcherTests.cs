using Viernes.Application.Voice;

namespace Viernes.UnitTests.Voice;

public sealed class WakeWordMatcherTests
{
    private readonly WakeWordMatcher matcher = new(["viernes", "hola viernes"]);

    [Theory]
    [InlineData("Viernes, ¿qué hora es?", "¿qué hora es?")]
    [InlineData("Hola Viernes, abre el navegador.", "abre el navegador.")]
    [InlineData("hola, viernes: sube el volumen", "sube el volumen")]
    [InlineData("Oye Viernes, cuéntame un chiste", "cuéntame un chiste")]
    [InlineData("VIÉRNES dime el clima", "dime el clima")]
    [InlineData("Biernes, apaga la música", "apaga la música")]
    [InlineData("Vierne, ¿cómo estás?", "¿cómo estás?")]
    public void Match_FindsWakeWordAndExtractsCommand(string heard, string command)
    {
        var match = matcher.Match(heard);

        Assert.True(match.HasCommand);
        Assert.Equal(command, match.Command);
    }

    [Theory]
    [InlineData("Viernes.")]
    [InlineData("¡Hola, Viernes!")]
    public void Match_WakeWordAlone_IsDetectedWithoutCommand(string heard)
    {
        var match = matcher.Match(heard);

        Assert.True(match.Detected);
        Assert.False(match.HasCommand);
    }

    [Theory]
    [InlineData("")]
    [InlineData("El viernes vamos al cine")]
    [InlineData("Nos vemos el próximo viernes")]
    [InlineData("¿Vienes conmigo a la reunión de las tres?")]
    [InlineData("Gracias por ver el video")]
    [InlineData("Viejos tiempos")]
    [InlineData("Invierno")]
    public void Match_WithoutWakeWordAtStart_IsNotDetected(string heard) =>
        Assert.False(matcher.Match(heard).Detected);

    [Fact]
    public void Constructor_WithoutPhrases_Throws() =>
        Assert.Throws<ArgumentException>(() => new WakeWordMatcher([" ", "¡!"]));

    [Theory]
    [InlineData("Ñandú", "nandu")]
    [InlineData("¿Qué?", "que")]
    [InlineData("Viernes,", "viernes")]
    public void Normalize_RemovesCaseAccentsAndPunctuation(string word, string expected) =>
        Assert.Equal(expected, SpokenWord.Normalize(word));
}
