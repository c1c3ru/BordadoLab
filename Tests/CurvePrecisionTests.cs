using System.Globalization;
using BordadoLab.Core;

/// <summary>Oráculos analíticos (parábola, círculo, Bernstein), independentes do avaliador do importador.</summary>
internal static class CurvePrecisionTests
{
    // Contrato de SPEC BL-020, repetido aqui para que afrouxar o núcleo não passe despercebido.
    private const double Tolerance=0.01, Slack=1e-7;
    internal static (string Name, Action Run)[] Cases => new (string,Action)[] {
        ("Curvas DXF: parábola da BL-020 dentro de 0,01 mm", Parabola),
        ("Curvas DXF: spline racional reproduz arco em várias escalas", RationalArc),
        ("Curvas DXF: cúbica com inflexão e extremos preservados", Inflection),
        ("Curvas DXF: subdivisão acompanha o tamanho da curva", Adaptive),
        ("Curvas DXF: segmento reto não recebe vértices extras", Straight),
        ("Curvas DXF: vão de 0,05 mm entre arcos não é cruzado", Gap),
        ("Curvas DXF: círculos em escalas diferentes", Circles),
        ("Curvas DXF: fechamento e orientação preservados", ClosedLoop),
        ("Curvas DXF: recusa explícita quando o limite impede a tolerância", Limit)
    };
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static string N(double v)=>v.ToString("R",CultureInfo.InvariantCulture);
    private static Drawing Read(string entities)=>new DxfImporter().Read(new StringReader(
        "0\nSECTION\n2\nHEADER\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n"+entities+"0\nENDSEC\n0\nEOF\n"));
    private static string Spline(int degree,double[] knots,Pt[] control,double[]? weights=null,int flags=8)=>
        $"0\nSPLINE\n70\n{flags}\n71\n{degree}\n72\n{knots.Length}\n73\n{control.Length}\n"+
        string.Concat(knots.Select(k=>$"40\n{N(k)}\n"))+
        string.Concat((weights??Array.Empty<double>()).Select(w=>$"41\n{N(w)}\n"))+
        string.Concat(control.Select(p=>$"10\n{N(p.X)}\n20\n{N(p.Y)}\n"));
    private static double[] Bezier(int degree)=>
        Enumerable.Repeat(0.0,degree+1).Concat(Enumerable.Repeat(1.0,degree+1)).ToArray();
    private static IReadOnlyList<Pt> Points(string entity)=>Read(entity).Contours.Single().Points;
    private static double ToSegment(Pt p,Pt a,Pt b)
    {
        var v=b-a;var w=p-a;double length=v.X*v.X+v.Y*v.Y;
        double t=length==0?0:Math.Clamp((w.X*v.X+w.Y*v.Y)/length,0,1);
        return p.Distance(a+v*t);
    }
    // Maior distância da curva exata à poligonal inteira (não é diferença vertical).
    private static double Error(IReadOnlyList<Pt> polyline,Func<double,Pt> exact,int samples=20_000)
    {
        double worst=0;
        for(int i=0;i<=samples;i++){
            var p=exact((double)i/samples);double best=double.MaxValue;
            for(int j=1;j<polyline.Count;j++)best=Math.Min(best,ToSegment(p,polyline[j-1],polyline[j]));
            worst=Math.Max(worst,best);
        }
        return worst;
    }

    private static string ParabolaEntity(double scale)=>
        Spline(2,Bezier(2),new Pt[]{new(0,0),new(50*scale,100*scale),new(100*scale,0)});
    private static void Parabola()
    {
        var points=Points(ParabolaEntity(1));
        double error=Error(points,t=>new(100*t,200*t*(1-t)));
        Check(error<=Tolerance+Slack,$"distância de {error:F5} mm");
        // Em t=1/16: Y exato 11,71875 mm; a amostragem fixa dava 10,9375 mm.
        int k=Enumerable.Range(1,points.Count-1).First(i=>points[i].X>=6.25);
        var (a,b)=(points[k-1],points[k]);
        double y=a.Y+(6.25-a.X)*(b.Y-a.Y)/(b.X-a.X);
        Check(Math.Abs(y-11.71875)<0.03,$"diferença vertical de {Math.Abs(y-11.71875):F5} mm");
        foreach(var p in points)Check(Math.Abs(p.Y-200*(p.X/100)*(1-p.X/100))<1e-9,"vértice fora da curva");
    }

    private static string Arc(double r)=>Spline(2,Bezier(2),new Pt[]{new(r,0),new(r,r),new(0,r)},
        new[]{1,Math.Sqrt(.5),1});
    private static void RationalArc()
    {
        foreach(double r in new[]{0.5,10,100,5_000}){
            var points=Points(Arc(r));
            Check(points[0].Distance(new(r,0))<1e-8&&points[^1].Distance(new(0,r))<1e-8,"extremos do arco");
            for(int i=1;i<points.Count;i++){
                Check(Math.Abs(points[i].Distance(new(0,0))-r)<1e-8,"vértice fora do arco");
                double sagitta=r-((points[i-1]+points[i])*.5).Distance(new(0,0));
                Check(sagitta<=Tolerance+Slack,$"raio {r}: flecha {sagitta:F5} mm");
            }
        }
    }

    private static void Inflection()
    {
        // O ponto médio desta cúbica fica sobre a corda: testar só o meio não basta.
        Pt a=new(0,0),b=new(400,900),c=new(600,-900),d=new(1000,0);
        var points=Points(Spline(3,Bezier(3),new[]{a,b,c,d}));
        double error=Error(points,t=>{double s=1-t;return a*(s*s*s)+b*(3*s*s*t)+c*(3*s*t*t)+d*(t*t*t);},4_000);
        Check(error<=Tolerance+Slack,$"distância de {error:F5} mm");
        Check(points[0]==a&&points[^1].Distance(d)<1e-9,"extremos ou orientação");
    }

    private static void Adaptive()
    {
        int small=Points(ParabolaEntity(.005)).Count,normal=Points(ParabolaEntity(1)).Count,
            large=Points(ParabolaEntity(100)).Count;
        Check(small==9&&small<normal&&normal<large,$"contagens {small}/{normal}/{large}");
        Check(normal<=257&&large<=2049,"subdivisão excessiva");
    }

    private static void Straight()
    {
        var points=Points(Spline(3,Bezier(3),new Pt[]{new(0,0),new(1000,1000),new(2000,2000),new(3000,3000)}));
        Check(points.Count==9,$"{points.Count} vértices em segmento reto");
        Check(points.All(p=>Math.Abs(p.X-p.Y)<1e-9),"segmento reto deslocado");
    }

    private static void Gap()
    {
        var arcs=Read(Arc(100)+Arc(100.05)).Contours;
        // Ambas inscritas: a externa pode recuar no máximo a tolerância; nunca tocar a interna.
        for(int i=1;i<arcs[1].Points.Count;i++)
            Check(((arcs[1].Points[i-1]+arcs[1].Points[i])*.5).Distance(new(0,0))>=100.05-Tolerance-Slack,"vão alterado");
        Check(arcs[0].Points.All(p=>p.Distance(new(0,0))<=100+1e-8),"arco interno expandido");
    }

    private static void Circles()
    {
        foreach(double r in new[]{0.05,1,30,2_000,90_000}){
            var circle=Read($"0\nCIRCLE\n10\n0\n20\n0\n40\n{N(r)}\n").Contours.Single();
            Check(circle.Closed,"círculo aberto");
            for(int i=0;i<circle.Points.Count;i++){
                var middle=(circle.Points[i]+circle.Points[(i+1)%circle.Points.Count])*.5;
                double sagitta=r-middle.Distance(new(0,0));
                Check(sagitta<=Tolerance+Slack,$"raio {r}: flecha {sagitta:F5} mm");
            }
        }
    }

    private static double Area(IReadOnlyList<Pt> p)=>Enumerable.Range(0,p.Count)
        .Sum(i=>p[i].X*p[(i+1)%p.Count].Y-p[(i+1)%p.Count].X*p[i].Y)/2;
    private static void ClosedLoop()
    {
        // Círculo racional de quatro arcos, raio 50, anti-horário.
        const double r=50;double w=Math.Sqrt(.5);
        var control=new Pt[]{new(r,0),new(r,r),new(0,r),new(-r,r),new(-r,0),new(-r,-r),new(0,-r),new(r,-r),new(r,0)};
        var weights=new[]{1,w,1,w,1,w,1,w,1};
        double[] knots={0,0,0,1,1,2,2,3,3,4,4,4};
        var contour=Read(Spline(2,knots,control,weights,flags:9)).Contours.Single();
        Check(contour.Closed&&contour.Points[0].Distance(contour.Points[^1])>.01,"fechamento duplicado");
        double missing=Math.PI*r*r-Area(contour.Points);
        Check(missing>=0&&missing<=2*Math.PI*r*Tolerance,$"área ou orientação: {missing:F4} mm²");
        Array.Reverse(control);
        Check(Area(Read(Spline(2,knots,control,weights,flags:9)).Contours.Single().Points)<0,"orientação invertida");
        control[^1]=new(r,.06);
        try{Read(Spline(2,knots,control,weights,flags:9));}catch(FormatException){return;}
        throw new Exception("lacuna maior que 0,05 mm foi aceita");
    }

    private static void Limit()
    {
        const int count=1000;
        var control=Enumerable.Range(0,count).Select(i=>new Pt(i*90,i%2==0?-90_000:90_000)).ToArray();
        var knots=new double[]{0,0}.Concat(Enumerable.Range(0,count-1).Select(i=>(double)i))
            .Concat(new double[]{count-2,count-2}).ToArray();
        try{Read(Spline(2,knots,control));}
        catch(FormatException ex){
            Check(ex.Message.Contains("tolerância",StringComparison.OrdinalIgnoreCase)&&ex.Message.Contains("0,01 mm"),
                "mensagem não explica: "+ex.Message);
            return;
        }
        throw new Exception("curva fora da tolerância aceita");
    }
}
