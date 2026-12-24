using System.Text;

namespace BordadoLab.Core;

/// <summary>DST convencional, experimental, somente planos de linha.</summary>
public static class DstExport
{
    private const int MaxCoordinate=99_999, MaxDelta=121, MaxRecords=500_000;
    private readonly record struct GridPoint(int X,int Y);
    private static readonly (int Byte,int Positive,int Negative)[] XBits =
        {(0,0,1),(1,0,1),(0,2,3),(1,2,3),(2,2,3)};
    private static readonly (int Byte,int Positive,int Negative)[] YBits =
        {(0,7,6),(1,7,6),(0,5,4),(1,5,4),(2,5,4)};

    public static byte[] Encode(IReadOnlyList<TatamiRun> runs)
    {
        ArgumentNullException.ThrowIfNull(runs);
        if(runs.Count==0||runs.Count>MaxRecords)
            throw new ArgumentException("Informe um plano de linha não vazio e dentro do limite.",nameof(runs));
        var body=new List<byte>();
        var current=new GridPoint(0,0);
        int minX=0,maxX=0,minY=0,maxY=0,inputPoints=0;

        void Move(GridPoint target,bool jump)
        {
            int dx=target.X-current.X,dy=target.Y-current.Y;
            if(Math.Abs(dx)>MaxDelta||Math.Abs(dy)>MaxDelta)
                throw new ArgumentException("Ponto excede deslocamento DST de 12,1 mm por eixo.");
            if(body.Count/3>=MaxRecords-1)throw new InvalidOperationException("Limite de registros DST excedido.");
            Span<byte> record=stackalloc byte[3];
            record.Clear(); record[2]=jump?(byte)0x83:(byte)0x03;
            WriteAxis(dx,XBits,record);WriteAxis(dy,YBits,record);
            body.Add(record[0]);body.Add(record[1]);body.Add(record[2]);
            current=target;
            minX=Math.Min(minX,target.X);maxX=Math.Max(maxX,target.X);
            minY=Math.Min(minY,target.Y);maxY=Math.Max(maxY,target.Y);
        }

        foreach(var run in runs)
        {
            if(run?.Points==null||run.Points.Count<2||run.Points.Count>MaxRecords-inputPoints)
                throw new ArgumentException("Trajeto inválido ou limite de posições excedido.");
            inputPoints+=run.Points.Count;
            var start=Quantize(run.Points[0]);
            // Um salto aproxima a agulha do início; nunca costurar entre trajetos.
            var from=current;
            int dx=start.X-from.X,dy=start.Y-from.Y;
            int steps=(Math.Max(Math.Abs(dx),Math.Abs(dy))+MaxDelta-1)/MaxDelta;
            for(int i=1;i<=steps;i++)
                Move(new(from.X+(int)((long)dx*i/steps),from.Y+(int)((long)dy*i/steps)),true);
            // Um ponto de entrada na posição inicial, sem macro de repetição.
            Move(start,false);
            bool hasMovement=false;
            for(int i=1;i<run.Points.Count;i++)
            {
                var target=Quantize(run.Points[i]);
                if(target==current)continue;
                Move(target,false);hasMovement=true;
            }
            if(!hasMovement)throw new ArgumentException("Trajeto sem deslocamento na resolução DST de 0,1 mm.");
        }
        string header=FormattableString.Invariant(
            $"LA:BORDADOLAB      \rST:{body.Count/3,7}\rCO:  0\r+X:{maxX,5}\r-X:{-minX,5}\r+Y:{maxY,5}\r-Y:{-minY,5}\rAX:{Signed(current.X)}\rAY:{Signed(current.Y)}\rMX:+    0\rMY:+    0\rPD:******\r");
        var result=new byte[512+body.Count+3];
        Array.Fill(result,(byte)' ',0,512);
        int headerLength=Encoding.ASCII.GetBytes(header,result);
        result[headerLength]=0x1a;
        body.CopyTo(result,512);
        result[^1]=0xf3;
        return result;
    }

    private static GridPoint Quantize(Pt p)=>new(Coordinate(p.X),Coordinate(p.Y));
    private static int Coordinate(double value)
    {
        double grid=Math.Round(value*10,MidpointRounding.AwayFromZero);
        if(!double.IsFinite(grid)||Math.Abs(grid)>MaxCoordinate)
            throw new ArgumentException("Coordenada inválida ou fora do campo DST de cinco dígitos.");
        return (int)grid;
    }
    private static string Signed(int value)=>FormattableString.Invariant($"{(value<0?"-":"+")}{Math.Abs(value),5}");

    private static void WriteAxis(int value,(int Byte,int Positive,int Negative)[] bits,Span<byte> record)
    {
        foreach(var (index,positive,negative) in bits)
        {
            int digit=value%3;value/=3;
            if(digit==2){digit=-1;value++;}
            else if(digit==-2){digit=1;value--;}
            if(digit==1)record[index]|=(byte)(1<<positive);
            else if(digit==-1)record[index]|=(byte)(1<<negative);
        }
        if(value!=0)throw new ArgumentException("Deslocamento DST fora do intervalo.");
    }
}
