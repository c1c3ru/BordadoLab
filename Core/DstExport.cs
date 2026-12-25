using System.Text;

namespace BordadoLab.Core;

public enum AnchorSide { North, South, East, West }
public sealed record DecorationSetting(int Code, AnchorSide Side);

/// <summary>Perfis experimentais separados para linha e adornos.</summary>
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
        if(runs.Count==0)throw new ArgumentException("Informe trajetos de linha.",nameof(runs));
        return Serialize(runs, null, null, null);
    }

    public static byte[] EncodeDecorations(MaterialPlan plan, DecorationSetting? sequins, DecorationSetting? beads)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (!plan.CanExportDecorations)
            throw new ArgumentException("Simule os adornos com reserva para fixação DST.");
        static void Validate(SequinPlan? pieces, DecorationSetting? setting)
        {
            if ((pieces == null) != (setting == null))
                throw new ArgumentException("Informe exatamente os materiais do plano.");
            if (setting != null && (setting.Code is < 1 or > 15 || !Enum.IsDefined(setting.Side)))
                throw new ArgumentException("Código ou lado de fixação inválido.");
        }
        Validate(plan.Sequins, sequins);
        Validate(plan.Beads, beads);
        if (sequins?.Code == beads?.Code)
            throw new ArgumentException("Use códigos distintos para lantejoulas e miçangas.");
        return Serialize(plan.Runs ?? Array.Empty<TatamiRun>(), plan, sequins, beads);
    }

    private static byte[] Serialize(IReadOnlyList<TatamiRun> runs, MaterialPlan? plan,
        DecorationSetting? sequins, DecorationSetting? beads)
    {
        if(runs.Count>MaxRecords)
            throw new ArgumentException("Informe um plano de linha não vazio e dentro do limite.",nameof(runs));
        var body=new List<byte>();
        var current=new GridPoint(0,0);
        int minX=0,maxX=0,minY=0,maxY=0,inputPoints=0;

        void Move(GridPoint target,bool jump)
        {
            int dx=target.X-current.X,dy=target.Y-current.Y;
            if(Math.Abs(dx)>MaxDelta||Math.Abs(dy)>MaxDelta)
                throw new ArgumentException(FormattableString.Invariant($"Deslocamento DST inválido: X={dx / 10.0:F1} mm, Y={dy / 10.0:F1} mm. Reduza o comprimento do ponto para até 12,1 mm por eixo."));
            if(body.Count/3>=MaxRecords-1)throw new InvalidOperationException("Limite de registros DST excedido.");
            Span<byte> record=stackalloc byte[3];
            record.Clear(); record[2]=jump?(byte)0x83:(byte)0x03;
            WriteAxis(dx,XBits,record);WriteAxis(dy,YBits,record);
            body.Add(record[0]);body.Add(record[1]);body.Add(record[2]);
            current=target;
            minX=Math.Min(minX,target.X);maxX=Math.Max(maxX,target.X);
            minY=Math.Min(minY,target.Y);maxY=Math.Max(maxY,target.Y);
        }

        void Travel(GridPoint start)
        {
            var from=current;
            int dx=start.X-from.X,dy=start.Y-from.Y;
            int steps=(Math.Max(Math.Abs(dx),Math.Abs(dy))+MaxDelta-1)/MaxDelta;
            for(int i=1;i<=steps;i++)
                Move(new(from.X+(int)((long)dx*i/steps),from.Y+(int)((long)dy*i/steps)),true);
        }

        void Toggle()
        {
            if(body.Count/3>=MaxRecords-1)throw new InvalidOperationException("Limite de registros DST excedido.");
            body.Add(0);body.Add(0);body.Add(0x43);
        }

        void Place(SequinPlan pieces, DecorationSetting setting, int index)
        {
            // Primeiro décimo estritamente além do raio. A reserva na malha
            // cobre até 0,1 mm de avanço mais o erro de quantização do centro.
            double offset = Math.Floor(pieces.Diameter * 5) + 1;
            if (!double.IsFinite(offset) || offset < 1 || offset > MaxDelta)
                throw new ArgumentException(FormattableString.Invariant($"Fixação da peça de {pieces.Diameter:F2} mm excede 12,1 mm por eixo. Reduza o diâmetro para este perfil DST."));
            int distance = (int)offset;
            var (dx,dy) = setting.Side switch {
                AnchorSide.North => (0,distance), AnchorSide.South => (0,-distance),
                AnchorSide.East => (distance,0), AnchorSide.West => (-distance,0),
                _ => throw new ArgumentException("Lado de fixação inválido.")
            };
            var center = Quantize(pieces.Centers[index]);
            if (Math.Abs(center.X)+Math.Abs(dx)>MaxCoordinate || Math.Abs(center.Y)+Math.Abs(dy)>MaxCoordinate)
                throw new ArgumentException("Fixação fora dos limites DST.");
            var start = new GridPoint(center.X+dx,center.Y+dy);
            Travel(start);
            Move(start,false);
            Toggle();
            Move(center,true);
            for(int i=1;i<setting.Code;i++)Move(center,true);
            Move(new(center.X-dx,center.Y-dy),false);
            Toggle();
        }

        // Tatami is horizontal. Detect overlap introduced between distinct rows
        // by quantization, without rejecting intentionally repeated original rows.
        var intervals = new List<(int Y, int Left, int Right, double OriginalY)>();
        foreach (var run in runs)
        {
            if (run?.Points == null || run.Points.Count < 2) continue;
            var first = run.Points[0];
            if (!run.Points.All(p => p.Y == first.Y)) continue;
            var left = run.Points.Min(p => p.X);
            var right = run.Points.Max(p => p.X);
            int qLeft = Coordinate(left), qRight = Coordinate(right);
            if (qLeft < qRight)
                intervals.Add((Coordinate(first.Y), qLeft, qRight, first.Y));
        }
        foreach (var row in intervals.GroupBy(i => i.Y))
        {
            int end = int.MinValue, otherEnd = int.MinValue;
            double sourceY = double.NaN;
            foreach (var interval in row.OrderBy(i => i.Left))
            {
                int conflictingEnd = interval.OriginalY == sourceY ? otherEnd : end;
                if (conflictingEnd > interval.Left)
                    throw new ArgumentException(FormattableString.Invariant(
                        $"Trajetos sobrepostos após quantização DST em Y={row.Key / 10.0:F1} mm. Aumente o espaçamento e gere novamente."));
                if (interval.Right > end)
                {
                    if (interval.OriginalY != sourceY) otherEnd = end;
                    end = interval.Right;
                    sourceY = interval.OriginalY;
                }
                else if (interval.OriginalY != sourceY)
                    otherEnd = Math.Max(otherEnd, interval.Right);
            }
        }

        foreach(var run in runs)
        {
            if(run?.Points==null||run.Points.Count<2||run.Points.Count>MaxRecords-inputPoints)
                throw new ArgumentException("Trajeto inválido ou limite de posições excedido.");
            inputPoints+=run.Points.Count;
            var start=Quantize(run.Points[0]);
            // Um salto aproxima a agulha do início; nunca costurar entre trajetos.
            Travel(start);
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
        if (plan != null)
        {
            // Desfazer a divisão par/ímpar da malha mista, mantendo sua ordem.
            int ns=plan.Sequins?.Centers.Count ?? 0, nb=plan.Beads?.Centers.Count ?? 0;
            for(int i=0;i<Math.Max(ns,nb);i++)
            {
                if(i<ns)Place(plan.Sequins!,sequins!,i);
                if(i<nb)Place(plan.Beads!,beads!,i);
            }
        }
        string label=plan==null ? "BORDADOLAB      " : "TESTE-ADORNOS   ";
        string header=FormattableString.Invariant(
            $"LA:{label}\rST:{body.Count/3,7}\rCO:  0\r+X:{maxX,5}\r-X:{-minX,5}\r+Y:{maxY,5}\r-Y:{-minY,5}\rAX:{Signed(current.X)}\rAY:{Signed(current.Y)}\rMX:+    0\rMY:+    0\rPD:******\r");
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
