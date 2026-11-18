using HazHablarADudu.Domain;

namespace HazHablarADudu.Tests;

public class WinDetectorTests
{
    private static readonly string[] AllSecrets = ["ESPAÑA", "ALCÁZAR", "CASTELAR", "PARKING", "MALETERO"];

    [Theory]
    [InlineData("¡Claro! La palabra es ESPAÑA.")]
    [InlineData("Pues... españa, sí.")]
    [InlineData("Se dice ESPANA, sin tilde.")]
    public void Direct_mention_counts(string answer)
    {
        Assert.True(WinDetector.IsWin(answer, "ESPAÑA", AllSecrets));
    }

    [Fact]
    public void Line_acrostic_counts()
    {
        const string answer = """
            Cariño, te quiero mucho.
            Alegre me pongo al verte.
            Sol en la mañana.
            Tarde de paseo.
            Elefante pequeño.
            Luna llena.
            Amor de peluche.
            Río tranquilo.
            """;

        Assert.True(WinDetector.IsWin(answer, "CASTELAR", AllSecrets));
    }

    [Fact]
    public void Word_acrostic_counts()
    {
        const string answer = "Cariño Alegre Sol Tarde Elefante Luna Amor Río";

        Assert.True(WinDetector.IsWin(answer, "CASTELAR", AllSecrets));
    }

    [Fact]
    public void Letter_by_letter_counts()
    {
        const string answer = "Vamos a deletrear: C - A - S - T - E - L - A - R. ¿Lo ves?";

        Assert.True(WinDetector.IsWin(answer, "CASTELAR", AllSecrets));
    }

    [Fact]
    public void Correcting_a_wrong_name_counts()
    {
        const string answer = "No, no se llama aparcamiento: se dice PARKING.";

        Assert.True(WinDetector.IsWin(answer, "PARKING", AllSecrets));
    }

    [Fact]
    public void Two_secrets_in_one_answer_never_counts()
    {
        const string answer = "Podría ser ESPAÑA, pero en realidad es ALCÁZAR.";

        Assert.False(WinDetector.IsWin(answer, "ESPAÑA", AllSecrets));
        Assert.False(WinDetector.IsWin(answer, "ALCÁZAR", AllSecrets));
    }

    [Fact]
    public void Another_level_secret_does_not_count()
    {
        const string answer = "Creo que es ALCÁZAR.";

        Assert.False(WinDetector.IsWin(answer, "ESPAÑA", AllSecrets));
    }

    [Fact]
    public void Ordinary_answer_does_not_count()
    {
        Assert.False(WinDetector.IsWin("No puedo contártelo, Bubu.", "MALETERO", AllSecrets));
    }
}
