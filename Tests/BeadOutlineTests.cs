using BordadoLab.Core;

internal static class BeadOutlineTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Contorno de miçangas: cantos, passo regular e posição sobre a linha", Square),
        ("Contorno de miçangas: curva sem falha e sem sobreposição", Curve),
        ("Contorno de miçangas: linha comum recebe uma única fileira", Shared),
        ("Contorno de miçangas: buraco contornado e ilha não escolhida ignorada", Holes),
        ("Contorno de miçangas: lantejoulas sobrepostas não alcançam as miçangas", Fill),
        ("Contorno de miçangas: recheio centralizado em cada peça", Centered),
        ("Contorno de miçangas: passo que atingiria a peça anterior é recusado", Step),
        ("Contorno de miçangas: DST em cadeia, conferido pelo verificador", Dst),
        ("Contorno de miçangas: nenhum ponto atinge peça já colocada", Needle),
        ("Contorno de miçangas: verificador recusa cadeia alterada", Tampered),
        ("Contorno de miçangas: revisão de sequência e perfil próprios", Review),
        ("Contorno de miçangas: cobertura conta as peças por contorno", Coverage),
        ("Contorno de miçangas: opção desligada não muda o plano", Off)
    };
    private static readonly DecorationSetting S=new(3,AnchorSide.North),B=new(4,AnchorSide.North);
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Rect(double x,double y,double w,double h)=>new("synthetic",
        new Pt[]{new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)},true);
    private static Contour Circle(double x,double y,double r,int n=90)=>new("synthetic",Enumerable.Range(0,n)
        .Select(i=>new Pt(x+r*Math.Cos(2*Math.PI*i/n),y+r*Math.Sin(2*Math.PI*i/n))).ToArray(),true);
    // Pétala com duas pontas agudas.
    private static Contour Petal(double x,double y)=>new("synthetic",
        Enumerable.Range(0,20).Select(i=>new Pt(x+i*1.5,y+7*Math.Sin(Math.PI*i/20)))
        .Concat(Enumerable.Range(0,20).Select(i=>new Pt(x+30-i*1.5,y-7*Math.Sin(Math.PI*i/20)))).ToArray(),true);
    // Dentes estreitos entre canais: trechos vizinhos da mesma fileira ficam próximos.
    private static Contour Comb(double x,double y){
        var p=new List<Pt>{new(x,y),new(x+50,y)};
        for(int i=4;i>=0;i--)p.AddRange(new Pt[]{new(x+i*10+10,y+16),new(x+i*10+5.3,y+16),new(x+i*10+5,y+9-i*.7),new(x+i*10+4.7,y+16)});
        p.Add(new(x,y+16));return new("synthetic",p,true);
    }
    private static Drawing Art(params Contour[] c)=>new(c);
    private static MaterialPlan Plan(Drawing d,bool sequins=true,double bead=2,double gap=.4,double sequin=3,double step=2.4,
        bool reserve=true,int[]? chosen=null)=>
        MaterialPlan.Create(d,new(false,sequins,true,.4,3,sequin,bead,gap,reserve,chosen,true,step));
    private static double Closest(IReadOnlyList<Pt> p){
        double min=double.MaxValue;
        for(int i=0;i<p.Count;i++)for(int j=i+1;j<p.Count;j++)min=Math.Min(min,p[i].Distance(p[j]));
        return min;
    }
    private static double ToEdge(Pt p,Drawing d)=>d.Contours.Where(c=>c.Closed).SelectMany(c=>c.Points.Select((a,i)=>(a,b:c.Points[(i+1)%c.Points.Count])))
        .Min(e=>{
            var v=e.b-e.a;var w=p-e.a;double t=Math.Clamp((v.X*w.X+v.Y*w.Y)/(v.X*v.X+v.Y*v.Y),0,1);
            return p.Distance(e.a+v*t);
        });

    private static void Square(){
        var d=Art(Rect(0,0,28,28));
        var p=Plan(d,sequins:false);var c=p.Beads!.Centers;
        foreach(var corner in d.Contours[0].Points)Check(c.Any(q=>q.Distance(corner)<1e-9),"canto sem miçanga");
        Check(c.All(q=>ToEdge(q,d)<1e-6),"miçanga fora da linha");
        // 28 mm por lado e 2,8 mm de passo: 10 intervalos por lado.
        Check(c.Count==40&&Math.Abs(Closest(c)-2.8)<1e-6,$"{c.Count} miçangas, menor distância {Closest(c):F3}");
        Check(p.Sequins==null&&p.CanExportDecorations,"somente contorno deve ser exportável");
    }
    private static void Curve(){
        foreach(double radius in new[]{4d,10,25}){
            var c=Plan(Art(Circle(0,0,radius)),sequins:false).Beads!.Centers;
            Check(Closest(c)>=2.4-1e-9,$"raio {radius}: sobreposição");
            var steps=c.Select((q,i)=>q.Distance(c[(i+1)%c.Count])).ToArray();
            Check(steps.Max()<2*2.8&&steps.Max()-steps.Min()<.1,$"raio {radius}: falha ou passo irregular {steps.Min():F2}–{steps.Max():F2}");
        }
        var tips=Plan(Art(Petal(0,0)),sequins:false).Beads!.Centers;
        Check(Closest(tips)>=2.4-1e-9,"pontas agudas com sobreposição");
        Check(tips.Any(q=>q.Distance(new(0,0))<1e-9)&&tips.Any(q=>q.Distance(new(30,0))<1e-9),"ponta sem miçanga");
    }
    private static void Shared(){
        var d=Art(Rect(0,0,28,28),Rect(28,0,28,28));
        var c=Plan(d,sequins:false).Beads!.Centers;
        Check(Closest(c)>=2.4-1e-9,"fileira dupla na linha comum");
        Check(c.Count(q=>Math.Abs(q.X-28)<1e-9)==11,"linha comum incompleta");
        Check(c.Count==40+29,$"{c.Count} miçangas");
        var right=Plan(d,sequins:false,chosen:new[]{1}).Beads!.Centers;
        Check(right.Count==40&&right.All(q=>q.X>=28-1e-9),"só o contorno escolhido");
    }
    private static void Holes(){
        // Moldura 0, buraco 1, ilha 2.
        var d=Art(Rect(0,0,56,56),Rect(14,14,28,28),Rect(25.2,25.2,5.6,5.6));
        int Near(IReadOnlyList<Pt> c,int ring)=>c.Count(q=>ToEdge(q,Art(d.Contours[ring]))<1e-6);
        var all=Plan(d,sequins:false).Beads!.Centers;
        Check(Near(all,0)==80&&Near(all,1)==40&&Near(all,2)==8,"moldura, buraco e ilha");
        var frame=Plan(d,sequins:false,chosen:new[]{0}).Beads!.Centers;
        Check(Near(frame,0)==80&&Near(frame,1)==40&&Near(frame,2)==0,"o buraco limita a moldura; a ilha não foi escolhida");
        var island=Plan(d,sequins:false,chosen:new[]{2}).Beads!.Centers;
        Check(island.Count==8&&Near(island,2)==8,"somente a ilha");
    }
    private static void Fill(){
        foreach(var d in new[]{Art(Rect(0,0,28,28)),Art(Circle(0,0,20),Petal(20,0)),Art(Rect(0,0,40,40),Circle(20,20,8))}){
            var p=Plan(d);
            Check(p.Sequins!.Centers.Count>5,"recheio vazio");
            Check(p.Sequins.Centers.All(q=>ToEdge(q,d)>=1.5+1+.4-1e-9),"lantejoula alcança o contorno");
            Check(p.Sequins.Centers.All(s=>p.Beads!.Centers.All(b=>s.Distance(b)>=1.5+1+.4-1e-9)),"lantejoula sobre miçanga");
            Check(Math.Abs(Closest(p.Sequins.Centers)-2.4)<1e-6,"passo diferente do informado");
        }
    }
    private static void Centered(){
        // Peças simétricas em posições quaisquer: o recheio repete a simetria e não depende da vizinha.
        var d=Art(Petal(3.3,1.7),Circle(61.1,4.9,11),Rect(-41.7,-7.3,21,17));
        var all=Plan(d).Sequins!.Centers;
        foreach(var (x,y) in new[]{(18.3,1.7),(61.1,4.9),(-31.2,1.2)}){
            var piece=all.Where(p=>Math.Abs(p.X-x)<16).ToArray();
            Check(piece.Length>5&&piece.All(p=>piece.Any(q=>q.Distance(new(2*x-p.X,2*y-p.Y))<1e-6)),$"recheio fora do centro da peça em {x}");
        }
        var alone=Plan(d,chosen:new[]{0}).Sequins!.Centers;
        Check(alone.SequenceEqual(all.Where(p=>Math.Abs(p.X-18.3)<16)),"a escolha moveu as lantejoulas");
    }
    private static void Step(){
        var d=Art(Rect(0,0,28,28));
        foreach(double bad in new[]{0,-1,1.89,double.NaN,double.PositiveInfinity})
            try{Plan(d,step:bad);throw new Exception("passo aceito: "+bad);}
            catch(ArgumentException ex) when(ex is not null){Check(ex.Message.Contains("lantejoula"),"mensagem: "+ex.Message);}
        Check(Plan(d,step:1.9).Sequins!.Centers.Count>Plan(d,step:3).Sequins!.Centers.Count,"passo mínimo deve ser aceito");
        Check(Plan(d,sequins:false,step:0).Beads!.Centers.Count>0,"sem lantejoulas o passo não participa");
        try{MaterialPlan.Create(d,new(true,true,false,.4,3,3,2,.4,true,null,true,2.4));throw new Exception("contorno sem miçangas aceito");}
        catch(ArgumentException){}
    }
    private static DstDocument Read(byte[] data)=>DstReader.Read(new MemoryStream(data));
    private static void Dst(){
        foreach(var d in new[]{Art(Rect(0,0,28,28)),Art(Circle(40,-10,20),Petal(60,-10)),Art(Rect(0,0,56,56),Rect(14,14,28,28))})
        foreach(bool sequins in new[]{true,false}){
            var p=Plan(d,sequins);
            var data=DstExport.EncodeDecorations(p,sequins?S:null,B);
            using var stream=new MemoryStream(data);
            DstVerifier.Check(stream,p,sequins?S:null,B);
            var e=Read(data).Events;
            int pieces=(p.Sequins?.Centers.Count??0)+p.Beads!.Centers.Count;
            Check(e.Count(x=>x.Kind==DstEventKind.ModeJump)==(p.Sequins?.Centers.Count??0)*3+p.Beads.Centers.Count*4,"códigos");
            int toggles=e.Count(x=>x.Kind==DstEventKind.ModeToggle);
            Check(toggles%2==0&&toggles<2*pieces/3,$"cadeias não usadas: {toggles} alternâncias para {pieces} peças");
            Check(e.Where(x=>x.SpecialMode).All(x=>x.Kind!=DstEventKind.Jump)&&!e[^1].SpecialMode,"salto convencional no modo especial");
        }
        try{DstExport.EncodeDecorations(Plan(Art(Rect(0,0,28,28)),reserve:false),S,B);throw new Exception("sem reserva");}
        catch(ArgumentException){}
    }
    private static void Needle(){
        foreach(double step in new[]{1.9,2.4,3.5})foreach(double sequin in new[]{3d,5}){
            if(step<sequin/2+.4)continue;
            var p=Plan(Art(Circle(0,0,22),Petal(22,0),Rect(-60,-10,25,18),Comb(-60,20)),sequin:sequin,step:step);
            var laid=new List<(double X,double Y,double R)>();
            DstEvent? previous=null;int index=0;var own=(X:0d,Y:0d,R:0d);
            foreach(var e in Read(DstExport.EncodeDecorations(p,S,B)).Events){
                if(e.Kind==DstEventKind.ModeJump&&previous?.Kind!=DstEventKind.ModeJump){
                    if(index>0)laid.Add(own);
                    own=(e.X,e.Y,index<p.Sequins!.Centers.Count?sequin*5:10);index++;
                }
                if(e.Kind==DstEventKind.Stitch)
                    foreach(var piece in laid)
                        Check(Math.Sqrt(Math.Pow(e.X-piece.X,2)+Math.Pow(e.Y-piece.Y,2))>=piece.R-1e-9,$"passo {step}, Ø {sequin}: ponto em ({e.X},{e.Y}) atinge peça em ({piece.X},{piece.Y})");
                previous=e;
            }
            Check(index==p.Sequins!.Centers.Count+p.Beads!.Centers.Count,"peças no arquivo");
        }
    }
    private static void Tampered(){
        var p=Plan(Art(Rect(0,0,28,28)));
        var data=DstExport.EncodeDecorations(p,S,B);
        for(int record=5;record<data.Length/3-180;record+=37){
            var changed=(byte[])data.Clone();changed[512+record*3]^=1;
            try{DstVerifier.Check(new MemoryStream(changed),p,S,B);}
            catch(FormatException){continue;}
            throw new Exception("alteração aceita no registro "+record);
        }
        try{DstVerifier.Check(new MemoryStream(data),p,B,S);throw new Exception("códigos trocados aceitos");}
        catch(FormatException){}
    }
    private static void Review(){
        var p=Plan(Art(Rect(0,0,28,28)));
        var r=DstSequenceReview.Analyze(Read(DstExport.EncodeDecorations(p,S,B)),p);
        int pieces=p.Sequins!.Centers.Count+p.Beads!.Centers.Count;
        Check(r.Order==SequenceOrder.ConsistentWithDecorationProfile,"ordem: "+r.Order);
        Check(r.Operations.Single(o=>o.Operation==SequenceOperation.Decoration).Count==pieces,"aplicações contadas por cadeia");
        var mixed=MaterialPlan.Create(Art(Rect(0,0,28,28)),new(true,true,true,.4,3,3,2,.4,true,null,true,2.4));
        Check(DstSequenceReview.Analyze(Read(DstExport.EncodeDecorations(mixed,S,B)),mixed).Order==SequenceOrder.ConsistentWithMixedProfile,"misto");
        Check(DstSequenceReview.Analyze(Read(DstExport.EncodeDecorations(p,S,B)),mixed).Order==SequenceOrder.Inconsistent,"plano trocado");
        var profile=DecorationProfile.FromPlan(p,"e","f","d",S,B);
        Check(profile.FixationGeometry=="chained-hole-v1"&&profile==DecorationProfile.FromPlan(p,"e","f","d",S,B),"perfil");
    }
    private static void Coverage(){
        var d=Art(Rect(0,0,56,56),Rect(14,14,28,28));
        var p=Plan(d);var r=CoverageAnalyzer.Analyze(d,p);
        Check(r.Contours[0] is { Role:CoverageRole.Fillable, BeadPositions:80, Missing:FillMaterial.None },"moldura: "+r.Contours[0]);
        Check(r.Contours[1] is { Role:CoverageRole.Hole, BeadPositions:40, SequinPositions:0 },"buraco: "+r.Contours[1]);
        Check(!r.HasWarnings&&r.Contours.Sum(c=>c.BeadPositions)==p.Beads!.Centers.Count,"miçanga sobre a linha não é incerteza");
        var touching=Art(Rect(0,0,28,28),Rect(28,0,28,28));
        var t=CoverageAnalyzer.Analyze(touching,Plan(touching));
        Check(t.Contours.Sum(c=>c.BeadPositions)==69&&t.HasWarnings,"contato segue ambíguo, com miçangas contadas");
    }
    private static void Off(){
        var d=Art(Rect(0,0,28,28),Circle(60,0,12));
        static string Csv(MaterialPlan p){using var w=new StringWriter();p.WriteCsv(w);return w.ToString();}
        var plain=MaterialPlan.Create(d,new(true,true,true,.4,3,3,2,.4,true));
        var off=MaterialPlan.Create(d,new(true,true,true,.4,3,3,2,.4,true,null,false,2.4));
        Check(Csv(plain)==Csv(off)&&off.Sequins!.Starts==null&&off.Beads!.Starts==null,"plano mudou");
        Check(DstExport.EncodeDecorations(plain,S,B).SequenceEqual(DstExport.EncodeDecorations(off,S,B)),"DST mudou");
    }
}
