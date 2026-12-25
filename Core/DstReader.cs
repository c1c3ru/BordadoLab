using System.Globalization;
using System.Text;

namespace BordadoLab.Core;

public enum DstEventKind { Stitch, Jump, ModeJump, ModeToggle, ColorChange, End }
/// <summary>Posições em unidades de 0,1 mm, Y positivo para cima; modo é estado após o registro.</summary>
public sealed record DstEvent(DstEventKind Kind,int X,int Y,int Dx,int Dy,bool SpecialMode,int Raw);
public sealed record DstHeader(string Label,int? DeclaredCount,int? DeclaredColors,int? PositiveX,int? NegativeX,int? PositiveY,int? NegativeY,int? EndX,int? EndY);
public sealed record DstDocument(DstHeader Header,IReadOnlyList<DstEvent> Events,int MinX,int MinY,int MaxX,int MaxY,bool CountDiffers,bool? BoundsMatch)
{
    public bool? EndMatches => Header.EndX is int x&&Header.EndY is int y
        ? Events[^1].X==x&&Events[^1].Y==y : null;
}

/// <summary>Inspeção somente leitura do subconjunto DST. Não interpreta o acionamento do dosador.</summary>
public static class DstReader
{
    public const int MaxRecords=500_000;
    private static readonly (int Byte,int Positive,int Negative,int Weight)[] XBits =
        {(0,0,1,1),(1,0,1,3),(0,2,3,9),(1,2,3,27),(2,2,3,81)};
    private static readonly (int Byte,int Positive,int Negative,int Weight)[] YBits =
        {(0,7,6,1),(1,7,6,3),(0,5,4,9),(1,5,4,27),(2,5,4,81)};

    public static DstDocument Read(Stream stream,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(stream);
        Span<byte> headerBytes=stackalloc byte[512];
        try{stream.ReadExactly(headerBytes);}catch(EndOfStreamException){throw new FormatException("Cabeçalho DST incompleto.");}
        var header=ParseHeader(headerBytes);
        var events=new List<DstEvent>();
        Span<byte> record=stackalloc byte[3];
        bool mode=false;
        int x=0,y=0,minX=0,minY=0,maxX=0,maxY=0;
        for(int i=0;i<MaxRecords;i++){
            cancellationToken.ThrowIfCancellationRequested();
            try{stream.ReadExactly(record);}catch(EndOfStreamException){throw new FormatException("Registro DST incompleto ou sem fim.");}
            cancellationToken.ThrowIfCancellationRequested();
            int raw=record[0]|(record[1]<<8)|(record[2]<<16);
            if(raw==0xf30000){
                events.Add(new(DstEventKind.End,x,y,0,0,mode,raw));
                int suffix=stream.ReadByte();
                if(suffix==0x1a)suffix=stream.ReadByte();
                if(suffix!=-1)throw new FormatException("Dados inesperados após fim DST.");
                bool differs=header.DeclaredCount is int st&&st!=events.Count&&st!=events.Count-1;
                bool? bounds=header.PositiveX is int px&&header.NegativeX is int nx&&
                    header.PositiveY is int py&&header.NegativeY is int ny
                    ? maxX==px&&-minX==nx&&maxY==py&&-minY==ny : null;
                cancellationToken.ThrowIfCancellationRequested();
                return new(header,events.AsReadOnly(),minX,minY,maxX,maxY,differs,bounds);
            }
            if((record[2]&3)!=3||(record[2]&0xf3)==0xf3)
                throw new FormatException($"Registro DST inválido na posição {i+1}.");
            int dx=DecodeAxis(record,XBits),dy=DecodeAxis(record,YBits);
            var kind=(record[2]&0xc3) switch {
                0x03=>DstEventKind.Stitch,
                0x83=>mode?DstEventKind.ModeJump:DstEventKind.Jump,
                0x43=>DstEventKind.ModeToggle,
                _=>DstEventKind.ColorChange
            };
            if(kind==DstEventKind.ModeToggle)mode=!mode;
            x+=dx;y+=dy;
            minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);
            events.Add(new(kind,x,y,dx,dy,mode,raw));
        }
        throw new FormatException("Limite de registros DST excedido ou fim ausente.");
    }

    private static DstHeader ParseHeader(ReadOnlySpan<byte> bytes)
    {
        int end=bytes.IndexOf((byte)0x1a);
        if(end<0||!bytes[..end].StartsWith("LA:"u8))throw new FormatException("Cabeçalho DST não reconhecido.");
        foreach(byte b in bytes[..end])
            if(b!=13&&b!=10&&(b<32||b>126))throw new FormatException("Cabeçalho DST não ASCII.");
        var fields=new Dictionary<string,string>(StringComparer.Ordinal);
        foreach(string line in Encoding.ASCII.GetString(bytes[..end]).Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
            if(line.Length<3||line[2]!=':')throw new FormatException("Linha de cabeçalho DST inválida.");
            if(!fields.TryAdd(line[..2],line[3..].Trim())&&line[..2] is "LA" or "ST" or "CO" or "+X" or "-X" or "+Y" or "-Y" or "AX" or "AY")
                throw new FormatException("Campo DST duplicado: "+line[..2]);
        }
        int? Number(string key,bool signed=false){
            if(!fields.TryGetValue(key,out string? text))return null;
            if(text.Length>0&&text[0] is '+' or '-')text=text[0]+text[1..].TrimStart();
            if(!int.TryParse(text,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int value)||
               (!signed&&value<0)||value is < -9_999_999 or > 9_999_999)
                throw new FormatException("Campo DST inválido: "+key);
            return value;
        }
        return new(fields["LA"],Number("ST"),Number("CO"),Number("+X"),Number("-X"),
            Number("+Y"),Number("-Y"),Number("AX",true),Number("AY",true));
    }
    private static int DecodeAxis(ReadOnlySpan<byte> bytes,(int Byte,int Positive,int Negative,int Weight)[] bits)
    {
        int total=0;
        foreach(var (index,positive,negative,weight) in bits){
            int p=(bytes[index]>>positive)&1,n=(bytes[index]>>negative)&1;
            if(p==1&&n==1)throw new FormatException("Bits opostos no mesmo peso de deslocamento DST.");
            total+=(p-n)*weight;
        }
        return total;
    }
}
