namespace BordadoLab.Core;

public readonly record struct Pt(double X, double Y)
{
    public static Pt operator +(Pt a, Pt b) => new(a.X+b.X, a.Y+b.Y);
    public static Pt operator -(Pt a, Pt b) => new(a.X-b.X, a.Y-b.Y);
    public static Pt operator *(Pt a, double t) => new(a.X*t, a.Y*t);
    public double Distance(Pt b) => Math.Sqrt(Math.Pow(X-b.X,2)+Math.Pow(Y-b.Y,2));
}
public sealed record Contour(string Kind, IReadOnlyList<Pt> Points, bool Closed);
public sealed record Drawing(IReadOnlyList<Contour> Contours)
{
    public int ClosedCount => Contours.Count(c => c.Closed);
    public int OpenCount => Contours.Count(c => !c.Closed);
}
public interface IDrawingImporter { Drawing Read(TextReader reader,CancellationToken cancellationToken=default); }
public sealed record TatamiRun(IReadOnlyList<Pt> Points);
public sealed record SequinPlan(double Diameter, IReadOnlyList<Pt> Centers);
