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
    private readonly record struct Spot(Pt At,bool Corner);

    /// <param name="chosen">Contornos escolhidos, ou nulo para todos.</param>
    /// <param name="pitch">Passo desejado; o usado entre dois cantos é igual ou um pouco maior.</param>
    /// <param name="separation">Menor distância aceita entre duas peças quaisquer.</param>
    public static SequinPlan Beads(Drawing drawing,IReadOnlySet<int>? chosen,double diameter,double pitch,double separation,
        CancellationToken token=default)
    {
        token.ThrowIfCancellationRequested();
        if(!double.IsFinite(pitch)||!double.IsFinite(separation)||separation<=0||pitch<separation)
            throw new ArgumentOutOfRangeException(nameof(pitch),"Folga entre miçangas inválida.");
        var placed=Lines(drawing,chosen,token).Select(line=>(line,spots:Spots(line,pitch,separation,token))).ToArray();
        var kept=placed.Select(x=>new bool[x.spots.Count]).ToArray();
        var cells=new Dictionary<(long,long),List<Pt>>();
        // Os cantos definem o desenho e têm prioridade. Uma linha comum a duas peças fica com uma só fileira.
        foreach(bool corners in new[]{true,false})
            for(int i=0;i<placed.Length;i++)for(int j=0;j<kept[i].Length;j++){
                token.ThrowIfCancellationRequested();
                var spot=placed[i].spots[j];
                if(spot.Corner==corners)kept[i][j]=Take(cells,spot.At,separation);
            }
        var centers=new List<Pt>();var starts=new List<int>();var contours=new List<int>();
        for(int i=0;i<placed.Length;i++){
            bool open=false;
            for(int j=0;j<kept[i].Length;j++){
                if(!kept[i][j])continue;
                var at=placed[i].spots[j].At;
                if(!open||centers[^1].Distance(at)>=2*pitch)starts.Add(centers.Count);
                open=true;centers.Add(at);contours.Add(placed[i].line.Contour);
            }
        }
        return new(diameter,centers){Starts=starts,Contours=contours};
    }

    /// <summary>Fileiras horizontais em vaivém, centralizadas em cada peça. Todo centro fica a pelo menos
    /// <paramref name="clearance"/> de todas as linhas da arte.</summary>
    public static SequinPlan Rows(Drawing drawing,IReadOnlySet<int>? chosen,double diameter,double step,double clearance,
        CancellationToken token=default)
    {
        var owners=new ContourOwners(drawing);
        var edges=drawing.Contours.Where(c=>c.Closed).SelectMany(c=>c.Points.Select((a,i)=>(a,c.Points[(i+1)%c.Points.Count]))).ToArray();
        var centers=new List<Pt>();var starts=new List<int>();long work=0;
        for(int index=0;index<drawing.Contours.Count;index++){
            var contour=drawing.Contours[index];
            if(!contour.Closed||contour.Points.Count<3||chosen?.Contains(index)==false)continue;
            double bottom=contour.Points.Min(p=>p.Y),height=contour.Points.Max(p=>p.Y)-bottom;
            double count=Math.Floor((height-2*clearance)/step+1e-9)+1;
            if(!(count>=1))continue;
            work+=(long)Math.Min(count,MaxWork)*edges.Length;
            if(work>MaxWork)throw new InvalidOperationException("Limite de cálculo excedido; aumente o passo entre lantejoulas.");
            for(int row=0;row<count;row++){
                double y=bottom+height/2+(row-(count-1)/2)*step;
                var line=new List<Pt>();
                foreach(var (from,to) in Free(edges,y,clearance,token)){
                    // Um trecho livre não cruza linha alguma; o meio dele identifica a peça.
                    var middle=new Pt((from+to)/2,y);
                    if(owners.At(middle)!=index||!owners.Fills(middle))continue;
                    double left=line.Count==0?from:Math.Max(from,line[^1].X+step);
                    double pieces=Math.Floor((to-left)/step+1e-9)+1;
                    if(!(pieces>=1))continue;
                    if(pieces>MaxItems-centers.Count-line.Count)
                        throw new InvalidOperationException("Limite de lantejoulas excedido; aumente o passo.");
                    double origin=(left+to-(pieces-1)*step)/2;
                    for(int n=0;n<pieces;n++)line.Add(new(origin+n*step,y));
                }
                if(row%2!=0)line.Reverse();
                for(int n=0;n<line.Count;n++){
                    // Trechos próximos seguem na mesma cadeia: uma entrada nova atingiria a peça anterior.
                    if(n==0||line[n].Distance(line[n-1])>=2*step)starts.Add(centers.Count);
                    centers.Add(line[n]);
                }
            }
        }
        return new(diameter,centers){Starts=starts};
    }

    /// <summary>Trechos da horizontal em <paramref name="y"/> a pelo menos <paramref name="radius"/> de todas as arestas.</summary>
    private static List<(double From,double To)> Free((Pt A,Pt B)[] edges,double y,double radius,CancellationToken token)
    {
        var blocked=new List<(double From,double To)>();
        foreach(var (a,b) in edges){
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

    private static bool Take(Dictionary<(long,long),List<Pt>> cells,Pt p,double separation)
    {
        long x=(long)Math.Floor(p.X/separation),y=(long)Math.Floor(p.Y/separation);
        for(long i=x-1;i<=x+1;i++)for(long j=y-1;j<=y+1;j++)
            if(cells.TryGetValue((i,j),out var near)&&near.Any(q=>q.Distance(p)<separation-1e-9))return false;
        if(!cells.TryGetValue((x,y),out var cell))cells[(x,y)]=cell=new();
        cell.Add(p);return true;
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

    private static List<Spot> Spots(Line line,double pitch,double separation,CancellationToken token)
    {
        var p=line.Points;int edges=line.Closed?p.Count:p.Count-1;
        var at=new double[edges+1];
        for(int i=0;i<edges;i++)at[i+1]=at[i]+p[i].Distance(p[(i+1)%p.Count]);
        double total=at[edges];
        var anchors=new List<double>();
        bool Corner(int i){
            if(!line.Closed&&i==0)return true;
            var u=p[i]-p[(i+p.Count-1)%p.Count];var v=p[(i+1)%p.Count]-p[i];
            return Math.Abs(Math.Atan2(u.X*v.Y-u.Y*v.X,u.X*v.X+u.Y*v.Y))*180/Math.PI>CornerDegrees;
        }
        for(int i=0;i<edges;i++)
            if(Corner(i)&&(anchors.Count==0||(at[i]-anchors[^1]>=separation&&
                (line.Closed?anchors[0]+total-at[i]:total-at[i])>=separation)))anchors.Add(at[i]);
        bool corners=anchors.Count>0;
        if(!corners)anchors.Add(0);
        // Em linha fechada, o último trecho volta ao primeiro canto.
        anchors.Add(line.Closed?anchors[0]+total:total);
        var spots=new List<Spot>();int edge=0;
        Pt Point(double s){
            if(s>=total&&line.Closed){s-=total;}
            if(s<at[edge])edge=0;
            while(edge<edges-1&&at[edge+1]<=s)edge++;
            var a=p[edge];var b=p[(edge+1)%p.Count];
            double t=Math.Clamp((s-at[edge])/(at[edge+1]-at[edge]),0,1);
            return t==0?a:t==1?b:a+(b-a)*t;
        }
        for(int k=0;k+1<anchors.Count;k++){
            double from=anchors[k],length=anchors[k+1]-from;
            double pieces=Math.Max(1,Math.Floor(length/pitch+1e-9));
            if(!double.IsFinite(pieces)||pieces>MaxItems-spots.Count)
                throw new InvalidOperationException("Limite de miçangas excedido; aumente o diâmetro ou a folga.");
            for(int n=0;n<pieces;n++){
                token.ThrowIfCancellationRequested();
                spots.Add(new(Point(from+length*n/pieces),corners&&n==0));
            }
        }
        if(!line.Closed)spots.Add(new(p[^1],true));
        return spots;
    }
}
