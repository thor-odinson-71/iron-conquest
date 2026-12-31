using IronConquest.Core.Strategy;
using IronConquest.Core.Simulation;

namespace IronConquest.SimulationLab;

internal static class OpponentSelectionSelfTest
{
    private static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException("Opponent selection self-test failed: " + message);
        Console.WriteLine("PASS " + message);
    }

    public static void Run()
    {
        var choices=new[] { new OpponentChoice(OpponentMode.Hidden), new OpponentChoice(OpponentMode.Random),
            new OpponentChoice(OpponentMode.Selected,"napoleon"),new OpponentChoice(OpponentMode.Hidden),
            new OpponentChoice(OpponentMode.Random),new OpponentChoice(OpponentMode.Hidden) };
        var first=OpponentSelection.Resolve(choices,123);
        Check(first.Length==6 && first.Distinct().Count()==6 && first[2]=="napoleon" &&
              first.All(id=>OpponentSelection.Find(id)!=null), "six unique opponents including explicitly reserved character");
        Check(first.SequenceEqual(OpponentSelection.Resolve(choices,123)) &&
              Enumerable.Range(1,20).Select(seed=>string.Join(",",OpponentSelection.Resolve(choices,seed))).Distinct().Count()>1,
              "opponent draws reproducible and seed-dependent");
        var classic=OpponentSelection.Resolve(new[]{new OpponentChoice(OpponentMode.Classic),
            new OpponentChoice(OpponentMode.Selected,"caesar")},123);
        Check(classic[0]==null && classic[1]=="caesar" && (int)OpponentMode.Classic==0,
            "legacy mode consumes no character");
        bool DuplicateRejected=false, UnknownRejected=false;
        try { OpponentSelection.Resolve(new[]{new OpponentChoice(OpponentMode.Selected,"caesar"),
            new OpponentChoice(OpponentMode.Selected,"caesar")},0); } catch(ArgumentException) { DuplicateRejected=true; }
        try { OpponentSelection.Resolve(new[]{new OpponentChoice(OpponentMode.Selected,"invalid")},0); }
        catch(ArgumentException) { UnknownRejected=true; }
        Check(DuplicateRejected && UnknownRejected,"duplicate and unknown character selections rejected");
        Check(OpponentSelection.PublicName(OpponentMode.Hidden,"napoleon","KI 2")=="KI 2" &&
              OpponentSelection.PublicName(OpponentMode.Random,"napoleon","KI 2")=="Napoleon" &&
              OpponentSelection.PublicName(OpponentMode.Selected,"napoleon","KI 2")=="Napoleon" &&
              OpponentSelection.PublicName(OpponentMode.Hidden,"invalid","KI 2")=="KI 2",
              "public labels never expose hidden assignment");
        var board=new StrategyView("a",true,false,null,Array.Empty<SimulationCardType>(),
            new[]{new StrategyTerritory("x","a",0,15,new[]{"z"}),
                  new StrategyTerritory("y","a",0,15,new[]{"z"}),
                  new StrategyTerritory("z","b",0,2,new[]{"x","y"})},
            new Dictionary<string,int>{{"west",0}},new Dictionary<int,int>{{0,2}});
        foreach(var profile in PersonalityCatalog.All)
        {
            var factory=OpponentSelection.CreateEngine(profile.Id,123);
            var baseline=new StrategicDecisionEngine(profile,PersonalityVariant.Adaptive,123);
            var a=factory.SelectAttack(board); var b=baseline.SelectAttack(board);
            Check(factory.SelectPlacement(board,true)==baseline.SelectPlacement(board,true) &&
                  a?.SourceId==b?.SourceId && a?.TargetId==b?.TargetId && a?.Score==b?.Score,
                profile.Id+": live factory selects measured adaptive policy");
        }
        var fallback=OpponentSelection.CreateEngine("missing",123);
        var original=new StrategicDecisionEngine();
        Check(fallback.SelectPlacement(board,true)==original.SelectPlacement(board,true),
            "missing personality safely uses legacy strategy");
    }
}
