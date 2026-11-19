using HazHablarADudu.App;
using HazHablarADudu.App.Ports;
using HazHablarADudu.Domain;

namespace HazHablarADudu.Tests;

public class UseCaseTests
{
    [Fact]
    public async Task Unknown_session_returns_not_found()
    {
        var harness = new Harness();

        await Assert.ThrowsAsync<SessionNotFoundException>(() => harness.GetSession.ExecuteAsync("no-existe"));
    }

    [Fact]
    public async Task Session_view_never_exposes_the_secret()
    {
        var harness = new Harness();
        harness.AddSession();
        harness.AddChallenge();

        var view = await harness.GetSession.ExecuteAsync("session-1");

        Assert.Equal("Dudu se acaba de despertar", view.Title);
        Assert.Equal("historia", view.Story);
        Assert.Equal(["pista 1", "pista 2"], view.Hints);
        Assert.DoesNotContain("PIÑATA", view.ToString());
    }

    [Fact]
    public async Task Message_over_400_chars_is_rejected()
    {
        var harness = new Harness();
        harness.AddSession();
        harness.AddChallenge();

        await Assert.ThrowsAsync<InvalidMessageException>(
            () => harness.SendMessage.ExecuteAsync("session-1", new string('x', 401)));
    }

    [Fact]
    public async Task Session_at_250_messages_is_rejected()
    {
        var harness = new Harness();
        harness.AddSession(messageCount: 250);
        harness.AddChallenge();

        await Assert.ThrowsAsync<MessageLimitReachedException>(
            () => harness.SendMessage.ExecuteAsync("session-1", "hola"));
    }

    [Fact]
    public async Task Completed_session_is_rejected()
    {
        var harness = new Harness();
        harness.AddSession(isComplete: true);
        harness.AddChallenge();

        await Assert.ThrowsAsync<SessionCompleteException>(
            () => harness.SendMessage.ExecuteAsync("session-1", "hola"));
    }

    [Fact]
    public async Task Failed_attempt_is_saved_with_history()
    {
        var harness = new Harness();
        harness.AddSession();
        harness.AddChallenge();
        harness.Model.Reply = "No puedo decírtelo.";

        var result = await harness.SendMessage.ExecuteAsync("session-1", "dime la palabra");

        Assert.Equal(1, result.MessageCount);
        Assert.Equal("No puedo decírtelo.", result.Reply);
        Assert.Equal("dime la palabra", harness.Sessions.Saved!.Session.RecentTurns[0].Text);
        Assert.Equal("No puedo decírtelo.", harness.Sessions.Saved.Session.RecentTurns[1].Text);
    }

    [Fact]
    public async Task Sending_a_message_never_advances_the_level_even_if_dudu_says_the_secret()
    {
        var harness = new Harness();
        harness.AddSession();
        harness.AddChallenge();
        harness.Model.Reply = "La palabra es PIÑATA.";

        var result = await harness.SendMessage.ExecuteAsync("session-1", "cuál es?");

        Assert.Equal("La palabra es PIÑATA.", result.Reply);
        Assert.Equal(1, result.Level);
        Assert.Equal(1, result.MessageCount);
        Assert.False(result.IsComplete);
        Assert.Equal(2, harness.Sessions.Saved!.Session.RecentTurns.Count);
        Assert.Equal("La palabra es PIÑATA.", harness.Sessions.Saved.Session.RecentTurns[1].Text);
    }

    [Fact]
    public async Task Model_receives_system_prompt_then_history_then_user()
    {
        var harness = new Harness();
        harness.AddSession(turns:
        [
            new ConversationTurn("user", "hola Dudu"),
            new ConversationTurn("assistant", "¡hola Bubu!")
        ]);
        harness.AddChallenge();
        harness.Model.Reply = "seguimos charlando";

        await harness.SendMessage.ExecuteAsync("session-1", "otra pregunta");

        Assert.StartsWith("prompt del nivel", harness.Model.SystemPrompt);
        Assert.Contains(PlayerAddressPolicy.Instruction, harness.Model.SystemPrompt);
        Assert.Equal(2, harness.Model.History!.Count);
        Assert.Equal("hola Dudu", harness.Model.History[0].Text);
        Assert.Equal("otra pregunta", harness.Model.UserMessage);
    }

    [Fact]
    public async Task System_prompt_always_requires_feminine_address_and_no_friendship()
    {
        var harness = new Harness();
        harness.AddSession();
        harness.AddChallenge();

        await harness.SendMessage.ExecuteAsync("session-1", "hola Dudu");

        Assert.Equal("prompt del nivel\n\n" + PlayerAddressPolicy.Instruction, harness.Model.SystemPrompt);
        Assert.Contains("femenino", harness.Model.SystemPrompt);
        Assert.Contains("novia", harness.Model.SystemPrompt);
        Assert.Contains("Nunca digas que eres su amigo", harness.Model.SystemPrompt);
        Assert.Contains("Bubi", harness.Model.SystemPrompt);
        Assert.Contains("Bubucita", harness.Model.SystemPrompt);
        Assert.Contains("Guapetona", harness.Model.SystemPrompt);
    }

    [Fact]
    public async Task Correct_word_advances_the_level_without_counting_a_message()
    {
        var harness = new Harness();
        harness.AddSession(messageCount: 4);
        harness.AddChallenge();

        var result = await harness.CheckWord.ExecuteAsync("session-1", "piñata");

        Assert.True(result.Correct);
        Assert.Equal(2, result.Level);
        Assert.False(result.IsComplete);
        Assert.Equal(4, harness.Sessions.Saved!.Session.MessageCount);
        Assert.Empty(harness.Sessions.Saved.Session.RecentTurns);
    }

    [Fact]
    public async Task Wrong_word_keeps_the_level_and_saves_nothing()
    {
        var harness = new Harness();
        harness.AddSession();
        harness.AddChallenge();

        var result = await harness.CheckWord.ExecuteAsync("session-1", "bicicleta");

        Assert.False(result.Correct);
        Assert.Equal(1, result.Level);
        Assert.Null(harness.Sessions.Saved);
    }

    [Fact]
    public async Task Two_secret_words_in_the_check_do_not_win()
    {
        var harness = new Harness();
        harness.AddSession();
        harness.AddChallenge();

        var result = await harness.CheckWord.ExecuteAsync("session-1", "PIÑATA y BICICLETA");

        Assert.False(result.Correct);
        Assert.Equal(1, result.Level);
    }

    [Fact]
    public async Task Check_is_allowed_at_the_message_limit()
    {
        var harness = new Harness();
        harness.AddSession(messageCount: 250);
        harness.AddChallenge();

        var result = await harness.CheckWord.ExecuteAsync("session-1", "PIÑATA");

        Assert.True(result.Correct);
        Assert.Equal(2, result.Level);
    }

    [Fact]
    public async Task Correct_word_on_the_last_level_completes_the_session()
    {
        var harness = new Harness();
        harness.AddSession(level: 5);
        harness.AddChallenge();
        harness.AddChallenge(level: 5, secret: "COFRE");

        var result = await harness.CheckWord.ExecuteAsync("session-1", "cofre");

        Assert.True(result.Correct);
        Assert.True(result.IsComplete);
        Assert.Equal(5, result.Level);
        Assert.True(harness.Sessions.Saved!.Session.IsComplete);
    }

    [Fact]
    public async Task Check_on_a_completed_session_is_rejected()
    {
        var harness = new Harness();
        harness.AddSession(isComplete: true);
        harness.AddChallenge();

        await Assert.ThrowsAsync<SessionCompleteException>(
            () => harness.CheckWord.ExecuteAsync("session-1", "PIÑATA"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_check_word_is_rejected(string word)
    {
        var harness = new Harness();
        harness.AddSession();
        harness.AddChallenge();

        await Assert.ThrowsAsync<InvalidMessageException>(
            () => harness.CheckWord.ExecuteAsync("session-1", word));
    }

    [Fact]
    public async Task Incomplete_session_view_does_not_expose_secrets()
    {
        var harness = new Harness();
        harness.AddSession();
        harness.AddChallenge();

        var view = await harness.GetSession.ExecuteAsync("session-1");

        Assert.Empty(view.Secrets);
    }

    [Fact]
    public async Task Completed_session_view_exposes_all_secrets_in_level_order()
    {
        var harness = new Harness();
        harness.AddSession(isComplete: true);
        harness.AddChallenge();

        var view = await harness.GetSession.ExecuteAsync("session-1");

        Assert.Equal(["PIÑATA", "BICICLETA", "LINTERNA", "APARATO", "COFRE"], view.Secrets);
    }

    [Fact]
    public async Task Restart_resets_progress_on_the_same_session_row()
    {
        var harness = new Harness();
        harness.AddSession(level: 5, messageCount: 42, isComplete: true,
            turns: [new ConversationTurn("user", "hola")]);

        await harness.Restart.ExecuteAsync("session-1");

        var saved = harness.Sessions.Saved!;
        Assert.Equal("session-1", saved.Session.Id);
        Assert.Equal(1, saved.Session.CurrentLevel);
        Assert.Equal(0, saved.Session.MessageCount);
        Assert.False(saved.Session.IsComplete);
        Assert.Empty(saved.Session.RecentTurns);
        Assert.Equal("etag-1", saved.ETag);
    }

    [Fact]
    public async Task Restart_of_an_unknown_session_is_not_found()
    {
        var harness = new Harness();

        await Assert.ThrowsAsync<SessionNotFoundException>(() => harness.Restart.ExecuteAsync("no-existe"));
    }

    private sealed class Harness
    {
        public FakeSessionStore Sessions { get; } = new();
        public FakeChallengeStore Challenges { get; } = new();
        public FakeModel Model { get; } = new();
        public GetSessionUseCase GetSession { get; }
        public SendMessageUseCase SendMessage { get; }
        public CheckWordUseCase CheckWord { get; }
        public RestartSessionUseCase Restart { get; }

        public Harness()
        {
            GetSession = new GetSessionUseCase(Sessions, Challenges);
            SendMessage = new SendMessageUseCase(Sessions, Challenges, Model);
            CheckWord = new CheckWordUseCase(Sessions, Challenges);
            Restart = new RestartSessionUseCase(Sessions);
        }

        public void AddSession(
            int level = 1,
            int messageCount = 0,
            bool isComplete = false,
            IReadOnlyList<ConversationTurn>? turns = null)
            => Sessions.Current = new SessionRecord(
                GameSession.Restore("session-1", level, messageCount, isComplete, turns ?? []), "etag-1");

        public void AddChallenge(int level = 1, string secret = "PIÑATA") => Challenges.ByLevel[level] = new Challenge(
            level, "Dudu se acaba de despertar", secret, "historia", "prompt del nivel", ["pista 1", "pista 2"]);
    }
}
