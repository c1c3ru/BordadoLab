using BordadoLab.Core;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

if(args.Length!=1||args[0] is not ("small" or "typical" or "near-limit")){
    Console.Error.WriteLine("Use small, typical ou near-limit.");return 2;
}
double side=args[0] switch {"small"=>30,"typical"=>120,_=>350};
Drawing drawing=new(new[]{new Contour("synthetic",new Pt[]{new(0,0),new(side,0),new(side,side),new(0,side)},true)});
var watch=Stopwatch.StartNew();
var plan=MaterialPlan.Create(drawing,new(true,true,true,.5,.5,1,1,.1));
var coverage=CoverageAnalyzer.Analyze(drawing,plan);
watch.Stop();long elapsed=watch.ElapsedMilliseconds;
using var writer=new StringWriter();
plan.WriteCsv(writer);
using var process=Process.GetCurrentProcess();
Console.WriteLine($"{args[0]}: {side} mm; runs={plan.Runs!.Count}; stitches={plan.Runs.Sum(r=>r.Points.Count)}; sequins={plan.Sequins!.Centers.Count}; beads={plan.Beads!.Centers.Count}; coverageWarnings={coverage.HasWarnings}; plan+coverage_ms={elapsed}; peak_working_set_bytes={process.PeakWorkingSet64}; csv_sha256={Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(writer.ToString()))).ToLowerInvariant()}");
return 0;
