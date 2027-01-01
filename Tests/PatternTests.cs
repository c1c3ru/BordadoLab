using BordadoLab.Core;

/// <summary>Padrão das lantejoulas e distância até a linha escolhidos pelo operador, com desenhos sintéticos.</summary>
internal static class PatternTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Padrão escolhido: a sequência segue a direção pedida, mesmo cobrindo menos", Direction),
        ("Padrão escolhido: distâncias da agulha mantidas e DST conferido", Needle),
        ("Padrão escolhido: vale também com lantejoulas separadas", Loose),
        ("Distância até a linha: respeitada em toda a borda", Edge),
        ("Distância até a linha: menor que a da agulha é recusada", Refused),
        ("Miçanga que desliza para outra célula não interrompe o cálculo", Crossing)
    };
    private const double Bead=2;
    private static readonly SequinPattern[] Chosen={SequinPattern.Horizontal,SequinPattern.Vertical,SequinPattern.Diagonal,SequinPattern.Contour};
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Shape(IEnumerable<Pt> p)=>new("synthetic",p.ToArray(),true);
    private static Contour Rect(double x,double y,double w,double h)=>Shape(new Pt[]{new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)});
    private static Contour Ellipse(double a,double b)=>Shape(Enumerable.Range(0,90).Select(i=>new Pt(a*Math.Cos(i*Math.PI/45),b*Math.Sin(i*Math.PI/45))));
    private static Contour Petal()=>Shape(Enumerable.Range(0,48).Select(i=>{
        double t=i<24?i/24d:2-i/24d;return new Pt(34*t,(i<24?1:-1)*9*Math.Sin(Math.PI*Math.Pow(t,.8)));}));
    private static MaterialPlan Plan(Drawing art,double sequin,SequinPattern pattern=SequinPattern.Automatic,double edge=0,double step=0)=>
        MaterialPlan.Create(art,new(false,true,true,.4,3,sequin,Bead,.4,true,null,true,step==0?OutlinePlanner.SuggestedStep(sequin):step,pattern,edge));
    private static (string Name,Drawing Art,double Sequin,SequinPattern Pattern,MaterialPlan Plan)[]? cases;
    /// <summary>Casos calculados uma vez para todos os testes, ao mesmo tempo.</summary>
    private static (string Name,Drawing Art,double Sequin,SequinPattern Pattern,MaterialPlan Plan)[] All=>cases??=
        (from shape in new[]{("retângulo",new[]{Rect(0,0,40,30)}),("elipse",new[]{Ellipse(22,15)}),("pétala",new[]{Petal()}),("anel",new[]{Ellipse(24,20),Ellipse(9,7)})}
         from sequin in new[]{3d,5} from pattern in Chosen select (shape,sequin,pattern)).AsParallel().AsOrdered()
        .Select(c=>{var art=new Drawing(c.shape.Item2);return ($"{c.shape.Item1} Ø{c.sequin} {c.pattern}",art,c.sequin,c.pattern,Plan(art,c.sequin,c.pattern));}).ToArray();

    /// <summary>Ponto da borda mais próximo e direção dela ali, em graus.</summary>
    private static (double Away,double Angle) Line(Pt p,Drawing art)=>art.Contours.SelectMany(c=>c.Points.Select((a,i)=>{
        var v=c.Points[(i+1)%c.Points.Count]-a;var w=p-a;double t=Math.Clamp((v.X*w.X+v.Y*w.Y)/(v.X*v.X+v.Y*v.Y),0,1);
        return (p.Distance(a+v*t),Math.Atan2(v.Y,v.X)*180/Math.PI);})).MinBy(e=>e.Item1);
    /// <summary>Parte dos passos da agulha, dentro de cada cadeia, a até 25° da direção pedida.</summary>
    private static double Along(MaterialPlan plan,Drawing art,SequinPattern pattern){
        var p=plan.Sequins!.Centers;var starts=plan.Sequins.Starts!.ToHashSet();int all=0,along=0;
        for(int i=1;i<p.Count;i++){
            if(starts.Contains(i))continue;
            double wanted=pattern switch{SequinPattern.Vertical=>90,SequinPattern.Diagonal=>45,SequinPattern.Contour=>Line((p[i]+p[i-1])*.5,art).Angle,_=>0};
            double off=((Math.Atan2(p[i].Y-p[i-1].Y,p[i].X-p[i-1].X)*180/Math.PI-wanted)%180+180)%180;
            all++;if(Math.Min(off,180-off)<=25)along++;
        }
        return 100d*along/Math.Max(1,all);
    }
    private static void Direction(){
        foreach(var c in All){
            double share=Along(c.Plan,c.Art,c.Pattern);
            Console.WriteLine($"{c.Name}: {share:F0}% na direção, {c.Plan.Sequins!.Centers.Count} lantejoulas, fundo {c.Plan.Coverage:F1}%");
        }
        foreach(var c in All)Check(Along(c.Plan,c.Art,c.Pattern)>=55,$"{c.Name}: só {Along(c.Plan,c.Art,c.Pattern):F0}% da sequência na direção pedida");
        // O número informado continua sendo o do arranjo pedido, não o do automático.
        foreach(var c in All)Check(c.Plan.Coverage>=80,$"{c.Name}: {c.Plan.Coverage:F1}% do fundo");
    }
    private static double Closest(IReadOnlyList<Pt> a,IReadOnlyList<Pt> b)=>a.SelectMany((p,i)=>b.Where((_,j)=>!ReferenceEquals(a,b)||j>i).Select(q=>q.Distance(p))).DefaultIfEmpty(99).Min();
    private static void Needles(string name,double sequin,MaterialPlan plan){
        var s=plan.Sequins!.Centers;var b=plan.Beads!.Centers;
        Check(Closest(s,s)>=OutlinePlanner.LeastStep(sequin)-1e-6,$"{name}: furo a {Closest(s,s):F3} mm de outra lantejoula");
        Check(Closest(b,b)>=Bead+.4-1e-6,$"{name}: miçangas a {Closest(b,b):F3} mm");
        Check(Closest(s,b)>=OutlinePlanner.LeastEdge(sequin,Bead)-1e-6,$"{name}: miçanga a {Closest(s,b):F3} mm do furo de uma lantejoula");
        DecorationSetting one=new(3,AnchorSide.North),two=new(4,AnchorSide.North);
        using var stream=new MemoryStream(DstExport.EncodeDecorations(plan,one,two));DstVerifier.Check(stream,plan,one,two);
    }
    private static void Needle(){foreach(var c in All)Needles(c.Name,c.Sequin,c.Plan);}
    private static void Loose(){
        var art=new Drawing(new[]{Rect(0,0,40,30)});
        foreach(var pattern in Chosen){
            var plan=Plan(art,3,pattern,step:4);
            Check(Along(plan,art,pattern)>=80&&Closest(plan.Sequins!.Centers,plan.Sequins.Centers)>=1.9-1e-6,$"{pattern}: {Along(plan,art,pattern):F0}% na direção com passo de 4 mm");
            // O vão é escolha do operador: peças a mais não o preenchem.
            Check(plan.Sequins!.Centers.Count<=110,$"{pattern}: {plan.Sequins.Centers.Count} lantejoulas com passo de 4 mm");
        }
    }
    private static void Edge(){
        foreach(var (name,art) in new[]{("retângulo",new Drawing(new[]{Rect(0,0,40,30)})),("anel",new Drawing(new[]{Ellipse(24,20),Ellipse(9,7)}))}){
            double least=OutlinePlanner.LeastEdge(3,Bead);double? before=null;
            Check(Plan(art,3,edge:least).Sequins!.Centers.SequenceEqual(Plan(art,3).Sequins!.Centers),$"{name}: o mínimo informado precisa dar o mesmo que não informar");
            foreach(var pattern in new[]{SequinPattern.Automatic,SequinPattern.Contour})foreach(double edge in new[]{least,2.5,3.5}){
                if(edge==least)before=null;
                var plan=Plan(art,3,pattern,edge);var away=plan.Sequins!.Centers.Select(p=>Line(p,art).Away).ToArray();
                Check(away.Min()>=edge-1e-3,$"{name} {pattern}: furo a {away.Min():F3} mm da linha, pedido {edge} mm");
                // A primeira fileira encosta na distância pedida, em vez de só respeitá-la.
                Check(away.Min()<=edge+.3,$"{name} {pattern}: furo mais próximo a {away.Min():F2} mm da linha, pedido {edge} mm");
                Check(before is not { } last||plan.Coverage<last,$"{name} {pattern}: afastar da linha não pode cobrir mais");before=plan.Coverage;
                Needles($"{name} {pattern} a {edge} mm",3,plan);
            }
        }
    }
    private static void Refused(){
        var art=new Drawing(new[]{Rect(0,0,30,30)});
        foreach(double edge in new[]{1.9,-1,double.NaN,double.PositiveInfinity}){
            try{Plan(art,3,edge:edge);}catch(ArgumentException){continue;}
            throw new Exception($"distância {edge} mm aceita");
        }
        try{Plan(art,3,(SequinPattern)9);}catch(ArgumentException){return;}
        throw new Exception("padrão desconhecido aceito");
    }
    private static void Crossing(){
        // Em cada um, uma miçanga do contorno desliza para uma célula vazia e depois precisa abrir espaço.
        foreach(var (sequin,points) in new (double,Pt[])[]{
            (5,[new(8.43,6.04),new(-11.54,8.76),new(-4.99,-3.43)]),
            (5,[new(8.44,10.44),new(-3.75,5.93),new(7.88,-7.74)]),
            (4,[new(2.55,8.72),new(-12.8,12.24),new(-17.62,1.93),new(-8.39,-4.29),new(-1.46,-4.85)])})
            Needles($"Ø{sequin}",sequin,Plan(new Drawing(new[]{Shape(points)}),sequin));
    }
}
