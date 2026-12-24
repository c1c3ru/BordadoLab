using BordadoLab.Core;

internal static class ComparisonTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Comparação: DXF/PLT equivalentes mantêm geometria e preenchimento", Equivalent),
        ("Comparação: deslocamento preservado na vista compartilhada", Translation),
        ("Comparação: contornos abertos não são fechados nem preenchidos", Open),
        ("Comparação: escala comum respeita dimensões da menor vista", Scale),
        ("Comparação: recusa desenho vazio ou coordenada inválida", InvalidGeometry),
        ("Comparação: recusa parâmetros inválidos", InvalidParameters),
        ("FRUTAS: comparação privada DXF/PLT", PrivatePair)
    };

    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Drawing Rect(double x,double y,bool closed=true) =>
        new(new[]{new Contour("test",new Pt[]{new(x,y),new(x+10,y),new(x+10,y+10),new(x,y+10)},closed)});
    private static DrawingComparison Compare(Drawing d,Drawing p) => DrawingComparison.Create(d,p,1,2,2,.5);
    private static void Equivalent(){
        const string dxf="0\nSECTION\n2\nHEADER\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n0\nLWPOLYLINE\n70\n1\n90\n4\n10\n0\n20\n0\n10\n10\n20\n0\n10\n10\n20\n10\n10\n0\n20\n10\n0\nENDSEC\n0\nEOF\n";
        const string plt="IN;PU0,0;PD400,0,400,400,0,400,0,0;PU;";
        var c=Compare(new DxfImporter().Read(new StringReader(dxf)),new PltImporter().Read(new StringReader(plt)));
        Check(c.Dxf.Bounds==c.Plt.Bounds && c.Dxf.Bounds.Width==10 && c.Dxf.Bounds.Height==10,"medidas");
        Check(c.Dxf.Drawing.ClosedCount==1 && c.Plt.Drawing.ClosedCount==1,"contornos");
        Check(c.Dxf.Tatami.Count==10 && c.Dxf.Tatami.Zip(c.Plt.Tatami).All(p=>p.First.Points.SequenceEqual(p.Second.Points)) &&
            c.Dxf.Tatami.Count==c.Plt.Tatami.Count,"Tatami diferente");
        Check(c.Dxf.Sequins.Centers.SequenceEqual(c.Plt.Sequins.Centers) && c.Dxf.Sequins.Centers.Count>0,"lantejoulas diferentes");
    }
    private static void Translation(){
        var c=Compare(Rect(-5,2),Rect(15,-7));
        Check(c.Dxf.Bounds.Width==c.Plt.Bounds.Width && c.Dxf.Bounds.Height==c.Plt.Bounds.Height,"tamanho mudou");
        Check(c.SharedBounds==new DrawingBounds(-5,-7,25,12),"origem não preservada");
        Check(c.Plt.Bounds.MinX-c.Dxf.Bounds.MinX==20 && c.Plt.Bounds.MinY-c.Dxf.Bounds.MinY==-9,"foi alinhado indevidamente");
    }
    private static void Open(){
        var c=Compare(Rect(0,0),Rect(0,0,false));
        Check(c.Plt.Drawing.OpenCount==1&&c.Plt.Drawing.ClosedCount==0,"contorno aberto foi fechado");
        Check(c.Plt.Tatami.Count==0&&c.Plt.Sequins.Centers.Count==0,"aberto preenchido");
        Check(c.Dxf.Tatami.Count>0&&c.Dxf.Sequins.Centers.Count>0,"lado fechado perdido");
    }
    private static void Scale(){
        var c=Compare(Rect(0,0),Rect(10,0));
        Check(Math.Abs(c.SharedBounds.FitScale(150,200)-4.3)<1e-10,"escala X incorreta");
        Check(Math.Abs(c.SharedBounds.FitScale(300,84)-2)<1e-10,"escala Y incorreta");
        Check(c.SharedBounds.FitScale(64,100)==0,"viewport inválido");
    }
    private static void InvalidGeometry(){
        foreach(var bad in new[]{new Drawing(Array.Empty<Contour>()),
            new Drawing(new[]{new Contour("test",new Pt[]{new(double.NaN,0),new(1,1)},false)})}){
            try{Compare(Rect(0,0),bad);}catch(ArgumentException){continue;}
            throw new Exception("geometria inválida aceita");
        }
    }
    private static void PrivatePair(){
        using var dx=File.OpenText(Path.Combine(AppContext.BaseDirectory,"FRUTAS.dxf"));
        using var pl=File.OpenText(Path.Combine(AppContext.BaseDirectory,"FRUTAS.plt"));
        var c=DrawingComparison.Create(new DxfImporter().Read(dx),new PltImporter().Read(pl),.4,3,3,.4);
        Check(c.Dxf.Drawing.ClosedCount==9&&c.Dxf.Drawing.OpenCount==3&&c.Plt.Drawing.ClosedCount==10&&c.Plt.Drawing.OpenCount==0,"contornos reais");
        Check(Math.Abs(c.Dxf.Bounds.Width-c.Plt.Bounds.Width)<.1&&Math.Abs(c.Dxf.Bounds.Height-c.Plt.Bounds.Height)<.1,"medidas divergentes");
        Check(c.Dxf.Tatami.Count==615&&c.Plt.Tatami.Count==726,"trajetos reais");
        Check(c.Dxf.Sequins.Centers.Count==221&&c.Plt.Sequins.Centers.Count==229,"centros reais");
        Console.WriteLine($"  DXF: {c.Dxf.Bounds.Width:F3} x {c.Dxf.Bounds.Height:F3} mm; {c.Dxf.Tatami.Count} trajetos / {c.Dxf.Tatami.Sum(r=>r.Points.Count)} posições; {c.Dxf.Sequins.Centers.Count} centros");
        Console.WriteLine($"  PLT: {c.Plt.Bounds.Width:F3} x {c.Plt.Bounds.Height:F3} mm; {c.Plt.Tatami.Count} trajetos / {c.Plt.Tatami.Sum(r=>r.Points.Count)} posições; {c.Plt.Sequins.Centers.Count} centros");
    }
    private static void InvalidParameters(){
        try{DrawingComparison.Create(Rect(0,0),Rect(0,0),0,2,2,.5);}catch(ArgumentException){return;}
        throw new Exception("parâmetros inválidos aceitos");
    }
}
