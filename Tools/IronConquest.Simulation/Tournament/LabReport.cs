using IronConquest.Core.Strategy;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IronConquest.SimulationLab;

internal sealed record SummaryRow(string Group, string Key, int Appearances, int Wins, int Draws, int Defeats,
    double WinPercent, double AvgMatchTurns, double AvgOwnTurns, double AvgFinalTerritories, double AvgConquests,
    double ConquestsPerOwnTurn, double LossesPerConquest, double EnemyLossesPerLoss, double ConquestsPer100AttackRolls,
    double CardsPerTurn, double CardsTradedPerTurn, int MissionWins, double ContinentControlTurnPercent,
    double AvgContinentsAtTurnEnd, double AvgLargestStackPercent, long StrategyCalls);

internal static class LabReport
{
    internal static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    public static SummaryRow[] Summarize(MatchResult[] matches)
    {
        var all = matches.SelectMany(m => m.Players.Select(p => (Match: m, Player: p))).ToArray();
        var rows = new List<SummaryRow>();
        void Add(string group, Func<PlayerResult,string> key)
        {
            foreach (var g in all.GroupBy(x => key(x.Player)).OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                var a = g.ToArray();
                var p = a.Select(x=>x.Player).ToArray();
                int wins = p.Count(x=>x.Won);
                double Ratio(long numerator,long denominator) => denominator == 0 ? 0 : (double)numerator/denominator;
                long turns = p.Sum(x=>(long)x.Turns), conquests = p.Sum(x=>(long)x.Conquests),
                    losses = p.Sum(x=>(long)x.Losses), samples = p.Sum(x=>(long)x.TurnSamples);
                rows.Add(new(group, g.Key, p.Length, wins, a.Count(x=>x.Match.WinnerSeat == null), p.Count(x=>x.Defeated),
                    100.0*wins/p.Length, a.Average(x=>x.Match.Turns), p.Average(x=>x.Turns),
                    p.Average(x=>x.Territories), p.Average(x=>x.Conquests), Ratio(conquests,turns),
                    Ratio(losses,conquests), Ratio(p.Sum(x=>(long)x.EnemyLosses),losses),
                    100*Ratio(conquests,p.Sum(x=>(long)x.AttackRolls)), Ratio(p.Sum(x=>(long)x.CardsEarned),turns),
                    Ratio(p.Sum(x=>(long)x.CardsTraded),turns), p.Count(x=>x.MissionCompleted),
                    100*Ratio(p.Sum(x=>(long)x.ContinentSamples), samples),
                    Ratio(p.Sum(x=>x.ContinentTotal),samples), Ratio(p.Sum(x=>x.LargestStackBasisPoints),samples)/100,
                    p.Sum(x=>x.StrategyCalls)));
            }
        }
        Add("profile", p=>p.Profile);
        Add("entrant", p=>p.Entrant.ToString(CultureInfo.InvariantCulture));
        Add("physical-seat", p=>p.Seat);
        Add("start-order", p=>p.StartOrder.ToString(CultureInfo.InvariantCulture));
        Add("profile/start-order", p=>$"{p.Profile}/{p.StartOrder}");
        return rows.ToArray();
    }

    public static string DeterministicJson(MatchResult[] results) => JsonSerializer.Serialize(results, JsonOptions);

    public static void Write(string directory, TournamentOptions options, ScenarioTemplate template, MatchResult[] matches)
    {
        if (Directory.Exists(directory) || File.Exists(directory))
            throw new IOException("Output path already exists. Choose a new directory: " + directory);
        Directory.CreateDirectory(directory);
        var summary = Summarize(matches);
        File.WriteAllText(Path.Combine(directory,"manifest.json"), JsonSerializer.Serialize(new {
            version = "RS-02.5d", options, actualGames = matches.Length,
            personalitySettings = options.Profiles.Distinct().Select(id =>
            {
                string normalized = id.ToLowerInvariant();
                string core = normalized.EndsWith("-normal", StringComparison.Ordinal) ? normalized[..^7] : normalized;
                var variant = core.EndsWith("-adaptive", StringComparison.Ordinal) ? PersonalityVariant.Adaptive
                    : core.EndsWith("-balanced", StringComparison.Ordinal) ? PersonalityVariant.Balanced : PersonalityVariant.Reference;
                string characterId = variant == PersonalityVariant.Adaptive ? core[..^9]
                    : variant == PersonalityVariant.Balanced ? core[..^9] : core;
                var profile = PersonalityCatalog.All.FirstOrDefault(p => p.Id == characterId);
                return new
                {
                    profile = id, difficulty = normalized == "normal" || normalized.EndsWith("-normal", StringComparison.Ordinal) ? "normal" : "hard",
                    traits = profile, variant = variant.ToString(),
                    behavior = PersonalityBehavior.For(profile, variant)
                };
            }),
            fingerprintSchema = "1; all + first5 own turns; missing denominator = null; raw pooled counts",
            variationSeed = "Match seed + public board/actor/action hash; independent of combat RNG.",
            scenario = template, semantics = "Complete cyclic seat blocks; equal seed and physical setup within a block. Timings are separate."
        }, JsonOptions));
        File.WriteAllText(Path.Combine(directory,"matches.json"), DeterministicJson(matches));
        File.WriteAllText(Path.Combine(directory,"summary.json"), JsonSerializer.Serialize(summary,JsonOptions));
        Csv(Path.Combine(directory,"summary.csv"), summary);
        Csv(Path.Combine(directory,"matches.csv"), matches.Select(m=>new {
            m.Game,m.Block,m.Rotation,m.Seed,m.Turns,m.End,m.WinnerSeat,m.WinnerEntrant,m.CheckedCommands,m.InitialBoard,m.FinalBoard }));
        Csv(Path.Combine(directory,"players.csv"), matches.SelectMany(m=>m.Players.Select(p=>new {
            m.Game,m.Block,m.Rotation,m.Seed,m.End,p.Entrant,p.Profile,p.Seat,p.StartOrder,p.InitialTerritories,p.Won,p.MissionCompleted,p.Defeated,
            p.Turns,p.Territories,p.Armies,p.Conquests,p.CardsEarned,p.CardsTraded,p.AttackRolls,p.Losses,p.EnemyLosses,
            p.TurnSamples,p.ContinentSamples,p.ContinentTotal,p.LargestStackBasisPoints,p.StrategyCalls })));
        FingerprintReport.Write(directory,matches);
        Csv(Path.Combine(directory,"timings.csv"), matches.SelectMany(m=>m.Players.Select(p=>new {
            m.Game,p.Entrant,p.Profile,p.Seat,p.StrategyCalls,p.StrategyMilliseconds,
            AverageCallMilliseconds=p.StrategyCalls==0?0:p.StrategyMilliseconds/p.StrategyCalls,m.WallMilliseconds })));
    }

    internal static void Csv<T>(string path, IEnumerable<T> rows)
    {
        PropertyInfo[] columns = typeof(T).GetProperties().Where(p => p.GetCustomAttribute<JsonIgnoreAttribute>() == null).ToArray();
        using var writer = new StreamWriter(path, false, new UTF8Encoding(true));
        writer.WriteLine(string.Join(";",columns.Select(p=>p.Name)));
        foreach (var row in rows)
            writer.WriteLine(string.Join(";",columns.Select(p=>Cell(p.GetValue(row)))));
    }

    private static string Cell(object value)
    {
        if (value == null) return "";
        if (value is string s)
        {
            if (s.Length > 0 && "=+-@\t\r".Contains(s[0])) s = "'" + s;
            return "\"" + s.Replace("\"","\"\"") + "\"";
        }
        return value is IFormattable f ? f.ToString(null,CultureInfo.InvariantCulture) : value.ToString();
    }
}
