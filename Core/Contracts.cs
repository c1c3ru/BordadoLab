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
public sealed record SequinPlan(double Diameter, IReadOnlyList<Pt> Centers)
{
    /// <summary>Início de cada cadeia de peças presas em sequência; nulo quando cada peça é presa sozinha.</summary>
    public IReadOnlyList<int>? Starts { get; init; }
    /// <summary>Contorno sobre o qual cada peça foi colocada, pela posição na arte; nulo no recheio.</summary>
    public IReadOnlyList<int>? Contours { get; init; }

    /// <summary>Distância, em mm, do furo ao ponto que prende a peça logo além da borda.</summary>
    public static double Reach(double diameter) => (Math.Floor(diameter * 5) + 2) / 10;

    /// <summary>Do furo à fixação da peça: na direção da próxima da cadeia, ou na da anterior quando é a última.</summary>
    public Pt Ahead(int index, int first, int end, double length)
    {
        var way = end - first == 1 ? new Pt(1, 0)
            : index + 1 < end ? Centers[index + 1] - Centers[index] : Centers[index] - Centers[index - 1];
        // Multiplicar antes de dividir, como o conferidor: em 30° ou 60° a outra ordem cai do outro lado do meio décimo.
        double size = Math.Sqrt(way.X * way.X + way.Y * way.Y);
        return new(length * way.X / size, length * way.Y / size);
    }

    /// <summary>Entrada de cada cadeia e ponto de fixação de cada peça, em mm.</summary>
    public IEnumerable<Pt> FixingPoints()
    {
        for (int c = 0; c < (Starts?.Count ?? 0); c++)
        {
            int first = Starts![c], end = c + 1 < Starts.Count ? Starts[c + 1] : Centers.Count;
            for (int i = first; i < end; i++)
            {
                var ahead = Ahead(i, first, end, Reach(Diameter));
                if (i == first) yield return Centers[i] - ahead;
                yield return Centers[i] + ahead;
            }
        }
    }
}
