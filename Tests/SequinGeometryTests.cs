using BordadoLab.Core;

internal static class SequinGeometryTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Lantejoulas: círculo pequeno respeita borda diagonal", SmallDiagonal),
        ("Lantejoulas: par-ímpar exclui a sobreposição", Overlap),
        ("Lantejoulas: ilha dentro de buraco conserva centros válidos", NestedIsland),
        ("Lantejoulas: ordem geométrica determinística e folga global", OrderedGrid),
        ("Lantejoulas: região estreita não força aplicações", NarrowRegion)
    };

    private static Contour Rect(double x, double y, double w, double h) =>
        new("test", new Pt[] { new(x,y), new(x+w,y), new(x+w,y+h), new(x,y+h) }, true);
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }
    private static void SmallDiagonal()
    {
        const double side = 0.0002, diameter = 0.000004;
        var triangle = new Contour("test", new Pt[] { new(0,0), new(side,0), new(0,side) }, true);
        var plan = FillPlanner.Sequins(new Drawing(new[] { triangle }), diameter, 0);
        Check(plan.Centers.Count > 0, "região válida ficou vazia");
        foreach (var p in plan.Centers)
        {
            double diagonalDistance = (side - p.X - p.Y) / Math.Sqrt(2);
            Check(diagonalDistance >= diameter / 2 - 1e-12,
                $"círculo invade diagonal: distância {diagonalDistance:G17}");
        }
    }
    private static void Overlap()
    {
        var plan = FillPlanner.Sequins(new Drawing(new[] { Rect(0,0,10,10), Rect(5,0,10,10) }), 2, .5);
        Check(plan.Centers.Any(p => p.X < 5) && plan.Centers.Any(p => p.X > 10), "faltam centros nas duas regiões");
        foreach (var p in plan.Centers)
            Check(p.X <= 4 + 1e-8 || p.X >= 11 - 1e-8, "círculo invade sobreposição par-ímpar");
    }
    private static void NestedIsland()
    {
        var plan = FillPlanner.Sequins(new Drawing(new[] { Rect(0,0,30,30), Rect(5,5,20,20), Rect(10,10,10,10) }), 2, .5);
        Check(plan.Centers.Any(p => p.X >= 11 && p.X <= 19 && p.Y >= 11 && p.Y <= 19), "ilha válida ficou vazia");
        foreach (var p in plan.Centers)
            Check(!(p.X > 5 && p.X < 25 && p.Y > 5 && p.Y < 25)
                || (p.X >= 11 - 1e-8 && p.X <= 19 + 1e-8 && p.Y >= 11 - 1e-8 && p.Y <= 19 + 1e-8),
                "centro em vazio ou círculo invade borda da ilha");
    }
    private static void OrderedGrid()
    {
        var d = new Drawing(new[] { Rect(-10,-5,20,12), Rect(13,-5,8,12) });
        var a = FillPlanner.Sequins(d, 2, .5);
        var b = FillPlanner.Sequins(d, 2, .5);
        Check(a.Centers.Count > 2 && a.Centers.SequenceEqual(b.Centers), "ordem instável");
        for (int i = 0; i < a.Centers.Count; i++)
        {
            var p = a.Centers[i];
            if (i > 0)
            {
                var prev = a.Centers[i-1];
                Check(p.Y > prev.Y || (p.Y == prev.Y && p.X > prev.X), "ordem não é linha/coluna");
            }
            for (int j = 0; j < i; j++)
                Check(p.Distance(a.Centers[j]) >= 2.5 - 1e-8, "folga não respeitada");
        }
    }
    private static void NarrowRegion()
    {
        var plan = FillPlanner.Sequins(new Drawing(new[] { Rect(0,0,1.99,30) }), 2, 0);
        Check(plan.Centers.Count == 0, "círculo excede largura disponível");
    }
}
