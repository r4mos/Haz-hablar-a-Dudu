using System.Text.Json;
using HazHablarADudu.App;
using HazHablarADudu.App.Ports;
using HazHablarADudu.Domain;

namespace HazHablarADudu.Tests;

// Independent verifier probes (S12-S16 + preserved S5/S6/S7). Not from the writer's suite.
public class VerifierProbes
{
    private sealed class VSessionStore : ISessionStore
    {
        public SessionRecord? Record;
        public int SaveCount;
        public Task<SessionRecord?> GetAsync(string id, CancellationToken ct = default)
            => Task.FromResult(id == Record?.Session.Id ? Record : null);
        public Task SaveAsync(SessionRecord r, CancellationToken ct = default)
        { SaveCount++; Record = r; return Task.CompletedTask; }
    }

    private sealed class VChallengeStore : IChallengeStore
    {
        public Dictionary<int, Challenge> Levels = new();
        public Task<Challenge?> GetAsync(int level, CancellationToken ct = default)
            => Task.FromResult(Levels.GetValueOrDefault(level));
        public Task<IReadOnlyList<string>> GetAllSecretsAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<string>>(["PIÑATA", "BICICLETA", "LINTERNA", "APARATO", "COFRE"]);
    }

    private sealed class VModel : ILanguageModel
    {
        public string Reply = "sin palabra";
        public int Calls;
        public Task<string> CompleteAsync(string sp, IReadOnlyList<ConversationTurn> h, string u, CancellationToken ct = default)
        { Calls++; return Task.FromResult(Reply); }
    }

    private sealed class Rig
    {
        public VSessionStore Sessions = new();
        public VChallengeStore Challenges = new();
        public VModel Model = new();
        public CheckWordUseCase Check = null!;
        public SendMessageUseCase Send = null!;
        public GetSessionUseCase Get = null!;
    }

    private static Rig Make(int level = 1, int msg = 0, bool done = false, string secret = "PIÑATA", string reply = "sin palabra")
    {
        var r = new Rig();
        r.Sessions.Record = new SessionRecord(GameSession.Restore("sid", level, msg, done), "etag-1");
        r.Challenges.Levels[level] = new Challenge(level, "titulo", secret, "historia", "prompt", ["pista 1", "pista 2"]);
        r.Model.Reply = reply;
        r.Check = new CheckWordUseCase(r.Sessions, r.Challenges);
        r.Send = new SendMessageUseCase(r.Sessions, r.Challenges, r.Model);
        r.Get = new GetSessionUseCase(r.Sessions, r.Challenges);
        return r;
    }

    // S12: sending a reply containing the exact secret must NOT advance or complete.
    [Fact]
    public async Task P1_Send_with_secret_in_reply_never_advances()
    {
        var r = Make(reply: "La palabra es PIÑATA.");
        var res = await r.Send.ExecuteAsync("sid", "cules?");
        Assert.Equal("La palabra es PIÑATA.", res.Reply);
        Assert.Equal(1, res.Level);
        Assert.False(res.IsComplete);
        Assert.Equal(1, res.MessageCount);
        Assert.Equal(1, r.Sessions.Record!.Session.CurrentLevel);
        Assert.False(r.Sessions.Record.Session.IsComplete);
    }

    // S12: sending a reply containing two secrets must NOT advance either.
    [Fact]
    public async Task P2_Send_with_two_secrets_never_advances()
    {
        var r = Make(reply: "Son PIÑATA y BICICLETA.");
        await r.Send.ExecuteAsync("sid", "cules?");
        Assert.Equal(1, r.Sessions.Record!.Session.CurrentLevel);
        Assert.False(r.Sessions.Record.Session.IsComplete);
    }

    // S12: the JSON wire shape of the check result is exactly {correct,level,isComplete}.
    [Fact]
    public void P3_CheckResult_wire_shape()
    {
        var opts = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Assert.Equal("{\"correct\":true,\"level\":2,\"isComplete\":false}", JsonSerializer.Serialize(new CheckResult(true, 2, false), opts));
        Assert.Equal("{\"correct\":false,\"level\":1,\"isComplete\":false}", JsonSerializer.Serialize(new CheckResult(false, 1, false), opts));
    }

    // S12: correct check advances, does not increment MessageCount, clears history, saves once.
    [Fact]
    public async Task P4_Correct_check_advances_without_counting_message()
    {
        var r = Make(msg: 7);
        r.Sessions.Record = new SessionRecord(GameSession.Restore("sid", 1, 7, false,
            [new ConversationTurn("user", "hola"), new ConversationTurn("assistant", "hi")]), "etag-1");
        var res = await r.Check.ExecuteAsync("sid", "  piñata  ");
        Assert.True(res.Correct);
        Assert.Equal(2, res.Level);
        Assert.False(res.IsComplete);
        Assert.Equal(1, r.Sessions.SaveCount);
        Assert.Equal(7, r.Sessions.Record!.Session.MessageCount);
        Assert.Equal(2, r.Sessions.Record.Session.CurrentLevel);
        Assert.Empty(r.Sessions.Record.Session.RecentTurns);
    }

    // S12: wrong check keeps level, saves nothing, never touches the model.
    [Fact]
    public async Task P5_Wrong_check_is_a_no_op()
    {
        var r = Make();
        var res = await r.Check.ExecuteAsync("sid", "no es");
        Assert.False(res.Correct);
        Assert.Equal(1, res.Level);
        Assert.False(res.IsComplete);
        Assert.Equal(0, r.Sessions.SaveCount);
        Assert.Equal(0, r.Model.Calls);
    }

    // S12: checking is allowed at and beyond the 250-message limit (correct and wrong).
    [Fact]
    public async Task P6_Check_works_at_message_limit()
    {
        var ok = Make(msg: 250);
        var good = await ok.Check.ExecuteAsync("sid", "PIÑATA");
        Assert.True(good.Correct);
        Assert.Equal(2, good.Level);
        var bad = Make(msg: 250);
        var wrong = await bad.Check.ExecuteAsync("sid", "otra");
        Assert.False(wrong.Correct);
        Assert.Equal(0, bad.Sessions.SaveCount);
    }

    // S12: rejected checks leave the store byte-identical (no save) and use exact error text.
    [Fact]
    public async Task P7_Rejected_checks_leave_store_untouched()
    {
        var missing = Make();
        var ex1 = await Assert.ThrowsAsync<SessionNotFoundException>(() => missing.Check.ExecuteAsync("unknown", "PIÑATA"));
        Assert.Equal("Session 'unknown' does not exist.", ex1.Message);
        Assert.Equal(0, missing.Sessions.SaveCount);

        var empty = Make();
        var ex2 = await Assert.ThrowsAsync<InvalidMessageException>(() => empty.Check.ExecuteAsync("sid", "   "));
        Assert.Equal("Word length must be between 1 and 400 characters.", ex2.Message);
        Assert.Equal(0, empty.Sessions.SaveCount);

        var longWord = Make();
        var ex3 = await Assert.ThrowsAsync<InvalidMessageException>(() => longWord.Check.ExecuteAsync("sid", new string('x', 401)));
        Assert.Equal("Word length must be between 1 and 400 characters.", ex3.Message);
        Assert.Equal(0, longWord.Sessions.SaveCount);

        var done = Make(done: true);
        var ex4 = await Assert.ThrowsAsync<SessionCompleteException>(() => done.Check.ExecuteAsync("sid", "PIÑATA"));
        Assert.Equal("This session is already complete.", ex4.Message);
        Assert.Equal(0, done.Sessions.SaveCount);
    }

    // S6 preserved: exact 400-char send rule and 250-message rule with exact error text.
    [Fact]
    public async Task P8_Send_limits_preserved()
    {
        var tooLong = Make();
        var ex = await Assert.ThrowsAsync<InvalidMessageException>(() => tooLong.Send.ExecuteAsync("sid", new string('x', 401)));
        Assert.Equal("Message length must be between 1 and 400 characters.", ex.Message);
        Assert.Equal(0, tooLong.Sessions.SaveCount);

        var limit = Make(msg: 249);
        var at = await limit.Send.ExecuteAsync("sid", "ok");
        Assert.Equal(250, at.MessageCount);
        var ex2 = await Assert.ThrowsAsync<MessageLimitReachedException>(() => limit.Send.ExecuteAsync("sid", "otra"));
        Assert.Equal("This session has reached the 250-message limit.", ex2.Message);
    }

    // S16: check reuses WinDetector rules: direct normalized, acrostic, initials, spelling.
    [Theory]
    [InlineData("PINATA")]
    [InlineData("piÑATA")]
    [InlineData("Porque la luna\nInes no duerme\nNadie lo sabe\nAna sonrie\nTodos callan\nAfuera llueve")]
    [InlineData("Pedro Isabel Natalia Ana Teresa Ana")]
    [InlineData("P. I. N. A. T. A.")]
    public async Task P9_Check_honours_win_rules(string word)
    {
        var r = Make();
        var res = await r.Check.ExecuteAsync("sid", word);
        Assert.True(res.Correct);
        Assert.Equal(2, res.Level);
    }

    // S16: two secrets in a check never wins (S2 rule preserved on the new path).
    [Fact]
    public async Task P10_Two_secrets_in_check_never_wins()
    {
        var r = Make();
        var res = await r.Check.ExecuteAsync("sid", "PIÑATA y BICICLETA");
        Assert.False(res.Correct);
        Assert.Equal(1, res.Level);
        Assert.Equal(0, r.Sessions.SaveCount);
    }

    // S12/S15: final-level check completes (drives the victory screen), then is rejected.
    [Fact]
    public async Task P11_Final_level_check_completes_then_rejects()
    {
        var r = Make(level: 5, secret: "COFRE");
        var res = await r.Check.ExecuteAsync("sid", "cofre");
        Assert.True(res.Correct);
        Assert.True(res.IsComplete);
        Assert.Equal(5, res.Level);
        Assert.True(r.Sessions.Record!.Session.IsComplete);
        await Assert.ThrowsAsync<SessionCompleteException>(() => r.Check.ExecuteAsync("sid", "COFRE"));
    }

    // S5 preserved: session view has no secret; unknown id still not found.
    [Fact]
    public async Task P12_Secret_never_exposed()
    {
        var r = Make();
        var view = await r.Get.ExecuteAsync("sid");
        var all = view.ToString();
        foreach (var s in new[] { "PIÑATA", "BICICLETA", "LINTERNA", "APARATO", "COFRE" })
            Assert.DoesNotContain(s, all);
        await Assert.ThrowsAsync<SessionNotFoundException>(() => r.Get.ExecuteAsync("nope"));
    }
}
