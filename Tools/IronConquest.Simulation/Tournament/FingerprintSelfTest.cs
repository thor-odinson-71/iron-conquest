using IronConquest.Core.Simulation;
using IronConquest.Core.Strategy;
using System.Text.Json;

namespace IronConquest.SimulationLab;

internal static class FingerprintSelfTest
{
    private static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException("Fingerprint self-test failed: " + message);
        Console.WriteLine("PASS " + message);
    }

    private static StrategyView Position(bool lost = false, bool card = false) => new("a",true,card,null,
        Array.Empty<SimulationCardType>(),new[] {
            new StrategyTerritory("x","a",0,20,new[]{"y","z"}),
            new StrategyTerritory("y",lost?"b":"a",0,1,new[]{"x"}),
            new StrategyTerritory("z","b",1,1,new[]{"x"})
        },new Dictionary<string,int>{{"west",0},{"east",1}},new Dictionary<int,int>{{0,2},{1,2}});

    public static void Run()
    {
        var board=Position();
        var observed=new StrategicDecisionEngine(PersonalityCatalog.Napoleon,PersonalityVariant.Adaptive,42)
            { CaptureDiagnostics=true };
        var silent=new StrategicDecisionEngine(PersonalityCatalog.Napoleon,PersonalityVariant.Adaptive,42);
        var selected=observed.SelectAttack(board);
        var unobserved=silent.SelectAttack(board);
        var o=observed.LastAttackObservation;
        Check(selected!=null && unobserved!=null && selected.SourceId==unobserved.SourceId &&
            selected.TargetId==unobserved.TargetId && selected.Score==unobserved.Score &&
            o.LegalCandidates==1 && o.Selected && o.EligibleCandidates==1 &&
            o.RiskQualifiedCandidates==1 && o.SelectedChanceBasisPoints>0 && o.SelectedChanceBasisPoints<=10000,
            "diagnostic scan observes selected attack without changing it");

        var tracker=new FingerprintTracker();
        tracker.Placement(board,"x",true);
        tracker.BeginTurn();
        tracker.Placement(board,"x",false);
        tracker.Placement(board,"y",false);
        tracker.Attack(board,new AttackObservation(1,1,1,true,7200,true,1,false));
        tracker.Attack(Position(card:true),new AttackObservation(1,1,1,true,9000,true,1,true));
        tracker.Attack(Position(card:true),new AttackObservation(1,0,0,false,0,false,1,true));
        tracker.Regroup(board,null);
        tracker.BeginTurn();
        tracker.Attack(Position(lost:true),new AttackObservation(2,1,1,true,8000,false,0,false));
        tracker.Regroup(Position(lost:true),null);
        for (int i=3;i<=6;i++)
        {
            tracker.BeginTurn();
            tracker.Attack(Position(lost:true),new AttackObservation(2,0,0,false,0,false,0,false));
            tracker.Regroup(Position(lost:true),null);
        }
        FingerprintSample S(FingerprintMetric metric,string window="all")
            => tracker.Snapshot().Single(s=>s.Metric==metric && s.Window==window);
        Check(S(FingerprintMetric.AttackRoundsPerPhase).Numerator==3 &&
            S(FingerprintMetric.AttackRoundsPerPhase).Denominator==6 &&
            S(FingerprintMetric.AttackRoundsPerPhase,"first5").Denominator==5,
            "first five own turns separated from later turns");
        Check(S(FingerprintMetric.AttackRoundsPerCardPhase).Numerator==1 &&
            S(FingerprintMetric.AttackRoundsPerCardPhase).Denominator==1 &&
            S(FingerprintMetric.AfterCardAttackWhenLegal).Denominator==2,
            "post-card continuation counts rounds and phases separately");
        Check(S(FingerprintMetric.MeanSelectedConquestChance).Numerator==24200 &&
            S(FingerprintMetric.MeanSelectedConquestChance).Denominator==3 &&
            S(FingerprintMetric.SelectedBelow75Percent).Numerator==1,
            "chance measured in basis points before the dice");
        Check(S(FingerprintMetric.BonusBorderPlacement).Numerator==1 &&
            S(FingerprintMetric.BonusBorderPlacement).Denominator==2 &&
            S(FingerprintMetric.FrontPlacement).Denominator==2,
            "initial placement excluded; threatened bonus borders classified");
        Check(S(FingerprintMetric.FirstAttackAfterTerritoryLoss).Numerator==1 &&
            S(FingerprintMetric.FirstAttackAfterTerritoryLoss).Denominator==1 &&
            S(FingerprintMetric.BonusContinentRetention).Numerator==0 &&
            S(FingerprintMetric.BonusContinentRetention).Denominator==1,
            "territory and bonus loss between own turns recorded");
        Check(S(FingerprintMetric.RegroupTowardFront).Denominator==0 &&
            S(FingerprintMetric.GoalChanged).Numerator==1,
            "missing regroup samples and goal changes preserved");

        var registry=new StrategyRegistry();
        var ids=PersonalityCatalog.All.Select(p=>p.Id+"-adaptive").ToArray();
        var options=new TournamentOptions(6,3000,40,1,ids,"world","Assets/data/territories.json",null,"");
        var template=LabScenarios.World(options.Map);
        var measured=TournamentRunner.Run(options,template,registry);
        var plain=TournamentRunner.Run(options with { Fingerprints=false },template,registry);
        var parallel=TournamentRunner.Run(options with { Workers=3 },template,registry);
        Check(LabReport.DeterministicJson(measured)==LabReport.DeterministicJson(plain),
            "telemetry on/off produces identical complete deterministic match results");
        Check(LabReport.DeterministicJson(measured)==LabReport.DeterministicJson(parallel) &&
            FingerprintReport.Rows(measured).SequenceEqual(FingerprintReport.Rows(parallel)),
            "fingerprint data reproducible across worker counts");
        Check(measured.SelectMany(m=>m.Players).All(p=>
            p.Fingerprints.Single(s=>s.Window=="all" && s.Metric==FingerprintMetric.AttackRoundsPerPhase).Numerator==p.AttackRolls),
            "observed attack rounds reconcile with authoritative game counters");
        var rows=FingerprintReport.Rows(measured).ToArray();
        int metrics=Enum.GetValues<FingerprintMetric>().Length;
        Check(rows.Length==6*6*2*metrics && rows.All(r=>r.Denominator>=0 && r.Numerator>=0 &&
            (r.Denominator==0 ? r.Value==null && r.Numerator==0 :
                r.Value.HasValue && double.IsFinite(r.Value.Value) &&
                (r.Unit!="percent" || r.Value.Value<=100))),
            "all raw metric denominators, missing samples and percentage ranges valid");
        var summary=FingerprintReport.Summarize(rows);
        Check(summary.Length==6*2*metrics && summary.All(s=>s.Appearances==6 && s.WithSamples<=s.Appearances),
            "fingerprint report contains all profiles and windows");
        string temp=Path.Combine(Path.GetTempPath(),"iron-fingerprint-test-"+Guid.NewGuid().ToString("N"));
        try
        {
            LabReport.Write(temp,options,template,measured);
            using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(temp,"fingerprints.json")));
            Check(json.RootElement.GetArrayLength()==summary.Length &&
                File.ReadLines(Path.Combine(temp,"fingerprints.csv")).Count()==summary.Length+1 &&
                File.ReadLines(Path.Combine(temp,"fingerprint_samples.csv")).Count()==rows.Length+1,
                "fingerprint JSON and both CSV exports have correct row counts");
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp,true); }
    }
}
