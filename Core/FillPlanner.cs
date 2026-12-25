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
