using BordadoLab.Core;

/// <summary>Acabamento do recheio com contorno: miçangas alinhadas e lantejoulas em anéis ou fileiras, com desenhos sintéticos.</summary>
internal static class TidyFillTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Acabamento: miçangas do contorno alinhadas com a linha", Aligned),
        ("Acabamento: miçangas com a mesma distância ao lado de outra linha", Rhythm),
        ("Acabamento: forma maior com a fileira contínua", Unbroken),
        ("Acabamento: ponta arredondada com miçanga", Tipped),
        ("Acabamento: lantejoulas presas em anéis ou fileiras", Flowing),
        ("Acabamento: forma redonda preenchida em anéis", Rings),
        ("Acabamento: ordem não tira cobertura", Covered),
        ("Acabamento: anéis redondos mesmo com a borda tremida", Shaky),
        ("Acabamento: pétalas com lantejoulas alinhadas, sem perder cobertura", Petals),
        ("Acabamento: miolo entre pétalas sem vão concentrado", Closed)
    };
    private const double Bead=2;
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Shape(IEnumerable<Pt> p)=>new("synthetic",p.ToArray(),true);
    private static Contour Oval(double a,double b)=>Shape(Enumerable.Range(0,120).Select(i=>new Pt(a*Math.Cos(i*Math.PI/60),b*Math.Sin(i*Math.PI/60))));
    private static Contour Leaf(double length,double width)=>Shape(Enumerable.Range(0,80).Select(i=>{
        double t=i<40?i/40d:2-i/40d;return new Pt(length*t,(i<40?1:-1)*width/2*Math.Sin(Math.PI*Math.Pow(t,.8)));
    }));
    private static readonly (string Name,Contour Art,double Sequin)[] Arts=(
        from art in new[]{("círculo",Oval(16,16)),("oval",Oval(20,13)),("folha",Leaf(42,20)),
            ("retângulo",Shape(new Pt[]{new(0,0),new(40,0),new(40,24),new(0,24)}))}
        from sequin in new[]{3d,4} select (art.Item1,art.Item2,sequin)).ToArray();
    private static (string Name,Drawing Art,double Sequin,MaterialPlan Plan)[]? cases;
    private static (string Name,Drawing Art,double Sequin,MaterialPlan Plan)[] All=>cases??=Arts.AsParallel().AsOrdered().Select(c=>{
        var art=new Drawing(new[]{c.Art});
        return ($"{c.Name} Ø{c.Sequin}",art,c.Sequin,MaterialPlan.Create(art,new(false,true,true,.4,3,c.Sequin,Bead,.4,true,null,true,OutlinePlanner.SuggestedStep(c.Sequin))));
    }).ToArray();
    private static double ToLine(Pt p,Drawing art)=>art.Contours.SelectMany(c=>c.Points.Select((a,i)=>{
        var v=c.Points[(i+1)%c.Points.Count]-a;var w=p-a;return p.Distance(a+v*Math.Clamp((v.X*w.X+v.Y*w.Y)/(v.X*v.X+v.Y*v.Y),0,1));
    })).Min();
    private static IEnumerable<Pt[]> Chains(SequinPlan plan){
        var starts=plan.Starts!;
        for(int k=0;k<starts.Count;k++){int end=k+1<starts.Count?starts[k+1]:plan.Centers.Count;yield return plan.Centers.Skip(starts[k]).Take(end-starts[k]).ToArray();}
    }

    private static void Aligned(){
        // A ponta da folha é uma faixa estreita: ali as miçangas das duas linhas se deslocam por outra regra.
        foreach(var c in All.Where(c=>!c.Name.StartsWith("folha"))){
            double worst=Chains(c.Plan.Beads!).Where(b=>b.Length>1).SelectMany(b=>b).Max(p=>ToLine(p,c.Art));
            Console.WriteLine($"{c.Name}: miçanga a até {worst:F2} mm da linha");
            Check(worst<=.1*Bead+1e-6,$"{c.Name}: miçanga do contorno a {worst:F2} mm da linha, máximo {.1*Bead} mm");
        }
    }
    /// <summary>Miolo com oito pétalas, a <paramref name="from"/> mm do centro.</summary>
    private static Drawing Flower(double from,Contour petal,bool middleFirst){
        var petals=Enumerable.Range(0,8).Select(k=>{
        double c=Math.Cos(k*Math.PI/4),s=Math.Sin(k*Math.PI/4);
        return Shape(petal.Points.Select(p=>new Pt((from+p.X)*c-p.Y*s,(from+p.X)*s+p.Y*c)));
        });
        return new((middleFirst?petals.Prepend(Oval(14,14)):petals.Append(Oval(14,14))).ToArray());
    }
    /// <summary>Pétala com base e ponta arredondadas, de raios diferentes.</summary>
    private static Contour Round()=>Shape([
        ..Enumerable.Range(0,13).Select(i=>-Math.PI/2+i*Math.PI/12).Select(a=>new Pt(17+1.2*Math.Cos(a),1.2*Math.Sin(a))),
        ..Enumerable.Range(0,25).Select(i=>Math.PI/2+i*Math.PI/24).Select(a=>new Pt(4+4*Math.Cos(a),4*Math.Sin(a)))]);
    private static SequinPlan Beads(Drawing art)=>OutlinePlanner.Beads(art,null,Bead,2.4,2.4,4.8);
    /// <summary>Distância entre vizinhas ao longo do miolo, seja qual for o contorno de cada miçanga.</summary>
    private static double[] Around(SequinPlan beads){
        var on=beads.Centers.Where(p=>Math.Abs(p.Distance(default)-14)<1).OrderBy(p=>Math.Atan2(p.Y,p.X)).ToArray();
        return on.Select((p,i)=>p.Distance(on[(i+1)%on.Length])).ToArray();
    }
    private static void Rhythm(){
        var gaps=Around(Beads(Flower(14.6,Leaf(20,11.2),true)));
        Console.WriteLine($"Miolo com pétalas encostadas: de {gaps.Min():F2} a {gaps.Max():F2} mm entre miçangas");
        Check(gaps.Max()-gaps.Min()<=.3,$"miçangas do miolo de {gaps.Min():F2} a {gaps.Max():F2} mm");
    }
    private static void Unbroken(){
        // A base das pétalas corre junto do miolo, que vem depois no arquivo e ainda assim fica redondo.
        var art=Flower(13.7,Round(),false);var beads=Beads(art);
        double worst=beads.Centers.Where(p=>p.Distance(default)<14.9).Max(p=>Math.Abs(p.Distance(default)-14));var gaps=Around(beads);
        Console.WriteLine($"Miolo sob as pétalas: a até {worst:F2} mm da linha, de {gaps.Min():F2} a {gaps.Max():F2} mm entre miçangas");
        Check(worst<=.35&&gaps.Max()<=2.8,$"miolo ondulado: {worst:F2} mm da linha, {gaps.Max():F2} mm entre miçangas");
    }
    private static void Tipped(){
        var art=new Drawing(new[]{Round()});
        var beads=Beads(art).Centers.OrderBy(p=>p.Distance(new(18.2,0))).ToArray();
        double far=beads[0].Distance(new(18.2,0));
        Console.WriteLine($"Ponta arredondada: miçanga a {far:F2} mm");
        Check(far<=.15,$"miçanga a {far:F2} mm da ponta");
        // As duas vizinhas ficam uma de cada lado, à mesma distância da ponta.
        double one=beads[1].Distance(beads[0]),two=beads[2].Distance(beads[0]);
        Check(beads[1].Y*beads[2].Y<0&&Math.Abs(one-two)<.3&&two<3,$"vizinhas da ponta a {one:F2} e {two:F2} mm");
        // Um círculo pequeno não tem ponta: a distribuição continua regular.
        var ring=Beads(new(new[]{Oval(4,4)})).Centers;
        var gaps=ring.Select((p,i)=>p.Distance(ring[(i+1)%ring.Count])).ToArray();
        Check(gaps.Max()-gaps.Min()<.05,$"círculo pequeno de {gaps.Min():F2} a {gaps.Max():F2} mm");
    }
    private static void Flowing(){
        // Numa fileira ou num anel, cada peça continua na direção da anterior. No arranjo solto, a cadeia vira a toda hora.
        var ahead=new List<double>();
        foreach(var c in All){
            int straight=0,all=0;
            foreach(var chain in Chains(c.Plan.Sequins!))for(int i=2;i<chain.Length;i++){
                var u=chain[i-1]-chain[i-2];var v=chain[i]-chain[i-1];all++;
                if(Math.Abs(Math.Atan2(u.X*v.Y-u.Y*v.X,u.X*v.X+u.Y*v.Y))<=Math.PI/4)straight++;
            }
            Console.WriteLine($"{c.Name}: {100d*straight/all:F0}% da sequência em frente");
            Check(straight>=.55*all,$"{c.Name}: {100d*straight/all:F0}% da sequência em frente, mínimo 55%");
            ahead.Add(100d*straight/all);
        }
        Check(ahead.Average()>=75,$"média {ahead.Average():F0}% da sequência em frente, mínimo 75%");
    }
    private static void Rings(){
        foreach(var c in All.Where(c=>c.Name.StartsWith("círculo"))){
            var p=c.Plan.Sequins!.Centers;int border=0,all=0;
            // As peças de fora ficam à mesma distância do centro.
            double far=p.Max(q=>q.Distance(default));
            foreach(var q in p)if(q.Distance(default)>far-.6*c.Sequin){all++;if(q.Distance(default)>far-.2*c.Sequin)border++;}
            Console.WriteLine($"{c.Name}: {border} de {all} peças de fora no mesmo anel");
            Check(border>=.85*all,$"{c.Name}: {border} de {all} peças de fora no mesmo anel");
        }
    }
    private static MaterialPlan Plan(Drawing art,double sequin)=>
        MaterialPlan.Create(art,new(false,true,true,.4,3,sequin,Bead,.4,true,null,true,OutlinePlanner.SuggestedStep(sequin)));
    /// <summary>Porcentagem das peças que seguem o passo e a direção, ou a curva, da sequência em que são presas.</summary>
    private static double Lined(SequinPlan plan){
        int good=0;
        foreach(var c in Chains(plan)){
            var turn=new double[c.Length];
            for(int i=1;i<c.Length-1;i++){var u=c[i]-c[i-1];var v=c[i+1]-c[i];turn[i]=Math.Atan2(u.X*v.Y-u.Y*v.X,u.X*v.X+u.Y*v.Y)*180/Math.PI;}
            bool Even(int i)=>i>0&&i<c.Length-1&&Math.Abs(c[i].Distance(c[i-1])-c[i].Distance(c[i+1]))<=.12*plan.Diameter&&(Math.Abs(turn[i])<=8||
                Math.Abs(turn[i])<50&&(i>1&&Math.Abs(turn[i]-turn[i-1])<=8||i<c.Length-2&&Math.Abs(turn[i]-turn[i+1])<=8));
            good+=Enumerable.Range(0,c.Length).Count(i=>Even(i-1)||Even(i)||Even(i+1));
        }
        return 100d*good/plan.Centers.Count;
    }
    private static void Shaky(){
        // Um contorno traçado sobre uma imagem treme um décimo de milímetro. Os anéis de dentro não podem copiar nem ampliar isso.
        var art=new Drawing(new[]{Shape(Enumerable.Range(0,280).Select(i=>{
            double a=i*Math.PI/140,r=15+.09*Math.Sin(i*2.4)+.06*Math.Sin(i*1.1);return new Pt(r*Math.Cos(a),r*Math.Sin(a));
        }))});
        foreach(double sequin in new[]{3,3.8}){
            var plan=Plan(art,sequin);double lined=Lined(plan.Sequins!);
            Console.WriteLine($"Borda tremida, Ø{sequin}: {lined:F0}% alinhadas, fundo {plan.Coverage:F1}%");
            Check(lined>=85&&plan.Coverage>=98,$"Ø{sequin}: {lined:F0}% alinhadas (mínimo 85%), fundo {plan.Coverage:F1}%");
        }
    }
    private static void Petals(){
        var results=(from angle in new[]{0d,25,70} from size in new[]{(24d,16d),(30,19)} from sequin in new[]{3,3.8} select (angle,size,sequin)).AsParallel().AsOrdered().Select(e=>{
            double c=Math.Cos(e.angle*Math.PI/180),s=Math.Sin(e.angle*Math.PI/180);
            var plan=Plan(new(new[]{Shape(Leaf(e.size.Item1,e.size.Item2).Points.Select(p=>new Pt(p.X*c-p.Y*s,p.X*s+p.Y*c)))}),e.sequin);
            return (Name:$"pétala {e.size.Item1} x {e.size.Item2} mm a {e.angle}°, Ø{e.sequin}",Lined:Lined(plan.Sequins!),plan.Coverage);
        }).ToArray();
        foreach(var r in results)Console.WriteLine($"{r.Name}: {r.Lined:F0}% alinhadas, fundo {r.Coverage:F1}%");
        Console.WriteLine($"Pétalas: média {results.Average(r=>r.Lined):F0}% alinhadas, fundo {results.Average(r=>r.Coverage):F1}%");
        Check(results.Average(r=>r.Lined)>=80&&results.All(r=>r.Coverage>=97),$"média {results.Average(r=>r.Lined):F0}% alinhadas, mínimo 80%; menor fundo {results.Min(r=>r.Coverage):F1}%, mínimo 97%");
    }
    private static void Closed(){
        // O ponto em que cada anel fecha é onde sobrava um vão visível, mesmo com 98% cobertos.
        const double sequin=3.8,pace=.1;
        var art=Flower(14.6,Leaf(20,11.2),true);
        var plan=MaterialPlan.Create(art,new(false,true,true,.4,3,sequin,Bead,.4,true,null,true,OutlinePlanner.SuggestedStep(sequin)));
        var open=new List<Pt>();
        for(double x=-13;x<=13;x+=pace)for(double y=-13;y<=13;y+=pace){
            var p=new Pt(x,y);
            if(p.Distance(default)<=13&&plan.Beads!.Centers.All(b=>b.Distance(p)>Bead/2)&&plan.Sequins!.Centers.All(s=>s.Distance(p)>sequin/2))open.Add(p);
        }
        double most=open.Select(p=>open.Count(q=>q.Distance(p)<=sequin/2)*pace*pace).DefaultIfEmpty(0).Max()/(Math.PI*sequin*sequin/4);
        Console.WriteLine($"Maior vão do miolo: {100*most:F1}% de uma lantejoula, fundo {plan.Coverage:F1}%");
        Check(most<=.08,$"vão de {100*most:F1}% de uma lantejoula no miolo, máximo 8%");
    }
    private static void Covered(){
        foreach(var c in All){Console.WriteLine($"{c.Name}: {c.Plan.Coverage:F1}%");Check(c.Plan.Coverage>=97,$"{c.Name}: {c.Plan.Coverage:F1}% cobertos, mínimo 97%");}
    }
}
