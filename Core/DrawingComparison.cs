namespace BordadoLab.Core;

public readonly record struct DrawingBounds(double MinX,double MinY,double MaxX,double MaxY)
{
    public double Width => MaxX-MinX;
    public double Height => MaxY-MinY;

    public static DrawingBounds From(Drawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        double minX=double.PositiveInfinity,minY=double.PositiveInfinity;
        double maxX=double.NegativeInfinity,maxY=double.NegativeInfinity;
        foreach(var contour in drawing.Contours)
        foreach(var p in contour.Points){
            if(!double.IsFinite(p.X)||!double.IsFinite(p.Y))
                throw new ArgumentException("Desenho contém coordenada inválida.");
            minX=Math.Min(minX,p.X);minY=Math.Min(minY,p.Y);
            maxX=Math.Max(maxX,p.X);maxY=Math.Max(maxY,p.Y);
        }
        var bounds=new DrawingBounds(minX,minY,maxX,maxY);
        if(!double.IsFinite(bounds.Width)||!double.IsFinite(bounds.Height))
            throw new ArgumentException("Desenho vazio ou dimensão inválida.");
        return bounds;
    }

    public DrawingBounds Union(DrawingBounds other)=>
        new(Math.Min(MinX,other.MinX),Math.Min(MinY,other.MinY),
            Math.Max(MaxX,other.MaxX),Math.Max(MaxY,other.MaxY));

    public double FitScale(int width,int height)
    {
        if(width<=64||height<=64||!double.IsFinite(Width)||!double.IsFinite(Height)||Width<0||Height<0)return 0;
        return Math.Min((width-64)/Math.Max(.001,Width),(height-64)/Math.Max(.001,Height));
    }
}

public sealed record ComparisonSide(Drawing Drawing,DrawingBounds Bounds,IReadOnlyList<TatamiRun> Tatami,SequinPlan Sequins);
public sealed record DrawingComparison(ComparisonSide Dxf,ComparisonSide Plt,DrawingBounds SharedBounds)
{
    /// <summary>Mesmo conjunto de parâmetros; não transforma as coordenadas de entrada.</summary>
    public static DrawingComparison Create(Drawing dxf,Drawing plt,double spacing,double length,double diameter,double gap,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db=DrawingBounds.From(dxf);var pb=DrawingBounds.From(plt);
        var shared=db.Union(pb);
        if(!double.IsFinite(shared.Width)||!double.IsFinite(shared.Height))
            throw new ArgumentException("Dimensão conjunta inválida.");
        ComparisonSide Side(Drawing d,DrawingBounds bounds)=>
            new(d,bounds,FillPlanner.Tatami(d,spacing,length,cancellationToken),FillPlanner.Sequins(d,diameter,gap,cancellationToken));
        return new(Side(dxf,db),Side(plt,pb),shared);
    }
}
