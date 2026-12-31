using IronConquest.Core.Simulation;
using IronConquest.Core.Strategy;

namespace IronConquest.SimulationLab;

internal static class BehaviorSelfTest
{
    private static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException("Behavior self-test failed: " + message);
        Console.WriteLine("PASS " + message);
    }

    private static StrategyView SymmetricPosition() => new("a",true,false,null,
        Array.Empty<SimulationCardType>(),
        new[] {
            new StrategyTerritory("x","a",0,5,new[]{"z"}),
            new StrategyTerritory("y","a",0,5,new[]{"z"}),
            new StrategyTerritory("z","b",0,1,new[]{"x","y"})
        }, new Dictionary<string,int>{{"west",0}}, new Dictionary<int,int>{{0,2}});

    public static void Run()
    {
        var registry = new StrategyRegistry();
        foreach (var character in PersonalityCatalog.All)
        {
            foreach (var suffix in new[] {"-balanced","-adaptive"})
                Check(registry.Create(character.Id+suffix,out _,31).IsHard &&
                    !registry.Create(character.Id+suffix+"-normal",out _,31).IsHard,
                    character.Id+suffix+": registered at both difficulties");
        }

        var g = PersonalityBehavior.For(PersonalityCatalog.Genghis,PersonalityVariant.Balanced);
        var n = PersonalityBehavior.For(PersonalityCatalog.Napoleon,PersonalityVariant.Balanced);
        var a = PersonalityBehavior.For(PersonalityCatalog.Alexander,PersonalityVariant.Balanced);
        Check(g.ReserveAdjustment(2,5,true,false,true)==4 &&
              g.ReserveAdjustment(2,5,true,true,true)==2 &&
              g.ReserveAdjustment(2,5,false,false,true)==2 &&
              g.ReserveAdjustment(2,5,true,false,false)==2,
              "Genghis consolidates threatened bonus borders, not at expense of card preparation");
        Check(n.TargetAdjustment(2,1,3,true)>n.TargetAdjustment(1,3,3,true) &&
              n.TargetAdjustment(0,1,3,false)==0,
              "Napoleon favors completing partially owned bonus continents");
        Check(a.BreakthroughAdjustment(.9,true,false)>a.BreakthroughAdjustment(.6,true,false) &&
              a.BreakthroughAdjustment(.9,false,false)==0 && a.BreakthroughAdjustment(.9,true,true)==0,
              "Alexander favors reliable focused advances");
        foreach (var p in new[] { PersonalityCatalog.Hannibal, PersonalityCatalog.Fabius, PersonalityCatalog.Caesar })
        {
            var b=PersonalityBehavior.For(p,PersonalityVariant.Balanced);
            Check(b.Consolidation==0 && b.Completion==0 && b.Focus==0 && b.BreakthroughSafety==0 && b.Variation==0,
                p.Id+": no deterministic balancing changes");
        }

        // Two equally scored starting territories, no clandestine information or dice involved.
        var view = SymmetricPosition();
        var choices = Enumerable.Range(1,64).Select(seed => new StrategicDecisionEngine(
            PersonalityCatalog.Caesar,PersonalityVariant.Adaptive,seed).SelectPlacement(view,true)).ToArray();
        Check(choices.All(c=>c=="x" || c=="y") && choices.Distinct().Count()==2,
            "seeded variation selects both equally strong choices");
        var one = new StrategicDecisionEngine(PersonalityCatalog.Caesar,PersonalityVariant.Adaptive,123);
        var two = new StrategicDecisionEngine(PersonalityCatalog.Caesar,PersonalityVariant.Adaptive,123);
        Check(one.SelectPlacement(view,true)==two.SelectPlacement(view,true) &&
              one.SelectAttack(view)?.TargetId==two.SelectAttack(view)?.TargetId,
              "same seed and board reproduce candidate decisions");
        bool bounded=true;
        for (int seed=0;seed<128;seed++)
        {
            uint context=DecisionVariation.Context(seed,view,"attack");
            long rank=DecisionVariation.Rank(100,context,12,"x","z");
            bounded &= rank>=100 && rank<=112 &&
                DecisionVariation.Rank(87,context,12,"y","z")<rank;
        }
        Check(bounded,"variation cannot displace a candidate more than 12 points stronger");
        var unsafeBoard = new StrategyView("a",true,true,null,Array.Empty<SimulationCardType>(),
            new[] { new StrategyTerritory("x","a",0,2,new[]{"z"}),
                    new StrategyTerritory("z","b",0,20,new[]{"x"}) },
            new Dictionary<string,int>{{"west",0}},new Dictionary<int,int>{{0,2}});
        Check(PersonalityCatalog.All.All(p=>new StrategicDecisionEngine(p,PersonalityVariant.Adaptive,333)
            .SelectAttack(unsafeBoard)==null),"adaptive variation cannot turn an illegal low-odds attack into a decision");

        var world=LabScenarios.World("Assets/data/territories.json");
        var original=PersonalityCatalog.All.Select(p=>p.Id).ToArray();
        var o=new TournamentOptions(6,3000,400,1,original,"world","Assets/data/territories.json",null,"");
        var baseline=TournamentRunner.Run(o,world,registry);
        Check(baseline.Select(m=>m.Turns).SequenceEqual(new[]{191,164,235,164,108,156}) &&
              baseline.Select(m=>m.WinnerSeat).SequenceEqual(new[]{"d","d","a","a","b","f"}),
              "RS-02.5a six-character seed block reproduced exactly");
        var adaptive=o with { MaxTurns=20, Profiles=original.Select(id=>id+"-adaptive").ToArray() };
        var serial=TournamentRunner.Run(adaptive,world,registry);
        var parallel=TournamentRunner.Run(adaptive with { Workers=3 },world,registry);
        Check(LabReport.DeterministicJson(serial)==LabReport.DeterministicJson(parallel) &&
              serial.All(m=>m.CheckedCommands>0), "adaptive six-player runs are legal and reproducible across worker counts");
        var balanced=o with { MaxTurns=12, Profiles=original.Select(id=>id+"-balanced").ToArray() };
        Check(TournamentRunner.Run(balanced,world,registry).All(m=>m.CheckedCommands>0),
            "balanced-only six-player runs remain legal");
    }
}
