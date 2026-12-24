using BordadoLab.Core;
using System.Text;

internal static class DstExportTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("DST: bytes de pontos e cabeçalho conhecidos", KnownBytes),
        ("DST: salto entre trajetos preserva vazios", Gap),
        ("DST: salto longo subdividido sem costura", LongJump),
        ("DST: quantização e sinais consistentes", Quantization),
        ("DST: recusa plano vazio, degenerado ou inválido", Invalid),
        ("DST: recusa ponto longo e limite de coordenadas", Limits),
        ("DST: Tatami de exemplo produz arquivo determinístico", Sample)
    };
    internal static void WriteFixture(string path)
    {
        File.WriteAllBytes(path, Encode(
            Run(new Pt(-2,3),new Pt(1,3),new Pt(1,1)),
            Run(new Pt(30,-12),new Pt(32,-12),new Pt(32,-10))));
    }
    private static TatamiRun Run(params Pt[] points) => new(points);
    private static byte[] Encode(params TatamiRun[] runs) => DstExport.Encode(runs);
    private static void Check(bool ok, string message)
    { if (!ok) throw new Exception(message); }
    private static void Reject(Action action)
    { try { action(); } catch (ArgumentException) { return; } catch (InvalidOperationException) { return; } throw new Exception("Plano inválido aceito"); }
    private static byte[][] Body(byte[] dst) => dst.Skip(512).Chunk(3).ToArray();
    private static void KnownBytes()
    {
        var bytes = Encode(Run(new Pt(0,0),new Pt(.1,.1),new Pt(0,0)));
        var header = Encoding.ASCII.GetString(bytes,0,512);
        Check(header.Contains("LA:BORDADOLAB") && header.Contains("ST:      3\r") && header.Contains("CO:  0\r"),"cabeçalho");
        Check(header.Contains("+X:    1\r-X:    0\r+Y:    1\r-Y:    0\r"),"limites");
        Check(Array.IndexOf(bytes,(byte)0x1a,0,512)>0,"terminador do cabeçalho");
        Check(bytes.Skip(512).SequenceEqual(new byte[]{0,0,3,0x81,0,3,0x42,0,3,0,0,0xf3}),"codificação conhecida");
    }
    private static void Gap()
    {
        var bytes=Encode(Run(new Pt(0,0),new Pt(1,0)),Run(new Pt(5,0),new Pt(6,0)));
        Check(Body(bytes).Select(x=>x[2]&0xc3).SequenceEqual(new[]{3,3,0x83,3,3,0xc3}),"movimento entre trajetos não é salto");
    }
    private static void LongJump()
    {
        var dst=Encode(Run(new Pt(100,-50),new Pt(101,-50)));
        var records=Body(dst);
        Check(records.Length==12,"salto de mil unidades requer nove registros mais dois pontos e fim");
        Check(records.Take(9).All(r=>(r[2]&0xc3)==0x83),"costura durante salto");
        Check((records[9][2]&0xc3)==3 && (records[10][2]&0xc3)==3,"pontos ausentes");
    }
    private static void Quantization()
    {
        var dst=Encode(Run(new Pt(-.15,.15),new Pt(-.14,.14),new Pt(-.11,.11)));
        var h=Encoding.ASCII.GetString(dst,0,512);
        Check(h.Contains("-X:    2\r")&&h.Contains("+Y:    2\r"),"arredondamento/sinal");
        Check(Body(dst).Length==4,"duplicata quantizada foi emitida");
    }
    private static void Invalid()
    {
        Reject(()=>Encode());
        Reject(()=>Encode(Run(new Pt(0,0))));
        Reject(()=>Encode(Run(new Pt(0,0),new Pt(.01,.01))));
        Reject(()=>Encode(Run(new Pt(0,0),new Pt(double.NaN,1))));
        Reject(()=>Encode(Run(new Pt(0,0),new Pt(1,double.PositiveInfinity))));
    }
    private static void Limits()
    {
        Reject(()=>Encode(Run(new Pt(0,0),new Pt(12.2,0))));
        Reject(()=>Encode(Run(new Pt(10000,0),new Pt(10001,0))));
    }
    private static void Sample()
    {
        var d=new PltImporter().Read(new StringReader("IN;PU0,0;PD400,0,400,400,0,400,0,0;PU;"));
        var runs=FillPlanner.Tatami(d,1,2);
        var a=DstExport.Encode(runs);
        Check(a.SequenceEqual(DstExport.Encode(runs)),"arquivo não determinístico");
        Check(a.Length>512 && (a.Length-512)%3==0 && a[^1]==0xf3,"estrutura inválida");
        Check(Body(a).Count(r=>(r[2]&0xc3)==0x83)==10,"saltos esperados entre dez linhas");
    }
}
