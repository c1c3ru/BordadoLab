using BordadoLab.Core;

/// <summary>Cobertura e distâncias da agulha em várias formas, escalas e lantejoulas, com desenhos sintéticos.</summary>
internal static class AnySizeTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Qualquer tamanho: cobre quase tudo que uma lantejoula alcança", Reach),
        ("Qualquer tamanho: distâncias entre furos, inclusive das miçangas extras", Holes),
        ("Qualquer tamanho: nenhum ponto do DST atinge peça já colocada", Needle),
        ("Qualquer tamanho: miçangas do contorno continuam sobre a linha", Lines),
        ("Qualquer tamanho: distância até a linha só diminui com a miçanga afastada", Moved),
        ("Qualquer tamanho: distância menor só com a miçanga afastada, nos dois lados da faixa", Both),
        ("Qualquer tamanho: faixa estreita não aproxima a lantejoula da peça vizinha", Neighbor),
        ("Qualquer tamanho: a mesma arte dá o mesmo resultado", Repeatable),
        ("Qualquer direção: fixação inclinada passa na conferência do DST", Slanted)
    };
    private const double Bead=2,Apart=Bead+.4;
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Shape(IEnumerable<Pt> p)=>new("synthetic",p.ToArray(),true);
    private static Contour Circle(double r)=>Shape(Enumerable.Range(0,120).Select(i=>new Pt(r*Math.Cos(i*Math.PI/60),r*Math.Sin(i*Math.PI/60))));
    private static Contour Rect(double x,double y,double w,double h)=>Shape(new Pt[]{new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)});
    private static Contour Half(double y,double r)=>Shape(Enumerable.Range(0,61).Select(i=>new Pt(r*Math.Cos(Math.PI+i*Math.PI/60),y+r*Math.Sin(Math.PI+i*Math.PI/60))));
    private static Contour Petal(double y,double angle,double from,double length,double width)=>Shape(Enumerable.Range(0,48).Select(i=>{
        double t=i<24?i/24d:2-i/24d,u=from+length*t,v=(i<24?1:-1)*width*Math.Sin(Math.PI*Math.Pow(t,.8));
        return new Pt(u*Math.Cos(angle)-v*Math.Sin(angle),y+u*Math.Sin(angle)+v*Math.Cos(angle));
    }));
    private static (string Name,Contour[] Art)[] Shapes=>new[]{
        ("fatia",new[]{Half(0,35),Half(-2,28)}),
        ("flor",Enumerable.Range(0,10).Select(i=>Petal(0,i*Math.PI/5+.2,15.2,15,5)).Prepend(Circle(15)).ToArray()),
        ("folha",new[]{Rect(-.8,0,1.6,22),Petal(22,.4,.5,20,4),Petal(8,2.6,.9,18,4)}),
        ("estrela",new[]{Shape(Enumerable.Range(0,10).Select(i=>new Pt((i%2==0?25:11)*Math.Sin(i*Math.PI/5),(i%2==0?25:11)*Math.Cos(i*Math.PI/5))))}),
        ("anel",new[]{Circle(20),Circle(13)}),
        ("triângulo",new[]{Shape(new Pt[]{new(0,0),new(30,0),new(15,26)})}),
        // Estreita aos poucos: tem um trecho em que só uma miçanga extra cabe entre as duas linhas.
        ("cunha",new[]{Shape(new Pt[]{new(0,0),new(40,-6),new(40,6)})})
    };
    private static Drawing Scaled(Contour[] art,double width){
        var x=art.SelectMany(c=>c.Points).Select(p=>p.X).ToArray();double scale=width/(x.Max()-x.Min());
        return new(art.Select(c=>Shape(c.Points.Select(p=>p*scale))).ToArray());
    }
    private static MaterialPlan Plan(Drawing art,double sequin)=>
        MaterialPlan.Create(art,new(false,true,true,.4,3,sequin,Bead,.4,true,null,true,OutlinePlanner.SuggestedStep(sequin)));
    private static (string Name,Drawing Art,double Sequin,MaterialPlan Plan)[]? cases;
    /// <summary>Casos calculados uma vez para todos os testes, ao mesmo tempo.</summary>
    private static (string Name,Drawing Art,double Sequin,MaterialPlan Plan)[] All=>cases??=
        (from shape in Shapes from width in new[]{40d,55} from sequin in new[]{2d,3,4,5}
         where shape.Name!="fatia"||sequin<width/13
         select (shape.Name,Art:Scaled(shape.Art,width),Width:width,Sequin:sequin)).AsParallel().AsOrdered()
        .Select(c=>($"{c.Name} {c.Width} mm, Ø{c.Sequin}",c.Art,c.Sequin,Plan(c.Art,c.Sequin))).ToArray();
    private static double Clearance(double sequin)=>sequin/2+Math.Max(.4,Bead/4);
    /// <summary>Ponto da linha mais próximo.</summary>
    private static Pt Foot(Pt p,Drawing art)=>art.Contours.SelectMany(c=>c.Points.Select((a,i)=>{
        var v=c.Points[(i+1)%c.Points.Count]-a;var w=p-a;return a+v*Math.Clamp((v.X*w.X+v.Y*w.Y)/(v.X*v.X+v.Y*v.Y),0,1);
    })).MinBy(q=>q.Distance(p));
    private static double ToLine(Pt p,Drawing art)=>Foot(p,art).Distance(p);
    private static IEnumerable<Pt> Grid(Drawing art,double pace){
        var p=art.Contours.SelectMany(c=>c.Points).ToArray();var owners=new ContourOwners(art);
        double minX=p.Min(q=>q.X),maxX=p.Max(q=>q.X),minY=p.Min(q=>q.Y),maxY=p.Max(q=>q.Y);
        for(double x=minX;x<=maxX;x+=pace)for(double y=minY;y<=maxY;y+=pace)if(owners.Fills(new(x,y)))yield return new(x,y);
    }

    private static void Reach(){
        // Fundo a mais de meia miçanga da linha. O limite é o que alguma lantejoula alcançaria sem quebrar as distâncias.
        var results=All.AsParallel().AsOrdered().Select(c=>{
            var beads=c.Plan.Beads!.Centers;var sequins=c.Plan.Sequins!.Centers;double radius=c.Sequin/2,clear=Clearance(c.Sequin);
            var ground=Grid(c.Art,.2).Select(p=>(At:p,Line:ToLine(p,c.Art))).ToArray();
            var places=ground.Where(g=>g.Line>=clear&&beads.All(b=>b.Distance(g.At)>=clear)).Select(g=>g.At).ToArray();
            int all=0,covered=0,possible=0;
            foreach(var (p,line) in ground){
                if(line<Bead/2)continue;
                all++;
                if(beads.Any(b=>b.Distance(p)<=Bead/2)||sequins.Any(s=>s.Distance(p)<=radius)){covered++;possible++;}
                else if(places.Any(s=>s.Distance(p)<=radius))possible++;
            }
            Check(Math.Abs(100d*covered/all-c.Plan.Coverage!.Value)<=1,$"{c.Name}: informado {c.Plan.Coverage:F1}%, medido {100d*covered/all:F1}%");
            return (c.Name,Percent:100d*covered/all,Possible:100d*possible/all);
        }).ToArray();
        foreach(var r in results.OrderBy(r=>r.Percent).Take(5))Console.WriteLine($"Menor cobertura {r.Name}: {r.Percent:F1}% de {r.Possible:F1}% alcançáveis");
        Console.WriteLine($"Cobertura média em {results.Length} casos: {results.Average(r=>r.Percent):F1}%");
        foreach(var r in results)Check(r.Percent>=.92*r.Possible,$"{r.Name}: {r.Percent:F1}% cobertos de {r.Possible:F1}% alcançáveis");
        Check(results.Average(r=>r.Percent)>=96,$"média {results.Average(r=>r.Percent):F1}%, mínimo 96%");
    }
    private static double Closest(IReadOnlyList<Pt> p)=>p.Select((a,i)=>p.Skip(i+1).Select(b=>b.Distance(a)).DefaultIfEmpty(double.MaxValue).Min()).Min();
    private static void Holes(){
        Check(All.Any(c=>c.Plan.Beads!.Centers.Any(b=>ToLine(b,c.Art)>=Bead/2)),"nenhum caso com miçangas extras");
        foreach(var c in All){
            var sequins=c.Plan.Sequins!.Centers;var beads=c.Plan.Beads!;
            Check(Closest(sequins)>=OutlinePlanner.LeastStep(c.Sequin)-1e-6,$"{c.Name}: furo a {Closest(sequins):F3} mm de outra lantejoula");
            Check(Closest(beads.Centers)>=Apart-1e-6,$"{c.Name}: miçangas a {Closest(beads.Centers):F3} mm");
            double hole=sequins.Min(s=>beads.Centers.Min(b=>b.Distance(s)));
            Check(hole>=Clearance(c.Sequin)-1e-6,$"{c.Name}: furo da miçanga a {hole:F3} mm do furo da lantejoula");
            double fixing=sequins.Min(s=>beads.FixingPoints().Min(b=>b.Distance(s)));
            Check(fixing>=c.Sequin/2+.25-1e-6,$"{c.Name}: fixação da miçanga a {fixing:F3} mm do furo da lantejoula");
        }
    }
    private static void Needle(){
        DecorationSetting sequin=new(3,AnchorSide.North),bead=new(4,AnchorSide.North);
        foreach(var c in All){
            var data=DstExport.EncodeDecorations(c.Plan,sequin,bead);
            using(var stream=new MemoryStream(data))DstVerifier.Check(stream,c.Plan,sequin,bead);
            var laid=new List<(double X,double Y,double R)>();DstEvent? previous=null;int index=0;var own=(X:0d,Y:0d,R:0d);
            foreach(var e in DstReader.Read(new MemoryStream(data)).Events){
                if(e.Kind==DstEventKind.ModeJump&&previous?.Kind!=DstEventKind.ModeJump){
                    if(index>0)laid.Add(own);
                    own=(e.X,e.Y,index<c.Plan.Sequins!.Centers.Count?c.Sequin*5:Bead*5);index++;
                }
                if(e.Kind==DstEventKind.Stitch)foreach(var piece in laid)
                    Check(Math.Sqrt(Math.Pow(e.X-piece.X,2)+Math.Pow(e.Y-piece.Y,2))>=piece.R-1e-9,$"{c.Name}: ponto em ({e.X},{e.Y}) atinge peça em ({piece.X},{piece.Y})");
                previous=e;
            }
            Check(index==c.Plan.Sequins!.Centers.Count+c.Plan.Beads!.Centers.Count,$"{c.Name}: peças no arquivo");
        }
    }
    private static void Lines(){
        foreach(var c in All){
            var beads=c.Plan.Beads!;var starts=beads.Starts!;
            // Entre duas linhas muito próximas, uma miçanga no meio cobre as duas; em faixa estreita, o deslocamento vai até 40% do diâmetro.
            int last=0;
            for(int k=0;k<starts.Count;k++){
                int end=k+1<starts.Count?starts[k+1]:beads.Centers.Count;
                if(end-starts[k]==1)continue;
                last=starts[k];
                for(int i=last;i<end;i++)Check(ToLine(beads.Centers[i],c.Art)<=Apart/2+1e-6,$"{c.Name}: miçanga do contorno a {ToLine(beads.Centers[i],c.Art):F2} mm da linha");
            }
            // Longe da linha só há miçangas extras, presas uma a uma depois das cadeias do contorno.
            Check(beads.Centers.Take(last).All(p=>ToLine(p,c.Art)<=Apart/2+1e-6),$"{c.Name}: miçanga extra antes do contorno");
            double total=0,bare=0;
            foreach(var line in c.Art.Contours)for(int i=0;i<line.Points.Count;i++){
                var a=line.Points[i];var b=line.Points[(i+1)%line.Points.Count];int n=(int)Math.Ceiling(a.Distance(b)/.2);
                for(int k=0;k<n;k++){var q=a+(b-a)*((k+.5)/n);total+=a.Distance(b)/n;if(beads.Centers.All(p=>p.Distance(q)>1.6))bare+=a.Distance(b)/n;}
            }
            Check(100*bare/total<=12,$"{c.Name}: {100*bare/total:F1}% das linhas sem miçanga");
        }
    }
    private static void Moved(){
        int closer=0;
        foreach(var c in All){
            double full=Clearance(c.Sequin);
            foreach(var s in c.Plan.Sequins!.Centers){
                var foot=Foot(s,c.Art);double missing=full-foot.Distance(s);
                if(missing<=1e-3)continue;
                closer++;
                Check(missing<=Bead*.25+1e-3,$"{c.Name}: furo {missing:F2} mm mais perto da linha, máximo {Bead*.25} mm");
                // As miçangas dos dois lados do ponto mais próximo estão do outro lado da linha.
                var outward=(foot-s)*(1/foot.Distance(s));
                var near=c.Plan.Beads!.Centers.Where(b=>b.Distance(foot)<=Apart/2+.8).ToArray();
                Check(near.Length>0&&near.All(b=>(b.X-foot.X)*outward.X+(b.Y-foot.Y)*outward.Y>=-.05),
                    $"{c.Name}: lantejoula em ({s.X:F1}; {s.Y:F1}) perto da linha sem a miçanga afastada");
            }
        }
        Check(closer>0,"nenhum caso com a distância menor");
    }
    private static void Both(){
        // No meio de uma faixa, a peça fica perto de duas linhas. A regra vale para cada uma, não só para a mais próxima.
        int closer=0;
        foreach(var c in All.Where(c=>c.Name.StartsWith("cunha",StringComparison.Ordinal))){
            double full=Clearance(c.Sequin);var line=c.Art.Contours[0].Points;
            foreach(var s in c.Plan.Sequins!.Centers)for(int i=0;i<line.Count;i++){
                var a=line[i];var v=line[(i+1)%line.Count]-a;var w=s-a;
                var foot=a+v*Math.Clamp((v.X*w.X+v.Y*w.Y)/(v.X*v.X+v.Y*v.Y),0,1);
                if(full-foot.Distance(s)<=1e-3)continue;
                closer++;
                var outward=(foot-s)*(1/foot.Distance(s));
                var inner=c.Plan.Beads!.Centers.Where(b=>b.Distance(foot)<=Apart/2+.8&&(b.X-foot.X)*outward.X+(b.Y-foot.Y)*outward.Y<-.05).ToArray();
                Check(inner.Length==0,$"{c.Name}: furo a {foot.Distance(s):F2} mm da linha (mínimo {full:F2}), com miçanga não afastada em ({inner.FirstOrDefault().X:F1}; {inner.FirstOrDefault().Y:F1})");
            }
        }
        Check(closer>0,"nenhum caso com a distância menor");
    }
    private static void Neighbor(){
        // A faixa da esquerda só aceita lantejoulas com as miçangas afastadas; a da direita tem espaço e não muda de distância.
        foreach(double sequin in new[]{3d,5}){
            double wide=2*Clearance(sequin)-.4;
            var art=new Drawing(new[]{Rect(0,0,wide,30),Rect(wide,0,20,30)});var centers=Plan(art,sequin).Sequins!.Centers;
            Check(centers.Any(p=>p.X<wide),$"Ø{sequin}: faixa estreita vazia");
            var right=centers.Where(p=>p.X>wide).Min(p=>p.X-wide);
            Check(right>=Clearance(sequin)-1e-6,$"Ø{sequin}: lantejoula vizinha a {right:F2} mm da linha");
        }
    }
    private static void Repeatable(){
        var c=All.First(c=>c.Name.StartsWith("anel"));var again=Plan(c.Art,c.Sequin);
        Check(again.Sequins!.Centers.SequenceEqual(c.Plan.Sequins!.Centers)&&again.Beads!.Centers.SequenceEqual(c.Plan.Beads!.Centers),"resultado mudou");
    }
    private static void Slanted(){
        // Em 30° e 60°, a fixação cai no meio de um décimo de milímetro: gravação e conferência precisam arredondar igual.
        DecorationSetting setting=new(3,AnchorSide.North);
        foreach(double angle in new[]{30d,45,60,120,150})foreach(double diameter in new[]{1.5,2,3,5}){
            Pt side=new(Math.Cos(angle*Math.PI/180)*40,Math.Sin(angle*Math.PI/180)*40),bottom=new(37,0);
            foreach(double shift in new[]{0,.13,1.7}){
                Pt at=new(shift,shift/3);var art=new Drawing(new[]{Shape(new[]{at,at+bottom,at+bottom+side,at+side})});
                var plan=MaterialPlan.Create(art,new(false,false,true,.4,3,3,diameter,.4,true,null,true));
                using var stream=new MemoryStream(DstExport.EncodeDecorations(plan,null,setting));
                try{DstVerifier.Check(stream,plan,null,setting);}
                catch(Exception e){throw new Exception($"{angle}°, Ø{diameter}: {e.Message}");}
            }
        }
    }
}
