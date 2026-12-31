namespace BordadoLab.Core;

/// <summary>Geração geométrica experimental em unidades mm. Não emite comandos de máquina.</summary>
public static class FillPlanner
{
    private const int MaxRows=100_000, MaxItems=500_000;
    private const long MaxWork=120_000_000;
    private readonly record struct Edge(Pt A,Pt B);
    private sealed class Region
    {
        public readonly Edge[] Edges;
        public readonly double MinX,MaxX,MinY,MaxY;
        public Region(Drawing d,CancellationToken token){
            token.ThrowIfCancellationRequested();
            var polygons=d.Contours.Where(c=>c.Closed).ToArray();
            Edges=polygons.SelectMany(c=>Enumerable.Range(0,c.Points.Count)
                .Select(i=>{token.ThrowIfCancellationRequested();return new Edge(c.Points[i],c.Points[(i+1)%c.Points.Count]);})).ToArray();
            token.ThrowIfCancellationRequested();
            if(Edges.Length==0)return;
            MinX=Edges.Min(e=>e.A.X);MaxX=Edges.Max(e=>e.A.X);
            MinY=Edges.Min(e=>e.A.Y);MaxY=Edges.Max(e=>e.A.Y);
        }
        public List<double> Crossings(double y,CancellationToken token){
            var xs=new List<double>();
            foreach(var e in Edges){
                token.ThrowIfCancellationRequested();
                var a=e.A;var b=e.B;
                if((a.Y>y)!=(b.Y>y))xs.Add(a.X+(y-a.Y)*(b.X-a.X)/(b.Y-a.Y));
            }
            xs.Sort();token.ThrowIfCancellationRequested();
            if(xs.Count%2!=0)throw new InvalidOperationException("Região inválida: interseções ímpares.");
            return xs;
        }
        public bool Clear(Pt p,double radius,CancellationToken token){
            double r2=radius*radius;
            // Tolerância relativa: a margem não pode superar o próprio raio ao quadrado.
            double minDistanceSquared=r2*(1-1e-12);
            foreach(var e in Edges){
                token.ThrowIfCancellationRequested();
                if(p.X<Math.Min(e.A.X,e.B.X)-radius||p.X>Math.Max(e.A.X,e.B.X)+radius||
                   p.Y<Math.Min(e.A.Y,e.B.Y)-radius||p.Y>Math.Max(e.A.Y,e.B.Y)+radius)continue;
                var v=e.B-e.A;var w=p-e.A;double len=v.X*v.X+v.Y*v.Y;
                double t=len==0?0:Math.Clamp((w.X*v.X+w.Y*v.Y)/len,0,1);
                var q=w-v*t;
                if(q.X*q.X+q.Y*q.Y<minDistanceSquared)return false;
            }
            return true;
        }
    }
    private static void Positive(double n,string name){
        if(!double.IsFinite(n)||n<=0)throw new ArgumentOutOfRangeException(name,"Informe valor positivo e finito.");
    }
    private static int Rows(double height,double step){
        double n=Math.Ceiling(height/step);
        if(!double.IsFinite(n)||n>MaxRows)throw new InvalidOperationException("Limite de linhas de simulação excedido.");
        return (int)n;
    }
    private static void Work(long w){if(w>MaxWork)throw new InvalidOperationException("Limite de cálculo excedido; aumente o espaçamento.");}

    public static IReadOnlyList<TatamiRun> Tatami(Drawing d,double spacing,double maxLength,CancellationToken cancellationToken=default){
        var token=cancellationToken;token.ThrowIfCancellationRequested();
        Positive(spacing,nameof(spacing));Positive(maxLength,nameof(maxLength));
        var region=new Region(d,token);var runs=new List<TatamiRun>();if(region.Edges.Length==0)return runs;
        int rows=Rows(region.MaxY-region.MinY,spacing),items=0;
        Work((long)rows*region.Edges.Length);
        for(int row=0;row<rows;row++){
            token.ThrowIfCancellationRequested();
            double y=region.MinY+(row+0.5)*spacing;if(y>=region.MaxY)break;
            var xs=region.Crossings(y,token);
            for(int k=0;k<xs.Count/2;k++){
                int i=row%2==0?2*k:xs.Count-2-2*k;
                double a=xs[i],b=xs[i+1];if(b-a<1e-8)continue;
                if(row%2!=0)(a,b)=(b,a);
                double pieces=Math.Ceiling(Math.Abs(b-a)/maxLength);
                if(!double.IsFinite(pieces)||pieces+1>MaxItems-items)
                    throw new InvalidOperationException("Limite de pontos excedido.");
                int n=(int)pieces;
                var pts=new Pt[n+1];
                for(int j=0;j<=n;j++){token.ThrowIfCancellationRequested();pts[j]=new Pt(a+(b-a)*j/n,y);}
                items+=pts.Length;runs.Add(new TatamiRun(pts));
            }
        }
        token.ThrowIfCancellationRequested();
        return runs;
    }

    /// <summary>Trajetos seguidos, um em cima do outro, sem desvio: podem ser costurados de uma vez, de baixo para cima ou de cima para baixo.</summary>
    private sealed record Column(List<TatamiRun> Runs){public int Part;public bool Done;}
    // Acima disto, comparar todas as colunas custaria caro: vale a ordem em que aparecem, uma parte de cada vez.
    private const int MaxColumns=4000;

    /// <summary>Os mesmos trajetos em uma ordem com menos viagens: termina cada coluna antes de passar à próxima, e cada parte
    /// contínua da arte antes da seguinte.</summary>
    /// <param name="runs">Trajetos horizontais, na ordem das fileiras.</param>
    public static IReadOnlyList<TatamiRun> Ordered(IReadOnlyList<TatamiRun> runs,double spacing,CancellationToken token=default)
    {
        if(runs.Count<2)return runs;
        static double Left(TatamiRun r)=>Math.Min(r.Points[0].X,r.Points[^1].X);
        static double Right(TatamiRun r)=>Math.Max(r.Points[0].X,r.Points[^1].X);
        var rows=runs.Select((run,i)=>(run,i)).GroupBy(e=>e.run.Points[0].Y).OrderBy(g=>g.Key)
            .Select(g=>(Y:g.Key,Items:g.Select(e=>e.i).OrderBy(i=>Left(runs[i])).ToArray())).ToArray();
        // Ligações entre fileiras vizinhas que se sobrepõem na horizontal.
        var above=new List<int>[runs.Count];var below=new List<int>[runs.Count];
        for(int i=0;i<runs.Count;i++){above[i]=new();below[i]=new();}
        for(int r=0;r+1<rows.Length;r++){
            token.ThrowIfCancellationRequested();
            if(rows[r+1].Y-rows[r].Y>1.5*spacing)continue;
            var (one,two)=(rows[r].Items,rows[r+1].Items);
            for(int a=0,b=0;a<one.Length&&b<two.Length;){
                var (p,q)=(runs[one[a]],runs[two[b]]);
                if(Left(p)<Right(q)&&Left(q)<Right(p)){above[one[a]].Add(two[b]);below[two[b]].Add(one[a]);}
                if(Right(p)<Right(q))a++;else b++;
            }
        }
        var columns=new List<Column>();var column=new int[runs.Count];
        foreach(var row in rows)foreach(int i in row.Items){
            if(below[i].Count==1&&above[below[i][0]].Count==1)columns[column[i]=column[below[i][0]]].Runs.Add(runs[i]);
            else{column[i]=columns.Count;columns.Add(new([runs[i]]));}
        }
        // Colunas que se tocam formam uma parte contínua da arte.
        var root=Enumerable.Range(0,columns.Count).ToArray();
        int Root(int c){while(root[c]!=c)c=root[c]=root[root[c]];return c;}
        for(int i=0;i<runs.Count;i++)foreach(int j in above[i])root[Root(column[j])]=Root(column[i]);
        for(int c=0;c<columns.Count;c++)columns[c].Part=Root(c);

        var result=new List<TatamiRun>(runs.Count);
        void Take(Column next,bool down){
            next.Done=true;
            // De cima para baixo ou de baixo para cima, as fileiras vizinhas já alternam o sentido.
            result.AddRange(down?next.Runs.AsEnumerable().Reverse():next.Runs);
        }
        if(columns.Count>MaxColumns){
            foreach(var next in columns.OrderBy(c=>c.Part)){token.ThrowIfCancellationRequested();Take(next,false);}
            return result;
        }
        var parts=columns.GroupBy(c=>c.Part).ToDictionary(g=>g.Key,g=>g.ToList());
        static double Reach(TatamiRun run,Pt from)=>run.Points[0].Distance(from);
        // Começa na forma mais à esquerda: as outras seguem em volta dela, sem voltar.
        var current=parts.Values.MinBy(p=>p.Min(c=>c.Runs.Min(Left)))!;
        Take(current[0],false);
        for(int left=columns.Count-1;left>0;left--){
            token.ThrowIfCancellationRequested();
            var at=result[^1].Points[^1];
            if(current.All(c=>c.Done)){
                parts.Remove(current[0].Part);
                current=parts.Values.MinBy(p=>p.Min(c=>Math.Min(Reach(c.Runs[0],at),Reach(c.Runs[^1],at))))!;
            }
            var (next,down)=current.Where(c=>!c.Done).SelectMany(c=>new[]{(c,false),(c,true)}).MinBy(e=>Reach(e.Item2?e.c.Runs[^1]:e.c.Runs[0],at));
            Take(next,down);
        }
        return result;
    }

    public static SequinPlan Sequins(Drawing d,double diameter,double gap,CancellationToken cancellationToken=default){
        var token=cancellationToken;token.ThrowIfCancellationRequested();
        Positive(diameter,nameof(diameter));
        if(!double.IsFinite(gap)||gap<0)throw new ArgumentOutOfRangeException(nameof(gap));
        double pitch=diameter+gap;Positive(pitch,nameof(gap));
        double h=pitch*Math.Sqrt(3)/2,r=diameter/2;
        var region=new Region(d,token);var centers=new List<Pt>();if(region.Edges.Length==0)return new(diameter,centers);
        int rows=Rows(region.MaxY-region.MinY,h);
        double cols=Math.Ceiling((region.MaxX-region.MinX)/pitch)+2;
        if(cols>MaxItems||cols*rows>MaxItems)throw new InvalidOperationException("Limite de candidatos excedido.");
        Work((long)(cols*rows+rows)*region.Edges.Length);
        for(int row=0;row<rows;row++){
            token.ThrowIfCancellationRequested();
            double y=region.MinY+r+row*h;if(y>region.MaxY-r+1e-9)break;
            var xs=region.Crossings(y,token);
            double origin=region.MinX+r+(row%2)*pitch/2;
            for(int i=0;i<xs.Count;i+=2){
                int from=(int)Math.Max(0,Math.Ceiling((xs[i]+r-origin)/pitch-1e-9));
                int to=(int)Math.Floor((xs[i+1]-r-origin)/pitch+1e-9);
                for(int col=from;col<=to;col++){
                    token.ThrowIfCancellationRequested();
                    var p=new Pt(origin+col*pitch,y);
                    if(region.Clear(p,r,token))centers.Add(p);
                }
            }
        }
        token.ThrowIfCancellationRequested();
        return new(diameter,centers);
    }
}
