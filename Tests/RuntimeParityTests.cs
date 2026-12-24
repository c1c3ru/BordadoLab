using System.Security.Cryptography;
using System.Text;
using BordadoLab.Core;

internal static class RuntimeParityTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Paridade de CSV e DST com linha e adornos", CompareOutputs)
    };

    private static void CompareOutputs()
    {
        Console.WriteLine($"Runtime: {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
        var art = new PltImporter().Read(new StringReader("IN;PU0,0;PD280,0,280,120,0,120,0,0;PU;"));
        foreach (bool mixed in new[] { false, true })
        {
            var plan = MaterialPlan.Create(art, new(true, mixed, mixed, .5, 2, 2, 2, .6, mixed));
            using var csv = new StringWriter { NewLine = "\n" };
            plan.WriteCsv(csv);
            var dst = mixed
                ? DstExport.EncodeDecorations(plan, new(1, AnchorSide.North), new(2, AnchorSide.West))
                : DstExport.Encode(plan.Runs!);
            var decoded = DstReader.Read(new MemoryStream(dst));
            if (decoded.CountDiffers || decoded.EndMatches != true || decoded.BoundsMatch != true)
                throw new Exception("Divergência no cabeçalho DST.");
            string tag = mixed ? "misto" : "linha";
            Check(tag + ".dst", dst);
            Check(tag + ".csv", Encoding.UTF8.GetBytes(csv.ToString()));
        }
    }

    private static void Check(string name, byte[] data)
    {
        if (data.Length == 0) throw new Exception("Saída vazia.");
        string hash = Convert.ToHexString(SHA256.HashData(data));
        Console.WriteLine($"Paridade {name}: {data.Length} bytes SHA256 {hash}");
    }
}
