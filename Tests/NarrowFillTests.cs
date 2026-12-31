using BordadoLab.Core;

/// <summary>Partes estreitas demais para a lantejoula: faixa curva, como uma casca, e folhas com a base junta, com desenhos sintéticos.</summary>
internal static class NarrowFillTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Partes estreitas: a faixa curva fecha de ponta a ponta", Band),
        ("Partes estreitas: lantejoulas de ponta a ponta com a miçanga afastada até 40%", Rind),
        ("Partes estreitas: folhas com a base junta ficam cheias", Leaves),
        ("Partes estreitas: nenhum trecho longo da linha sem miçanga", Lined),
        ("Partes estreitas: distâncias da agulha mantidas", Safe)
    };
    private const double Bead=2,Apart=Bead+.4;
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Shape(IEnumerable<Pt> p)=>new("synthetic",p.ToArray(),true);
    /// <summary>Faixa em meio círculo e uma forma solta, onde as lantejoulas cabem.</summary>
    private static Drawing Peel(double outer,double inner,double y=-7)=>new(new[]{Shape(Enumerable.Range(0,122).Select(i=>{
        double r=i<61?outer:inner,a=Math.PI+(i<61?i:121-i)*Math.PI/60;return new Pt(r*Math.Cos(a),r*Math.Sin(a));})),Shape(Enumerable.Range(0,60).Select(i=>new Pt(5*Math.Cos(i*Math.PI/30),y+5*Math.Sin(i*Math.PI/30))))});
    /// <summary>Folhas em volta de um miolo pequeno, em um só contorno: entre duas vizinhas, a linha entra até o miolo.</summary>
    private static Contour Crown(int leaves,double inner,double length)=>Shape(Enumerable.Range(0,360).Select(i=>{
        double t=i*Math.PI/180,r=inner+length*Math.Pow(Math.Abs(Math.Sin(leaves*t/2)),.6);return new Pt(r*Math.Cos(t),r*Math.Sin(t));
    }));
    private static (string Name,Drawing Art,double Sequin,MaterialPlan Plan)[]? cases;
    private static (string Name,Drawing Art,double Sequin,MaterialPlan Plan)[] All=>cases??=new (string Name,Drawing Art,double Sequin)[]{
        ("faixa de 4,3 mm",Peel(20,15.7),5),
        ("faixa de 4,7 mm",Peel(20,15.3),5),
        ("faixa de 3,7 mm",Peel(18,14.3),4),
        ("casca de 4,5 mm",Peel(20,15.5),5),
        ("casca de 4,9 mm",Peel(24,19.1),5),
        ("casca de 3,6 mm",Peel(18,14.4,-5),4),
        // O círculo fica a 2,4 mm da faixa: a miçanga que se afasta não pode tirar o lugar das dele.
        ("faixa de 3,6 mm com vizinho",Peel(18,14.4),4),
        ("dez folhas",new(new[]{Crown(10,5,9)}),5),
        ("oito folhas",new(new[]{Crown(8,4,9)}),5),
        ("nove pétalas",new(new[]{Crown(9,5,10)}),5)
    }.AsParallel().AsOrdered().Select(c=>(c.Name,c.Art,c.Sequin,MaterialPlan.Create(c.Art,new(false,true,true,.4,3,c.Sequin,Bead,.4,true,null,true,OutlinePlanner.SuggestedStep(c.Sequin))))).ToArray();
    private static bool Under(Pt q,MaterialPlan plan)=>plan.Beads!.Centers.Any(p=>p.Distance(q)<=Bead/2)||plan.Sequins!.Centers.Any(p=>p.Distance(q)<=plan.Sequins.Diameter/2);

    private static void Band(){
        foreach(var c in All.Where(c=>c.Name.StartsWith("faixa de 4"))){
            // Abaixo de 4,2 mm não cabe a terceira fileira. Um passeio pelo meio da faixa: a "quebra" é o maior trecho seguido sem peça.
            double middle=c.Art.Contours[0].Points.Average(p=>p.Distance(default));
            double run=0,most=0,bare=0,all=0,pace=Math.PI*middle/2000;
            for(int i=100;i<=1900;i++){
                double a=Math.PI+i*Math.PI/2000;all++;
                if(Under(new(middle*Math.Cos(a),middle*Math.Sin(a)),c.Plan))run=0;else{bare++;run+=pace;most=Math.Max(most,run);}
            }
            Console.WriteLine($"{c.Name}: maior quebra no meio {most:F1} mm, {100*bare/all:F0}% do meio descoberto, fundo {c.Plan.Coverage:F1}%");
            Check(most<2*Apart,$"{c.Name}: quebra de {most:F1} mm no meio da faixa, o lugar de duas miçangas");
        }
    }
    private static void Rind(){
        // Com a miçanga até 40% do diâmetro fora da linha, a lantejoula cabe a partir de duas vezes a distância da agulha menos os dois afastamentos.
        foreach(var c in All.Where(c=>c.Name.StartsWith("casca"))){
            var line=c.Art.Contours[0].Points;double outer=line.Max(p=>p.Distance(default)),inner=line.Min(p=>p.Distance(default)),middle=(outer+inner)/2;
            var row=c.Plan.Sequins!.Centers.Where(p=>p.Distance(default)>inner).Select(p=>Math.Atan2(-p.Y,-p.X)*middle).Order().ToArray();
            double most=row.Zip(row.Skip(1)).Select(e=>e.Second-e.First).DefaultIfEmpty(99).Max();
            Console.WriteLine($"{c.Name}: {row.Length} lantejoulas na faixa, maior passo {most:F1} mm, fundo {c.Plan.Coverage:F1}%");
            Check(row.Length>1&&most<=1.1*c.Sequin,$"{c.Name}: vão de {most:F1} mm entre lantejoulas da faixa, máximo {1.1*c.Sequin:F1} mm");
            Check(c.Plan.Coverage>=93,$"{c.Name}: {c.Plan.Coverage:F1}% do fundo coberto, mínimo 93%");
        }
    }
    private static void Leaves(){
        // Só com miçangas, a distância mínima entre elas limita o fundo coberto a cerca de 63%.
        foreach(var c in All.Where(c=>c.Name.Contains("folhas"))){
            Console.WriteLine($"{c.Name}: fundo {c.Plan.Coverage:F1}%");
            Check(c.Plan.Coverage>=50,$"{c.Name}: {c.Plan.Coverage:F1}% do fundo coberto, mínimo 50%");
        }
    }
    private static void Lined(){
        // A última casa decimal do seno muda de um computador para outro e troca a escolha entre posições quase iguais.
        // Os limites valem para todas as amostras medidas com os pontos deslocados em um bilionésimo de milímetro.
        foreach(var c in All){
            double most=0,limit=c.Name=="nove pétalas"?4.7:3.4;
            foreach(var line in c.Art.Contours){
                // Duas voltas, para o trecho que passa pelo início da linha.
                double run=0;
                for(int turn=0;turn<2;turn++)for(int i=0;i<line.Points.Count;i++){
                    var a=line.Points[i];var b=line.Points[(i+1)%line.Points.Count];int n=(int)Math.Ceiling(a.Distance(b)/.1);
                    for(int k=0;k<n;k++){var q=a+(b-a)*((k+.5)/n);if(c.Plan.Beads!.Centers.Any(p=>p.Distance(q)<=Bead/2))run=0;else most=Math.Max(most,run+=a.Distance(b)/n);}
                }
            }
            Console.WriteLine($"{c.Name}: maior trecho da linha sem miçanga {most:F2} mm");
            Check(most<=limit,$"{c.Name}: {most:F2} mm da linha sem miçanga, máximo {limit} mm");
        }
    }
    private static void Safe(){
        DecorationSetting one=new(3,AnchorSide.North),two=new(4,AnchorSide.North);
        foreach(var c in All){
            var beads=c.Plan.Beads!;var sequins=c.Plan.Sequins!.Centers;double clear=c.Sequin/2+Math.Max(.4,Bead/4);
            double near=beads.Centers.Select((p,i)=>beads.Centers.Skip(i+1).Select(q=>q.Distance(p)).DefaultIfEmpty(9).Min()).Min();
            Check(near>=Apart-1e-6,$"{c.Name}: miçangas a {near:F3} mm");
            double hole=sequins.Min(s=>beads.Centers.Min(b=>b.Distance(s))),fixing=sequins.Min(s=>beads.FixingPoints().Min(b=>b.Distance(s)));
            Check(hole>=clear-1e-6&&fixing>=c.Sequin/2+.25-1e-6,$"{c.Name}: furo da miçanga a {hole:F3} mm e fixação a {fixing:F3} mm do furo da lantejoula");
            var owners=new ContourOwners(c.Art);
            // Nenhuma peça sai do desenho além do que o contorno já permite: 40% do diâmetro.
            Check(beads.Centers.All(p=>owners.Fills(p)||c.Art.Contours.Any(l=>l.Points.Select((a,i)=>(a,b:l.Points[(i+1)%l.Points.Count])).Any(e=>{
                var v=e.b-e.a;var w=p-e.a;return p.Distance(e.a+v*Math.Clamp((v.X*w.X+v.Y*w.Y)/(v.X*v.X+v.Y*v.Y),0,1))<=.4*Bead+1e-6;}))),$"{c.Name}: miçanga fora do desenho");
            using var stream=new MemoryStream(DstExport.EncodeDecorations(c.Plan,one,two));DstVerifier.Check(stream,c.Plan,one,two);
        }
    }
}
