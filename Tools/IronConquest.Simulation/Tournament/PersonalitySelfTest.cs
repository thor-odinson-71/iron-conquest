using IronConquest.Core;
using IronConquest.Core.Simulation;
using IronConquest.Core.Strategy;

namespace IronConquest.SimulationLab;

internal static class PersonalitySelfTest
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Personality self-test failed: " + message);
        Console.WriteLine("PASS " + message);
    }

    private static StrategyView Position(bool hard, bool earned, int own, int enemy) =>
        new("a", hard, earned, null, Array.Empty<SimulationCardType>(),
            new[] { new StrategyTerritory("x", "a", 0, own, new[] {"y"}),
                    new StrategyTerritory("y", "b", 0, enemy, new[] {"x"}) },
            new Dictionary<string,int> { ["west"] = 0 }, new Dictionary<int,int> { [0] = 2 });

    public static void Run()
    {
        var registry = new StrategyRegistry();
        Check(PersonalityCatalog.All.Count == 6 &&
              PersonalityCatalog.All.Select(p=>p.Id).Distinct().Count() == 6,
              "six immutable personality profiles");
        bool rejected = false;
        try { _ = new PersonalityProfile("test","test",0,5,5,5,5); } catch (ArgumentOutOfRangeException) { rejected=true; }
        Check(rejected, "invalid trait values rejected");
        foreach (var profile in PersonalityCatalog.All)
        {
            var hardSeat = registry.Create(profile.Id, out _);
            var normalSeat = registry.Create(profile.Id + "-normal", out _);
            Check(hardSeat.IsHard && !normalSeat.IsHard && !ReferenceEquals(hardSeat.Strategy,normalSeat.Strategy),
                profile.Id + ": difficulty separate from personality");
        }
        // 9 committed armies vs 9 defenders: estimated conquest chance ~0.558.
        // On this same board after taking a card, Genghis accepts the risk; Fabius does not.
        var risky = Position(true,true,10,9);
        var genghis = new StrategicDecisionEngine(PersonalityCatalog.Genghis);
        var fabius = new StrategicDecisionEngine(PersonalityCatalog.Fabius);
        var attack = genghis.SelectAttack(risky);
        Check(attack != null && attack.SourceId == "x" && attack.TargetId == "y" &&
            fabius.SelectAttack(risky) == null, "same position: expansionist attacks; defensive character waits");
        foreach (var p in PersonalityCatalog.All)
        {
            var engine = new StrategicDecisionEngine(p);
            Check(engine.SelectAttack(Position(true,false,8,1)) != null &&
                engine.SelectAttack(Position(true,false,2,10)) == null,
                p.Id + ": reliable first conquest sought, impossible assault rejected");
        }
        Check(PersonalityPolicy.Garrison(8,20,1,PersonalityCatalog.Fabius) >
            PersonalityPolicy.Garrison(8,20,1,PersonalityCatalog.Genghis), "defense changes garrison requirement");
        Check(PersonalityPolicy.TargetBonus(PersonalityCatalog.Hannibal,true,1,5,5,true,0,3) >
            PersonalityPolicy.TargetBonus(PersonalityCatalog.Genghis,true,1,5,5,true,0,3), "tactics changes bonus interruption priority");
        // Legacy math must remain exactly the same for null profiles.
        bool same = true;
        foreach (bool hard in new[] { false,true })
        foreach (bool card in new[] { false,true })
        foreach (bool focus in new[] { false,true })
        for (int source=2;source<=20;source++)
        for (int defenders=1;defenders<=12;defenders++)
            same &= PersonalityPolicy.AttackScore(source,defenders,1,focus,hard,85,card,20,null) ==
                StrategicPolicy.AttackScore(source,defenders,1,focus,hard,85,card,20);
        Check(same,"reference attack policy unchanged across 1824 combinations");

        // Historical RS-02.4b result on the corrected 42-territory map.
        var world = LabScenarios.World("Assets/data/territories.json");
        var baseline = new TournamentOptions(3,42,100,1,["normal","hard","hard"],"world","Assets/data/territories.json",null,"");
        var results = TournamentRunner.Run(baseline,world,registry);
        Check(results[0].WinnerSeat=="c" && results[0].Turns==23 &&
            results[2].WinnerSeat=="c" && results[2].Turns==18,
            "reference benchmark seed 42 unchanged (23/18 turns)");
        var o = baseline with { Games=5, MaxTurns=10, Profiles=["hard","napoleon","genghis","hannibal","fabius"] };
        var serial = TournamentRunner.Run(o,world,registry);
        var parallel = TournamentRunner.Run(o with { Workers=3 },world,registry);
        Check(serial.Length==5 && serial.All(m=>m.CheckedCommands>0) &&
            LabReport.DeterministicJson(serial)==LabReport.DeterministicJson(parallel),
            "five-way personality match: legal and deterministic serial/parallel results");
        Check(serial.SelectMany(m=>m.Players).GroupBy(p=>p.Entrant)
            .All(g=>g.Select(p=>p.StartOrder).Distinct().Count()==5),
            "five-way personality match: balanced starting order");
        // All six distinct characters, no reference placeholder. Exercise every seat and
        // start order and reproduce complete results with different worker counts.
        var full = baseline with { Games=6, MaxTurns=12, Profiles=PersonalityCatalog.All.Select(p=>p.Id).ToArray() };
        var fullSerial = TournamentRunner.Run(full,world,registry);
        var fullParallel = TournamentRunner.Run(full with { Workers=3 },world,registry);
        Check(fullSerial.Length==6 && fullSerial.All(m=>m.CheckedCommands>0) &&
            LabReport.DeterministicJson(fullSerial)==LabReport.DeterministicJson(fullParallel),
            "six distinct personalities: legal and deterministic serial/parallel results");
        Check(fullSerial.SelectMany(m=>m.Players).GroupBy(p=>p.Entrant)
            .All(g=>g.Select(p=>p.StartOrder).Distinct().Count()==6 &&
                    g.Select(p=>p.Seat).Distinct().Count()==6),
            "six distinct personalities: balanced seats and starting order");
        Check(PersonalityPolicy.Garrison(8,20,1,PersonalityCatalog.Caesar) >
              PersonalityPolicy.Garrison(8,20,1,PersonalityCatalog.Alexander) &&
              PersonalityPolicy.AttackChance(true,true,false,PersonalityCatalog.Alexander) <
              PersonalityPolicy.AttackChance(true,true,false,PersonalityCatalog.Caesar),
            "new profiles differ in garrison and attack risk");
        var tactical = baseline with { Games=4, MaxTurns=15, Profiles=["fabius-normal","genghis-normal"] };
        var tr = TournamentRunner.Run(tactical,LabScenarios.BuiltIn("mission",""),registry);
        Check(tr.All(m=>m.CheckedCommands>0), "normal-difficulty characters in a mission scenario");
    }
}
