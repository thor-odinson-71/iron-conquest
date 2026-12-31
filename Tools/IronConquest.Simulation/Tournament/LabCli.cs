using System.Diagnostics;
using System.Globalization;

namespace IronConquest.SimulationLab;

internal static class LabCli
{
    public static int Run(string[] args)
    {
        try
        {
            if (args[0] == "--help" || args.Contains("--help")) { Help(); return 0; }
            if (args[0] == "self-test") { LabSelfTest.Run(); return 0; }
            var options = Parse(args.Skip(1).ToArray());
            if (Directory.Exists(options.Output) || File.Exists(options.Output))
                throw new IOException("Output path already exists: " + options.Output);
            var registry = new StrategyRegistry();
            var template = options.ScenarioFile == null ? LabScenarios.BuiltIn(options.Scenario, options.Map)
                : LabScenarios.FromFile(options.ScenarioFile);
            using var cancel = new CancellationTokenSource();
            ConsoleCancelEventHandler handler = (_,e) => { e.Cancel = true; cancel.Cancel(); };
            Console.CancelKeyPress += handler;
            try
            {
                Console.WriteLine($"RS-02.5d | {template.Name} | requested={options.Games}; scheduled={options.ActualGames}; workers={options.Workers}; seed={options.Seed}");
                Console.WriteLine("Complete seed blocks: same physical setup, rotating entrants. Turn cap counts individual player turns.");
                var clock = Stopwatch.StartNew();
                var last = TimeSpan.Zero;
                var results = TournamentRunner.Run(options,template,registry,(done,total)=>{
                    if (done == total || clock.Elapsed - last >= TimeSpan.FromSeconds(1))
                    {
                        last = clock.Elapsed;
                        Console.WriteLine(FormattableString.Invariant($"Progress {done}/{total} ({100.0*done/total:F1}%) | elapsed {clock.Elapsed:hh\\:mm\\:ss}"));
                    }
                }, cancel.Token);
                LabReport.Write(options.Output,options,template,results);
                Console.WriteLine($"Finished: {results.Length} matches; draws={results.Count(m=>m.WinnerSeat==null)}; invariant checks={results.Sum(m=>m.CheckedCommands)} commands");
                foreach (var r in LabReport.Summarize(results).Where(r=>r.Group=="profile" || r.Group=="start-order"))
                    Console.WriteLine(FormattableString.Invariant($"{r.Group} {r.Key}: wins={r.Wins}/{r.Appearances} ({r.WinPercent:F1}%), conquests/turn={r.ConquestsPerOwnTurn:F2}, losses/conquest={r.LossesPerConquest:F2}"));
                Console.WriteLine("Fingerprints: all turns and first 5 own turns, including raw denominators.");
                Console.WriteLine("Reports: " + Path.GetFullPath(options.Output));
                return 0;
            }
            finally { Console.CancelKeyPress -= handler; }
        }
        catch (OperationCanceledException) { Console.Error.WriteLine("Cancelled. No partial tournament report was written."); return 130; }
        catch (Exception ex) { Console.Error.WriteLine(ex.ToString()); return 2; }
    }

    internal static TournamentOptions Parse(string[] args)
    {
        var allowed = new HashSet<string> { "--games","--seed","--max-turns","--workers","--profiles",
            "--scenario","--map","--scenario-file","--output" };
        var values = new Dictionary<string,string>();
        for (int i=0;i<args.Length;i+=2)
        {
            if (i+1>=args.Length || !allowed.Contains(args[i]) || !values.TryAdd(args[i],args[i+1]))
                throw new ArgumentException("Invalid or repeated option: " + args[i]);
        }
        int Int(string k,int fallback) => values.TryGetValue(k,out var v)
            ? int.Parse(v, CultureInfo.InvariantCulture) : fallback;
        var profiles = values.GetValueOrDefault("--profiles","normal,hard,hard").Split(',')
            .Select(p=>p.Trim().ToLowerInvariant()).ToArray();
        if (profiles.Length < 2 || profiles.Length > 6) throw new ArgumentException("Choose 2–6 profiles.");
        if (values.ContainsKey("--scenario") && values.ContainsKey("--scenario-file"))
            throw new ArgumentException("Choose --scenario OR --scenario-file.");
        if (values.ContainsKey("--scenario-file") && values.ContainsKey("--map"))
            throw new ArgumentException("Custom scenarios include their own map.");
        int games = Int("--games",100), maxTurns = Int("--max-turns",200), workers = Int("--workers",Math.Max(1,Environment.ProcessorCount-1));
        if (games < 1 || games > 100000 || maxTurns < 1 || workers < 1)
            throw new ArgumentException("Games: 1–100000; max-turns/workers: positive.");
        string output = values.GetValueOrDefault("--output",Path.Combine("SimulationResults",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)));
        return new(games,Int("--seed",42),maxTurns,workers,profiles,
            values.GetValueOrDefault("--scenario","world").ToLowerInvariant(),values.GetValueOrDefault("--map","Assets/data/territories.json"),
            values.GetValueOrDefault("--scenario-file"),output);
    }

    private static void Help() => Console.WriteLine("""
        RS-02.5d
        dotnet run --project Tools/IronConquest.Simulation -- tournament [options]
          --games 100             Minimum games, rounded up to a full seat block
          --seed 42               First block seed
          --max-turns 200         Individual player turns per match
          --workers 4             Parallel matches
          --profiles napoleon,genghis,hannibal,fabius,alexander,caesar
          Characters use hard by default; append -normal for normal difficulty.
          Bare IDs = measured reference; append -balanced or -adaptive for new variants.
          --scenario world|breakthrough|defense|mission (the latter three require 2 players)
          --scenario-file path.json (instead of --scenario and --map)
          --map Assets/data/territories.json
          --output new-directory
        dotnet run --project Tools/IronConquest.Simulation -- self-test
        Legacy positional single-match invocation still works.
        """);
}
