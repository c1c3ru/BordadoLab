using BordadoLab.Core;

internal static class ContourChoiceTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Escolha: todos marcados produz exatamente o plano sem escolha", AllEqualsNone),
        ("Escolha: um, dois ou vários contornos geram só as suas posições", Subsets),
        ("Escolha: desmarcar não preenche buraco, ilha ou moldura vizinha", Nested),
        ("Escolha: peças que encostam ou se cruzam se separam sem perda nem repetição", Partition),
        ("Escolha: adornos mistos alternam dentro do que foi escolhido", Mixed),
        ("Escolha: cobertura distingue não marcado de omissão", Coverage),
        ("Escolha: DST de linha contém só o contorno marcado", Dst),
        ("Escolha: vazia, aberta ou inexistente é recusada", Invalid),
        ("Escolha: ponto na prévia encontra o menor contorno", Pick)
    };
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Rect(double x,double y,double w,double h)=>new("synthetic",
        new Pt[]{new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)},true);
    private static Contour Circle(double x,double y,double r)=>new("synthetic",Enumerable.Range(0,48)
        .Select(i=>new Pt(x+r*Math.Cos(2*Math.PI*i/48),y+r*Math.Sin(2*Math.PI*i/48))).ToArray(),true);
    private static readonly Contour Line=new("line",new Pt[]{new(-5,0),new(-5,9)},false);
    private static MaterialPlan Plan(Drawing d,int[]? chosen,bool thread=true,bool sequins=false,bool beads=false)=>
        MaterialPlan.Create(d,new(thread,sequins,beads,.4,3,2,2,.4,false,chosen));
    private static string Csv(MaterialPlan p){using var w=new StringWriter();p.WriteCsv(w);return w.ToString();}
    private static string[] Keys(MaterialPlan p)=>
        (p.Runs??Array.Empty<TatamiRun>()).Select(r=>string.Join(";",r.Points))
        .Concat((p.Sequins?.Centers??Array.Empty<Pt>()).Select(c=>"L"+c))
        .Concat((p.Beads?.Centers??Array.Empty<Pt>()).Select(c=>"M"+c)).ToArray();
    private static bool Within(Pt p,double x0,double x1)=>p.X>=x0-1e-9&&p.X<=x1+1e-9;

    private static void AllEqualsNone(){
        var d=new Drawing(new[]{Rect(0,0,20,20),Line,Rect(5,5,10,10),Circle(40,10,8)});
        foreach(var (t,s,b) in new[]{(true,false,false),(false,true,false),(true,true,true)}){
            var all=Plan(d,new[]{0,2,3},t,s,b);
            Check(Csv(all)==Csv(Plan(d,null,t,s,b)),"todos marcados divergiu do plano atual");
        }
        Check(Plan(d,null).Contours==null,"sem escolha não há conjunto registrado");
    }
    private static void Subsets(){
        var d=new Drawing(Enumerable.Range(0,5).Select(i=>Rect(i*20,i,10,10)).ToArray());
        foreach(var chosen in new[]{new[]{2},new[]{0,3},new[]{0,1,4}}){
            var p=Plan(d,chosen,sequins:true);
            var points=p.Runs!.SelectMany(r=>r.Points).Concat(p.Sequins!.Centers).ToArray();
            Check(points.All(q=>chosen.Any(i=>Within(q,i*20,i*20+10))),"posição fora da escolha");
            Check(chosen.All(i=>points.Any(q=>Within(q,i*20,i*20+10))),"contorno escolhido sem posições");
            Check(p.Contours!.Order().SequenceEqual(chosen),"escolha não registrada no plano");
        }
    }
    private static void Nested(){
        // Moldura 0, buraco 1, ilha 2.
        var d=new Drawing(new[]{Rect(0,0,30,30),Rect(5,5,20,20),Rect(10,10,10,10)});
        static bool Island(Pt q)=>q.X>10-1e-9&&q.X<20+1e-9&&q.Y>10&&q.Y<20;
        static bool Hole(Pt q)=>q.X>5+1e-9&&q.X<25-1e-9&&q.Y>5&&q.Y<25;
        var frame=Plan(d,new[]{0}).Runs!;
        Check(!frame.Any(r=>Hole((r.Points[0]+r.Points[^1])*.5)),"buraco ou ilha preenchidos ao desmarcar");
        Check(Csv(Plan(d,new[]{0,1}))==Csv(Plan(d,new[]{0})),"marcar o buraco não muda o preenchimento");
        var island=Plan(d,new[]{2}).Runs!;
        Check(island.Count>0&&island.SelectMany(r=>r.Points).All(Island),"ilha isolada");
    }
    private static void Partition(){
        var arts=new Dictionary<string,Drawing>{
            ["encostados"]=new(new[]{Rect(0,0,10,10),Rect(10,0,10,10),Rect(4,10,12,6)}),
            ["cruzados"]=new(new[]{Circle(0,0,10),Circle(8,3,7),Circle(-6,6,5)}),
            ["repetidos"]=new(new[]{Rect(0,0,9,9),Rect(0,0,9,9),Rect(0,0,9,9)}),
            ["laço"]=new(new[]{new Contour("laco",new Pt[]{new(0,0),new(12,12),new(12,0),new(0,12)},true),Rect(3,3,20,4)}),
            ["aninhados"]=new(new[]{Rect(0,0,30,30),Circle(15,15,10),Circle(15,15,5),Line,Rect(30,2,8,8)})
        };
        foreach(var (name,d) in arts)foreach(bool sequins in new[]{false,true}){
            var all=Keys(Plan(d,null,!sequins,sequins)).Order().ToArray();
            var parts=new List<string>();
            for(int i=0;i<d.Contours.Count;i++){
                if(!d.Contours[i].Closed)continue;
                try{parts.AddRange(Keys(Plan(d,new[]{i},!sequins,sequins)));}
                catch(InvalidOperationException){/* contorno sem área própria, como um buraco */}
            }
            Check(all.Length>0&&parts.Order().SequenceEqual(all),$"{name}: {parts.Count} posições somadas, {all.Length} no plano inteiro");
        }
    }
    private static void Mixed(){
        var d=new Drawing(new[]{Rect(0,0,12,12),Rect(20,0,12,12)});
        var p=Plan(d,new[]{1},false,true,true);
        Check(Math.Abs(p.Sequins!.Centers.Count-p.Beads!.Centers.Count)<=1&&p.Sequins.Centers.Count>0,"alternância perdida");
        Check(p.Sequins.Centers.Concat(p.Beads.Centers).All(q=>Within(q,20,32)),"adorno fora da escolha");
    }
    private static void Coverage(){
        var d=new Drawing(new[]{Rect(0,0,30,30),Rect(5,5,20,20),Rect(40,0,10,10),Rect(50,0,10,10),Rect(70,0,10,10)});
        var r=CoverageAnalyzer.Analyze(d,Plan(d,new[]{4}));
        Check(r.Contours[4] is { Role:CoverageRole.Fillable, ThreadPositions:>0, Missing:FillMaterial.None },"marcado");
        Check(r.Contours[1].Role==CoverageRole.Hole,"buraco continua identificado");
        Check(new[]{0,2,3}.All(i=>r.Contours[i] is { Role:CoverageRole.NotChosen, ThreadPositions:0, Missing:FillMaterial.None }),"não marcado");
        Check(!r.HasWarnings,"não marcado não é incerteza nem omissão");
        var touching=CoverageAnalyzer.Analyze(d,Plan(d,new[]{2}));
        Check(touching.Contours[2].Role==CoverageRole.Ambiguous&&touching.HasWarnings,"contato com o vizinho segue avisado");
        var limited=CoverageAnalyzer.Analyze(d,Plan(d,new[]{4}),workLimit:1);
        Check(limited.BudgetExceeded&&limited.HasWarnings,"orçamento");
    }
    private static void Dst(){
        var d=new Drawing(new[]{Rect(0,0,10,10),Rect(30,0,10,10)});
        var p=Plan(d,new[]{1});
        Check(p.CanExportDst,"plano exportável");
        using var data=new MemoryStream(DstExport.Encode(p.Runs!));
        var stitches=DstReader.Read(data).Events.Where(e=>e.Kind==DstEventKind.Stitch).ToArray();
        Check(stitches.Length>0&&stitches.All(e=>e.X>=300&&e.X<=400),"costura fora do contorno marcado ou arte deslocada");
    }
    private static void Invalid(){
        var d=new Drawing(new[]{Rect(0,0,10,10),Line,Rect(2,2,4,4)});
        foreach(var chosen in new[]{Array.Empty<int>(),new[]{1},new[]{-1},new[]{3},new[]{0,9}})
            try{Plan(d,chosen);throw new Exception("escolha inválida aceita: "+string.Join(",",chosen));}
            catch(ArgumentException){}
        try{Plan(d,new[]{2});throw new Exception("buraco sozinho não tem o que bordar");}
        catch(InvalidOperationException ex){Check(ex.Message.Contains("escolhidos"),"mensagem deve citar a escolha: "+ex.Message);}
    }
    private static void Pick(){
        var owners=new ContourOwners(new Drawing(new[]{Rect(0,0,30,30),Rect(5,5,20,20),Line,Rect(30,0,10,10)}));
        Check(owners.At(new(2,2))==0&&owners.At(new(15,15))==1&&owners.At(new(35,5))==3,"menor contorno");
        Check(owners.At(new(-5,4))==null&&owners.At(new(90,90))==null,"fora de tudo");
    }
}
