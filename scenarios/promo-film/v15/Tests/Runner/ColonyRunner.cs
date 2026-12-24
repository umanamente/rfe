using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using static RimFactory.MachineTests.RunRequest;

namespace RimFactory.MachineTests;

/// <summary>Builds the demonstration colony or the belt field in a private game and stores pictures or timings.</summary>
internal sealed class ColonyRunner(string root,string folder,Options options)
{
    internal async Task<int> Run(string zip)
    {
        var takes = options.Shots.Count > 0 ? options.Shots.ToArray() : PromoPlan.Takes;
        if (options.Promo && takes.Except(PromoPlan.Takes).Any()) throw new ArgumentException("Unknown promotional take.");
        var shots = options.Promo ? [] : JsonSerializer.Deserialize<ColonyShot[]>(File.ReadAllText(Path.Combine(root,"Tests/Projects/Integration/Colony.json")));
        if (!options.Promo) ColonyShot.Validate(shots);
        if (!options.Promo && options.Shots.Except(shots.Select(s => s.Id)).Any()) throw new ArgumentException("Unknown colony shot.");
        if (!options.Promo && options.Shots.Count > 0) shots = shots.Where(s => options.Shots.Contains(s.Id)).ToArray();

        if (options.Belts) shots = [];

        var fixture = new Fixture(root,folder,options,"colony");
        var request = fixture.Prepare() with { Profile = Path.Combine(folder,"colony"), Issues = [0] };
        // The toxalope comes from Biotech. RimFridge adds the refrigerated storage unit.
        if (options.Promo) request = request with { Active = [Mods[0],Mods[1],"ludeon.rimworld.biotech",..Mods[2..^2],"rimfridge.kv.rw",..Mods[^2..]] };
        if (zip != null && Hash(options.Package) != zip) throw new InvalidDataException("Package changed while staging.");
        var files = fixture.Manifest();
        Write(Path.Combine(folder,"manifest.json"),files);
        Fixture.CreateProfile(request,request.Active);
        Write(Path.Combine(request.Profile,"shots.json"),shots);
        if (options.Promo) Write(Path.Combine(request.Profile,"takes.json"),takes);
        string prefs = Path.Combine(request.Profile,"Config/Prefs.xml");
        var doc = XDocument.Load(prefs);
        doc.Root.Element("devMode").Value = "false";
        doc.Root.Add(new XElement("langFolderName","English"),new XElement("screenWidth",ColonyShot.Width),
            new XElement("screenHeight",ColonyShot.Height),new XElement("windowedSizeLogical",false),
            new XElement("scaleRelativeToSystem",true),new XElement("ignoreSystemScaling",true),
            new XElement("uiScale",1),new XElement("adaptiveTrainingEnabled",false),new XElement("textureCompression",false));
        doc.Save(prefs);

        var info = Program.GameStart(fixture,request);
        info.ArgumentList.Remove("-headless");
        info.ArgumentList.Add("-rfe-film-map");
        info.ArgumentList.Add("-rfe-colony");
        if (options.Belts) info.ArgumentList.Add("-rfe-belts");
        if (options.Promo) info.ArgumentList.Add("-rfe-promo");
        Console.WriteLine($"Game {request.Version}, Evolved {request.DllSha256}");
        var run = await Program.Execute(info,folder,"game",options.Timeout);

        var problems = new List<string>();
        ColonyResult result = null;
        BeltResult belts = null;
        if (run.Code != 0) problems.Add("Game exit " + run.Code);
        problems.AddRange(new[] { "game.stdout.txt","game.stderr.txt" }.SelectMany(f => File.ReadLines(Path.Combine(folder,f)))
            .Where(Verdict.IsGameError).Where(l => !l.EndsWith(@"\EOSOverlayVkLayer-Win64.json",StringComparison.OrdinalIgnoreCase)).Distinct().Take(12));
        try
        {
            if (options.Belts)
            {
                belts = JsonSerializer.Deserialize<BeltResult>(File.ReadAllText(Path.Combine(request.Profile,"belts.json")));
                if (belts.Build == null) throw new InvalidDataException(belts.Error ?? "The game reported no build.");
            }
            result = JsonSerializer.Deserialize<ColonyResult>(File.ReadAllText(Path.Combine(request.Profile,"colony.json")));
            var build = belts?.Build ?? result.Build;
            if (result.Error != null || build == null) throw new InvalidDataException(result.Error ?? "The game reported no build.");
            request.Verify(build);
            if (build.Pid != run.Pid) throw new InvalidDataException("Wrong process.");
            if (belts != null) belts.Verify();
            else if (options.Promo) PromoPlan.Verify(result,takes);
            else result.Verify(shots);
            var whole = new Shot("frame",0,0,0,0,ColonyShot.Width,ColonyShot.Height);
            foreach (var frame in result.Frames.Where(f => f.Number == 0))
                FrameCheck.Inspect(File.ReadAllBytes(Path.Combine(request.Profile,frame.File)),result.Width,result.Height,whole);
        }
        catch (Exception e) { problems.Add(e.Message); }
        var final = fixture.Manifest();
        if (files.Count != final.Count || files.Any(f => final.GetValueOrDefault(f.Key) != f.Value)) problems.Add("Staged mod changed during the run.");

        string status = problems.Count == 0 ? "PASS" : "FAIL";
        var md = new StringBuilder($"# {(options.Belts ? "Belt field" : options.Promo ? "Promotional film" : "Demonstration colony")} — {status}\n\nGame {request.Version} · Evolved `{request.DllSha256}`\n\n");
        foreach (var check in result?.Checks ?? []) md.AppendLine($"- {(check.Passed ? "PASS" : "**FAIL**")} {check.Detail}");
        md.AppendLine();
        foreach (var shot in shots) md.AppendLine($"- [{shot.Id}](colony/{shot.File(0)})" + (shot.Frames > 0 ? $", {shot.Frames} frames" : ""));
        if (options.Promo) foreach (var take in result?.Frames.GroupBy(f => f.Shot) ?? []) md.AppendLine($"- {take.Key}, {take.Count()} frames");
        if (belts != null) Describe(belts,md);
        foreach (string problem in problems) md.AppendLine("\n**FAIL** " + problem);
        File.WriteAllText(Path.Combine(folder,"summary.md"),md.ToString());
        Console.WriteLine($"{(options.Belts ? "Belts" : options.Promo ? "Promo" : "Colony")} {status}\n" + string.Join("\n",problems));
        return problems.Count == 0 ? 0 : 1;
    }

    private void Describe(BeltResult belts,StringBuilder md)
    {
        foreach (var (key,value) in belts.Conditions) md.AppendLine($"- {key}: {value}");
        md.AppendLine("\nMicroseconds. Median, 95th and 99th percentile of all passes. The range shows the medians of single passes.\n");
        md.AppendLine("| Belts | State | Tick | Tick range | Frame | Frame range | Bytes per frame | Cells moved |\n|---|---|---|---|---|---|---|---|");
        var csv = new StringBuilder("belts,state,pass,frame,tick_us,frame_us\n");
        foreach (var group in belts.Samples.GroupBy(s => (s.Belts,s.State)).OrderBy(g => g.Key.Belts))
        {
            string Row(Func<BeltSample,double[]> pick)
            {
                var all = group.SelectMany(pick).ToArray();
                var medians = group.Select(s => BeltResult.Percentile(pick(s),.5)).ToArray();
                return FormattableString.Invariant($"{BeltResult.Percentile(all,.5):F0} / {BeltResult.Percentile(all,.95):F0} / {BeltResult.Percentile(all,.99):F0} | {medians.Min():F0} to {medians.Max():F0}");
            }
            md.AppendLine($"| {group.Key.Belts} | {group.Key.State} | {Row(s => s.Tick)} | {Row(s => s.Frame)} | " +
                $"{group.Average(s => (double)s.Bytes / BeltResult.Frames):F0} | {string.Join(", ",group.Select(s => s.Cells))} |");
            foreach (var s in group)
                for (int i = 0; i < s.Tick.Length; i++) csv.AppendLine(FormattableString.Invariant($"{s.Belts},{s.State},{s.Pass},{i},{s.Tick[i]:F1},{s.Frame[i]:F1}"));
        }
        File.WriteAllText(Path.Combine(folder,"belts.csv"),csv.ToString());
    }
}
