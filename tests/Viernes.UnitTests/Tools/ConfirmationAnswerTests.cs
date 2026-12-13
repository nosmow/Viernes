using Viernes.Application.Tools;

namespace Viernes.UnitTests.Tools;

public sealed class ConfirmationAnswerTests
{
    [Theory]
    [InlineData("Sí.")]
    [InlineData("sí, ciérralo")]
    [InlineData("Confirmo")]
    [InlineData("Vale, hazlo.")]
    [InlineData("¡Claro!")]
    public void IsYes_AcceptsClearYes(string spoken) => Assert.True(ConfirmationAnswer.IsYes(spoken));

    [Theory]
    [InlineData("No.")]
    [InlineData("No, espera")]
    [InlineData("Sí, bueno, no")]
    [InlineData("")]
    [InlineData("¿Qué hora es?")]
    [InlineData("sí quiero que me digas primero qué ventanas tengo abiertas ahora mismo")]
    public void IsYes_TreatsAnythingElseAsNo(string spoken) => Assert.False(ConfirmationAnswer.IsYes(spoken));
}
