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
        // Windows .NET 8.0.34, GitHub Actions 51686512605. CSV em UTF-8 e LF.
        string expected = name switch
        {
            "linha.dst" => "80A1DCFA44B713ED59168C1C5E4646F983F84F1DE4F87B9CFFBD1D04A91A6D7D",
            "linha.csv" => "C1FEC00FB98B94F66D7F6CE2E5B0735EE67DBEC476A96EF48BBA2FC7A5A93C6A",
            "misto.dst" => "0D7B98A36A494A150280D16AEBC20213FF059D00AC08E0CE290B122FB5A5E759",
            "misto.csv" => "F2760B116F35A17AE84995EBC4AF4F686E0B55EA16CDED0779EC830377A2E536",
            _ => throw new ArgumentException("Amostra desconhecida.", nameof(name))
        };
        Console.WriteLine($"Paridade {name}: {data.Length} bytes SHA256 {hash}");
        if (hash != expected) throw new Exception($"Saída diferente da referência .NET 8 para {name}.");
    }
}
