using System.Runtime.ExceptionServices;

namespace BordadoLab.Core;

/// <summary>Miçangas sobre as linhas dos contornos e lantejoulas em fileiras sobrepostas.
/// Geometria em mm; não emite comandos de máquina.</summary>
public static class OutlinePlanner
{
    private const int MaxItems=500_000;
    private const long MaxWork=120_000_000;
    // Acima desta curva entre dois segmentos, o vértice é um canto do desenho.
    private const double CornerDegrees=30;
    private const double Side=1e-6;

    /// <summary>Contém os pontos de um contorno em sequência; aberto quando só parte dele limita a área.</summary>
    private sealed record Line(int Contour,IReadOnlyList<Pt> Points,bool Closed);
    /// <summary>Trecho entre dois cantos: posições possíveis das miçangas e distância de cada uma na linha.</summary>
    private sealed record Run(int Line,Pt[] Path,double[] At,bool Corner);

    /// <summary>Passo que cobre o fundo sem a agulha atingir a peça anterior, em centésimos de mm.</summary>
    public static double SuggestedStep(double diameter)=>Math.Ceiling(Math.Max(diameter*.75,LeastStep(diameter))*100-1e-6)/100;

    /// <summary>A agulha entra no centro da peça seguinte: ele precisa ficar fora da peça já colocada.</summary>
    public static double LeastStep(double diameter)=>diameter/2+.4;

    /// <param name="chosen">Contornos escolhidos, ou nulo para todos.</param>
    /// <param name="pitch">Passo desejado; o usado entre dois cantos é igual ou um pouco maior.</param>
    /// <param name="separation">Menor distância aceita entre duas peças quaisquer.</param>
    /// <param name="room">Largura entre duas linhas em que cabe uma fileira de lantejoulas, ou zero sem elas.</param>
    public static SequinPlan Beads(Drawing drawing,IReadOnlySet<int>? chosen,double diameter,double pitch,double separation,
        double room=0,CancellationToken token=default)
    {
        token.ThrowIfCancellationRequested();
        if(!double.IsFinite(pitch)||!double.IsFinite(separation)||separation<=0||pitch<separation)
            throw new ArgumentOutOfRangeException(nameof(pitch),"Folga entre miçangas inválida.");
        var lines=Lines(drawing,chosen,token);
        var walks=lines.Select(line=>new Walk(line)).ToArray();
        var facing=new Facing(drawing,chosen,lines,diameter,separation,room,token);
        var runs=walks.SelectMany((walk,i)=>Runs(i,walk,facing,separation,token)).ToArray();
        List<(double S,Pt At)>[] Place(bool parts){
            var kept=lines.Select(_=>new List<(double S,Pt At)>()).ToArray();
            var cells=new Dictionary<(long,long),List<Pt>>();
            int total=0;
            bool Try(int line,double s,Pt at){
                token.ThrowIfCancellationRequested();
                if(!Take(cells,at,separation))return false;
                if(++total>MaxItems)throw new InvalidOperationException("Limite de miçangas excedido; aumente o diâmetro ou a folga.");
                kept[line].Add((walks[line].Wrap(s),at));return true;
            }
            IEnumerable<(double S,Pt At)> Along(Run run,int first,int last){
                var path=run.Path[first..(last+1)];
                foreach(double at in Even(path,pitch,pitch,token)){
                    int n=(int)Math.Min(at,path.Length-2);double s=run.At[first+n]+(run.At[first+n+1]-run.At[first+n])*(at-n);
                    yield return (s,facing.Middle(walks[run.Line],s));
                }
            }
            // Só o que cabe com as peças já colocadas e com as anteriores da própria lista.
            List<(double S,Pt At)> Fitting(IEnumerable<(double S,Pt At)> places){
                var own=new Dictionary<(long,long),List<Pt>>();
                return places.Where(p=>!Near(cells,p.At,separation)&&Take(own,p.At,separation)).ToList();
            }
            IEnumerable<(double S,Pt At)> Parted(Run run){
                // De ponta a ponta de cada parte que outra linha deixou livre.
                var free=run.Path.Select(p=>!Near(cells,p,separation)).ToArray();
                for(int n=0;n<free.Length;n++){
                    if(!free[n])continue;
                    int first=n;while(n+1<free.Length&&free[n+1])n++;
                    if(run.Path[first].Distance(run.Path[n])<separation&&n-first<=16){int half=(first+n)/2;yield return (run.At[half],run.Path[half]);continue;}
                    yield return (run.At[first],run.Path[first]);yield return (run.At[n],run.Path[n]);
                    foreach(var place in Along(run,first,n))yield return place;
                }
            }
            // Os cantos definem o desenho e têm prioridade. Uma linha comum a duas peças fica com uma só fileira.
            foreach(var run in runs)if(run.Corner)Try(run.Line,run.At[0],run.Path[0]);
            for(int i=0;i<lines.Count;i++)if(!lines[i].Closed)Try(i,walks[i].Length,walks[i].Point(walks[i].Length,out _));
            foreach(var run in runs){
                if(!run.Corner)Try(run.Line,run.At[0],run.Path[0]);
                var regular=Along(run,0,run.Path.Length-1).ToList();var places=Fitting(regular);
                if(parts&&places.Count<regular.Count){
                    // Peças de outra linha ocupam parte do trecho: vale a distribuição em que cabem mais.
                    places=Fitting(regular.Concat(run.Path.Select((p,n)=>(run.At[n],p))));
                    var parted=Fitting(Parted(run));
                    if(parted.Count>=places.Count)places=parted;
                }
                foreach(var (s,at) in places)Try(run.Line,s,at);
            }
            // Onde uma peça não coube na posição regular, usa a primeira posição livre da linha.
            double fine=separation/8;
            for(int i=0;i<walks.Length;i++)for(double s=0;s<walks[i].Length;s+=fine)Try(i,s,facing.Middle(walks[i],s));
            return kept;
        }
        // Refazer o trecho ao lado de outra linha ajuda em uma ponta e atrapalha onde várias peças se tocam: fica o que põe mais.
        var kept=new[]{Place(false),Place(true)}.MaxBy(k=>k.Sum(l=>l.Count))!;
        var centers=new List<Pt>();var starts=new List<int>();var contours=new List<int>();
        for(int i=0;i<lines.Count;i++){
            bool open=false;
            foreach(var (_,at) in kept[i].OrderBy(k=>k.S)){
                if(!open||centers[^1].Distance(at)>=2*pitch)starts.Add(centers.Count);
                open=true;centers.Add(at);contours.Add(lines[i].Contour);
            }
        }
        return new(diameter,centers){Starts=starts,Contours=contours};
    }

    /// <summary>Fileiras em vaivém de borda a borda, na direção que mais cobre cada peça do desenho.</summary>
    /// <param name="step">Maior passo desejado; o usado fica entre <see cref="LeastStep"/> e ele, salvo onde nada mais cabe.</param>
    /// <param name="clearance">Menor distância de um furo às linhas da arte e aos furos das miçangas.</param>
    /// <param name="separation">Menor distância aceita entre duas miçangas.</param>
    public static SequinPlan Rows(Drawing drawing,IReadOnlySet<int>? chosen,SequinPlan beads,double diameter,double step,double clearance,double separation,
        CancellationToken token=default)
    {
        double least=LeastStep(diameter),point=diameter/2+.25;
        var owners=new ContourOwners(drawing);
        var facing=new Facing(drawing,chosen,Lines(drawing,chosen,token),beads.Diameter,separation,2*clearance,token);
        var obstacles=Edges(drawing,facing,clearance,token)
            .Concat(beads.Centers.Select(p=>new Obstacle(p,p,clearance)))
            // As miçangas vêm depois: a fixação delas não pode atingir uma lantejoula já colocada.
            .Concat(beads.FixingPoints().Select(p=>new Obstacle(p,p,point))).ToArray();
        var pieces=new List<Func<CancellationToken,List<List<Pt>>>>();long work=0;double searched=0;
        for(int i=0;i<drawing.Contours.Count;i++){
            // Cópia por volta: o cálculo de cada peça roda depois, em paralelo.
            int index=i;var contour=drawing.Contours[index];
            if(!contour.Closed||contour.Points.Count<3||chosen?.Contains(index)==false)continue;
            double minX=contour.Points.Min(p=>p.X),maxX=contour.Points.Max(p=>p.X),minY=contour.Points.Min(p=>p.Y),maxY=contour.Points.Max(p=>p.Y);
            var near=obstacles.Where(o=>Math.Max(o.A.X,o.B.X)>minX-o.Radius&&Math.Min(o.A.X,o.B.X)<maxX+o.Radius&&
                Math.Max(o.A.Y,o.B.Y)>minY-o.Radius&&Math.Min(o.A.Y,o.B.Y)<maxY+o.Radius).ToArray();
            var middle=new Pt((minX+maxX)/2,(minY+maxY)/2);
            double size=new Pt(minX,minY).Distance(new(maxX,maxY));
            double cost=(size/step+2*size/(diameter/8))*near.Length;
            work+=(long)Math.Min(cost,MaxWork+1d);
            if(work>MaxWork)throw new InvalidOperationException("Limite de cálculo excedido; aumente o passo entre lantejoulas.");
            bool Inside(Pt p)=>owners.At(p)==index&&owners.Fills(p);
            // Em peças muito detalhadas, só a horizontal: a escolha da direção custaria caro.
            bool turn=searched+cost*Angles.Length<MaxWork/2;
            if(turn)searched+=cost*Angles.Length;
            pieces.Add(stop=>{
            var sample=turn?Sample(minX,maxX,minY,maxY,diameter,Inside,6000,stop):[];
            List<List<Pt>> best=[];int covered=-1;
            // A cobertura é medida só com as peças que a agulha consegue prender.
            var tried=new List<(int Seen,List<List<Pt>> Chains)>();
            void Compare(List<List<Pt>> rows){
                var chains=Join(rows,step,diameter,stop);
                int seen=sample.Length==0?chains.Sum(c=>c.Count):Covered(sample,chains,diameter/2,stop);
                tried.Add((seen,chains));
                // A diferença mínima mantém a horizontal quando a direção não importa.
                if(covered<0||seen>covered+sample.Length/100){best=chains;covered=seen;}
            }
            List<List<Pt>> Straight(Obstacle[] around,double angle,bool stagger)=>
                Fill(around,Turn.By(angle,middle),minX,maxX,minY,maxY,step,least,diameter,Inside,stagger,MaxItems,stop);
            double[] angles=turn?[..Angles,Longest(contour)]:[0];
            foreach(double angle in angles)Compare(Straight(near,angle,false));
            if(turn)Compare(Echo(contour,near,step,least,clearance,Inside,false,stop));
            // Com passo maior que a lantejoula, os vãos são escolha do operador e não recebem acabamento.
            if(turn&&step<=diameter){
                // Uma fileira acompanha a borda e as retas ficam dentro dela: a curva não corta a última fileira.
                foreach(double along in new[]{step,least}){
                    var border=Echo(contour,near,along,least,clearance,Inside,true,stop);
                    if(border.Count==0)break;
                    var around=near.Concat(border.SelectMany(b=>b).Select(p=>new Obstacle(p,p,least))).ToArray();
                    var within=around.Select(o=>o.A==o.B?o:o with{Radius=o.Radius+Math.Max(least,step*.87)}).ToArray();
                    foreach(double angle in angles){
                        Compare([..Straight(within,angle,false),..border]);
                        Compare([..Straight(around,angle,true),..border]);
                    }
                }
                // As melhores tentativas recebem o acabamento; fica a que mais cobre.
                var fine=new Field(Sample(minX,maxX,minY,maxY,diameter,Inside,12_000,stop),diameter/2);
                var barrier=new Barrier(near,stop);
                // Em peça pequena para a lantejoula, fileiras deixam sobras: vale também colocar uma a uma onde mais cobre,
                // procurando o lugar em malha mais fina.
                bool few=tried.Max(e=>e.Chains.Sum(c=>c.Count))<=Few;
                var valid=(few?Sample(minX,maxX,minY,maxY,diameter,Inside,30_000,stop,16):fine.Points).Where(barrier.Allows).ToArray();
                int most=-1;
                var finalists=tried.OrderByDescending(e=>e.Seen).Take(few?4:2).Select(e=>e.Chains).Prepend(best);
                foreach(var start in (few?finalists.Append([]):finalists).Distinct().ToArray()){
                    var chains=Complete(start,fine,valid,step,least,diameter,stop);int seen=fine.Seen(chains,stop);
                    for(int n=0;n<12&&seen<fine.Points.Length*.998;n++){
                        var moved=Complete(Join(Settle(chains,fine,barrier,least,diameter,stop),step,diameter,stop),fine,valid,step,least,diameter,stop);
                        int now=fine.Seen(moved,stop);
                        if(now<=seen+fine.Points.Length/2000)break;
                        chains=moved;seen=now;
                    }
                    if(seen>most+fine.Points.Length/200){best=chains;most=seen;}
                }
                if(few)best=Rework(best,fine,valid,barrier,step,least,diameter,stop);
                best=Patch(best,fine,p=>Inside(p)&&barrier.Allows(p),step,least,diameter,stop);
            }
            return best;
            });
        }
        // Uma peça do desenho não depende da outra: são calculadas ao mesmo tempo e guardadas na ordem do arquivo.
        var done=new List<List<Pt>>[pieces.Count];
        try{Parallel.For(0,pieces.Count,new ParallelOptions{CancellationToken=token},i=>done[i]=pieces[i](token));}
        catch(AggregateException e){ExceptionDispatchInfo.Capture(e.InnerExceptions[0]).Throw();}
        var centers=new List<Pt>();var starts=new List<int>();
        foreach(var chain in done.SelectMany(c=>c)){starts.Add(centers.Count);centers.AddRange(chain);}
        if(centers.Count>MaxItems)throw new InvalidOperationException("Limite de lantejoulas excedido; aumente o passo.");
        return new(diameter,centers){Starts=starts};
    }

    /// <summary>Menor porcentagem do fundo coberta sem aviso.</summary>
    public const double CoverageGoal=98;

    /// <summary>Porcentagem do fundo coberta por alguma peça. O fundo é a área escolhida dentro da fileira de miçangas,
    /// inclusive as partes estreitas em que nenhuma lantejoula cabe.</summary>
    public static double Coverage(Drawing drawing,IReadOnlySet<int>? chosen,SequinPlan sequins,SequinPlan beads,CancellationToken token=default)
    {
        var owners=new ContourOwners(drawing);
        var closed=drawing.Contours.Where(c=>c.Closed).ToArray();
        var barrier=new Barrier(closed.SelectMany(c=>c.Points.Select((a,i)=>
            new Obstacle(a,c.Points[(i+1)%c.Points.Count],beads.Diameter/2))).ToArray(),token);
        var near=new[]{sequins,beads}.Select(plan=>{
            var cells=new Dictionary<(long,long),List<Pt>>();foreach(var p in plan.Centers)Put(cells,p,plan.Diameter/2);
            return (Cells:cells,Radius:plan.Diameter/2);
        }).ToArray();
        var all=closed.SelectMany(c=>c.Points).ToArray();
        if(all.Length==0)return 0;
        double minX=all.Min(p=>p.X),maxX=all.Max(p=>p.X),minY=all.Min(p=>p.Y),maxY=all.Max(p=>p.Y);
        double pace=Math.Max(sequins.Diameter/12,Math.Sqrt((maxX-minX)*(maxY-minY)/150_000));
        int inside=0,covered=0;
        for(double x=minX+pace/2;x<maxX;x+=pace)for(double y=minY+pace/2;y<maxY;y+=pace){
            token.ThrowIfCancellationRequested();
            var p=new Pt(x,y);
            if(!owners.Fills(p)||(chosen!=null&&!(owners.At(p) is { } owner&&chosen.Contains(owner)))||!barrier.Allows(p))continue;
            inside++;if(near.Any(e=>Near(e.Cells,p,e.Radius)))covered++;
        }
        return inside==0?0:100d*covered/inside;
    }

    private static readonly double[] Angles=[0,90,45,135,30,60,120,150,15,75,105,165];
    private readonly record struct Obstacle(Pt A,Pt B,double Radius);
    /// <summary>Responde se um furo respeita a distância de todos os obstáculos, olhando só os que estão perto.</summary>
    private sealed class Barrier
    {
        private readonly Dictionary<(long,long),HashSet<Obstacle>> cells=new();
        private readonly double size;
        public Barrier(Obstacle[] all,CancellationToken token){
            size=all.Length==0?1:all.Max(o=>o.Radius);
            foreach(var o in all){
                token.ThrowIfCancellationRequested();
                int n=(int)Math.Min(1_000_000,Math.Ceiling(o.A.Distance(o.B)/size*2));
                for(int k=0;k<=n;k++){
                    var key=Key(n==0?o.A:o.A+(o.B-o.A)*((double)k/n));
                    if(!cells.TryGetValue(key,out var cell))cells[key]=cell=new();
                    cell.Add(o);
                }
            }
        }
        private (long,long) Key(Pt p)=>((long)Math.Floor(p.X/size),(long)Math.Floor(p.Y/size));
        public bool Allows(Pt p){
            // O trecho mais próximo pode estar registrado a até um quarto de célula além do raio.
            var (x,y)=Key(p);
            for(long i=x-2;i<=x+2;i++)for(long j=y-2;j<=y+2;j++)
                if(cells.TryGetValue((i,j),out var cell))foreach(var o in cell)if(Away(p,o.A,o.B)<o.Radius)return false;
            return true;
        }
    }
    private readonly record struct Turn(double Cos,double Sin,Pt Middle)
    {
        public static Turn By(double degrees,Pt middle)=>degrees==0?new(1,0,middle):degrees==90?new(0,1,middle):
            new(Math.Cos(degrees*Math.PI/180),Math.Sin(degrees*Math.PI/180),middle);
        public Pt Level(Pt p){var v=p-Middle;return new(v.X*Cos+v.Y*Sin,v.Y*Cos-v.X*Sin);}
        public Pt Back(Pt p)=>Middle+new Pt(p.X*Cos-p.Y*Sin,p.X*Sin+p.Y*Cos);
    }

    /// <summary>Posições, em índices de <paramref name="path"/>, das peças entre as duas pontas, que já têm peça.
    /// A distância reta entre vizinhas é a mesma, de <paramref name="least"/> a <paramref name="step"/> quando possível.</summary>
    private static List<double> Even(Pt[] path,double step,double least,CancellationToken token)
    {
        var best=March(path,step,token);
        if(step>least&&March(path,least,token).Count>best.Count)best=Stretch(best.Count+1,least);
        else best=Stretch(best.Count,least);
        return best;
        List<double> Stretch(int count,double low){
            if(count==0)return [];
            double high=2*step;var result=March(path,low,token);
            for(int n=0;n<24;n++){
                double half=(low+high)/2;var next=March(path,half,token);
                if(next.Count>=count){low=half;result=next;}else high=half;
            }
            return result;
        }
    }
    private static List<double> March(Pt[] path,double step,CancellationToken token)
    {
        var result=new List<double>();var last=path[0];var end=path[^1];
        var left=new double[path.Length];
        for(int i=path.Length-2;i>=0;i--)left[i]=left[i+1]+path[i].Distance(path[i+1]);
        double low=0;
        for(int i=1;i<path.Length;i++,low=0){
            token.ThrowIfCancellationRequested();
        again:
            if(path[i].Distance(last)<step)continue;
            double high=1;
            for(int n=0;n<30;n++){
                double half=(low+high)/2;
                if((path[i-1]+(path[i]-path[i-1])*half).Distance(last)<step)low=half;else high=half;
            }
            var next=path[i-1]+(path[i]-path[i-1])*high;
            // Perto do fim, a peça precisa caber antes da última.
            if(left[i]<3*step&&next.Distance(end)<step-1e-6)break;
            // Um segmento longo pode receber mais de uma peça, sempre adiante da última.
            result.Add(i-1+high);last=next;low=high;
            if(high<1)goto again;
        }
        return result;
    }

    /// <summary>Direção, em graus, do lado mais comprido.</summary>
    private static double Longest(Contour contour)
    {
        var p=contour.Points;var side=p.Select((a,i)=>p[(i+1)%p.Count]-a).MaxBy(v=>Math.Round(v.X*v.X+v.Y*v.Y,6));
        double degrees=Math.Atan2(side.Y,side.X)*180/Math.PI;
        return degrees<0?degrees+180:degrees;
    }

    /// <summary>Divide um trecho para as peças irem de ponta a ponta; zero quando só cabe uma.</summary>
    private static int Parts(double length,double step,double least)
    {
        double most=Math.Floor(length/least+1e-9);
        return (int)Math.Min(Math.Min(Math.Ceiling(length/step-1e-9),most),int.MaxValue);
    }

    private static List<List<Pt>> Fill(Obstacle[] near,Turn turn,double minX,double maxX,double minY,double maxY,double step,double least,
        double diameter,Func<Pt,bool> inside,bool stagger,int limit,CancellationToken token)
    {
        var level=near.Select(o=>new Obstacle(turn.Level(o.A),turn.Level(o.B),o.Radius)).ToArray();
        var box=new[]{new Pt(minX,minY),new(minX,maxY),new(maxX,minY),new(maxX,maxY)}.Select(turn.Level).ToArray();
        double height=box.Max(p=>p.Y);
        List<(double From,double To)> At(double y)=>Free(level,y,token).Where(f=>inside(turn.Back(new((f.From+f.To)/2,y)))).ToList();
        // Primeira e última altura em que cabe um furo, para as fileiras irem de borda a borda.
        int scans=2*Math.Max(1,(int)Math.Ceiling(height/(diameter/8)));
        double? Edge(int side){
            for(int i=0;i<=scans;i++){
                double y=side*height*(1-2d*i/scans);
                if(At(y).Count==0)continue;
                double outer=i==0?y:side*height*(1-2d*(i-1)/scans);
                for(int n=0;n<40&&i>0;n++){double half=(outer+y)/2;if(At(half).Count>0)y=half;else outer=half;}
                return y;
            }
            return null;
        }
        var rows=new List<List<Pt>>();
        if(Edge(-1) is not { } low||Edge(1) is not { } high)return rows;
        int parts=stagger?(int)Math.Min((high-low)/(Math.Max(step,least)*Math.Sqrt(.75))+1e-9,int.MaxValue):Parts(high-low,step,least),count=0;
        for(int row=0;row<=parts;row++){
            double y=parts==0?(low+high)/2:low+(high-low)*row/parts;
            var line=new List<Pt>();
            foreach(var (from,to) in At(y)){
                if(stagger){
                    // Cada furo fica no meio de dois da fileira vizinha: é a malha que menos deixa vazios.
                    double shift=row%2*step/2;
                    for(double k=Math.Ceiling((from-shift)/step);k*step+shift<=to;k++){
                        if(++count>limit)throw new InvalidOperationException("Limite de lantejoulas excedido; aumente o passo.");
                        line.Add(new(k*step+shift,y));
                    }
                    continue;
                }
                double left=line.Count==0?from:Math.Max(from,line[^1].X+least);
                if(to<left-1e-9)continue;
                int pieces=Parts(to-left,step,least);
                if((count+=pieces+1)>limit||pieces==int.MaxValue)throw new InvalidOperationException("Limite de lantejoulas excedido; aumente o passo.");
                for(int n=0;n<=pieces;n++)line.Add(new(pieces==0?(left+to)/2:left+(to-left)*n/pieces,y));
            }
            if(row%2!=0)line.Reverse();
            if(line.Count>0)rows.Add(line.Select(turn.Back).ToList());
        }
        return rows;
    }

    /// <summary>Fileiras que acompanham o contorno, de dentro para fora: a peça do meio, se fosse a última, não teria
    /// onde ser presa.</summary>
    private static List<List<Pt>> Echo(Contour contour,Obstacle[] near,double step,double least,double clearance,Func<Pt,bool> inside,bool border,CancellationToken token)
    {
        var line=contour.Points.Where((q,i)=>q!=contour.Points[(i+1)%contour.Points.Count]).ToArray();
        var rows=new List<List<Pt>>();
        if(line.Length<3)return rows;
        var walk=new Walk(new(0,line,true));
        double area=line.Select((a,i)=>(a-line[0],line[(i+1)%line.Length]-line[0])).Sum(e=>e.Item1.X*e.Item2.Y-e.Item1.Y*e.Item2.X);
        int side=area>0?1:-1,count=Math.Max(3,(int)Math.Min(20_000,Math.Ceiling(walk.Length/least*8)));
        var from=new Pt[count];var normal=new Pt[count];
        for(int i=0;i<count;i++){
            from[i]=walk.Point(walk.Length*(i+.5)/count,out int edge);
            var a=line[edge];var b=line[(edge+1)%line.Length];
            normal[i]=new Pt(a.Y-b.Y,b.X-a.X)*(side/a.Distance(b));
        }
        var cells=new Dictionary<(long,long),List<Pt>>();
        if(!Inner(0).Any(p=>p!=null))return rows;
        if(border)return Ring(0);
        // O último anel fica no meio da peça, para não sobrar um vazio ali.
        double deep=0,limit=walk.Length;
        for(int n=0;n<30;n++){double half=(deep+limit)/2;if(Inner(half).Any(p=>p!=null))deep=half;else limit=half;}
        int parts=Parts(deep,step,least);
        for(int n=parts;n>=0;n--){
            var ring=Ring(parts==0?deep/2:deep*n/parts);
            // Em vaivém, cada anel começa ao lado de onde o anterior terminou.
            if((parts-n)%2!=0){ring.Reverse();foreach(var row in ring)row.Reverse();}
            rows.AddRange(ring);
        }
        return rows;
        Pt?[] Inner(double inner){
            var at=new Pt?[count];
            for(int i=0;i<count;i++){
                token.ThrowIfCancellationRequested();
                var p=from[i]+normal[i]*(clearance+inner);
                bool free=inside(p);
                foreach(var o in near){
                    if(!free)break;
                    double radius=o.Radius+(o.A==o.B?0:inner);
                    if(Math.Min(o.A.X,o.B.X)>p.X+radius||Math.Max(o.A.X,o.B.X)<p.X-radius||Math.Min(o.A.Y,o.B.Y)>p.Y+radius||Math.Max(o.A.Y,o.B.Y)<p.Y-radius)continue;
                    free=Away(p,o.A,o.B)>=radius-1e-6;
                }
                if(free)at[i]=p;
            }
            return at;
        }
        List<List<Pt>> Ring(double inner){
            var at=Inner(inner);
            var found=new List<List<Pt>>();
            var free=at.Where(p=>p!=null).Select(p=>p!.Value).ToList();
            if(free.Count==0)return found;
            // Num vértice, o deslocamento pula alguns pontos; só uma distância maior separa dois trechos.
            bool Apart(int i)=>free[i].Distance(free[(i+free.Count-1)%free.Count])>least/2;
            int first=Enumerable.Range(0,free.Count).FirstOrDefault(Apart,-1);
            for(int i=0;i<free.Count;){
                var path=new List<Pt>();
                do path.Add(free[(Math.Max(first,0)+i++)%free.Count]);
                while(i<free.Count&&!(first>=0&&Apart((first+i)%free.Count)));
                if(first<0)path.Add(path[0]);
                var places=path.ToArray();
                var row=new List<Pt>{places[0]};
                foreach(double s in Even(places,step,least,token)){
                    int n=(int)Math.Min(s,places.Length-2);row.Add(places[n]+(places[n+1]-places[n])*(s-n));
                }
                if(first>=0)row.Add(places[^1]);
                row=row.Where(p=>Take(cells,p,least)).ToList();
                if(row.Count>0)found.Add(row);
            }
            return found;
        }
    }
    private static double Away(Pt p,Pt a,Pt b)
    {
        var v=b-a;var w=p-a;double length=v.X*v.X+v.Y*v.Y;
        return p.Distance(length==0?a:a+v*Math.Clamp((w.X*v.X+w.Y*v.Y)/length,0,1));
    }

    /// <summary>Pontos do fundo de uma peça do desenho e quantas lantejoulas cobrem cada um.</summary>
    private sealed class Field
    {
        private readonly Dictionary<(long,long),List<int>> cells=new();
        private readonly double radius;
        public Pt[] Points { get; }
        public Field(Pt[] points,double radius){
            Points=points;this.radius=radius;
            for(int i=0;i<points.Length;i++){
                if(!cells.TryGetValue(Key(points[i]),out var cell))cells[Key(points[i])]=cell=new();
                cell.Add(i);
            }
        }
        private (long,long) Key(Pt p)=>((long)Math.Floor(p.X/radius),(long)Math.Floor(p.Y/radius));
        public List<int> Under(Pt p){
            var (x,y)=Key(p);var result=new List<int>();
            for(long i=x-1;i<=x+1;i++)for(long j=y-1;j<=y+1;j++)
                if(cells.TryGetValue((i,j),out var cell))foreach(int n in cell)if(Points[n].Distance(p)<radius)result.Add(n);
            return result;
        }
        /// <summary>Pontos descobertos que uma lantejoula em <paramref name="p"/> cobriria.</summary>
        public int Uncovered(Pt p,int[] over){
            var (x,y)=Key(p);int count=0;
            for(long i=x-1;i<=x+1;i++)for(long j=y-1;j<=y+1;j++)
                if(cells.TryGetValue((i,j),out var cell))foreach(int n in cell)if(over[n]==0&&Points[n].Distance(p)<radius)count++;
            return count;
        }
        public int[] Over(List<List<Pt>> chains,CancellationToken token){
            var over=new int[Points.Length];
            foreach(var p in chains.SelectMany(c=>c)){token.ThrowIfCancellationRequested();foreach(int n in Under(p))over[n]++;}
            return over;
        }
        public int Seen(List<List<Pt>> chains,CancellationToken token)=>Over(chains,token).Count(n=>n>0);
    }

    // Um lugar vale uma peça quando ela cobre ao menos 1/Worth de área nova.
    private const int Worth=25;

    /// <summary>Põe uma lantejoula em cada lugar vazio onde ela cabe e pode ser presa, do maior vazio para o menor.</summary>
    private static List<List<Pt>> Complete(List<List<Pt>> chains,Field field,Pt[] valid,double step,double least,double diameter,CancellationToken token)
    {
        if(valid.Length==0)return chains;
        double apart=Math.Max(least,step*.75);
        int whole=valid.Where((_,i)=>i%(1+valid.Length/50)==0).Max(p=>field.Under(p).Count),covered=field.Seen(chains,token);
        // As novas vêm antes ou depois das outras, conforme a ordem em que a agulha consegue prendê-las.
        foreach(bool first in new[]{false,true}){
            var refused=new HashSet<Pt>();
            for(int round=0;round<10;round++){
                var cells=new Dictionary<(long,long),List<Pt>>();
                foreach(var p in chains.SelectMany(c=>c))Put(cells,p,apart);
                var over=field.Over(chains,token);
                int Gain(Pt p)=>field.Uncovered(p,over);
                // Só interessa o lugar que alcança algum ponto descoberto.
                var open=new Dictionary<(long,long),List<Pt>>();
                for(int n=0;n<over.Length;n++)if(over[n]==0)Put(open,field.Points[n],diameter/2);
                if(open.Count==0)break;
                var extra=new List<Pt>();
                foreach(var (p,_) in valid.Where(p=>!Near(cells,p,apart)&&Near(open,p,diameter/2)&&!refused.Contains(p)).Select(p=>(p,Gain:Gain(p)))
                    .Where(e=>e.Gain>0&&e.Gain*Worth>=whole).OrderByDescending(e=>e.Gain).ToArray()){
                    token.ThrowIfCancellationRequested();
                    if(Near(cells,p,apart)||Gain(p)*Worth<whole)continue;
                    extra.Add(p);Put(cells,p,apart);
                    foreach(int n in field.Under(p))over[n]++;
                }
                if(extra.Count==0)break;
                var path=new List<Pt>();var rest=new List<Pt>(extra);var at=chains.Count==0?rest[0]:first?chains[0][0]:chains[^1][^1];
                while(rest.Count>0){token.ThrowIfCancellationRequested();at=rest.MinBy(p=>p.Distance(at));rest.Remove(at);path.Add(at);}
                var next=Join(first?[path,..chains]:[..chains,path],step,diameter,token);
                var kept=next.SelectMany(c=>c).ToHashSet();
                int seen=field.Seen(next,token);
                if(seen>covered){chains=next;covered=seen;refused.UnionWith(extra.Where(p=>!kept.Contains(p)));}
                else refused.UnionWith(extra);
            }
        }
        return chains;
    }

    /// <summary>Tenta cada vazio que sobrou, um por vez, em outros momentos da sequência: no começo, no fim, ao lado de uma
    /// vizinha ou junto com ela em uma cadeia própria, para a agulha ter por onde prender as duas.</summary>
    private static List<List<Pt>> Patch(List<List<Pt>> chains,Field field,Func<Pt,bool> valid,double step,double least,double diameter,CancellationToken token)
    {
        int count=chains.Sum(c=>c.Count);
        if(count==0)return chains;
        double apart=Math.Max(least,step*.75);
        int whole=chains.SelectMany(c=>c).Take(50).Max(p=>field.Under(p).Count),covered=field.Seen(chains,token);
        // O lugar livre pode ser menor que a distância entre os pontos do fundo: procura em malha fina, só em volta dos vazios.
        double pace=diameter/16;var known=new Dictionary<(int,int),bool>();
        bool Valid((int X,int Y) k)=>known.TryGetValue(k,out bool ok)?ok:known[k]=valid(new(k.X*pace,k.Y*pace));
        var refused=new Dictionary<(long,long),List<Pt>>();
        // Cada tentativa refaz a sequência inteira; o limite mantém o tempo curto em peças grandes.
        int left=Math.Max(400,200_000/count);
        for(bool found=true;found&&left>0;){
            token.ThrowIfCancellationRequested();found=false;
            var cells=new Dictionary<(long,long),List<Pt>>();foreach(var p in chains.SelectMany(c=>c))Put(cells,p,apart);
            var over=field.Over(chains,token);
            var around=new HashSet<(int X,int Y)>();
            for(int n=0;n<over.Length;n++)if(over[n]==0){
                int x=(int)Math.Round(field.Points[n].X/pace),y=(int)Math.Round(field.Points[n].Y/pace);
                for(int i=-8;i<=8;i++)for(int j=-8;j<=8;j++)around.Add((x+i,y+j));
            }
            var gaps=around.Order().Select(k=>(Key:k,At:new Pt(k.X*pace,k.Y*pace)))
                .Where(e=>!Near(cells,e.At,apart)&&!Near(refused,e.At,diameter/8)&&Valid(e.Key))
                .Select(e=>(e.At,Gain:field.Uncovered(e.At,over))).Where(e=>e.Gain>0&&e.Gain*8>=whole).OrderByDescending(e=>e.Gain).ToArray();
            foreach(var (place,_) in gaps){
                if(Near(refused,place,diameter/8))continue;
                foreach(var option in Options(place)){
                    if(left--<=0)return chains;
                    var next=Join(option,step,diameter,token);int seen=field.Seen(next,token);
                    if(seen<=covered)continue;
                    chains=next;covered=seen;found=true;break;
                }
                if(found)break;
                Put(refused,place,diameter/8);
            }
        }
        return chains;
        IEnumerable<List<List<Pt>>> Options(Pt place){
            yield return [..chains,[place]];
            yield return [[place],..chains];
            foreach(var side in chains.SelectMany(c=>c).Where(p=>p.Distance(place)<2*step).OrderBy(p=>p.Distance(place)).Take(6).ToArray()){
                yield return chains.Select(c=>c.SelectMany(p=>p==side?new[]{place,p}:[p]).ToList()).ToList();
                yield return chains.Select(c=>c.SelectMany(p=>p==side?new[]{p,place}:[p]).ToList()).ToList();
                var rest=chains.Select(c=>c.Where(p=>p!=side).ToList()).Where(c=>c.Count>0).ToList();
                foreach(var pair in new List<Pt>[]{[place,side],[side,place]}){yield return [pair,..rest];yield return [..rest,pair];}
            }
        }
    }

    // Até esta quantidade de lantejoulas, compensa refazer trechos inteiros de uma peça do desenho.
    private const int Few=150;
    /// <summary>Tira as lantejoulas em volta de um vazio e preenche de novo; fica quando cobre mais. Sempre dá o mesmo resultado.</summary>
    private static List<List<Pt>> Rework(List<List<Pt>> chains,Field field,Pt[] valid,Barrier barrier,double step,double least,double diameter,CancellationToken token)
    {
        int covered=field.Seen(chains,token),count=chains.Sum(c=>c.Count);
        for(int n=0,left=Math.Clamp(2000/Math.Max(1,count),12,80);n<left&&covered<field.Points.Length*.998;n++){
            token.ThrowIfCancellationRequested();
            var over=field.Over(chains,token);var gaps=Enumerable.Range(0,over.Length).Where(i=>over[i]==0).ToArray();
            // Percorre os vazios em saltos regulares, com raios diferentes, sem sorteio.
            var center=field.Points[gaps[(int)(n*.618034%1*gaps.Length)]];double radius=diameter*(.7+.3*(n%4));
            var rest=chains.Select(c=>c.Where(p=>p.Distance(center)>=radius).ToList()).Where(c=>c.Count>0).ToList();
            // Só os lugares em volta do trecho refeito.
            var close=valid.Where(p=>p.Distance(center)<radius+diameter/2).ToArray();
            var next=Complete(Join(rest,step,diameter,token),field,close,step,least,diameter,token);
            int seen=field.Seen(next,token);
            // O ajuste fino só compensa quando o trecho refeito chega perto do melhor.
            if(seen<=covered-field.Points.Length/200)continue;
            next=Join(Settle(next,field,barrier,least,diameter,token),step,diameter,token);seen=field.Seen(next,token);
            if(seen>covered){chains=next;covered=seen;}
        }
        return chains;
    }

    /// <summary>Move um pouco as lantejoulas vizinhas de um vazio, só quando isso cobre mais. As outras ficam no lugar.</summary>
    private static List<List<Pt>> Settle(List<List<Pt>> chains,Field field,Barrier barrier,double least,double diameter,CancellationToken token)
    {
        var over=field.Over(chains,token);var holes=new Dictionary<(long,long),List<Pt>>();
        for(int n=0;n<over.Length;n++)if(over[n]==0&&!Near(holes,field.Points[n],diameter/4))Put(holes,field.Points[n],diameter/4);
        var wide=new Dictionary<(long,long),List<Pt>>();
        foreach(var p in holes.Values.SelectMany(c=>c))Put(wide,p,diameter);
        var result=chains.Select(c=>c.ToList()).ToList();var places=new Dictionary<(long,long),List<Pt>>();
        foreach(var p in result.SelectMany(c=>c))Put(places,p,least);
        foreach(double move in new[]{.2,.1,.05})foreach(var chain in result)for(int i=0;i<chain.Count;i++){
            token.ThrowIfCancellationRequested();
            if(!Near(wide,chain[i],diameter))continue;
            var from=chain[i];int best=0;var to=from;
            var under=field.Under(from);foreach(int n in under)over[n]--;
            places[((long)Math.Floor(from.X/least),(long)Math.Floor(from.Y/least))].Remove(from);
            int kept=under.Count(n=>over[n]==0);
            for(int turn=0;turn<12;turn++){
                var next=from+new Pt(Math.Cos(turn*Math.PI/6),Math.Sin(turn*Math.PI/6))*(diameter*move);
                if(Near(places,next,least))continue;
                int gain=field.Uncovered(next,over)-kept;
                if(gain>best&&barrier.Allows(next)){best=gain;to=next;}
            }
            chain[i]=to;Put(places,to,least);
            foreach(int n in field.Under(to))over[n]++;
        }
        return result;
    }

    /// <summary>Pontos da peça que as miçangas do contorno não cobrem, para comparar direções.</summary>
    private static Pt[] Sample(double minX,double maxX,double minY,double maxY,double diameter,Func<Pt,bool> inside,int samples,CancellationToken token,double parts=8)
    {
        double pace=Math.Max(diameter/parts,Math.Sqrt((maxX-minX)*(maxY-minY)/samples));
        int across=(int)((maxX-minX)/pace)+1,up=(int)((maxY-minY)/pace)+1;
        var result=new List<Pt>();
        for(int i=0;i<across;i++)for(int j=0;j<up;j++){
            token.ThrowIfCancellationRequested();
            var p=new Pt((minX+maxX)/2+(i-(across-1)/2d)*pace,(minY+maxY)/2+(j-(up-1)/2d)*pace);
            if(inside(p))result.Add(p);
        }
        return result.ToArray();
    }

    private static int Covered(Pt[] sample,List<List<Pt>> rows,double radius,CancellationToken token)
    {
        var cells=new Dictionary<(long,long),List<Pt>>();
        foreach(var p in rows.SelectMany(r=>r))Put(cells,p,radius);
        int count=0;
        foreach(var p in sample){token.ThrowIfCancellationRequested();if(Near(cells,p,radius))count++;}
        return count;
    }

    /// <summary>Liga as fileiras numa cadeia só onde a fixação não atinge peça já colocada.</summary>
    private static List<List<Pt>> Join(List<List<Pt>> rows,double step,double diameter,CancellationToken token)
    {
        double clear=diameter/2+.2,reach=SequinPlan.Reach(diameter);
        var laid=new Dictionary<(long,long),List<Pt>>();
        bool Clear(Pt p)=>!Near(laid,p,clear);
        Pt Toward(Pt from,Pt to)=>from+(to-from)*(reach/from.Distance(to));
        var chains=new List<List<Pt>>();
        foreach(var p in rows.SelectMany(r=>r)){
            token.ThrowIfCancellationRequested();
            var last=chains.Count>0?chains[^1][^1]:default;
            if(chains.Count>0&&last.Distance(p)<2*step&&Clear(Toward(last,p))){Put(laid,last,clear);chains[^1].Add(p);continue;}
            if(chains.Count>0)Put(laid,last,clear);
            chains.Add([p]);
        }
        laid.Clear();
        foreach(var chain in chains){
            var side=chain.Count==1?new Pt(reach,0):Toward(chain[0],chain[1])-chain[0];
            // Entrada da cadeia e, na peça única, também a saída: uma peça que não pode ser presa fica de fora.
            while(chain.Count>0&&(!Clear(chain[0]-side)||(chain.Count==1&&!Clear(chain[0]+side)))){
                chain.RemoveAt(0);
                if(chain.Count>0)side=chain.Count==1?new Pt(reach,0):Toward(chain[0],chain[1])-chain[0];
            }
            // Depois da última peça, a fixação segue na mesma direção.
            while(chain.Count>1&&chain[^1]*2-Toward(chain[^1],chain[^2]) is var end&&
                (!Clear(end)||chain.SkipLast(1).Any(p=>p.Distance(end)<clear)))chain.RemoveAt(chain.Count-1);
            foreach(var p in chain)Put(laid,p,clear);
        }
        chains.RemoveAll(c=>c.Count==0);
        return chains;
    }

    /// <summary>Trechos da horizontal em <paramref name="y"/> fora do raio de todos os obstáculos.</summary>
    private static List<(double From,double To)> Free(Obstacle[] edges,double y,CancellationToken token)
    {
        var blocked=new List<(double From,double To)>();
        foreach(var (a,b,radius) in edges){
            token.ThrowIfCancellationRequested();
            if(y<=Math.Min(a.Y,b.Y)-radius||y>=Math.Max(a.Y,b.Y)+radius)continue;
            double from=double.MaxValue,to=double.MinValue;
            void Reach(double x){from=Math.Min(from,x);to=Math.Max(to,x);}
            foreach(var p in new[]{a,b})
                if(radius*radius-(y-p.Y)*(y-p.Y) is >0 and var rest){Reach(p.X-Math.Sqrt(rest));Reach(p.X+Math.Sqrt(rest));}
            double length=a.Distance(b);
            if(length>0&&a.Y!=b.Y)foreach(int side in new[]{-1,1}){
                var shift=new Pt(a.Y-b.Y,b.X-a.X)*(side*radius/length);
                double t=(y-a.Y-shift.Y)/(b.Y-a.Y);
                if(t is >=0 and <=1)Reach(a.X+shift.X+(b.X-a.X)*t);
            }
            if(from<to)blocked.Add((from,to));
        }
        blocked.Sort();
        var free=new List<(double,double)>();
        if(blocked.Count==0)return free;
        double end=blocked[0].To;
        foreach(var (from,to) in blocked){
            if(from>=end-1e-9)free.Add((Math.Min(end,from),Math.Max(end,from)));
            end=Math.Max(end,to);
        }
        return free;
    }

    private static bool Near(Dictionary<(long,long),List<Pt>> cells,Pt p,double radius)
    {
        long x=(long)Math.Floor(p.X/radius),y=(long)Math.Floor(p.Y/radius);
        for(long i=x-1;i<=x+1;i++)for(long j=y-1;j<=y+1;j++)
            if(cells.TryGetValue((i,j),out var near)&&near.Any(q=>q.Distance(p)<radius-1e-9))return true;
        return false;
    }
    private static void Put(Dictionary<(long,long),List<Pt>> cells,Pt p,double radius)
    {
        var key=((long)Math.Floor(p.X/radius),(long)Math.Floor(p.Y/radius));
        if(!cells.TryGetValue(key,out var cell))cells[key]=cell=new();
        cell.Add(p);
    }
    private static bool Take(Dictionary<(long,long),List<Pt>> cells,Pt p,double separation)
    {
        if(Near(cells,p,separation))return false;
        Put(cells,p,separation);return true;
    }

    /// <summary>Trechos em que ao menos um lado da linha será bordado. Os contornos escolhidos vêm primeiro.</summary>
    private static List<Line> Lines(Drawing drawing,IReadOnlySet<int>? chosen,CancellationToken token)
    {
        var rings=drawing.Contours.Select((c,i)=>(c,i)).Where(x=>x.c.Closed&&x.c.Points.Count>1)
            .OrderBy(x=>chosen?.Contains(x.i)==false).ThenBy(x=>x.i).ToArray();
        long edges=rings.Sum(x=>(long)x.c.Points.Count);
        if(edges*edges*2>MaxWork)throw new InvalidOperationException("Limite de cálculo excedido; simplifique a arte.");
        var owners=new ContourOwners(drawing);
        bool Filled(Pt p){
            token.ThrowIfCancellationRequested();
            return owners.Fills(p)&&(chosen==null||(owners.At(p) is int owner&&chosen.Contains(owner)));
        }
        var lines=new List<Line>();
        foreach(var (contour,index) in rings){
            var p=contour.Points.Where((q,i)=>q!=contour.Points[(i+1)%contour.Points.Count]).ToArray();
            if(p.Length<2)continue;
            var used=p.Select((a,i)=>{
                var b=p[(i+1)%p.Length];double length=a.Distance(b);
                var normal=new Pt(a.Y-b.Y,b.X-a.X)*(Side/length);var middle=(a+b)*.5;
                return Filled(middle+normal)||Filled(middle-normal);
            }).ToArray();
            if(used.All(u=>u)){lines.Add(new(index,p,true));continue;}
            for(int i=0;i<p.Length;i++){
                if(!used[i]||used[(i+p.Length-1)%p.Length])continue;
                var part=new List<Pt>{p[i]};
                for(int j=i;used[j%p.Length];j++)part.Add(p[(j+1)%p.Length]);
                lines.Add(new(index,part,false));
            }
        }
        return lines;
    }

    /// <summary>Percorre uma linha pela distância desde o primeiro ponto.</summary>
    private sealed class Walk
    {
        private readonly double[] at;
        public Line Line { get; }
        public int Edges { get; }
        public double Length => at[Edges];
        public double this[int vertex] => at[vertex];
        public Walk(Line line){
            Line=line;var p=line.Points;Edges=line.Closed?p.Count:p.Count-1;at=new double[Edges+1];
            for(int i=0;i<Edges;i++)at[i+1]=at[i]+p[i].Distance(p[(i+1)%p.Count]);
        }
        public double Wrap(double s)=>!Line.Closed?s:s<0?s+Length:s>=Length?s-Length:s;
        public Pt Point(double s,out int edge){
            s=Wrap(s);
            edge=Array.BinarySearch(at,s);
            edge=Math.Clamp(edge<0?~edge-1:edge,0,Edges-1);
            var a=Line.Points[edge];var b=Line.Points[(edge+1)%Line.Points.Count];
            double t=Math.Clamp((s-at[edge])/(at[edge+1]-at[edge]),0,1);
            return t==0?a:t==1?b:a+(b-a)*t;
        }
    }

    /// <summary>Encontra a linha em frente e ajusta a posição das miçangas nas partes estreitas. Onde não cabem duas
    /// fileiras, uma no meio cobre as duas linhas. Onde cabem duas, mas nenhuma lantejoula entre elas, as miçangas
    /// se afastam para abrir espaço ou se aproximam para fechar o vão, sempre sobre a linha.</summary>
    private sealed class Facing
    {
        private readonly Dictionary<(long,long),HashSet<(Pt A,Pt B)>> cells=new();
        // Folga além da largura exata, para a lantejoula caber em toda a faixa e não só em um ponto.
        private const double Ease=.4;
        private readonly double reach,separation,room,open,close;
        private readonly ContourOwners owners;
        private readonly IReadOnlySet<int>? chosen;
        public Facing(Drawing drawing,IReadOnlySet<int>? chosen,List<Line> lines,double diameter,double separation,double room,CancellationToken token){
            this.separation=separation;this.room=room;this.chosen=chosen;owners=new(drawing);
            reach=Math.Max(separation,room+(room>0?Ease:0));open=diameter*.25;close=diameter*.4;long work=0;
            foreach(var line in lines)for(int i=0;i<(line.Closed?line.Points.Count:line.Points.Count-1);i++){
                token.ThrowIfCancellationRequested();
                var a=line.Points[i];var b=line.Points[(i+1)%line.Points.Count];
                double n=Math.Ceiling(a.Distance(b)/(reach/2))+1;
                if((work+=(long)Math.Min(n,MaxWork))>MaxWork/10)throw new InvalidOperationException("Limite de cálculo excedido; aumente o diâmetro da miçanga.");
                for(int k=0;k<=n;k++){
                    var key=Key(a+(b-a)*(k/n));
                    if(!cells.TryGetValue(key,out var cell))cells[key]=cell=new();
                    cell.Add((a,b));
                }
            }
        }
        private (long,long) Key(Pt p)=>((long)Math.Floor(p.X/reach),(long)Math.Floor(p.Y/reach));
        public Pt Middle(Walk walk,double s){
            var p=walk.Point(s,out int edge);
            var a=walk.Line.Points[edge];var b=walk.Line.Points[(edge+1)%walk.Line.Points.Count];
            var normal=new Pt(a.Y-b.Y,b.X-a.X)*(1/a.Distance(b));
            return p+normal*Shift(p,normal).Move;
        }
        /// <summary>Deslocamento da miçanga na direção da normal e quanto dele abre espaço para a lantejoula.</summary>
        private (double Move,double Opened) Shift(Pt p,Pt normal){
            double ahead=reach,behind=-reach;var (x,y)=Key(p);
            for(long i=x-2;i<=x+2;i++)for(long j=y-2;j<=y+2;j++){
                if(!cells.TryGetValue((i,j),out var cell))continue;
                foreach(var (c,d) in cell){
                    var v=d-c;double cross=normal.X*v.Y-normal.Y*v.X;
                    if(Math.Abs(cross)<1e-12)continue;
                    var w=c-p;double distance=(w.X*v.Y-w.Y*v.X)/cross,along=(w.X*normal.Y-w.Y*normal.X)/cross;
                    if(along is <0 or >1||Math.Abs(distance)<=1e-6)continue;
                    if(distance>0)ahead=Math.Min(ahead,distance-1e-9);else behind=Math.Max(behind,distance+1e-9);
                }
            }
            double best=ahead<=-behind?ahead:behind;
            if(Math.Abs(best)<separation)return (best/2,0);
            // Só dentro do bordado: o vão entre duas peças separadas não precisa de lantejoula.
            foreach(double width in ahead<=-behind?new[]{ahead,behind}:new[]{behind,ahead}){
                double size=Math.Abs(width);var middle=p+normal*(width/2);
                if(size>=room+Ease-1e-6||!owners.Fills(middle)||chosen!=null&&!(owners.At(middle) is { } owner&&chosen.Contains(owner)))continue;
                double needed=(room-size)/2;
                double wide=Math.Min(open,needed+Ease/2);
                return needed<=open?(-Math.Sign(width)*(wide+1e-6),wide):(Math.Sign(width)*Math.Min(close,(size-separation)/2),0);
            }
            return (0,0);
        }
        /// <summary>Quanto as miçangas se afastam da peça no ponto <paramref name="at"/> do segmento, para a lantejoula caber.</summary>
        public double Opened(Pt a,Pt b,double at)=>Shift(a+(b-a)*at,new Pt(a.Y-b.Y,b.X-a.X)*(1/a.Distance(b))).Opened;
    }

    /// <summary>Distância que os furos guardam das linhas, menor só onde as miçangas se afastaram delas.</summary>
    private static IEnumerable<Obstacle> Edges(Drawing drawing,Facing facing,double clearance,CancellationToken token)
    {
        foreach(var contour in drawing.Contours.Where(c=>c.Closed))for(int i=0;i<contour.Points.Count;i++){
            var a=contour.Points[i];var b=contour.Points[(i+1)%contour.Points.Count];double length=a.Distance(b);
            if(length==0){yield return new(a,b,clearance);continue;}
            int parts=(int)Math.Clamp(Math.Ceiling(length*2),1,10_000),from=0;
            double Radius(int k)=>clearance-Math.Max(facing.Opened(a,b,(double)k/parts),facing.Opened(a,b,(k+1d)/parts));
            double radius=Radius(0);
            for(int k=1;k<=parts;k++){
                token.ThrowIfCancellationRequested();
                double next=k<parts?Radius(k):double.NaN;
                if(Math.Abs(next-radius)<1e-6)continue;
                yield return new(a+(b-a)*((double)from/parts),a+(b-a)*((double)k/parts),radius);
                from=k;radius=next;
            }
        }
    }

    /// <summary>Acrescenta miçangas nos vãos em que nenhuma lantejoula cabe. Elas vêm por último, cada uma presa sozinha.</summary>
    public static SequinPlan Fillers(Drawing drawing,IReadOnlySet<int>? chosen,SequinPlan beads,SequinPlan sequins,double separation,double clearance,
        CancellationToken token=default)
    {
        double radius=beads.Diameter/2,reach=SequinPlan.Reach(beads.Diameter),point=sequins.Diameter/2+.25,clear=radius+.2;
        var owners=new ContourOwners(drawing);
        var centers=beads.Centers.ToList();var starts=beads.Starts!.ToList();var contours=beads.Contours!.ToList();
        var laid=new Dictionary<(long,long),List<Pt>>();var apart=new Dictionary<(long,long),List<Pt>>();var fixing=new Dictionary<(long,long),List<Pt>>();
        var holes=new Dictionary<(long,long),List<Pt>>();var points=new Dictionary<(long,long),List<Pt>>();var cover=new Dictionary<(long,long),List<Pt>>();
        void Lay(Pt p){Put(laid,p,radius);Put(apart,p,separation);Put(fixing,p,clear);}
        foreach(var p in centers)Lay(p);
        foreach(var p in sequins.Centers){Put(holes,p,clearance);Put(points,p,point);Put(cover,p,sequins.Diameter/2);}
        for(int index=0;index<drawing.Contours.Count;index++){
            var contour=drawing.Contours[index];
            if(!contour.Closed||contour.Points.Count<3||chosen?.Contains(index)==false)continue;
            bool Inside(Pt p)=>owners.At(p)==index&&owners.Fills(p);
            bool Fixed(Pt p)=>!Near(fixing,p,clear)&&!Near(points,p,point);
            bool Fits(Pt p)=>!Near(apart,p,separation)&&!Near(holes,p,clearance)&&Fixed(p-new Pt(reach,0))&&Fixed(p+new Pt(reach,0))&&Inside(p);
            var open=Sample(contour.Points.Min(p=>p.X),contour.Points.Max(p=>p.X),contour.Points.Min(p=>p.Y),contour.Points.Max(p=>p.Y),
                beads.Diameter,Inside,40_000,token).Where(p=>!Near(laid,p,radius)&&!Near(cover,p,sequins.Diameter/2)).ToArray();
            if(open.Length==0)continue;
            var field=new Field(open,radius);var over=new int[open.Length];
            // Uma peça inteira cobre estes pontos; o vão precisa valer ao menos meia.
            double spacing=Math.Max(beads.Diameter/8,Math.Sqrt((contour.Points.Max(p=>p.X)-contour.Points.Min(p=>p.X))*(contour.Points.Max(p=>p.Y)-contour.Points.Min(p=>p.Y))/40_000));
            double whole=Math.PI*radius*radius/(spacing*spacing);
            int Gain(Pt p)=>field.Uncovered(p,over);
            foreach(var (p,_) in open.Where(Fits).Select(p=>(p,Gain:Gain(p))).Where(e=>e.Gain*2>=whole).OrderByDescending(e=>e.Gain).ToArray()){
                token.ThrowIfCancellationRequested();
                if(Gain(p)*2<whole||!Fits(p))continue;
                if(centers.Count>=MaxItems)throw new InvalidOperationException("Limite de miçangas excedido; aumente o diâmetro ou a folga.");
                starts.Add(centers.Count);centers.Add(p);contours.Add(index);Lay(p);
                foreach(int n in field.Under(p))over[n]++;
            }
        }
        return new(beads.Diameter,centers){Starts=starts,Contours=contours};
    }

    private static List<Run> Runs(int index,Walk walk,Facing facing,double separation,CancellationToken token)
    {
        var line=walk.Line;var p=line.Points;double total=walk.Length;
        bool Corner(int i){
            if(!line.Closed&&i==0)return true;
            var u=p[i]-p[(i+p.Count-1)%p.Count];var v=p[(i+1)%p.Count]-p[i];
            return Math.Abs(Math.Atan2(u.X*v.Y-u.Y*v.X,u.X*v.X+u.Y*v.Y))*180/Math.PI>CornerDegrees;
        }
        // Cantos próximos demais, como a ponta reta de uma haste, dividem uma peça no meio deles.
        var groups=new List<(double From,double To)>();
        for(int i=0;i<walk.Edges;i++)if(Corner(i)){
            if(groups.Count>0&&walk[i]-groups[^1].From<separation)groups[^1]=(groups[^1].From,walk[i]);
            else groups.Add((walk[i],walk[i]));
        }
        if(line.Closed&&groups.Count>1&&groups[0].To+total-groups[^1].From<separation){
            groups[0]=(groups[^1].From-total,groups[0].To);groups.RemoveAt(groups.Count-1);
        }
        if(!line.Closed)while(groups.Count>1&&total-groups[^1].From<separation)groups.RemoveAt(groups.Count-1);
        var anchors=groups.Select(g=>line.Closed?(g.From+g.To)/2:g.From).ToList();
        bool corners=anchors.Count>0;
        if(!corners)anchors.Add(0);
        // Em linha fechada, o último trecho volta ao primeiro canto.
        anchors.Add(line.Closed?anchors[0]+total:total);
        var runs=new List<Run>();
        for(int k=0;k+1<anchors.Count;k++){
            double from=anchors[k],length=anchors[k+1]-from;
            double fine=Math.Ceiling(length/separation*16);
            if(!(fine<MaxItems*16d))throw new InvalidOperationException("Limite de miçangas excedido; aumente o diâmetro ou a folga.");
            var path=new Pt[(int)Math.Max(1,fine)+1];var at=new double[path.Length];
            for(int n=0;n<path.Length;n++){
                token.ThrowIfCancellationRequested();
                at[n]=from+length*n/(path.Length-1);
                path[n]=corners&&(n==0||n==path.Length-1)?walk.Point(walk.Wrap(at[n]),out _):facing.Middle(walk,at[n]);
            }
            runs.Add(new(index,path,at,corners));
        }
        return runs;
    }
}
