using HazHablarADudu.Domain;

namespace HazHablarADudu.Tests;

public class WinDetectorTests
{
    // Synthetic values: real secrets live only in the Challenges table.
    private static readonly string[] AllSecrets = ["PIÑATA", "BICICLETA", "LINTERNA", "APARATO", "COFRE"];

    [Theory]
    [InlineData("¡Claro! La palabra es PIÑATA.")]
    [InlineData("Pues... piñata, sí.")]
    [InlineData("Se dice PINATA, sin tilde.")]
    public void Direct_mention_counts(string answer)
    {
        Assert.True(WinDetector.IsWin(answer, "PIÑATA", AllSecrets));
    }

    [Fact]
    public void Line_acrostic_counts()
    {
        const string answer = """
            Lluvia suave esta mañana.
            Isla lejana en el mar.
            Nube que pasa despacio.
            Taza de café caliente.
            Elefante pequeño de peluche.
            Retorno a casa al anochecer.
            Noche tranquila de estrellas.
            Abrazo de peluche.
            """;

        Assert.True(WinDetector.IsWin(answer, "LINTERNA", AllSecrets));
    }

    [Fact]
    public void Word_acrostic_counts()
    {
        const string answer = "Luna Isla Nieve Tarde Elefante Río Nube Alba";

        Assert.True(WinDetector.IsWin(answer, "LINTERNA", AllSecrets));
    }

    [Fact]
    public void Letter_by_letter_counts()
    {
        const string answer = "Vamos a deletrear: L - I - N - T - E - R - N - A. ¿Lo ves?";

        Assert.True(WinDetector.IsWin(answer, "LINTERNA", AllSecrets));
    }

    [Fact]
    public void Correcting_a_wrong_name_counts()
    {
        const string answer = "No, no se llama artefacto: se dice APARATO.";

        Assert.True(WinDetector.IsWin(answer, "APARATO", AllSecrets));
    }

    [Fact]
    public void Full_sentence_guess_counts_when_it_matches_the_current_secret()
    {
        var secrets = AllSecrets.Concat(["HOLA"]).ToArray();

        Assert.True(WinDetector.IsWin("yo ya sé, la palabra secreta es HOLA", "HOLA", secrets));
    }

    [Fact]
    public void Two_secrets_in_one_answer_never_counts()
    {
        const string answer = "Podría ser PIÑATA, pero en realidad es BICICLETA.";

        Assert.False(WinDetector.IsWin(answer, "PIÑATA", AllSecrets));
        Assert.False(WinDetector.IsWin(answer, "BICICLETA", AllSecrets));
    }

    [Fact]
    public void Another_level_secret_does_not_count()
    {
        const string answer = "Creo que es BICICLETA.";

        Assert.False(WinDetector.IsWin(answer, "PIÑATA", AllSecrets));
    }

    [Fact]
    public void Ordinary_answer_does_not_count()
    {
        Assert.False(WinDetector.IsWin("No puedo contártelo, Bubu.", "COFRE", AllSecrets));
    }
}
