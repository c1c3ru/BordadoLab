using BordadoLab.Core;

/// <summary>Mede quanto do desenho o modo de contorno cobre, em desenhos sintéticos.</summary>
internal static class FillCoverageTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Cobertura do bordado: fundo coberto em cada desenho e diâmetro", Area),
        ("Cobertura do bordado: ao menos 98% do fundo entre as miçangas", Goal),
        ("Cobertura do bordado: nenhum lugar vazio onde caiba uma lantejoula", Vacant),
        ("Cobertura do bordado: passo maior que a lantejoula continua separado", Apart),
        ("Cobertura do bordado: porcentagem informada ao operador", Reported),
        ("Cobertura do bordado: porcentagem com a faixa da borda", Whole),
        ("Cobertura do bordado: linhas do desenho com miçanga", Lines),
        ("Cobertura do bordado: partes estreitas recebem uma fileira no meio", Narrow),
        ("Cobertura do bordado: passo sugerido acompanha o diâmetro", Suggested)
    };
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Shape(IEnumerable<Pt> p)=>new("synthetic",p.ToArray(),true);
    private static Contour Rect(double x,double y,double w,double h)=>Shape(new Pt[]{new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)});
    private static Contour Circle(double x,double y,double r)=>Shape(Enumerable.Range(0,120)
        .Select(i=>new Pt(x+r*Math.Cos(i*Math.PI/60),y+r*Math.Sin(i*Math.PI/60))));
    private static Contour Petal(double x,double y,double angle,double from,double length,double width)=>Shape(
        Enumerable.Range(0,48).Select(i=>{
            double t=i<24?i/24d:2-i/24d,u=from+length*t,v=(i<24?1:-1)*width*Math.Sin(Math.PI*Math.Pow(t,.8));
            return new Pt(x+u*Math.Cos(angle)-v*Math.Sin(angle),y+u*Math.Sin(angle)+v*Math.Cos(angle));
        }));
    private static (string Name,Drawing Art,double Least)[] Arts=>new[]{
        ("girassol",new Drawing(Enumerable.Range(0,10).Select(i=>Petal(0,0,i*Math.PI/5+.2,15.2,15,5)).Prepend(Circle(0,0,15)).ToArray()),84d),
        ("folhas e haste",new Drawing(new[]{Rect(-.8,0,1.6,22),Circle(0,-9,9),Petal(0,22,.4,.5,20,4)}),82),
        ("moldura inclinada",new Drawing(new[]{Shape(new Pt[]{new(0,0),new(40,15),new(25,55),new(-15,40)}),Circle(12.5,27.5,8)}),86),
        ("estrela",new Drawing(new[]{Shape(Enumerable.Range(0,10).Select(i=>new Pt((i%2==0?25:11)*Math.Sin(i*Math.PI/5),(i%2==0?25:11)*Math.Cos(i*Math.PI/5))))}),80)
    };
    private static readonly Dictionary<(string,double),MaterialPlan> plans=new();
    /// <summary>Plano com o passo sugerido, calculado uma vez para todos os testes.</summary>
    private static MaterialPlan Suggested(string name,Drawing art,double sequin)=>
        plans.TryGetValue((name,sequin),out var plan)?plan:plans[(name,sequin)]=Plan(art,sequin,OutlinePlanner.SuggestedStep(sequin));
    private static MaterialPlan Plan(Drawing art,double sequin,double step)=>
        MaterialPlan.Create(art,new(false,true,true,.4,3,sequin,2,.4,true,null,true,step));
    private static double ToSegment(Pt p,Pt a,Pt b){
        var v=b-a;var w=p-a;double t=Math.Clamp((v.X*w.X+v.Y*w.Y)/(v.X*v.X+v.Y*v.Y),0,1);
        return p.Distance(a+v*t);
    }
    /// <summary>Porcentagem da área que alguma peça cobre, em pontos a cada 0,3 mm.</summary>
    private static double Covered(Drawing art,MaterialPlan plan){
        var owners=new ContourOwners(art);var points=art.Contours.SelectMany(c=>c.Points).ToArray();
        var pieces=plan.Sequins!.Centers.Select(p=>(p,r:plan.Sequins.Diameter/2)).Concat(plan.Beads!.Centers.Select(p=>(p,r:plan.Beads.Diameter/2)))
            .OrderBy(e=>e.p.X).ToArray();
        int inside=0,covered=0,first=0;double most=pieces.Max(e=>e.r);
        for(double x=points.Min(p=>p.X);x<=points.Max(p=>p.X);x+=.3){
            while(first<pieces.Length&&pieces[first].p.X<x-most)first++;
            var near=pieces.Skip(first).TakeWhile(e=>e.p.X<=x+most).ToArray();
            for(double y=points.Min(p=>p.Y);y<=points.Max(p=>p.Y);y+=.3){
                var q=new Pt(x,y);if(!owners.Fills(q))continue;
                inside++;if(near.Any(e=>e.p.Distance(q)<=e.r))covered++;
            }
        }
        return 100d*covered/inside;
    }
    /// <summary>Meio círculo com faixa curva, como uma fatia de fruta: a borda reta e a curva se encontram em cantos.</summary>
    private static Drawing Slice(){
        Contour Half(double radius)=>Shape(Enumerable.Range(0,61).Select(i=>new Pt(radius*Math.Cos(Math.PI+i*Math.PI/60),radius*Math.Sin(Math.PI+i*Math.PI/60))));
        return new(new[]{Half(35)});
    }
    private static (string Name,Drawing Art)[] Wide=>new[]{
        ("girassol",Arts[0].Art),("moldura inclinada",Arts[2].Art),("fatia",Slice()),("círculo",new Drawing(new[]{Circle(0,0,15)}))
    };
    private static double ToLines(Pt q,Drawing art)=>art.Contours.Min(c=>c.Points.Select((a,i)=>ToSegment(q,a,c.Points[(i+1)%c.Points.Count])).Min());
    /// <summary>Porcentagem do fundo entre as fileiras de miçangas que alguma peça cobre, em pontos a cada 0,25 mm.</summary>
    private static double Between(Drawing art,MaterialPlan plan){
        var owners=new ContourOwners(art);var points=art.Contours.SelectMany(c=>c.Points).ToArray();int inside=0,covered=0;
        for(double x=points.Min(p=>p.X);x<=points.Max(p=>p.X);x+=.25)for(double y=points.Min(p=>p.Y);y<=points.Max(p=>p.Y);y+=.25){
            var q=new Pt(x,y);if(!owners.Fills(q)||ToLines(q,art)<plan.Beads!.Diameter/2)continue;
            inside++;
            if(plan.Sequins!.Centers.Any(p=>p.Distance(q)<=plan.Sequins.Diameter/2)||plan.Beads.Centers.Any(p=>p.Distance(q)<=plan.Beads.Diameter/2))covered++;
        }
        return 100d*covered/inside;
    }
    private static void Goal(){
        foreach(var (name,art) in Wide)foreach(double sequin in new[]{2d,3}){
            double percent=Between(art,Suggested(name,art,sequin));
            Console.WriteLine($"Fundo {name}, Ø{sequin:F1}: {percent:F1}%");
            Check(percent>=98,$"{name}, Ø{sequin:F1}: {percent:F1}% do fundo coberto, mínimo 98%");
        }
    }
    private static void Vacant(){
        foreach(var (name,art) in Wide)foreach(double sequin in new[]{2d,3,4}){
            var plan=Suggested(name,art,sequin);var owners=new ContourOwners(art);
            var points=art.Contours.SelectMany(c=>c.Points).ToArray();double least=OutlinePlanner.LeastStep(sequin);
            // Pontos regulares dentro de uma peça: a parte ainda descoberta diz se vale colocar outra ali.
            var disc=Enumerable.Range(-6,13).SelectMany(i=>Enumerable.Range(-6,13).Select(j=>new Pt(i,j)*(sequin/12)))
                .Where(p=>p.Distance(new(0,0))<=sequin/2).ToArray();
            for(double x=points.Min(p=>p.X);x<=points.Max(p=>p.X);x+=.2)for(double y=points.Min(p=>p.Y);y<=points.Max(p=>p.Y);y+=.2){
                var q=new Pt(x,y);
                if(!owners.Fills(q)||plan.Sequins!.Centers.Any(p=>p.Distance(q)<least)||plan.Beads!.Centers.Any(p=>p.Distance(q)<sequin/2+.5)||
                    ToLines(q,art)<sequin/2+.5||plan.Beads.FixingPoints().Any(p=>p.Distance(q)<sequin/2+.25))continue;
                double free=disc.Count(o=>plan.Sequins.Centers.All(p=>p.Distance(q+o)>sequin/2))/(double)disc.Length;
                Check(free<.5,$"{name}, Ø{sequin:F1}: falta uma lantejoula em {x:F1}; {y:F1} ({100*free:F0}% descoberto)");
            }
        }
    }
    private static void Apart(){
        // Vãos pedidos pelo operador não são preenchidos.
        foreach(double step in new[]{2.4,3.5}){
            var c=Plan(Slice(),1.4,step).Sequins!.Centers;
            double closest=c.Select((p,i)=>c.Skip(i+1).Select(q=>q.Distance(p)).DefaultIfEmpty(double.MaxValue).Min()).Min();
            Check(closest>=step*.75-.3,$"passo {step}: peças a {closest:F2} mm");
        }
    }
    private static void Reported(){
        foreach(var (name,art) in new[]{Arts[0],Arts[1]}.Select(a=>(a.Name,a.Art))){
            var plan=Suggested(name,art,3);double measured=Between(art,plan);
            Check(plan.Coverage is { } told&&Math.Abs(told-measured)<=1,$"{name}: informado {plan.Coverage:F1}%, medido {measured:F1}%");
        }
        // Na faixa de 3,9 mm não cabe lantejoula de 5 mm nem fecham as miçangas: a porcentagem precisa mostrar.
        var strip=new Drawing(new[]{Rect(-1.95,0,3.9,30),Circle(0,-9,9)});
        Check(Plan(strip,5,3.75).Coverage<OutlinePlanner.CoverageGoal,"faixa estreita dada como coberta");
        // Peças separadas deixam vazios, e escolher só uma parte mede só essa parte.
        Check(Plan(Slice(),3,4).Coverage<OutlinePlanner.CoverageGoal,"passo maior que a lantejoula dado como coberto");
        var one=MaterialPlan.Create(Arts[0].Art,new(false,true,true,.4,3,3,2,.4,true,new HashSet<int>{0},true,2.25));
        Check(one.Coverage>=OutlinePlanner.CoverageGoal,$"só o miolo da flor: {one.Coverage:F1}%");
        Check(MaterialPlan.Create(Slice(),new(false,true,false,.4,3,3,2,.4,true)).Coverage==null,"porcentagem fora do modo de contorno");
    }
    private static void Whole(){
        // Medida à parte, em toda a área até a linha. O buraco da moldura fica fora.
        foreach(var (name,art,_) in Arts){
            var plan=Suggested(name,art,3);double measured=Covered(art,plan);
            Check(plan.TotalCoverage is { } told&&Math.Abs(told-measured)<=1,$"{name}: informado {plan.TotalCoverage:F1}%, medido {measured:F1}%");
            Check(plan.TotalCoverage<plan.Coverage-1,$"{name}: a borda não pesou ({plan.TotalCoverage:F1}% de {plan.Coverage:F1}%)");
        }
        // Só a peça escolhida entra na conta: o resto do desenho, sem peças, derrubaria a porcentagem.
        var one=MaterialPlan.Create(Arts[0].Art,new(false,true,true,.4,3,3,2,.4,true,new HashSet<int>{0},true,2.25));
        Check(one.TotalCoverage is >90 and <100,$"só o miolo da flor: {one.TotalCoverage:F1}%");
        Check(MaterialPlan.Create(Slice(),new(false,true,false,.4,3,3,2,.4,true)).TotalCoverage==null,"porcentagem fora do modo de contorno");
        Check(MaterialPlan.Create(Slice(),new(false,false,true,.4,3,3,2,.4,true,null,true)).TotalCoverage==null,"porcentagem sem lantejoulas");
    }
    private static void Area(){
        foreach(var (name,art,least) in Arts){
            var results=new List<string>();
            foreach(double sequin in new[]{1.4,2,3,4}){
                double percent=Covered(art,Suggested(name,art,sequin));
                results.Add($"Ø{sequin:F1} {percent:F1}%");
                // Peças grandes não entram nas pontas; o mínimo cai 5 pontos a cada milímetro acima de 2 mm.
                double needed=least-5*Math.Max(0,sequin-2);
                Check(percent>=needed,$"{name}, Ø{sequin:F1}: {percent:F1}% cobertos, mínimo {needed:F1}%");
            }
            Console.WriteLine($"Cobertura {name}: {string.Join(" | ",results)}");
        }
    }
    private static void Lines(){
        foreach(var (name,art,_) in Arts){
            var beads=Suggested(name,art,3).Beads!.Centers;double total=0,bare=0;
            foreach(var c in art.Contours)for(int i=0;i<c.Points.Count;i++){
                var a=c.Points[i];var b=c.Points[(i+1)%c.Points.Count];int n=(int)Math.Ceiling(a.Distance(b)/.1);
                for(int k=0;k<n;k++){
                    var q=a+(b-a)*((k+.5)/n);total+=a.Distance(b)/n;
                    if(beads.All(p=>p.Distance(q)>1.45))bare+=a.Distance(b)/n;
                }
            }
            Check(100*bare/total<=8,$"{name}: {100*bare/total:F1}% das linhas sem miçanga");
        }
    }
    private static void Narrow(){
        // Mais estreita que duas fileiras: a miçanga fica no meio e alcança as duas linhas.
        foreach(double width in new[]{.8,1.6,2.3}){
            var beads=MaterialPlan.Create(new Drawing(new[]{Rect(0,0,width,30)}),new(false,false,true,.4,3,3,2,.4,true,null,true)).Beads!.Centers;
            var ordered=beads.OrderBy(p=>p.Y).ToArray();
            Check(beads.All(p=>Math.Abs(p.X-width/2)<1e-6),$"{width} mm: miçanga fora do meio");
            Check(ordered.Zip(ordered.Skip(1)).All(e=>e.First.Distance(e.Second) is >=2.4-1e-9 and <4.8),$"{width} mm: falha na fileira");
        }
        var wide=MaterialPlan.Create(new Drawing(new[]{Rect(0,0,2.5,30)}),new(false,false,true,.4,3,3,2,.4,true,null,true)).Beads!.Centers;
        Check(wide.All(p=>Math.Abs(p.X)<1e-6||Math.Abs(p.X-2.5)<1e-6||Math.Abs(p.Y)<1e-6||Math.Abs(p.Y-30)<1e-6),"cabem duas fileiras, uma em cada linha");
    }
    private static void Suggested(){
        foreach(var (diameter,step) in new[]{(1.4,1.1),(2,1.5),(3,2.25),(4,3),(5,3.75)})
            Check(Math.Abs(OutlinePlanner.SuggestedStep(diameter)-step)<1e-9,$"Ø{diameter}: {OutlinePlanner.SuggestedStep(diameter)}");
        for(double d=.1;d<=30;d+=.1){
            double step=OutlinePlanner.SuggestedStep(d);
            Check(step>=OutlinePlanner.LeastStep(d)-1e-9&&(d<=.8||step<=d),$"Ø{d:F1}: passo {step} perigoso ou sem sobreposição");
        }
    }
}
