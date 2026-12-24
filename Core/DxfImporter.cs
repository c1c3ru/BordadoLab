using System.Globalization;

namespace BordadoLab.Core;

public sealed class DxfImporter : IDrawingImporter
{
    private const int MaxPairs=500_000, MaxVertices=100_000;
    private const double ClosureTolerance=0.05;
    private readonly record struct Pair(int Code,string Value);

    public Drawing Read(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        var pairs=new List<Pair>();
        int pairCount=0;
        string? line;
        while((line=reader.ReadLine())!=null){
            if(!int.TryParse(line.Trim(),NumberStyles.Integer,CultureInfo.InvariantCulture,out int code))
                throw new FormatException("DXF ASCII inválido: código de grupo.");
            string value=reader.ReadLine()??throw new FormatException("DXF truncado.");
            if(++pairCount>MaxPairs || value.Length>100_000) throw new FormatException("DXF excede limite do protótipo.");
            if(pairs.Count>0 && pairs[^1]==new Pair(0,"EOF"))
                throw new FormatException("Dados após EOF. Exporte um único DXF completo.");
            if(code!=999)pairs.Add(new(code,value.Trim())); // Comentários não são geometria.
        }
        var (start,end)=ValidateSections(pairs);
        var contours=new List<Contour>();
        int total=0;
        for(int i=start;i<end;){
            if(pairs[i].Code!=0) throw new FormatException("Entidade malformada.");
            string kind=pairs[i++].Value; int begin=i;
            while(i<end && pairs[i].Code!=0) i++;
            var data=pairs.GetRange(begin,i-begin);
            ValidatePlane(data);
            Contour contour=kind switch {
                "LWPOLYLINE"=>Polyline(data),
                "SPLINE"=>Spline(data),
                "LINE"=>new(kind,new[]{Point(data,10,20),Point(data,11,21)},false),
                "CIRCLE"=>Circle(data),
                _=>throw new FormatException($"Entidade não suportada: {kind}. Exporte curvas 2D suportadas.")
            };
            total+=contour.Points.Count;
            if(total>MaxVertices) throw new FormatException("Quantidade de vértices excede limite.");
            contours.Add(contour);
        }
        if(contours.Count==0) throw new FormatException("Não há contornos.");
        return new Drawing(contours);
    }

    private static (int Start,int End) ValidateSections(List<Pair> pairs)
    {
        // Validar a moldura de TODO o documento antes de extrair qualquer arte.
        // Somente ENTITIES fornece geometria; as demais seções conhecidas são metadados/definições.
        var sections=new Dictionary<string,(int Start,int End)>(StringComparer.Ordinal);
        bool eof=false;
        for(int i=0;i<pairs.Count;){
            if(pairs[i]==new Pair(0,"EOF")){
                if(i!=pairs.Count-1)throw new FormatException("Dados após EOF. Exporte um único DXF completo.");
                eof=true;break;
            }
            if(pairs[i]!=new Pair(0,"SECTION")||i+1>=pairs.Count||pairs[i+1].Code!=2)
                throw new FormatException("Estrutura DXF inválida: esperava SECTION seguida do nome da seção ou EOF.");
            string name=pairs[i+1].Value;
            if(name is not ("HEADER" or "CLASSES" or "TABLES" or "BLOCKS" or "ENTITIES" or "OBJECTS" or "THUMBNAILIMAGE" or "ACDSDATA"))
                throw new FormatException($"Seção DXF não suportada: {name}. Exporte novamente em DXF 2D.");
            if(sections.ContainsKey(name))throw new FormatException($"Seção DXF repetida: {name}. Exporte um único desenho.");
            int start=i+2;i=start;
            while(i<pairs.Count&&pairs[i]!=new Pair(0,"ENDSEC")){
                if(pairs[i]==new Pair(0,"SECTION")||pairs[i]==new Pair(0,"EOF"))
                    throw new FormatException($"Seção {name} sem ENDSEC. Exporte novamente o desenho.");
                if(name!="HEADER"&&pairs[i]==new Pair(9,"$INSUNITS"))
                    throw new FormatException($"Unidades declaradas fora de HEADER ({name}). Exporte em milímetros.");
                i++;
            }
            if(i==pairs.Count)throw new FormatException($"Seção {name} truncada: ENDSEC ausente.");
            sections.Add(name,(start,i));i++;
        }
        if(!eof)throw new FormatException("DXF truncado: EOF ausente. Exporte novamente.");
        if(!sections.TryGetValue("HEADER",out var header))
            throw new FormatException("Seção HEADER ausente. Exporte DXF em milímetros ($INSUNITS=4).");
        if(!sections.TryGetValue("ENTITIES",out var entities))
            throw new FormatException("Seção ENTITIES ausente.");
        if(header.Start==header.End||pairs[header.Start].Code!=9)
            throw new FormatException("HEADER inválido: esperava uma variável de cabeçalho. Exporte novamente.");
        int units=-1;
        for(int i=header.Start;i<header.End;i++){
            if(pairs[i].Code==0)
                throw new FormatException("Entidade indevida dentro de HEADER. Exporte novamente o DXF.");
            if(pairs[i]!=new Pair(9,"$INSUNITS"))continue;
            if(units>=0)throw new FormatException("$INSUNITS repetido no HEADER. Exporte um DXF com unidade única.");
            units=i;
        }
        if(units<0||units+1>=header.End||pairs[units+1]!=new Pair(70,"4")||
           (units+2<header.End&&pairs[units+2].Code!=9))
            throw new FormatException("Exporte DXF em milímetros ($INSUNITS=4). Unidades não serão presumidas.");
        return entities;
    }

    private static double Number(string value){
        if(!double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out double n)||!double.IsFinite(n))
            throw new FormatException("Número DXF inválido.");
        return n;
    }
    private static double Get(List<Pair> p,int code,double? fallback=null){
        int i=p.FindIndex(x=>x.Code==code);
        return i>=0?Number(p[i].Value):fallback??throw new FormatException($"Grupo obrigatório ausente: {code}.");
    }
    private static int Int(List<Pair> p,int code,int? fallback=null){
        double value=Get(p,code,fallback);
        if(value!=Math.Truncate(value)||value<0||value>int.MaxValue) throw new FormatException($"Inteiro DXF inválido: {code}.");
        return (int)value;
    }
    private static double[] Values(List<Pair> p,int code)=>p.Where(x=>x.Code==code).Select(x=>Number(x.Value)).ToArray();
    private static Pt CheckedPoint(double x,double y){
        if(!double.IsFinite(x)||!double.IsFinite(y)||Math.Abs(x)>100_000||Math.Abs(y)>100_000)
            throw new FormatException("Coordenadas fora do limite de +/-100.000 mm.");
        return new Pt(x,y);
    }
    private static Pt Point(List<Pair> p,int x,int y)=>CheckedPoint(Get(p,x),Get(p,y));
    private static Pt[] Points(List<Pair> p){
        var x=Values(p,10);var y=Values(p,20);
        if(x.Length!=y.Length || x.Length<2 || x.Length>MaxVertices) throw new FormatException("Vértices DXF inválidos.");
        return x.Zip(y,CheckedPoint).ToArray();
    }
    private static void ValidatePlane(List<Pair> p){
        foreach(int code in new[]{30,31,38,39,210,220})
            if(Values(p,code).Any(v=>Math.Abs(v)>1e-8)) throw new FormatException("Somente geometria XY plana sem extrusão é suportada.");
        if(Math.Abs(Get(p,230,1)-1)>1e-8) throw new FormatException("Normal não suportada.");
    }
    private static Contour Polyline(List<Pair> p){
        if(Values(p,42).Any(v=>v!=0)) throw new FormatException("Polilinha com bulge não suportada; exporte como spline ou segmentos.");
        if(new[]{40,41,43}.Any(code=>Values(p,code).Any(v=>v!=0))) throw new FormatException("Polilinha de largura não nula não suportada.");
        var vertices=Points(p);
        if(Int(p,90)!=vertices.Length) throw new FormatException("Contagem de vértices inconsistente.");
        return Complete("LWPOLYLINE",vertices,(Int(p,70,0)&1)!=0,false);
    }
    private static Contour Circle(List<Pair> p){
        var center=Point(p,10,20); double r=Get(p,40);
        if(r<=0||r>100_000) throw new FormatException("Raio inválido.");
        int n=(int)Math.Clamp(Math.Ceiling(2*Math.PI*r/0.2),32,4096);
        var pts=Enumerable.Range(0,n).Select(i=>CheckedPoint(center.X+r*Math.Cos(i*2*Math.PI/n),center.Y+r*Math.Sin(i*2*Math.PI/n))).ToArray();
        return Complete("CIRCLE",pts,true,false);
    }
    private static Contour Spline(List<Pair> p){
        var control=Points(p); var knots=Values(p,40); var weights=Values(p,41);
        int degree=Int(p,71);
        if(degree<1||degree>8||control.Length<=degree||knots.Length!=control.Length+degree+1
            ||Int(p,72)!=knots.Length||Int(p,73)!=control.Length)
            throw new FormatException("Spline: grau ou vetores inconsistentes.");
        if(knots.Zip(knots.Skip(1),(a,b)=>a>b).Any(v=>v)||knots[degree]>=knots[control.Length])
            throw new FormatException("Spline: nós inválidos.");
        if(weights.Length==0) weights=Enumerable.Repeat(1.0,control.Length).ToArray();
        if(weights.Length!=control.Length||weights.Any(w=>w<=0||w>1e12))
            throw new FormatException("Spline: pesos inválidos.");
        var sampled=new List<Pt>();
        for(int span=degree;span<control.Length;span++){
            double lo=knots[span],hi=knots[span+1]; if(hi<=lo)continue;
            // Amostragem constante por intervalo de nós; aproximação, não tesselação CAD exata.
            for(int step=0;step<=8;step++){
                var point=Evaluate(control,weights,knots,degree,span,lo+(hi-lo)*step/8);
                if(sampled.Count==0||sampled[^1].Distance(point)>1e-9)sampled.Add(point);
                if(sampled.Count>MaxVertices)throw new FormatException("Spline excede limite de amostragem.");
            }
        }
        if(sampled.Count<2)throw new FormatException("Spline sem comprimento.");
        return Complete("SPLINE",sampled.ToArray(),(Int(p,70,0)&1)!=0,true);
    }
    private static Pt Evaluate(Pt[] cp,double[] w,double[] u,int degree,int span,double t){
        var xs=new double[degree+1];var ys=new double[degree+1];var ws=new double[degree+1];
        for(int j=0;j<=degree;j++){int i=span-degree+j;ws[j]=w[i];xs[j]=cp[i].X*w[i];ys[j]=cp[i].Y*w[i];}
        for(int r=1;r<=degree;r++)for(int j=degree;j>=r;j--){
            int i=span-degree+j;double den=u[i+degree-r+1]-u[i];double a=den==0?0:(t-u[i])/den;
            xs[j]=(1-a)*xs[j-1]+a*xs[j];ys[j]=(1-a)*ys[j-1]+a*ys[j];ws[j]=(1-a)*ws[j-1]+a*ws[j];
        }
        return CheckedPoint(xs[degree]/ws[degree],ys[degree]/ws[degree]);
    }
    private static Contour Complete(string kind,Pt[] vertices,bool closed,bool requireCoincident){
        if(closed && requireCoincident && vertices[0].Distance(vertices[^1])>ClosureTolerance)
            throw new FormatException("Spline marcada fechada com lacuna maior que 0,05 mm.");
        if(closed && vertices[0].Distance(vertices[^1])<1e-8) vertices=vertices[..^1];
        if(closed){
            if(vertices.Length<3)throw new FormatException("Contorno fechado sem vértices suficientes.");
            var origin=vertices[0];double area=0;
            for(int i=0;i<vertices.Length;i++){var a=vertices[i]-origin;var b=vertices[(i+1)%vertices.Length]-origin;area+=a.X*b.Y-b.X*a.Y;}
            if(Math.Abs(area)<1e-8)throw new FormatException("Contorno fechado sem área.");
        }
        return new Contour(kind,vertices,closed);
    }
}
