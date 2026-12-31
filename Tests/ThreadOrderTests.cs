using BordadoLab.Core;

/// <summary>Ordem dos trajetos de linha: menos viagens entre formas e entre partes de uma forma, com desenhos sintéticos.</summary>
internal static class ThreadOrderTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Ordem da linha: cada forma termina antes da próxima", Shapes),
        ("Ordem da linha: poucas viagens em forma com braços ou buraco", Arms),
        ("Ordem da linha: mesmos trajetos, sem perder nem repetir", Same),
        ("Ordem da linha: forma simples continua idêntica", Simple),
        ("Ordem da linha: poucas viagens longas no DST", File)
    };
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Shape(IEnumerable<Pt> p)=>new("synthetic",p.ToArray(),true);
    private static Contour Circle(double x,double y,double r)=>Shape(Enumerable.Range(0,90).Select(i=>new Pt(x+r*Math.Cos(i*Math.PI/45),y+r*Math.Sin(i*Math.PI/45))));
    private static Drawing Row()=>new(new[]{Circle(0,0,10),Circle(60,2,9),Circle(30,-3,8),Circle(90,0,10)});
    private static Drawing Comb()=>new(new[]{Shape(new Pt[]{new(0,0),new(50,0),new(50,30),new(40,30),new(40,8),new(30,8),new(30,30),new(20,30),new(20,8),new(10,8),new(10,30),new(0,30)})});
    private static Drawing Ring()=>new(new[]{Circle(0,0,18),Circle(0,0,9)});
    private static IReadOnlyList<TatamiRun> Runs(Drawing art,IReadOnlyCollection<int>? chosen=null)=>
        MaterialPlan.Create(art,new(true,false,false,.4,3,3,2,.4,false,chosen)).Runs!;
    /// <summary>Distâncias entre o fim de um trajeto e o começo do seguinte.</summary>
    private static double[] Trips(IReadOnlyList<TatamiRun> runs)=>runs.Zip(runs.Skip(1)).Select(e=>e.First.Points[^1].Distance(e.Second.Points[0])).ToArray();

    private static void Shapes(){
        var art=Row();var owners=new ContourOwners(art);var runs=Runs(art);
        var order=runs.Select(r=>owners.At((r.Points[0]+r.Points[^1])*.5)!.Value).ToArray();
        int changes=order.Zip(order.Skip(1)).Count(e=>e.First!=e.Second);
        Console.WriteLine($"Quatro círculos: {changes} passagens de um para outro, {Trips(runs).Sum():F0} mm de viagem");
        Check(changes==3,$"{changes} passagens entre quatro formas, esperado 3");
        // Da primeira para a vizinha, sem pular uma forma e voltar.
        Check(order.Distinct().SequenceEqual(new[]{2,0,1,3})||Trips(runs).Where(t=>t>5).Sum()<130,"viagem maior que a necessária: "+string.Join(" ",order.Distinct()));
        var two=Runs(art,new[]{0,3});
        Check(Trips(two).Count(t=>t>5)==1,"a escolha de contornos precisa manter a ordem");
    }
    private static void Arms(){
        foreach(var (name,art,most) in new[]{("pente",Comb(),3),("anel",Ring(),3)}){
            int far=Trips(Runs(art)).Count(t=>t>5);
            Console.WriteLine($"{name}: {far} viagens de mais de 5 mm");
            Check(far<=most,$"{name}: {far} viagens de mais de 5 mm, máximo {most}");
        }
    }
    private static void Same(){
        static string Key(TatamiRun r)=>string.Join(";",r.Points);
        foreach(var art in new[]{Row(),Comb(),Ring()}){
            var before=FillPlanner.Tatami(art,.4,3).Select(Key).Order();
            Check(before.SequenceEqual(Runs(art).Select(Key).Order()),"os trajetos mudaram além da ordem");
        }
    }
    private static void Simple(){
        foreach(var art in new[]{new Drawing(new[]{Circle(5,5,12)}),new Drawing(new[]{Shape(new Pt[]{new(0,0),new(30,0),new(30,20),new(0,20)})})})
            Check(FillPlanner.Tatami(art,.4,3).SelectMany(r=>r.Points).SequenceEqual(Runs(art).SelectMany(r=>r.Points)),"forma simples mudou");
    }
    private static void File(){
        var plan=MaterialPlan.Create(Row(),new(true,false,false,.4,3,3,2,.4));var data=DstExport.Encode(plan.Runs!);
        using(var stream=new MemoryStream(data))DstVerifier.Check(stream,plan,null,null);
        DstEvent? from=null,previous=null;int far=0;
        foreach(var e in DstReader.Read(new MemoryStream(data)).Events){
            if(e.Kind==DstEventKind.Jump)from??=previous;
            else{if(from!=null&&Math.Max(Math.Abs(previous!.X-from.X),Math.Abs(previous.Y-from.Y))>50)far++;from=null;}
            previous=e;
        }
        Console.WriteLine($"Quatro círculos no DST: {far} viagens de mais de 5 mm");
        Check(far<=3,$"{far} viagens de mais de 5 mm no DST, máximo 3");
    }
}
