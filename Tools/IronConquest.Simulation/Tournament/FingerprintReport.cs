using System.Text.Json;

namespace IronConquest.SimulationLab;

internal sealed record FingerprintRow(int Game, int Block, int Rotation, int Seed, string Profile,
    string Seat, int StartOrder, string Window, string Metric, long Numerator, long Denominator,
    string Unit, double? Value);

internal sealed record FingerprintSummary(string Profile, string Window, string Metric, int Appearances,
    int WithSamples, long Numerator, long Denominator, string Unit, double? Value);

internal static class FingerprintReport
{
    private static bool IsBasisPoints(FingerprintMetric m) => m is
        FingerprintMetric.MeanSelectedConquestChance or FingerprintMetric.FrontArmyShareBeforeRegroup
        or FingerprintMetric.LargestStackShareBeforeRegroup;

    private static bool IsRounds(FingerprintMetric m) => m is FingerprintMetric.AttackRoundsPerPhase
        or FingerprintMetric.AttackRoundsPerCardPhase;

    private static string Unit(FingerprintMetric m) => IsRounds(m) ? "rounds" : "percent";
    private static double? Value(FingerprintMetric m, long n, long d)
        => d == 0 ? null : (double)n/d * (IsBasisPoints(m) ? .01 : IsRounds(m) ? 1 : 100);

    public static IEnumerable<FingerprintRow> Rows(IEnumerable<MatchResult> matches)
        => matches.SelectMany(m=>m.Players.SelectMany(p=>(p.Fingerprints ?? Array.Empty<FingerprintSample>())
            .Select(s=>new FingerprintRow(m.Game,m.Block,m.Rotation,m.Seed,p.Profile,p.Seat,p.StartOrder,
                s.Window,s.Metric.ToString(),s.Numerator,s.Denominator,Unit(s.Metric),
                Value(s.Metric,s.Numerator,s.Denominator)))));

    public static FingerprintSummary[] Summarize(IEnumerable<FingerprintRow> rows)
        => rows.GroupBy(r=>(r.Profile,r.Window,r.Metric))
            .OrderBy(g=>g.Key.Profile,StringComparer.Ordinal).ThenBy(g=>g.Key.Window,StringComparer.Ordinal)
            .ThenBy(g=>g.Key.Metric,StringComparer.Ordinal)
            .Select(g=>
            {
                long n=g.Sum(r=>r.Numerator), d=g.Sum(r=>r.Denominator);
                var metric=Enum.Parse<FingerprintMetric>(g.Key.Metric);
                return new FingerprintSummary(g.Key.Profile,g.Key.Window,g.Key.Metric,g.Count(),
                    g.Count(r=>r.Denominator>0),n,d,Unit(metric),Value(metric,n,d));
            }).ToArray();

    public static void Write(string directory, MatchResult[] matches)
    {
        var rows=Rows(matches).ToArray();
        var summary=Summarize(rows);
        File.WriteAllText(Path.Combine(directory,"fingerprints.json"),JsonSerializer.Serialize(summary,LabReport.JsonOptions));
        LabReport.Csv(Path.Combine(directory,"fingerprints.csv"),summary);
        LabReport.Csv(Path.Combine(directory,"fingerprint_samples.csv"),rows);
    }
}
