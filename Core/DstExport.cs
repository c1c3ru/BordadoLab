using System.Text;

namespace BordadoLab.Core;

public enum AnchorSide { North, South, East, West }
public sealed record DecorationSetting(int Code, AnchorSide Side);

/// <summary>Perfis experimentais separados para linha e adornos.</summary>
public static class DstExport
{
    private const int MaxCoordinate=99_999, MaxDelta=121, MaxRecords=500_000;
    private readonly record struct GridPoint(int X,int Y);
    private readonly record struct GridSegment(int Ux,int Uy,long Line,long Start,long End,int Run);
    private static readonly (int Byte,int Positive,int Negative)[] XBits =
        {(0,0,1),(1,0,1),(0,2,3),(1,2,3),(2,2,3)};
    private static readonly (int Byte,int Positive,int Negative)[] YBits =
        {(0,7,6),(1,7,6),(0,5,4),(1,5,4),(2,5,4)};

    public static byte[] Encode(IReadOnlyList<TatamiRun> runs,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(runs);
        if(runs.Count==0)throw new ArgumentException("Informe trajetos de linha.",nameof(runs));
        return Serialize(runs, null, null, null,cancellationToken);
    }

    public static byte[] EncodeDecorations(MaterialPlan plan, DecorationSetting? sequins, DecorationSetting? beads,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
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
        return Serialize(plan.Runs ?? Array.Empty<TatamiRun>(), plan, sequins, beads,cancellationToken);
    }

    private static byte[] Serialize(IReadOnlyList<TatamiRun> runs, MaterialPlan? plan,
        DecorationSetting? sequins, DecorationSetting? beads,CancellationToken token)
    {
        if(runs.Count>MaxRecords)
            throw new ArgumentException("Informe um plano de linha não vazio e dentro do limite.",nameof(runs));
        var body=new List<byte>();
        var segments=new List<GridSegment>();
        var current=new GridPoint(0,0);
        int minX=0,maxX=0,minY=0,maxY=0,inputPoints=0;

        void Move(GridPoint target,bool jump)
        {
            token.ThrowIfCancellationRequested();
            int dx=target.X-current.X,dy=target.Y-current.Y;
            if(Math.Abs(dx)>MaxDelta||Math.Abs(dy)>MaxDelta)
                throw new ArgumentException($"Ponto excede deslocamento DST de 12,1 mm por eixo (X={Math.Abs(dx)/10m:F1} mm, Y={Math.Abs(dy)/10m:F1} mm). Reduza o comprimento do ponto ou as medidas da fixação.");
            if(body.Count/3>=MaxRecords-1)throw new InvalidOperationException("Limite de 500.000 registros DST excedido. Aumente o espaçamento ou divida a arte.");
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
            token.ThrowIfCancellationRequested();
            if(body.Count/3>=MaxRecords-1)throw new InvalidOperationException("Limite de 500.000 registros DST excedido. Aumente o espaçamento ou divida a arte.");
            body.Add(0);body.Add(0);body.Add(0x43);
        }

        void Place(SequinPlan pieces, DecorationSetting setting, int index)
        {
            // Primeiro décimo estritamente além do raio. A reserva na malha
            // cobre até 0,1 mm de avanço mais o erro de quantização do centro.
            double offset = Math.Floor(pieces.Diameter * 5) + 1;
            if (!double.IsFinite(offset) || offset < 1 || offset > MaxDelta)
                throw new ArgumentException($"Fixação para peça de {pieces.Diameter:F2} mm excede o deslocamento DST de 12,1 mm por eixo. Reduza o diâmetro ou mantenha a simulação CSV.");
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

        int runNumber=0;
        foreach(var run in runs)
        {
            token.ThrowIfCancellationRequested();
            runNumber++;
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
                token.ThrowIfCancellationRequested();
                var target=Quantize(run.Points[i]);
                if(target==current)continue;
                segments.Add(ToSegment(current,target,runNumber));
                Move(target,false);hasMovement=true;
            }
            if(!hasMovement)throw new ArgumentException($"Trajeto {runNumber} sem deslocamento na resolução DST de 0,1 mm. Revise as medidas da arte ou mantenha a simulação CSV.");
        }
        RejectOverlaps(segments,token);
        // Peças em sequência: cada uma é presa por um ponto logo além da borda, em direção à
        // próxima, e pela volta ao furo. A peça seguinte cobre esse ponto. Entre cadeias, salto convencional.
        void Chain(SequinPlan pieces, DecorationSetting setting)
        {
            double reach = Math.Floor(pieces.Diameter * 5) + 2;
            if (!double.IsFinite(reach) || reach > MaxDelta)
                throw new ArgumentException($"Fixação para peça de {pieces.Diameter:F2} mm excede o deslocamento DST de 12,1 mm por eixo. Reduza o diâmetro ou mantenha a simulação CSV.");
            var starts = pieces.Starts!;
            for (int c = 0; c < starts.Count; c++)
            {
                int first = starts[c], end = c + 1 < starts.Count ? starts[c + 1] : pieces.Centers.Count;
                for (int i = first; i < end; i++)
                {
                    token.ThrowIfCancellationRequested();
                    var way = end - first == 1 ? new Pt(1, 0)
                        : i + 1 < end ? pieces.Centers[i + 1] - pieces.Centers[i] : pieces.Centers[i] - pieces.Centers[i - 1];
                    double length = Math.Sqrt(way.X * way.X + way.Y * way.Y);
                    int dx = (int)Math.Round(reach * way.X / length, MidpointRounding.AwayFromZero);
                    int dy = (int)Math.Round(reach * way.Y / length, MidpointRounding.AwayFromZero);
                    var center = Quantize(pieces.Centers[i]);
                    if (Math.Abs(center.X) + Math.Abs(dx) > MaxCoordinate || Math.Abs(center.Y) + Math.Abs(dy) > MaxCoordinate)
                        throw new ArgumentException("Fixação fora dos limites DST.");
                    if (i == first)
                    {
                        var entry = new GridPoint(center.X - dx, center.Y - dy);
                        Travel(entry); Move(entry, false); Toggle();
                    }
                    for (int n = 0; n < setting.Code; n++) Move(center, true);
                    Move(new(center.X + dx, center.Y + dy), false);
                    Move(center, false);
                }
                Toggle();
            }
        }
        if (plan is { IsChained: true })
        {
            if (plan.Sequins != null) Chain(plan.Sequins, sequins!);
            if (plan.Beads != null) Chain(plan.Beads, beads!);
        }
        else if (plan != null)
        {
            // Desfazer a divisão par/ímpar da malha mista, mantendo sua ordem.
            int ns=plan.Sequins?.Centers.Count ?? 0, nb=plan.Beads?.Centers.Count ?? 0;
            for(int i=0;i<Math.Max(ns,nb);i++)
            {
                token.ThrowIfCancellationRequested();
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
        token.ThrowIfCancellationRequested();
        return result;
    }

    // Linha e intervalo exatos na grade inteira de 0,1 mm. Segmentos de
    // trajetos distintos não podem compartilhar comprimento positivo;
    // contato nos extremos e retornos dentro de um mesmo trajeto são permitidos.
    private static GridSegment ToSegment(GridPoint a,GridPoint b,int run)
    {
        int dx=b.X-a.X,dy=b.Y-a.Y;
        int x=Math.Abs(dx),y=Math.Abs(dy);
        while(y!=0){int next=x%y;x=y;y=next;}
        int ux=dx/x,uy=dy/x;
        if(ux<0||(ux==0&&uy<0)){ux=-ux;uy=-uy;}
        long line=(long)ux*a.Y-(long)uy*a.X;
        long pa=(long)ux*a.X+(long)uy*a.Y,pb=(long)ux*b.X+(long)uy*b.Y;
        return new(ux,uy,line,Math.Min(pa,pb),Math.Max(pa,pb),run);
    }

    private static void RejectOverlaps(List<GridSegment> segments,CancellationToken token)
    {
        // Ordenação O(n log n), n limitado pelo número de pontos/registros.
        // Em cada linha, manter os dois maiores extremos de trajetos distintos.
        foreach(var line in segments.GroupBy(s=>{token.ThrowIfCancellationRequested();return (s.Ux,s.Uy,s.Line);}))
        {
            GridSegment? longest=null,other=null;
            foreach(var segment in line.OrderBy(s=>s.Start))
            {
                token.ThrowIfCancellationRequested();
                var previous=longest is GridSegment best&&best.Run!=segment.Run?longest:other;
                if(previous is GridSegment overlap&&overlap.End>segment.Start)
                {
                    double length=(Math.Min(overlap.End,segment.End)-segment.Start)
                        /Math.Sqrt((double)segment.Ux*segment.Ux+(double)segment.Uy*segment.Uy)/10;
                    throw new ArgumentException($"Sobreposição no DST entre trajetos {overlap.Run} e {segment.Run} ({length:F2} mm) na grade de 0,1 mm. Aumente o espaçamento ou revise os contornos; CSV de simulação continua disponível.");
                }
                if(longest is not GridSegment max){longest=segment;continue;}
                if(segment.Run==max.Run){if(segment.End>max.End)longest=segment;}
                else if(segment.End>max.End){other=longest;longest=segment;}
                else if(other==null||segment.End>other.Value.End)other=segment;
            }
        }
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
