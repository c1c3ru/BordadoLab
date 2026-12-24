using BordadoLab.Core;
using System.Text;

internal static class DstReaderTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Leitor DST: cabeçalho, sinais e extremos", Coordinates),
        ("Leitor DST: preserva modos, saltos zero, cor e fim", ModeEvents),
        ("Leitor DST: divergência de ST não descarta registros", CountDifference),
        ("Leitor DST: recusa arquivo truncado ou sem fim", Truncated),
        ("Leitor DST: recusa bits conflitantes e sufixo inválido", InvalidRecords),
        ("Leitor DST: recusa cabeçalho inválido", InvalidHeader),
        ("Leitor DST: limita quantidade de registros", RecordLimit)
    };
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static void Reject(Action action){try{action();}catch(FormatException){return;}throw new Exception("Entrada inválida aceita.");}
    private static byte[] FileBytes(byte[] body,string header="LA:SYNTHETIC\rST:      2\rCO:  0\r")
    {
        var bytes=new byte[512+body.Length];Array.Fill(bytes,(byte)' ',0,512);
        int n=Encoding.ASCII.GetBytes(header,bytes);bytes[n]=0x1a;body.CopyTo(bytes,512);return bytes;
    }
    private static DstDocument Read(byte[] body,string header="LA:SYNTHETIC\rST:      2\rCO:  0\r") =>
        DstReader.Read(new MemoryStream(FileBytes(body,header)));
    private static void Coordinates(){
        var d=Read(new byte[]{0xa5,0xa5,0x27,0x5a,0x5a,0x1b,0,0,0xf3,0x1a},
            "LA:SYNTHETIC\rST:      2\rCO:  0\r+X:  121\r-X:    0\r+Y:  121\r-Y:    0\rAX:+    0\rAY:+    0\r");
        Check(d.Header.Label=="SYNTHETIC"&&d.Header.DeclaredCount==2,"cabeçalho");
        Check(d.Events[0].X==121&&d.Events[0].Y==121&&d.Events[1].X==0&&d.Events[1].Y==0,"sinais");
        Check(d.MinX==0&&d.MinY==0&&d.MaxX==121&&d.MaxY==121&&d.BoundsMatch==true,"extremos");
        Check(!d.CountDiffers,"ST sem terminador deve ser aceito");
    }
    private static void ModeEvents(){
        var d=Read(new byte[]{0,0,0x43,0,0,0x83,1,0,0x83,0,0,0x43,2,0,0x83,0,0,0xc3,0,0,0xf3});
        Check(d.Events.Select(e=>e.Kind).SequenceEqual(new[]{DstEventKind.ModeToggle,DstEventKind.ModeJump,
            DstEventKind.ModeJump,DstEventKind.ModeToggle,DstEventKind.Jump,DstEventKind.ColorChange,DstEventKind.End}),"ordem dos registros");
        Check(d.Events[1].Dx==0&&d.Events[1].Dy==0&&d.Events[2].X==1&&d.Events[4].X==0,"saltos");
        Check(d.Events[0].SpecialMode&&!d.Events[3].SpecialMode&&d.Events[^1].Raw==0xf30000,"modo/fim");
    }
    private static void CountDifference(){
        var d=Read(new byte[]{0,0,3,0,0,3,0,0,0xf3},"LA:SYNTHETIC\rST:      9\r");
        Check(d.Events.Count==3&&d.CountDiffers,"registros truncados pelo ST");
        Check(d.BoundsMatch==null,"limite ausente não é comprovado");
    }
    private static void Truncated(){
        Reject(()=>DstReader.Read(new MemoryStream(new byte[511])));
        Reject(()=>Read(new byte[]{0,0,3}));
        Reject(()=>Read(new byte[]{0,0,3,0,0}));
    }
    private static void InvalidRecords(){
        Reject(()=>Read(new byte[]{3,0,3,0,0,0xf3}));
        Reject(()=>Read(new byte[]{0,0,0,0,0,0xf3}));
        Reject(()=>Read(new byte[]{0,0,0xf3,0x1a,0}));
    }
    private static void InvalidHeader(){
        Reject(()=>Read(new byte[]{0,0,0xf3},"ST:      2\r"));
        Reject(()=>Read(new byte[]{0,0,0xf3},"LA:SYNTHETIC\rST:abc\r"));
        Reject(()=>Read(new byte[]{0,0,0xf3},"LA:SYNTHETIC\rST:1 2\r"));
        Reject(()=>Read(new byte[]{0,0,0xf3},"LA:SYNTHETIC\rST:1\rST:2\r"));
    }
    private static void RecordLimit(){
        var body=new byte[(DstReader.MaxRecords+1)*3];
        for(int i=2;i<body.Length;i+=3)body[i]=3;
        body[^1]=0xf3;
        Reject(()=>Read(body));
    }
}
