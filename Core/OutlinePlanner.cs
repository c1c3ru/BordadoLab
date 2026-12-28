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
    private readonly record struct Spot(double S,bool Corner);

    /// <summary>Passo que cobre o fundo sem a agulha atingir a peça anterior, em centésimos de mm.</summary>
    public static double SuggestedStep(double diameter)=>Math.Ceiling(Math.Max(diameter*.75,LeastStep(diameter))*100-1e-6)/100;

    /// <summary>A agulha entra no centro da peça seguinte: ele precisa ficar fora da peça já colocada.</summary>
    public static double LeastStep(double diameter)=>diameter/2+.4;

    /// <param name="chosen">Contornos escolhidos, ou nulo para todos.</param>
    /// <param name="pitch">Passo desejado; o usado entre dois cantos é igual ou um pouco maior.</param>
    /// <param name="separation">Menor distância aceita entre duas peças quaisquer.</param>
    public static SequinPlan Beads(Drawing drawing,IReadOnlySet<int>? chosen,double diameter,double pitch,double separation,
        CancellationToken token=default)
    {
        token.ThrowIfCancellationRequested();
        if(!double.IsFinite(pitch)||!double.IsFinite(separation)||separation<=0||pitch<separation)
            throw new ArgumentOutOfRangeException(nameof(pitch),"Folga entre miçangas inválida.");
        var lines=Lines(drawing,chosen,token);
        var walks=lines.Select(line=>new Walk(line)).ToArray();
        var facing=new Facing(lines,separation,token);
        var kept=lines.Select(_=>new List<(double S,Pt At)>()).ToArray();
        var cells=new Dictionary<(long,long),List<Pt>>();
        int total=0;
        void Try(int line,double s,bool corner){
            token.ThrowIfCancellationRequested();
            var at=corner?walks[line].Point(s,out _):facing.Middle(walks[line],s);
            if(!Take(cells,at,separation))return;
            if(++total>MaxItems)throw new InvalidOperationException("Limite de miçangas excedido; aumente o diâmetro ou a folga.");
            kept[line].Add((s,at));
        }
        var spots=walks.Select(walk=>Spots(walk,facing,pitch,separation,token)).ToArray();
        // Os cantos definem o desenho e têm prioridade. Uma linha comum a duas peças fica com uma só fileira.
        foreach(bool corners in new[]{true,false})
            for(int i=0;i<spots.Length;i++)foreach(var spot in spots[i])if(spot.Corner==corners)Try(i,spot.S,corners);
        // Onde uma peça não coube na posição regular, usa a primeira posição livre da linha.
        double fine=separation/8;
        for(int i=0;i<walks.Length;i++)for(double s=0;s<walks[i].Length;s+=fine)Try(i,s,false);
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
    public static SequinPlan Rows(Drawing drawing,IReadOnlySet<int>? chosen,SequinPlan beads,double diameter,double step,double clearance,
        CancellationToken token=default)
    {
        double least=LeastStep(diameter),point=diameter/2+.25;
        var owners=new ContourOwners(drawing);
        var obstacles=drawing.Contours.Where(c=>c.Closed).SelectMany(c=>c.Points.Select((a,i)=>
                new Obstacle(a,c.Points[(i+1)%c.Points.Count],clearance)))
            .Concat(beads.Centers.Select(p=>new Obstacle(p,p,clearance)))
            // As miçangas vêm depois: a fixação delas não pode atingir uma lantejoula já colocada.
            .Concat(beads.FixingPoints().Select(p=>new Obstacle(p,p,point))).ToArray();
        var centers=new List<Pt>();var starts=new List<int>();long work=0;
        for(int index=0;index<drawing.Contours.Count;index++){
            var contour=drawing.Contours[index];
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
            bool turn=cost*Angles.Length<MaxWork/20;
            var sample=turn?Sample(minX,maxX,minY,maxY,diameter,Inside,near,token):[];
            List<List<Pt>> best=[];int covered=-1;
            // A cobertura é medida só com as peças que a agulha consegue prender.
            void Compare(List<List<Pt>> rows){
                var chains=Join(rows,step,diameter,token);
                int seen=sample.Length==0?chains.Sum(c=>c.Count):Covered(sample,chains,diameter/2,token);
                // A diferença mínima mantém a horizontal quando a direção não importa.
                if(covered<0||seen>covered+sample.Length/100){best=chains;covered=seen;}
            }
            foreach(double angle in turn?Angles.Append(Longest(contour)):[0d])
                Compare(Fill(near,Turn.By(angle,middle),minX,maxX,minY,maxY,step,least,diameter,Inside,MaxItems-centers.Count,token));
            if(turn)Compare(Echo(contour,near,step,least,clearance,Inside,token));
            foreach(var chain in best){starts.Add(centers.Count);centers.AddRange(chain);}
        }
        return new(diameter,centers){Starts=starts};
    }

    private static readonly double[] Angles=[0,90,45,135,30,60,120,150,15,75,105,165];
    private readonly record struct Obstacle(Pt A,Pt B,double Radius);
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
        double diameter,Func<Pt,bool> inside,int limit,CancellationToken token)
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
        int parts=Parts(high-low,step,least),count=0;
        for(int row=0;row<=parts;row++){
            double y=parts==0?(low+high)/2:low+(high-low)*row/parts;
            var line=new List<Pt>();
            foreach(var (from,to) in At(y)){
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
    private static List<List<Pt>> Echo(Contour contour,Obstacle[] near,double step,double least,double clearance,Func<Pt,bool> inside,CancellationToken token)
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

    /// <summary>Pontos da peça que as miçangas do contorno não cobrem, para comparar direções.</summary>
    private static Pt[] Sample(double minX,double maxX,double minY,double maxY,double diameter,Func<Pt,bool> inside,Obstacle[] near,CancellationToken token)
    {
        double pace=Math.Max(diameter/5,Math.Sqrt((maxX-minX)*(maxY-minY)/6000));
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
        public Pt Point(double s,out int edge){
            if(s>=Length&&Line.Closed)s-=Length;
            edge=Array.BinarySearch(at,s);
            edge=Math.Clamp(edge<0?~edge-1:edge,0,Edges-1);
            var a=Line.Points[edge];var b=Line.Points[(edge+1)%Line.Points.Count];
            double t=Math.Clamp((s-at[edge])/(at[edge+1]-at[edge]),0,1);
            return t==0?a:t==1?b:a+(b-a)*t;
        }
    }

    /// <summary>Encontra a linha em frente. Onde duas linhas ficam próximas demais para duas fileiras,
    /// uma fileira no meio cobre as duas.</summary>
    private sealed class Facing
    {
        private readonly Dictionary<(long,long),HashSet<(Pt A,Pt B)>> cells=new();
        private readonly double reach;
        public Facing(List<Line> lines,double reach,CancellationToken token){
            this.reach=reach;long work=0;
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
            double best=reach;var (x,y)=Key(p);
            for(long i=x-2;i<=x+2;i++)for(long j=y-2;j<=y+2;j++){
                if(!cells.TryGetValue((i,j),out var cell))continue;
                foreach(var (c,d) in cell){
                    var v=d-c;double cross=normal.X*v.Y-normal.Y*v.X;
                    if(Math.Abs(cross)<1e-12)continue;
                    var w=c-p;double distance=(w.X*v.Y-w.Y*v.X)/cross,along=(w.X*normal.Y-w.Y*normal.X)/cross;
                    if(along is >=0 and <=1&&Math.Abs(distance)>1e-6&&Math.Abs(distance)<Math.Abs(best)-1e-9)best=distance;
                }
            }
            return Math.Abs(best)<reach?p+normal*(best/2):p;
        }
    }

    private static List<Spot> Spots(Walk walk,Facing facing,double pitch,double separation,CancellationToken token)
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
        var spots=new List<Spot>();
        double Wrap(double s)=>s<0?s+total:line.Closed&&s>=total?s-total:s;
        for(int k=0;k+1<anchors.Count;k++){
            double from=anchors[k],length=anchors[k+1]-from;
            double fine=Math.Ceiling(length/separation*16);
            if(!(fine<MaxItems*16d))throw new InvalidOperationException("Limite de miçangas excedido; aumente o diâmetro ou a folga.");
            var path=new Pt[(int)Math.Max(1,fine)+1];
            for(int n=0;n<path.Length;n++){
                token.ThrowIfCancellationRequested();
                double s=Wrap(from+length*n/(path.Length-1));
                path[n]=corners&&(n==0||n==path.Length-1)?walk.Point(s,out _):facing.Middle(walk,s);
            }
            spots.Add(new(Wrap(from),corners));
            foreach(double at in Even(path,pitch,pitch,token))spots.Add(new(Wrap(from+length*at/(path.Length-1)),false));
        }
        if(!line.Closed)spots.Add(new(total,true));
        return spots;
    }
}
