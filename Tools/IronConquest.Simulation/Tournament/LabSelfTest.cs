using System.Text.Json;
using IronConquest.Core;
using IronConquest.Core.Simulation;

namespace IronConquest.SimulationLab;

internal static class LabSelfTest
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Self-test failed: " + message);
        Console.WriteLine("PASS " + message);
    }

    private static void MenuFlowSelfTest()
    {
        var request = new MenuRequestGate();
        request.Request();
        Check(!request.TryConsume(true, false) && request.IsRequested,
            "menu request waits for attack roll");
        request.Request();
        Check(!request.TryConsume(true, false) && request.IsRequested,
            "menu request survives required post-conquest transfer");
        Check(request.TryConsume(true, true) && !request.TryConsume(true, true),
            "menu request opens exactly once at safe boundary");

        var turn = new TurnStartGate();
        long ticket = turn.Begin();
        var round = new RoundCompletionGate();
        request.Request();
        Check(round.TryEnter() && !request.TryConsume(true, !turn.IsPending && !round.IsActive),
            "menu waits for turn start and round transition");
        Check(turn.TryConfirm(ticket) && !request.TryConsume(true, !turn.IsPending && !round.IsActive),
            "turn confirmation alone cannot release active round transition");
        round.Exit();
        Check(request.TryConsume(true, !turn.IsPending && !round.IsActive),
            "menu opens after both transition gates finish");
        request.Request();
        Check(!request.TryConsume(false, true) && !request.IsRequested,
            "game over discards obsolete menu request");
        request.Request();
        request.Cancel();
        Check(!request.TryConsume(true, true), "new or loaded game discards old menu request");
    }

    private static void AudioSettingsSelfTest()
    {
        Check(AudioPreferenceRules.NormalizeVolume(0f) == 0f &&
              AudioPreferenceRules.NormalizeVolume(-1f) == 0f &&
              AudioPreferenceRules.NormalizeVolume(2f) == 1f &&
              AudioPreferenceRules.NormalizeVolume(float.NaN) == 1f, "audio preference volume normalization");
        Check(AudioPreferenceRules.ShouldMute(0.7f, true, 0.4f, false) &&
              AudioPreferenceRules.ShouldMute(0.7f, false, 0.4f, true) &&
              AudioPreferenceRules.ShouldMute(0f, false, 0.4f, false) &&
              AudioPreferenceRules.ShouldMute(0.7f, false, 0f, false) &&
              !AudioPreferenceRules.ShouldMute(0.7f, false, 0.4f, false), "audio master/channel mute and zero volume");
        Check(Math.Abs(AudioPreferenceRules.ToDecibels(0.5f, false) + 6.0206f) < 0.001f &&
              AudioPreferenceRules.ToDecibels(0.5f, true) == -80f, "audio mute preserves volume gain");
        Check(Math.Abs(AudioPreferenceRules.SourceGain(0.8f, 0.5f, true, 0.25f, true) - 0.8f) < 0.0001f &&
              Math.Abs(AudioPreferenceRules.SourceGain(0.8f, 0.5f, false, 0.25f, true) - 0.4f) < 0.0001f &&
              Math.Abs(AudioPreferenceRules.SourceGain(0.8f, 0.5f, true, 0.25f, false) - 0.2f) < 0.0001f &&
              Math.Abs(AudioPreferenceRules.SourceGain(0.8f, 0.5f, false, 0.25f, false) - 0.1f) < 0.0001f,
              "audio mixer fallback applies missing gains only");
    }

    public static void Run()
    {
        var registry = new StrategyRegistry();
        var o = new TournamentOptions(3,42,30,1,["normal","hard"],"breakthrough","",null,"");
        var template = LabScenarios.BuiltIn(o.Scenario,o.Map);
        var serial = TournamentRunner.Run(o,template,registry);
        var parallel = TournamentRunner.Run(o with { Workers=2 },template,registry);
        Check(serial.Length==4,"incomplete block rounded to four games");
        Check(LabReport.DeterministicJson(serial)==LabReport.DeterministicJson(parallel),"serial/parallel deterministic results including final board");
        Check(serial.Chunk(2).All(g=>g[0].Seed==g[1].Seed && g[0].InitialBoard==g[1].InitialBoard),
            "identical physical starting board and seed within each block");
        Check(serial.Chunk(2).All(g=>g.SelectMany(m=>m.Players).GroupBy(p=>p.Entrant)
            .All(p=>p.Select(x=>x.Seat).Distinct().Count()==2 && p.Select(x=>x.StartOrder).Distinct().Count()==2)),
            "each entrant plays every physical seat and start order");
        Check(serial.All(m=>m.CheckedCommands>0 && m.Turns<=o.MaxTurns && m.End!="None"),"all games validated and ended");
        Check(serial.All(m=>m.Players.Sum(p=>p.Losses)==m.Players.Sum(p=>p.EnemyLosses)),"loss accounting");
        var summary = LabReport.Summarize(serial);
        Check(summary.Where(s=>s.Group=="profile").Sum(s=>s.Appearances)==serial.Length*2 &&
            summary.Where(s=>s.Group=="profile").Sum(s=>s.Wins)==serial.Count(m=>m.WinnerSeat!=null),"summary aggregation");
        var defense = TournamentRunner.Run(o with { Games=2 },LabScenarios.BuiltIn("defense",""),registry);
        var mission = TournamentRunner.Run(o with { Games=2 },LabScenarios.BuiltIn("mission",""),registry);
        Check(defense.Concat(mission).All(m=>m.CheckedCommands>0),"defense and mission scenarios executed");
        // Randomized physical setup, three seats, unequal requested number and all six seats.
        var world = LabScenarios.World("Assets/data/territories.json");
        var w = o with { Games=4, MaxTurns=2, Profiles=["normal","hard","hard"], Workers=2 };
        var worldResults = TournamentRunner.Run(w,world,registry);
        Check(worldResults.Length==6 && worldResults.Chunk(3).All(g=>g.Select(m=>m.InitialBoard).Distinct().Count()==1 &&
           g.SelectMany(m=>m.Players).GroupBy(p=>p.Entrant).All(p=>p.Select(x=>x.StartOrder).Distinct().Count()==3)),
            "random world setup with three balanced seats");
        var six = TournamentRunner.Run(w with { Games=1, MaxTurns=1, Profiles=["normal","hard","normal","hard","normal","hard"] },world,registry);
        Check(six.Length==6 && six.SelectMany(m=>m.Players).GroupBy(p=>p.Entrant).All(g=>g.Select(p=>p.Seat).Distinct().Count()==6),
            "six-seat rotation");
        string temp = Path.Combine(Path.GetTempPath(),"iron-lab-test-"+Guid.NewGuid().ToString("N"));
        try
        {
            LabReport.Write(temp,o,template,serial);
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(temp,"matches.json")));
            Check(json.RootElement.GetArrayLength()==serial.Length && File.ReadLines(Path.Combine(temp,"players.csv")).Count()==1+serial.Length*2,
                "CSV and JSON export row counts");
            Check(!File.ReadAllText(Path.Combine(temp,"matches.json")).Contains("StrategyMilliseconds") &&
                  File.Exists(Path.Combine(temp,"timings.csv")), "non-deterministic timings separated");
            var custom = Path.Combine(temp,"custom.json");
            File.WriteAllText(custom, """
                {"name":"tiny","players":2,"territories":[
                {"id":"x","continent":"west","cardType":"Infantry","neighbors":["y"]},
                {"id":"y","continent":"east","cardType":"Cavalry","neighbors":["x"]}],
                "bonuses":{"west":1,"east":1},
                "positions":[{"territoryId":"x","ownerId":"a","armies":5},{"territoryId":"y","ownerId":"b","armies":5}],
                "missions":{"a":{"kind":"destroyPlayer","targetPlayerId":"b"}}}
                """);
            var customResults = TournamentRunner.Run(o with { Games=2 },LabScenarios.FromFile(custom),registry);
            Check(customResults.All(m=>m.CheckedCommands>0),"custom scenario JSON and mission executed");
            bool rejected=false;
            try { LabReport.Write(temp,o,template,serial); } catch (IOException) { rejected=true; }
            Check(rejected,"existing report directory is protected");
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp,true); }
        PersonalitySelfTest.Run();
        BehaviorSelfTest.Run();
        FingerprintSelfTest.Run();
        OpponentSelectionSelfTest.Run();
        MenuFlowSelfTest();
        AudioSettingsSelfTest();
        Console.WriteLine("RS-02.7b self-test complete.");
    }
}
