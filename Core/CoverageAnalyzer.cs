namespace BordadoLab.Core;

[Flags] public enum FillMaterial { None=0,Thread=1,Sequins=2,Beads=4 }
public enum CoverageRole { OpenExcluded,Fillable,Hole,Ambiguous,Unresolved,NotChosen }
public sealed record ContourCoverage(int Number,CoverageRole Role,int ThreadPositions,int SequinPositions,int BeadPositions,FillMaterial Missing);
public sealed record CoverageReport(IReadOnlyList<ContourCoverage> Contours,FillMaterial Selected,bool BudgetExceeded,int UnassignedPositions)
{
    public bool HasWarnings => BudgetExceeded || UnassignedPositions!=0 || Contours.Any(c=>
        c.Role is CoverageRole.OpenExcluded or CoverageRole.Ambiguous or CoverageRole.Unresolved || c.Missing!=FillMaterial.None);
}

/// <summary>Diagnóstico conservador do plano existente; não preenche, une ou altera contornos.</summary>
public static class CoverageAnalyzer
{
    private const double Epsilon=1e-8;
    private enum Location { Outside,Inside,Boundary }
    private sealed class WorkLimitException : Exception { }
    private sealed class Budget(long limit,CancellationToken token)
    {
        private long remaining=limit;
        public void Step(){token.ThrowIfCancellationRequested();if(--remaining<0)throw new WorkLimitException();}
    }
    private readonly record struct Box(double MinX,double MinY,double MaxX,double MaxY)
    {
        public bool Contains(Pt p)=>p.X>=MinX-Epsilon&&p.X<=MaxX+Epsilon&&p.Y>=MinY-Epsilon&&p.Y<=MaxY+Epsilon;
        public bool Overlaps(Box b)=>MinX<=b.MaxX+Epsilon&&MaxX+Epsilon>=b.MinX&&MinY<=b.MaxY+Epsilon&&MaxY+Epsilon>=b.MinY;
        public static Box Segment(Pt a,Pt b)=>new(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
    }
    private sealed class Ring(int index,IReadOnlyList<Pt> points)
    {
        public int Index {get;}=index;
        public IReadOnlyList<Pt> Points {get;}=points;
        public Box Bounds {get;}=new(points.Min(p=>p.X),points.Min(p=>p.Y),points.Max(p=>p.X),points.Max(p=>p.Y));
        public int Depth {get;set;}
        public bool Ambiguous {get;set;}
    }
    private sealed class Groups(int count)
    {
        private readonly int[] parents=Enumerable.Range(0,count).ToArray();
        public int Find(int i){
            while(parents[i]!=i){parents[i]=parents[parents[i]];i=parents[i];}
            return i;
        }
        public void Union(int i,int j){i=Find(i);j=Find(j);if(i!=j)parents[j]=i;}
    }

    public static CoverageReport Analyze(Drawing drawing,MaterialPlan plan,long workLimit=20_000_000,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(drawing);ArgumentNullException.ThrowIfNull(plan);
        if(workLimit<=0)throw new ArgumentOutOfRangeException(nameof(workLimit));
        var selection=(plan.Runs!=null?FillMaterial.Thread:FillMaterial.None)|
            (plan.Sequins!=null?FillMaterial.Sequins:FillMaterial.None)|
            (plan.Beads!=null?FillMaterial.Beads:FillMaterial.None);
        var entries=drawing.Contours.Select((c,i)=>new ContourCoverage(i+1,c.Closed?CoverageRole.Unresolved:
            CoverageRole.OpenExcluded,0,0,0,FillMaterial.None)).ToArray();
        // Buraco segue identificado: nada é gerado nele, marcado ou não.
        CoverageRole Seen(int index,CoverageRole role)=>
            role==CoverageRole.Hole||plan.Contours?.Contains(index)!=false?role:CoverageRole.NotChosen;
        var rings=drawing.Contours.Select((c,i)=>(c,i)).Where(x=>x.c.Closed).Select(x=>
            new Ring(x.i,x.c.Points)).ToArray();
        var budget=new Budget(workLimit,cancellationToken);
        try{
            var groups=new Groups(rings.Length);
            foreach(var ring in rings)ring.Ambiguous=!Simple(ring,budget);
            for(int i=0;i<rings.Length;i++)
            for(int j=i+1;j<rings.Length;j++){
                budget.Step();
                var a=rings[i];var b=rings[j];
                if(!a.Bounds.Overlaps(b.Bounds))continue;
                // Agrupar também caixas sobrepostas sem cruzamento: se houver ambiguidade
                // em qualquer parte, não inferir a topologia dos outros anéis do grupo.
                groups.Union(i,j);
                if(a.Ambiguous||b.Ambiguous)continue;
                if(Intersect(a,b,budget)){a.Ambiguous=b.Ambiguous=true;continue;}
                var ab=Locate(a,b.Points[0],budget);var ba=Locate(b,a.Points[0],budget);
                if(ab==Location.Boundary||ba==Location.Boundary||(ab==Location.Inside&&ba==Location.Inside)){
                    a.Ambiguous=b.Ambiguous=true;continue;
                }
                if(ab==Location.Inside)b.Depth++;
                if(ba==Location.Inside)a.Depth++;
            }
            var uncertain=new HashSet<int>();
            for(int i=0;i<rings.Length;i++)if(rings[i].Ambiguous)uncertain.Add(groups.Find(i));
            var counts=new int[rings.Length,3];
            int unassigned=0;
            void Assign(Pt p,int material,int positions,bool row=false){
                int best=-1,candidate=-1;
                for(int i=0;i<rings.Length;i++){
                    budget.Step();
                    var ring=rings[i];
                    if(!ring.Bounds.Contains(p))continue;
                    int group=groups.Find(i);candidate=group;
                    if(uncertain.Contains(group))continue;
                    var location=row?LocateRow(ring,p,budget):Locate(ring,p,budget);
                    if(location==Location.Boundary){uncertain.Add(group);break;}
                    if(location==Location.Inside&&(best<0||ring.Depth>rings[best].Depth))best=i;
                }
                if(best>=0&&!uncertain.Contains(groups.Find(best))&&rings[best].Depth%2==0){
                    counts[best,material]+=positions;return;
                }
                if(candidate>=0)uncertain.Add(candidate);
                unassigned+=positions;
            }
            if(plan.Runs is { } runs)foreach(var run in runs){
                // O Tatami existente produz segmentos horizontais independentes,
                // com extremidades na fronteira; seu ponto médio identifica o intervalo.
                // A linha pode tangenciar um vértice ou coincidir com uma borda sem
                // que haja dúvida: vale a mesma paridade usada para gerar o trajeto.
                var a=run.Points[0];var b=run.Points[^1];
                Assign((a+b)*.5,0,run.Points.Count,row:true);
            }
            if(plan.Sequins is { } s)foreach(var p in s.Centers)Assign(p,1,1);
            // Miçangas sobre a linha já trazem o contorno; a posição na borda não é uma dúvida.
            var outline=new int[drawing.Contours.Count];
            if(plan.Beads?.Contours is { } lines)foreach(int line in lines){budget.Step();outline[line]++;}
            else if(plan.Beads is { } bds)foreach(var p in bds.Centers)Assign(p,2,1);

            for(int i=0;i<rings.Length;i++){
                budget.Step();
                var ring=rings[i];
                CoverageRole role=ring.Ambiguous?CoverageRole.Ambiguous:uncertain.Contains(groups.Find(i))?
                    CoverageRole.Unresolved:ring.Depth%2==0?CoverageRole.Fillable:CoverageRole.Hole;
                int thread=counts[i,0],seq=counts[i,1],beads=counts[i,2];
                role=Seen(ring.Index,role);
                if(role!=CoverageRole.Fillable){
                    unassigned+=thread+seq+beads;
                    thread=seq=beads=0;
                }
                beads+=outline[ring.Index];
                FillMaterial missing=FillMaterial.None;
                if(role==CoverageRole.Fillable){
                    if(selection.HasFlag(FillMaterial.Thread)&&thread==0)missing|=FillMaterial.Thread;
                    if(selection.HasFlag(FillMaterial.Sequins)&&seq==0)missing|=FillMaterial.Sequins;
                    if(selection.HasFlag(FillMaterial.Beads)&&beads==0)missing|=FillMaterial.Beads;
                }
                entries[ring.Index]=new(ring.Index+1,role,thread,seq,beads,missing);
            }
            cancellationToken.ThrowIfCancellationRequested();
            return new(entries,selection,false,unassigned);
        }catch(WorkLimitException){
            cancellationToken.ThrowIfCancellationRequested();
            // Nenhum resultado parcial pode se apresentar como região comprovada.
            var total=(plan.Runs?.Sum(r=>r.Points.Count)??0)+(plan.Sequins?.Centers.Count??0)+(plan.Beads?.Centers.Count??0);
            for(int i=0;i<entries.Length;i++)
                if(drawing.Contours[i].Closed)entries[i]=new(i+1,Seen(i,CoverageRole.Unresolved),0,0,0,FillMaterial.None);
            return new(entries,selection,true,total);
        }
    }

    private static bool Simple(Ring ring,Budget budget)
    {
        var p=ring.Points;int n=p.Count;
        if(n<3)return false;
        double area=0;
        for(int i=0;i<n;i++){
            budget.Step();
            var a=p[i];var prev=p[(i+n-1)%n];var next=p[(i+1)%n];
            if(a.Distance(next)<=Epsilon)return false;
            var u=prev-a;var v=next-a;
            if(Orientation(a,prev,next)==0&&u.X*v.X+u.Y*v.Y>0)return false;
            var x=a-p[0];var y=next-p[0];
            area+=x.X*y.Y-x.Y*y.X;
        }
        if(Math.Abs(area)<=Epsilon*Epsilon)return false;
        for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){
            budget.Step();
            if(j==i+1||(i==0&&j==n-1))continue;
            if(SegmentsTouch(p[i],p[(i+1)%n],p[j],p[(j+1)%n]))return false;
        }
        return true;
    }

    private static bool Intersect(Ring a,Ring b,Budget budget)
    {
        var p=a.Points;var q=b.Points;
        for(int i=0;i<p.Count;i++)for(int j=0;j<q.Count;j++){
            budget.Step();
            if(SegmentsTouch(p[i],p[(i+1)%p.Count],q[j],q[(j+1)%q.Count]))return true;
        }
        return false;
    }

    private static int Orientation(Pt a,Pt b,Pt c)
    {
        var v=b-a;var w=c-a;
        double cross=v.X*w.Y-v.Y*w.X;
        double tolerance=Epsilon*Math.Sqrt(v.X*v.X+v.Y*v.Y);
        return Math.Abs(cross)<=tolerance?0:cross<0?-1:1;
    }
    private static bool SegmentsTouch(Pt a,Pt b,Pt c,Pt d)
    {
        var ab=Box.Segment(a,b);var cd=Box.Segment(c,d);
        if(!ab.Overlaps(cd))return false;
        int ac=Orientation(a,b,c),ad=Orientation(a,b,d),ca=Orientation(c,d,a),cb=Orientation(c,d,b);
        return (ac==0&&ab.Contains(c))||(ad==0&&ab.Contains(d))||
            (ca==0&&cd.Contains(a))||(cb==0&&cd.Contains(b))||
            (ac*ad<0&&ca*cb<0);
    }
    // Regra semiaberta de FillPlanner.Region.Crossings, sem o caso de fronteira.
    private static Location LocateRow(Ring ring,Pt p,Budget budget)
    {
        if(!ring.Bounds.Contains(p))return Location.Outside;
        bool inside=false;
        var points=ring.Points;
        for(int i=0;i<points.Count;i++){
            budget.Step();
            if(CrossesRight(points[i],points[(i+1)%points.Count],p))inside=!inside;
        }
        return inside?Location.Inside:Location.Outside;
    }
    private static bool CrossesRight(Pt a,Pt b,Pt p)=>
        (a.Y>p.Y)!=(b.Y>p.Y)&&p.X<a.X+(p.Y-a.Y)*(b.X-a.X)/(b.Y-a.Y);
    private static Location Locate(Ring ring,Pt p,Budget budget)
    {
        if(!ring.Bounds.Contains(p))return Location.Outside;
        bool inside=false;
        var points=ring.Points;
        for(int i=0;i<points.Count;i++){
            budget.Step();
            var a=points[i];var b=points[(i+1)%points.Count];
            if(Box.Segment(a,b).Contains(p)&&Orientation(a,b,p)==0)return Location.Boundary;
            if(CrossesRight(a,b,p))inside=!inside;
        }
        return inside?Location.Inside:Location.Outside;
    }
}
