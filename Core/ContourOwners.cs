namespace BordadoLab.Core;

/// <summary>Atribui cada ponto ao menor contorno fechado que o contém. Separa peças que
/// encostam, se cruzam ou ficam uma dentro da outra sem unir ou modificar contornos.</summary>
public sealed class ContourOwners
{
    private sealed record Ring(int Index,IReadOnlyList<Pt> Points,double MinX,double MaxX,double MinY,double MaxY,double Area);
    private readonly Ring[] rings;

    public ContourOwners(Drawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        rings=drawing.Contours.Select((c,i)=>(c,i)).Where(x=>x.c.Closed&&x.c.Points.Count>0).Select(x=>{
            var p=x.c.Points;
            return new Ring(x.i,p,p.Min(q=>q.X),p.Max(q=>q.X),p.Min(q=>q.Y),p.Max(q=>q.Y),Area(p));
        }).OrderBy(r=>r.Area).ThenBy(r=>r.Index).ToArray();
    }

    /// <summary>Posição do contorno na arte, ou nulo fora de todos.</summary>
    public int? At(Pt p)
    {
        foreach(var ring in rings)
            if(p.X>=ring.MinX&&p.X<=ring.MaxX&&p.Y>=ring.MinY&&p.Y<=ring.MaxY&&Contains(ring.Points,p))return ring.Index;
        return null;
    }

    /// <summary>Regra par-ímpar usada no recheio: dentro de um número ímpar de contornos.</summary>
    public bool Fills(Pt p)=>rings.Count(ring=>p.X>=ring.MinX&&p.X<=ring.MaxX&&p.Y>=ring.MinY&&p.Y<=ring.MaxY&&
        Contains(ring.Points,p))%2==1;

    private static double Area(IReadOnlyList<Pt> p)
    {
        double sum=0;
        for(int i=0;i<p.Count;i++){
            var a=p[i]-p[0];var b=p[(i+1)%p.Count]-p[0];
            sum+=a.X*b.Y-a.Y*b.X;
        }
        return Math.Abs(sum)/2;
    }
    // Mesma regra semiaberta usada para gerar o Tatami em FillPlanner.
    private static bool Contains(IReadOnlyList<Pt> points,Pt p)
    {
        bool inside=false;
        for(int i=0;i<points.Count;i++){
            var a=points[i];var b=points[(i+1)%points.Count];
            if((a.Y>p.Y)!=(b.Y>p.Y)&&p.X<a.X+(p.Y-a.Y)*(b.X-a.X)/(b.Y-a.Y))inside=!inside;
        }
        return inside;
    }
}
