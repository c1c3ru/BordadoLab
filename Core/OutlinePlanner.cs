using System.Runtime.ExceptionServices;

namespace BordadoLab.Core;

/// <summary>Arrumação das lantejoulas dentro do contorno de miçangas. Automático escolhe a que mais cobre.</summary>
public enum SequinPattern { Automatic, Horizontal, Vertical, Diagonal, Contour }

/// <summary>Miçangas sobre as linhas dos contornos e lantejoulas em fileiras sobrepostas.
/// Geometria em mm; não emite comandos de máquina.</summary>
public static class OutlinePlanner
{
    private const int MaxItems=500_000;
    private const long MaxWork=120_000_000;
    // Acima desta curva entre dois segmentos, o vértice é um canto do desenho.
    private const double CornerDegrees=30;
    // Numa curva fechada que vira mais que isto no comprimento de uma miçanga, há uma ponta arredondada.
    private const double TipDegrees=50;
    private const double Side=1e-6;

    /// <summary>Contém os pontos de um contorno em sequência; aberto quando só parte dele limita a área.</summary>
    private sealed record Line(int Contour,IReadOnlyList<Pt> Points,bool Closed);
    /// <summary>Trecho entre dois cantos: posições possíveis das miçangas e distância de cada uma na linha.</summary>
    private sealed record Run(int Line,Pt[] Path,double[] At,bool Corner,bool Tip);

    /// <summary>Passo que cobre o fundo sem a agulha atingir a peça anterior, em centésimos de mm.</summary>
    public static double SuggestedStep(double diameter)=>Math.Ceiling(Math.Max(diameter*.75,LeastStep(diameter))*100-1e-6)/100;

    /// <summary>A agulha entra no centro da peça seguinte: ele precisa ficar fora da peça já colocada.</summary>
    public static double LeastStep(double diameter)=>diameter/2+.4;

    /// <summary>Menor distância do furo da lantejoula até a linha: a borda dela entra um pouco sob a miçanga, e a agulha da miçanga cai fora dela.</summary>
    public static double LeastEdge(double sequin,double bead)=>sequin/2+Math.Max(.4,bead/4);

    /// <param name="chosen">Contornos escolhidos, ou nulo para todos.</param>
    /// <param name="pitch">Passo desejado; o usado entre dois cantos é igual ou um pouco maior.</param>
    /// <param name="separation">Menor distância aceita entre duas peças quaisquer.</param>
    /// <param name="room">Largura entre duas linhas em que cabe uma fileira de lantejoulas, ou zero sem elas.</param>
    public static SequinPlan Beads(Drawing drawing,IReadOnlySet<int>? chosen,double diameter,double pitch,double separation,
        double room=0,CancellationToken token=default)
    {
        token.ThrowIfCancellationRequested();
        if(!double.IsFinite(pitch)||!double.IsFinite(separation)||separation<=0||pitch<separation)
            throw new ArgumentOutOfRangeException(nameof(pitch),"Folga entre miçangas inválida.");
        var lines=Lines(drawing,chosen,token);
        var walks=lines.Select(line=>new Walk(line)).ToArray();
        var facing=new Facing(drawing,chosen,lines,diameter,separation,room,token);
        // A forma maior fica com a fileira contínua; as menores encostam nela.
        double Area(int i){
            var c=drawing.Contours[lines[i].Contour].Points;
            return Math.Round(Math.Abs(c.Select((a,k)=>(a-c[0],c[(k+1)%c.Count]-c[0])).Sum(e=>e.Item1.X*e.Item2.Y-e.Item1.Y*e.Item2.X)),6);
        }
        var runs=Enumerable.Range(0,walks.Length).OrderByDescending(Area).SelectMany(i=>Runs(i,walks[i],facing,separation,token)).ToArray();
        (List<(double S,Pt At)>[] Kept,double Uneven) Place(bool parts,bool even){
            var kept=lines.Select(_=>new List<(double S,Pt At)>()).ToArray();
            var cells=new Dictionary<(long,long),List<Pt>>();
            int total=0;
            bool Try(int line,double s,Pt at){
                token.ThrowIfCancellationRequested();
                if(!Take(cells,at,separation))return false;
                if(++total>MaxItems)throw new InvalidOperationException("Limite de miçangas excedido; aumente o diâmetro ou a folga.");
                kept[line].Add((walks[line].Wrap(s),at));return true;
            }
            IEnumerable<(double S,Pt At)> Along(Run run,int first,int last){
                var path=run.Path[first..(last+1)];
                foreach(double at in Even(path,pitch,pitch,token)){
                    int n=(int)Math.Min(at,path.Length-2);double s=run.At[first+n]+(run.At[first+n+1]-run.At[first+n])*(at-n);
                    yield return (s,facing.Middle(walks[run.Line],s));
                }
            }
            // Só o que cabe com as peças já colocadas e com as anteriores da própria lista.
            List<(double S,Pt At)> Fitting(IEnumerable<(double S,Pt At)> places){
                var own=new Dictionary<(long,long),List<Pt>>();
                return places.Where(p=>!Near(cells,p.At,separation)&&Take(own,p.At,separation)).ToList();
            }
            IEnumerable<(double S,Pt At)> Parted(Run run){
                // De ponta a ponta de cada parte que outra linha deixou livre.
                var free=run.Path.Select(p=>!Near(cells,p,separation)).ToArray();
                for(int n=0;n<free.Length;n++){
                    if(!free[n])continue;
                    int first=n;while(n+1<free.Length&&free[n+1])n++;
                    if(run.Path[first].Distance(run.Path[n])<separation&&n-first<=16){int half=(first+n)/2;yield return (run.At[half],run.Path[half]);continue;}
                    yield return (run.At[first],run.Path[first]);yield return (run.At[n],run.Path[n]);
                    foreach(var place in Along(run,first,n))yield return place;
                }
            }
            // Peças já postas que ocupam a linha, de qualquer contorno, no ponto do trecho mais perto de cada uma.
            List<(int At,Pt Peer)> Anchors(Run run){
                var close=new Dictionary<Pt,(int At,double Far)>();
                for(int n=0;n<run.Path.Length;n++){
                    var p=run.Path[n];long x=(long)Math.Floor(p.X/separation),y=(long)Math.Floor(p.Y/separation);
                    for(long i=x-1;i<=x+1;i++)for(long j=y-1;j<=y+1;j++)if(cells.TryGetValue((i,j),out var cell))foreach(var q in cell){
                        double far=q.Distance(p);
                        if(far<separation&&(!close.TryGetValue(q,out var best)||far<best.Far))close[q]=(n,far);
                    }
                }
                return close.Select(e=>(e.Value.At,e.Key)).OrderBy(e=>e.At).ThenBy(e=>e.Key.X).ThenBy(e=>e.Key.Y).ToList();
            }
            // Entre duas peças já postas, a mesma distância de ponta a ponta: a fileira não perde o ritmo ao lado de outra linha.
            IEnumerable<(double S,Pt At)> Spread(Run run){
                var anchors=Anchors(run);
                // Em linha fechada, o último trecho volta à primeira peça.
                if(anchors.Count>0&&run.Path[0]==run.Path[^1])anchors.Add((run.Path.Length-1,anchors[0].Peer));
                for(int k=0;k+1<anchors.Count;k++){
                    var (first,from)=anchors[k];var (last,to)=anchors[k+1];
                    if(last-first<2)continue;
                    Pt[] path=[from,..run.Path[(first+1)..last],to];
                    foreach(double at in Even(path,pitch,pitch,token)){
                        int n=(int)Math.Min(at,path.Length-2);
                        double s=run.At[first+n]+(run.At[first+n+1]-run.At[first+n])*(at-n);
                        yield return (s,facing.Middle(walks[run.Line],s));
                    }
                }
            }
            // As duas vizinhas de uma ponta entram juntas, à mesma distância: uma sozinha tiraria o lugar da outra.
            void Flank(Run tip){
                var walk=walks[tip.Line];double from=tip.At[0];
                for(double far=separation;far<1.5*separation;far+=separation/32){
                    if(!walk.Line.Closed&&(from-far<0||from+far>walk.Length))return;
                    var one=facing.Middle(walk,from-far);var two=facing.Middle(walk,from+far);
                    // As linhas inclinadas aproximam o par mais que o previsto: volta em direção à linha até as duas caberem.
                    var left=walk.Point(from-far,out _);var right=walk.Point(from+far,out _);
                    for(int back=1;back<=8&&one.Distance(two)<separation;back++){one+=(left-one)*(1d/(9-back));two+=(right-two)*(1d/(9-back));}
                    if(one.Distance(two)<separation||one.Distance(tip.Path[0])<pitch||two.Distance(tip.Path[0])<pitch)continue;
                    if(Near(cells,one,separation)||Near(cells,two,separation))return;
                    Try(tip.Line,walk.Wrap(from-far),one);Try(tip.Line,walk.Wrap(from+far),two);return;
                }
            }
            // Os cantos definem o desenho e têm prioridade. Uma linha comum a duas peças fica com uma só fileira.
            foreach(var run in runs)if(run.Corner)Try(run.Line,run.At[0],run.Path[0]);
            for(int i=0;i<lines.Count;i++)if(!lines[i].Closed)Try(i,walks[i].Length,walks[i].Point(walks[i].Length,out _));
            int current=-1;
            foreach(var each in runs){
                var run=each;
                // As pontas arredondadas de uma linha vêm antes do resto dela.
                if(run.Line!=current){current=run.Line;foreach(var tip in runs)if(tip.Line==current&&tip.Tip&&Try(current,tip.At[0],tip.Path[0])&&even)Flank(tip);}
                if(!run.Corner&&!run.Tip){
                    // Linha sem canto: começa na peça vizinha, se houver, para não criar uma emenda.
                    var anchors=even?Anchors(run):[];
                    if(anchors.Count>0)run=Turned(run,anchors[0].At,walks[run.Line].Length);else Try(run.Line,run.At[0],run.Path[0]);
                }
                var regular=Along(run,0,run.Path.Length-1).ToList();var places=Fitting(regular);
                if(parts&&places.Count<regular.Count){
                    // Peças de outra linha ocupam parte do trecho: vale a distribuição em que cabem mais.
                    places=Fitting(regular.Concat(run.Path.Select((p,n)=>(run.At[n],p))));
                    var parted=Fitting(Parted(run));
                    if(parted.Count>=places.Count)places=parted;
                    var spread=even?Fitting(Spread(run)):[];
                    if(spread.Count>0&&spread.Count>=places.Count)places=spread;
                }
                foreach(var (s,at) in places)Try(run.Line,s,at);
            }
            // Onde uma peça não coube na posição regular, usa a primeira posição livre da linha.
            double fine=separation/8;
            for(int i=0;i<walks.Length;i++)for(double s=0;s<walks[i].Length;s+=fine)Try(i,s,facing.Middle(walks[i],s));
            // Aproximada da linha em frente, a peça pode não caber entre as de lá: mais perto da própria linha ainda pode haver lugar.
            for(int i=0;i<walks.Length;i++)for(double s=0;s<walks[i].Length;s+=fine){
                var foot=walks[i].Point(s,out _);var aside=facing.Middle(walks[i],s)-foot;
                if(aside.Distance(default)<=diameter*Facing.Limit+1e-6)foreach(double part in new[]{.75,.5,.25,0})if(Try(i,s,foot+aside*part))break;
            }
            // O que passa do passo pedido entre duas vizinhas, ao quadrado: um vão grande pesa mais que vários pequenos.
            double uneven=0;
            foreach(var run in runs){
                var anchors=Anchors(run);
                if(anchors.Count>0&&run.Path[0]==run.Path[^1])anchors.Add((run.Path.Length-1,anchors[0].Peer));
                for(int k=0;k+1<anchors.Count;k++)uneven+=Math.Pow(Math.Max(0,anchors[k].Peer.Distance(anchors[k+1].Peer)-pitch),2);
            }
            return (kept,uneven);
        }
        // Refazer o trecho ao lado de outra linha ajuda em uma ponta e atrapalha onde várias peças se tocam: fica a que deixa menos vão.
        // Em resultado parecido, vale a de distâncias iguais.
        var tries=new[]{Place(true,true),Place(true,false),Place(false,false)};
        var kept=(tries[0].Uneven<=tries.Min(t=>t.Uneven)*1.1+1e-6?tries[0]:tries.MinBy(t=>t.Uneven)).Kept;
        var centers=new List<Pt>();var starts=new List<int>();var contours=new List<int>();
        for(int i=0;i<lines.Count;i++){
            bool open=false;
            foreach(var (_,at) in kept[i].OrderBy(k=>k.S)){
                if(!open||centers[^1].Distance(at)>=2*pitch)starts.Add(centers.Count);
                open=true;centers.Add(at);contours.Add(lines[i].Contour);
            }
        }
        return new(diameter,centers){Starts=starts,Contours=contours};
    }

    /// <summary>Fileiras em vaivém de borda a borda, na direção que mais cobre cada peça do desenho.</summary>
    /// <param name="step">Maior passo desejado; o usado fica entre <see cref="LeastStep"/> e ele, salvo onde nada mais cabe.</param>
    /// <param name="clearance">Menor distância de um furo aos furos das miçangas.</param>
    /// <param name="separation">Menor distância aceita entre duas miçangas.</param>
    /// <param name="edge">Distância de um furo às linhas da arte, igual a <paramref name="clearance"/> ou maior.</param>
    /// <param name="pattern">Arrumação pedida; fora do automático, nenhuma outra é usada, mesmo que cubra mais.</param>
    public static SequinPlan Rows(Drawing drawing,IReadOnlySet<int>? chosen,SequinPlan beads,double diameter,double step,double clearance,double separation,
        double edge,SequinPattern pattern=SequinPattern.Automatic,CancellationToken token=default)
    {
        double least=LeastStep(diameter),point=diameter/2+.25;
        var owners=new ContourOwners(drawing);
        var facing=new Facing(drawing,chosen,Lines(drawing,chosen,token),beads.Diameter,separation,2*clearance,token);
        var limits=Edges(drawing,facing,beads.Centers,separation/2+beads.Diameter/2,edge,token).Concat(beads.Centers.Select(p=>new Obstacle(p,p,clearance))).ToArray();
        // As miçangas vêm depois: a fixação delas não pode atingir uma lantejoula já colocada.
        var fixing=beads.FixingPoints().Select(p=>new Obstacle(p,p,point)).ToArray();
        var pieces=new List<Func<CancellationToken,List<List<Pt>>>>();long work=0;double searched=0;
        for(int i=0;i<drawing.Contours.Count;i++){
            // Cópia por volta: o cálculo de cada peça roda depois, em paralelo.
            int index=i;var contour=drawing.Contours[index];
            if(!contour.Closed||contour.Points.Count<3||chosen?.Contains(index)==false)continue;
            double minX=contour.Points.Min(p=>p.X),maxX=contour.Points.Max(p=>p.X),minY=contour.Points.Min(p=>p.Y),maxY=contour.Points.Max(p=>p.Y);
            Obstacle[] Reach(Obstacle[] all)=>all.Where(o=>Math.Max(o.A.X,o.B.X)>minX-edge&&Math.Min(o.A.X,o.B.X)<maxX+edge&&
                Math.Max(o.A.Y,o.B.Y)>minY-edge&&Math.Min(o.A.Y,o.B.Y)<maxY+edge).ToArray();
            // A distância menor vale só para a peça do desenho de que as miçangas se afastaram, não para a vizinha.
            var around=Reach(limits).Select(o=>o.Opened is { } opened&&opened!=index?o with{Radius=edge}:o).ToArray();
            Obstacle[] near=[..around,..Reach(fixing)];
            var middle=new Pt((minX+maxX)/2,(minY+maxY)/2);
            double size=new Pt(minX,minY).Distance(new(maxX,maxY));
            double cost=(size/step+2*size/(diameter/8))*near.Length;
            work+=(long)Math.Min(cost,MaxWork+1d);
            if(work>MaxWork)throw new InvalidOperationException("Limite de cálculo excedido; aumente o passo entre lantejoulas.");
            bool Inside(Pt p)=>owners.At(p)==index&&owners.Fills(p);
            // Em peças muito detalhadas, só a horizontal: a escolha da direção custaria caro.
            bool turn=searched+cost*Angles.Length<MaxWork/2,free=pattern==SequinPattern.Automatic;
            double[] Along(IEnumerable<double> all)=>pattern switch{SequinPattern.Automatic=>all.ToArray(),SequinPattern.Horizontal=>[0],
                SequinPattern.Vertical=>[90],SequinPattern.Diagonal=>[45],_=>[]};
            bool rings=free||pattern==SequinPattern.Contour;
            if(turn)searched+=cost*Angles.Length;
            pieces.Add(stop=>{
            // Só o fundo entre as miçangas: o que elas já cobrem não precisa de lantejoula.
            var bare=new Barrier(around.Select(o=>o with{Radius=beads.Diameter/2}).ToArray(),stop);
            var sample=turn?Ground(minX,maxX,minY,maxY,Math.Max(diameter/8,Math.Sqrt((maxX-minX)*(maxY-minY)/6000)),bare,Inside,stop):[];
            List<List<Pt>> best=[],neat=[];int covered=-1,ordered=-1,gap=0;(List<List<Pt>> Chains,int Seen,int Gap) widest=([],-1,0);Barrier? barrier=null;Field? fine=null;
            // A cobertura é medida só com as peças que a agulha consegue prender.
            var tried=new List<(int Seen,List<List<Pt>> Chains)>();
            void Compare(List<List<Pt>> rows){
                var chains=Join(rows,step,diameter,stop);
                int seen=sample.Length==0?chains.Sum(c=>c.Count):Covered(sample,chains,diameter/2,stop);
                tried.Add((seen,chains));
                // A diferença mínima mantém a horizontal quando a direção não importa.
                if(covered<0||seen>covered+sample.Length/100){best=chains;covered=seen;}
            }
            List<List<Pt>> Straight(Obstacle[] around,double angle,bool stagger)=>
                Fill(around,Turn.By(angle,middle),minX,maxX,minY,maxY,step,step,least,diameter,Inside,stagger,MaxItems,stop);
            // O passo pedido vale para o recheio inteiro: as peças só se juntam um pouco mais para fechar vãos.
            double apart=Math.Max(least,step*.75);
            if(turn&&step<=diameter){
                barrier=new Barrier(near,stop);
                double pace=Math.Max(diameter/12,Math.Sqrt((maxX-minX)*(maxY-minY)/250_000));
                fine=new Field(Ground(minX,maxX,minY,maxY,pace,bare,Inside,stop),pace,diameter/2);
                if(fine.Points.Length>0){
                    // Fileiras retas em várias direções e anéis, com as peças mais ou menos juntas. Quanto mais juntas na fileira, mais
                    // afastadas podem ficar as fileiras sem abrir vão entre elas.
                    var tidy=new List<(int Seen,bool Rings,List<List<Pt>> Rows)>();
                    void Offer(List<List<Pt>> rows,bool rings)=>tidy.Add((Covered(sample,rows,diameter/2,stop),rings,rows));
                    foreach(double along in new[]{apart,(apart+step)/2,step}.Distinct()){
                        double full=Math.Clamp(Math.Sqrt(diameter*diameter-along*along),apart,step);
                        foreach(double between in new[]{apart,full,step}.Distinct()){
                            foreach(double angle in Along(Angles.Append(Longest(contour))))
                                Offer(Fill(near,Turn.By(angle,middle),minX,maxX,minY,maxY,along,between,apart,diameter,Inside,false,MaxItems,stop),false);
                            if(rings)Offer(Echo(contour,near,along,between,apart,edge,diameter*.35,Inside,false,stop),true);
                        }
                    }
                    // As duas famílias chegam à escolha: anéis cobrem bem a borda, mas quebram nas pontas de uma pétala.
                    // Medidas diferentes dão muitas vezes as mesmas fileiras: cada arranjo entra uma vez só.
                    var ranked=tidy.OrderByDescending(e=>e.Seen).DistinctBy(e=>string.Join(' ',e.Rows.SelectMany(c=>c).Select(p=>$"{p.X:F1};{p.Y:F1}").Order(StringComparer.Ordinal))).ToArray();
                    var fields=ranked.Where(e=>!e.Rings).Take(6).Concat(ranked.Where(e=>e.Rings).Take(2)).Select(e=>e.Rows).ToList();
                    // Primeiro as fileiras puras; elas só ficam mais flexíveis se ainda sobrar vão.
                    // Um vão concentrado aparece mais que a mesma área espalhada em frestas, por isso pesa na escolha.
                    int score=int.MinValue/2;
                    // Com o padrão escolhido, as fileiras só cedem o que não o desfaz.
                    foreach(double stiff in free?new[]{double.PositiveInfinity,16,8,4,2,1,.5}:[double.PositiveInfinity,16,8]){
                        var worths=new List<(int Worth,List<List<Pt>> Rows)>();
                        foreach(var rows in fields){
                            var settled=Settle(rows,fine,barrier,apart,diameter,stiff,stop);
                            var chains=Sequence(settled.SelectMany(c=>c).ToList(),settled,fine,step,diameter,stop);int seen=fine.Points.Length-fine.Open,hole=fine.Gap();
                            int worth=seen-Heavy*hole-(int)(Uneven(settled,diameter)*fine.Whole*Tidy);
                            worths.Add((worth,rows));
                            if(seen-hole>widest.Seen-widest.Gap)widest=(chains,seen,hole);
                            if(worth>score+fine.Points.Length/200){neat=chains;ordered=seen;score=worth;gap=hole;}
                        }
                        if(ordered>=fine.Points.Length*Enough&&gap<=fine.Whole*Visible)return neat;
                        // Com o fundo já coberto, ceder mais só entorta as fileiras e gasta tempo.
                        if(ordered>=fine.Points.Length*Enough&&stiff<=8)break;
                        // Só as mais promissoras continuam: ceder custa bem mais tempo que medir.
                        fields=worths.OrderByDescending(e=>e.Worth).Take(3).Select(e=>e.Rows).ToList();
                    }
                    if(!free)return neat;
                }
            }
            double[] angles=Along(turn?[..(step<=diameter?Angles.Take(4):Angles),Longest(contour)]:[0]);
            foreach(double angle in angles)Compare(Straight(near,angle,false));
            if(turn&&rings||pattern==SequinPattern.Contour)Compare(Echo(contour,near,step,step,least,edge,0,Inside,false,stop));
            if(!free)return best;
            // Com passo maior que a lantejoula, os vãos são escolha do operador e não recebem acabamento.
            if(turn&&step<=diameter){
                // Uma fileira acompanha a borda e as retas ficam dentro dela: a curva não corta a última fileira.
                foreach(double along in new[]{step,least}){
                    var border=Echo(contour,near,along,along,least,edge,0,Inside,true,stop);
                    if(border.Count==0)break;
                    var filled=near.Concat(border.SelectMany(b=>b).Select(p=>new Obstacle(p,p,least))).ToArray();
                    var within=filled.Select(o=>o.A==o.B?o:o with{Radius=o.Radius+Math.Max(least,step*.87)}).ToArray();
                    foreach(double angle in angles){
                        Compare([..Straight(within,angle,false),..border]);
                        Compare([..Straight(filled,angle,true),..border]);
                    }
                }
                // As melhores tentativas e as que avançam de ponta a ponta recebem o acabamento; fica a que mais cobre.
                if(fine is null||barrier is null||fine.Points.Length==0)return best;
                double wide=Math.Max(apart,step),enough=fine.Points.Length*.998;
                IEnumerable<List<Pt>> Starts(){
                    foreach(var chains in tried.OrderByDescending(e=>e.Seen).Take(3).Select(e=>e.Chains).Prepend(best).Distinct())yield return chains.SelectMany(c=>c).ToList();
                    var places=Places(minX,maxX,minY,maxY,Math.Max(diameter/40,Math.Sqrt((maxX-minX)*(maxY-minY)/100_000)),barrier,Inside,stop);
                    foreach(double d in new[]{apart,(apart+wide)/2,wide}.Distinct())yield return Advance(places,d);
                }
                var improved=new List<(List<Pt> Centers,int Seen)>();
                foreach(var start in Starts()){
                    improved.Add(Improve(start,fine,barrier,apart,diameter,10_000+4*start.Count,1,stop));
                    if(improved[^1].Seen>=enough)break;
                }
                best=[];int most=-1,empty=0;
                foreach(var start in improved.OrderByDescending(e=>e.Seen).Take(3)){
                    var (centers,_)=Improve(start.Centers,fine,barrier,apart,diameter,start.Seen>=enough?0:30_000+40*start.Centers.Count,2,stop);
                    var chains=Sequence(centers,[],fine,step,diameter,stop);int seen=fine.Points.Length-fine.Open;
                    if(seen>most+fine.Points.Length/1000){best=chains;most=seen;empty=fine.Gap();}
                    if(seen>=enough)break;
                }
                // Com cobertura parecida, vale o arranjo ordenado: primeiro o mais alinhado, depois o que mais cobre.
                // Abaixo da meta, ele só pode perder a metade.
                bool Close(int seen,int hole)=>seen>=most-fine.Points.Length*(seen<fine.Points.Length*Enough?Slack/2:Slack)&&hole<=Math.Max(empty,fine.Whole*Notable);
                if(Close(ordered,gap))best=neat;
                else if(Close(widest.Seen,widest.Gap))best=widest.Chains;
            }
            return best;
            });
        }
        // Uma peça do desenho não depende da outra: são calculadas ao mesmo tempo e guardadas na ordem do arquivo.
        var done=new List<List<Pt>>[pieces.Count];
        try{Parallel.For(0,pieces.Count,new ParallelOptions{CancellationToken=token},i=>done[i]=pieces[i](token));}
        catch(AggregateException e){ExceptionDispatchInfo.Capture(e.InnerExceptions[0]).Throw();}
        var centers=new List<Pt>();var starts=new List<int>();
        foreach(var chain in done.SelectMany(c=>c)){starts.Add(centers.Count);centers.AddRange(chain);}
        if(centers.Count>MaxItems)throw new InvalidOperationException("Limite de lantejoulas excedido; aumente o passo.");
        return new(diameter,centers){Starts=starts};
    }

    /// <summary>Referência de fundo coberto, em porcentagem: abaixo dela, um passo maior que o sugerido recebe aviso.</summary>
    public const double CoverageGoal=98;

    /// <summary>Porcentagens cobertas por alguma peça, vista de cima como um círculo. O fundo é a área escolhida dentro da fileira de
    /// miçangas, inclusive as partes estreitas em que nenhuma lantejoula cabe. O total vai até a linha e inclui os vãos entre as miçangas.</summary>
    public static (double Ground,double Total) Coverage(Drawing drawing,IReadOnlySet<int>? chosen,SequinPlan sequins,SequinPlan beads,CancellationToken token=default)
    {
        var owners=new ContourOwners(drawing);
        var closed=drawing.Contours.Where(c=>c.Closed).ToArray();
        var barrier=new Barrier(closed.SelectMany(c=>c.Points.Select((a,i)=>
            new Obstacle(a,c.Points[(i+1)%c.Points.Count],beads.Diameter/2))).ToArray(),token);
        var near=new[]{sequins,beads}.Select(plan=>{
            var cells=new Dictionary<(long,long),List<Pt>>();foreach(var p in plan.Centers)Put(cells,p,plan.Diameter/2);
            return (Cells:cells,Radius:plan.Diameter/2);
        }).ToArray();
        var all=closed.SelectMany(c=>c.Points).ToArray();
        if(all.Length==0)return (0,0);
        double minX=all.Min(p=>p.X),maxX=all.Max(p=>p.X),minY=all.Min(p=>p.Y),maxY=all.Max(p=>p.Y);
        double pace=Math.Max(Math.Min(sequins.Diameter,beads.Diameter)/12,Math.Sqrt((maxX-minX)*(maxY-minY)/150_000));
        int inside=0,covered=0,whole=0,total=0;
        for(double x=minX+pace/2;x<maxX;x+=pace)for(double y=minY+pace/2;y<maxY;y+=pace){
            token.ThrowIfCancellationRequested();
            var p=new Pt(x,y);
            if(!owners.Fills(p)||(chosen!=null&&!(owners.At(p) is { } owner&&chosen.Contains(owner))))continue;
            bool under=near.Any(e=>Near(e.Cells,p,e.Radius));whole++;if(under)total++;
            if(barrier.Allows(p)){inside++;if(under)covered++;}
        }
        return (inside==0?0:100d*covered/inside,whole==0?0:100d*total/whole);
    }

    private static readonly double[] Angles=[0,90,45,135,30,60,120,150,15,75,105,165];
    /// <param name="Opened">Peça do desenho em que vale a distância menor, onde as miçangas se afastaram dela; nulo se vale em todas.</param>
    private readonly record struct Obstacle(Pt A,Pt B,double Radius,int? Opened=null);
    /// <summary>Responde se um furo respeita a distância de todos os obstáculos, olhando só os que alcançam a célula dele.</summary>
    private sealed class Barrier
    {
        private readonly Dictionary<(int,int),List<Obstacle>> cells=new();
        private readonly double size;
        public Barrier(Obstacle[] all,CancellationToken token){
            size=all.Length==0?1:all.Max(o=>o.Radius)/2;
            foreach(var o in all){
                token.ThrowIfCancellationRequested();
                double reach=o.Radius+size*.75;
                int Row(double y)=>(int)Math.Floor(y/size);
                for(int y=Row(Math.Min(o.A.Y,o.B.Y)-reach);y<=Row(Math.Max(o.A.Y,o.B.Y)+reach);y++){
                    // Parte do trecho que passa perto desta fileira de células.
                    double low=y*size-reach,high=(y+1)*size+reach,rise=o.B.Y-o.A.Y,from=0,to=1;
                    if(Math.Abs(rise)>1e-12){
                        double one=(low-o.A.Y)/rise,two=(high-o.A.Y)/rise;
                        from=Math.Clamp(Math.Min(one,two),0,1);to=Math.Clamp(Math.Max(one,two),0,1);
                    }
                    double left=o.A.X+(o.B.X-o.A.X)*from,right=o.A.X+(o.B.X-o.A.X)*to;
                    for(int x=Row(Math.Min(left,right)-reach);x<=Row(Math.Max(left,right)+reach);x++){
                        if(Away(new((x+.5)*size,(y+.5)*size),o.A,o.B)>=reach)continue;
                        if(!cells.TryGetValue((x,y),out var cell))cells[(x,y)]=cell=new();
                        cell.Add(o);
                    }
                }
            }
        }
        public bool Allows(Pt p){
            if(cells.TryGetValue(((int)Math.Floor(p.X/size),(int)Math.Floor(p.Y/size)),out var cell))
                foreach(var o in cell)if(Away(p,o.A,o.B)<o.Radius)return false;
            return true;
        }
    }
    private readonly record struct Turn(double Cos,double Sin,Pt Middle)
    {
        public static Turn By(double degrees,Pt middle)=>degrees==0?new(1,0,middle):degrees==90?new(0,1,middle):
            new(Math.Cos(degrees*Math.PI/180),Math.Sin(degrees*Math.PI/180),middle);
        public Pt Level(Pt p){var v=p-Middle;return new(v.X*Cos+v.Y*Sin,v.Y*Cos-v.X*Sin);}
        public Pt Back(Pt p)=>Middle+new Pt(p.X*Cos-p.Y*Sin,p.X*Sin+p.Y*Cos);
    }

    /// <summary>Posições, em índices de <paramref name="path"/>, das peças entre as duas pontas, que já têm peça.
    /// A distância reta entre vizinhas é a mesma, de <paramref name="least"/> a <paramref name="step"/> quando possível.</summary>
    private static List<double> Even(Pt[] path,double step,double least,CancellationToken token)
    {
        var best=March(path,step,token);
        if(step>least&&March(path,least,token).Count>best.Count)best=Stretch(best.Count+1,least);
        else best=Stretch(best.Count,least);
        return best;
        List<double> Stretch(int count,double low){
            if(count==0)return [];
            double high=2*step;var result=March(path,low,token);
            for(int n=0;n<24;n++){
                double half=(low+high)/2;var next=March(path,half,token);
                if(next.Count>=count){low=half;result=next;}else high=half;
            }
            return result;
        }
    }
    private static List<double> March(Pt[] path,double step,CancellationToken token)
    {
        var result=new List<double>();var last=path[0];var end=path[^1];
        var left=new double[path.Length];
        for(int i=path.Length-2;i>=0;i--)left[i]=left[i+1]+path[i].Distance(path[i+1]);
        double low=0;
        for(int i=1;i<path.Length;i++,low=0){
            token.ThrowIfCancellationRequested();
        again:
            if(path[i].Distance(last)<step)continue;
            double high=1;
            for(int n=0;n<30;n++){
                double half=(low+high)/2;
                if((path[i-1]+(path[i]-path[i-1])*half).Distance(last)<step)low=half;else high=half;
            }
            var next=path[i-1]+(path[i]-path[i-1])*high;
            // Perto do fim, a peça precisa caber antes da última.
            if(left[i]<3*step&&next.Distance(end)<step-1e-6)break;
            // Um segmento longo pode receber mais de uma peça, sempre adiante da última.
            result.Add(i-1+high);last=next;low=high;
            if(high<1)goto again;
        }
        return result;
    }

    /// <summary>Direção, em graus, do lado mais comprido.</summary>
    private static double Longest(Contour contour)
    {
        var p=contour.Points;var side=p.Select((a,i)=>p[(i+1)%p.Count]-a).MaxBy(v=>Math.Round(v.X*v.X+v.Y*v.Y,6));
        double degrees=Math.Atan2(side.Y,side.X)*180/Math.PI;
        return degrees<0?degrees+180:degrees;
    }

    /// <summary>Divide um trecho para as peças irem de ponta a ponta; zero quando só cabe uma.</summary>
    private static int Parts(double length,double step,double least)
    {
        double most=Math.Floor(length/least+1e-9);
        return (int)Math.Min(Math.Min(Math.Ceiling(length/step-1e-9),most),int.MaxValue);
    }

    private static List<List<Pt>> Fill(Obstacle[] near,Turn turn,double minX,double maxX,double minY,double maxY,double step,double between,double least,
        double diameter,Func<Pt,bool> inside,bool stagger,int limit,CancellationToken token)
    {
        var level=near.Select(o=>new Obstacle(turn.Level(o.A),turn.Level(o.B),o.Radius)).ToArray();
        var box=new[]{new Pt(minX,minY),new(minX,maxY),new(maxX,minY),new(maxX,maxY)}.Select(turn.Level).ToArray();
        double height=box.Max(p=>p.Y);
        List<(double From,double To)> At(double y)=>Free(level,y,token).Where(f=>inside(turn.Back(new((f.From+f.To)/2,y)))).ToList();
        // Primeira e última altura em que cabe um furo, para as fileiras irem de borda a borda.
        int scans=2*Math.Max(1,(int)Math.Ceiling(height/(diameter/8)));
        double? Edge(int side){
            for(int i=0;i<=scans;i++){
                double y=side*height*(1-2d*i/scans);
                if(At(y).Count==0)continue;
                double outer=i==0?y:side*height*(1-2d*(i-1)/scans);
                for(int n=0;n<40&&i>0;n++){double half=(outer+y)/2;if(At(half).Count>0)y=half;else outer=half;}
                return y;
            }
            return null;
        }
        var rows=new List<List<Pt>>();
        if(Edge(-1) is not { } low||Edge(1) is not { } high)return rows;
        int parts=stagger?(int)Math.Min((high-low)/(Math.Max(step,least)*Math.Sqrt(.75))+1e-9,int.MaxValue):Parts(high-low,between,least),count=0;
        for(int row=0;row<=parts;row++){
            double y=parts==0?(low+high)/2:low+(high-low)*row/parts;
            var line=new List<Pt>();
            foreach(var (from,to) in At(y)){
                if(stagger){
                    // Cada furo fica no meio de dois da fileira vizinha: é a malha que menos deixa vazios.
                    double shift=row%2*step/2;
                    for(double k=Math.Ceiling((from-shift)/step);k*step+shift<=to;k++){
                        if(++count>limit)throw new InvalidOperationException("Limite de lantejoulas excedido; aumente o passo.");
                        line.Add(new(k*step+shift,y));
                    }
                    continue;
                }
                double left=line.Count==0?from:Math.Max(from,line[^1].X+least);
                if(to<left-1e-9)continue;
                int pieces=Parts(to-left,step,least);
                if((count+=pieces+1)>limit||pieces==int.MaxValue)throw new InvalidOperationException("Limite de lantejoulas excedido; aumente o passo.");
                for(int n=0;n<=pieces;n++)line.Add(new(pieces==0?(left+to)/2:left+(to-left)*n/pieces,y));
            }
            if(row%2!=0)line.Reverse();
            if(line.Count>0)rows.Add(line.Select(turn.Back).ToList());
        }
        return rows;
    }

    /// <summary>Fileiras que acompanham o contorno, de dentro para fora: a peça do meio, se fosse a última, não teria
    /// onde ser presa.</summary>
    private static List<List<Pt>> Echo(Contour contour,Obstacle[] near,double step,double between,double least,double clearance,double bend,Func<Pt,bool> inside,bool border,CancellationToken token)
    {
        var line=contour.Points.Where((q,i)=>q!=contour.Points[(i+1)%contour.Points.Count]).ToArray();
        var rows=new List<List<Pt>>();
        if(line.Length<3)return rows;
        var walk=new Walk(new(0,line,true));
        double area=line.Select((a,i)=>(a-line[0],line[(i+1)%line.Length]-line[0])).Sum(e=>e.Item1.X*e.Item2.Y-e.Item1.Y*e.Item2.X);
        int side=area>0?1:-1,count=Math.Max(3,(int)Math.Min(20_000,Math.Ceiling(walk.Length/least*8)));
        var from=new Pt[count];var normal=new Pt[count];
        for(int i=0;i<count;i++){
            from[i]=walk.Point(walk.Length*(i+.5)/count,out int edge);
            var a=line[edge];var b=line[(edge+1)%line.Length];
            normal[i]=new Pt(a.Y-b.Y,b.X-a.X)*(side/a.Distance(b));
        }
        // A direção vem da linha sem o tremor: numa borda serrilhada, cada ponto apontaria para um lado e o anel se partiria.
        double slack=0;
        if(bend>0&&count>=48){
            int wide=(int)Math.Clamp(step*.75/(walk.Length/count),1,count/8);var soft=Soften([..from],true,wide,token);
            for(int i=0;i<count;i++){
                var v=soft[(i+2)%count]-soft[(i+count-2)%count];double size=v.Distance(default);
                if(size>1e-9){slack=Math.Max(slack,Math.Min(bend/4,soft[i].Distance(from[i])));from[i]=soft[i];normal[i]=new Pt(-v.Y,v.X)*(side/size);}
            }
        }
        var cells=new Dictionary<(long,long),List<Pt>>();
        if(!Inner(0).Any(p=>p!=null))return rows;
        if(border)return Ring(0);
        // O último anel fica no meio da peça, para não sobrar um vazio ali.
        double deep=0,limit=walk.Length;
        for(int n=0;n<30;n++){double half=(deep+limit)/2;if(Inner(half).Any(p=>p!=null))deep=half;else limit=half;}
        int parts=Parts(deep,between,least);
        for(int n=parts;n>=0;n--){
            var ring=Ring(parts==0?deep/2:deep*n/parts);
            // Em vaivém, cada anel começa ao lado de onde o anterior terminou.
            if((parts-n)%2!=0){ring.Reverse();foreach(var row in ring)row.Reverse();}
            rows.AddRange(ring);
        }
        return rows;
        Pt?[] Inner(double inner){
            var at=new Pt?[count];
            bool Free(Pt p){
                if(!inside(p))return false;
                foreach(var o in near){
                    double radius=o.Radius+(o.A==o.B?0:Math.Max(0,inner-slack));
                    if(Math.Min(o.A.X,o.B.X)>p.X+radius||Math.Max(o.A.X,o.B.X)<p.X-radius||Math.Min(o.A.Y,o.B.Y)>p.Y+radius||Math.Max(o.A.Y,o.B.Y)<p.Y-radius)continue;
                    if(Away(p,o.A,o.B)<radius-1e-6)return false;
                }
                return true;
            }
            // Um ponto isolado no caminho, como a entrada de uma cadeia de miçangas, desvia o anel em vez de parti-lo.
            for(int i=0;i<count;i++){
                token.ThrowIfCancellationRequested();
                var start=from[i]+normal[i]*(clearance+inner);
                if(Aside(start,normal[i],bend/7,Free) is { } move)at[i]=start+normal[i]*move;
            }
            return at;
        }
        // Menor desvio para dentro que deixa o ponto livre: um passo grande demais afastaria o anel da borda sem motivo.
        double? Aside(Pt p,Pt way,double pace,Func<Pt,bool> free){
            if(free(p))return 0;
            for(double far=pace;pace>0&&far<=bend+1e-9;far+=pace){
                if(!free(p+way*far))continue;
                double low=far-pace;
                for(int k=0;k<6;k++){double half=(low+far)/2;if(free(p+way*half))far=half;else low=half;}
                return far;
            }
            return null;
        }
        List<List<Pt>> Ring(double inner){
            var at=Inner(inner);
            var found=new List<List<Pt>>();
            var free=at.Where(p=>p!=null).Select(p=>p!.Value).ToList();
            if(free.Count==0)return found;
            // Num vértice, o deslocamento pula alguns pontos; só uma distância maior separa dois trechos.
            bool Apart(int i)=>free[i].Distance(free[(i+free.Count-1)%free.Count])>least/2;
            int first=Enumerable.Range(0,free.Count).FirstOrDefault(Apart,-1);
            for(int i=0;i<free.Count;){
                var path=new List<Pt>();
                do path.Add(free[(Math.Max(first,0)+i++)%free.Count]);
                while(i<free.Count&&!(first>=0&&Apart((first+i)%free.Count)));
                if(bend>0)path=Smooth(path,first<0);
                if(first<0)path.Add(path[0]);
                var places=path.ToArray();
                var row=new List<Pt>{places[0]};
                foreach(double s in Even(places,step,least,token)){
                    int n=(int)Math.Min(s,places.Length-2);row.Add(places[n]+(places[n+1]-places[n])*(s-n));
                }
                if(first>=0)row.Add(places[^1]);
                row=row.Where(p=>Take(cells,p,least)).ToList();
                if(row.Count>0)found.Add(row);
            }
            return found;
        }
        // O anel não copia o tremor da borda e desvia dos obstáculos numa curva aberta, em vez de um pulo.
        List<Pt> Smooth(List<Pt> path,bool closed){
            // Pontos a distâncias iguais: nos anéis de dentro eles vêm amontoados, e a média quase não mudaria nada.
            var way=new Walk(new(0,path,closed));int n=(int)Math.Ceiling(way.Length/step*12);
            int wide=closed?Math.Min(9,n/8):9;
            if(n<16)return path;
            path=Enumerable.Range(0,n).Select(i=>way.Point(way.Length*i/(closed?n:n-1),out _)).ToList();
            int At(int i)=>closed?(i%n+n)%n:Math.Clamp(i,0,n-1);
            var soft=Soften(path,closed,wide,token);
            Pt Inward(int i){var v=soft[At(i+2)]-soft[At(i-2)];double size=v.Distance(default);return size<1e-9?default:new Pt(-v.Y,v.X)*(side/size);}
            bool Fits(Pt p)=>inside(p)&&near.All(o=>Away(p,o.A,o.B)>=o.Radius);
            var need=new double[n];
            for(int i=0;i<n;i++){
                token.ThrowIfCancellationRequested();
                need[i]=Aside(soft[i],Inward(i),bend/14,Fits)??0;
            }
            var most=Enumerable.Range(0,n).Select(i=>Enumerable.Range(-wide,2*wide+1).Max(k=>need[At(i+k)])).ToArray();
            return Enumerable.Range(0,n).Select(i=>{
                var p=soft[i]+Inward(i)*Enumerable.Range(-wide,2*wide+1).Average(k=>most[At(i+k)]);
                return Fits(p)?p:path[i];
            }).ToList();
        }
    }

    /// <summary>Linha sem tremor: cada ponto vai para a média do trecho em volta, em pontos igualmente espaçados.</summary>
    private static List<Pt> Soften(List<Pt> path,bool closed,int wide,CancellationToken token)
    {
        int n=path.Count;
        List<Pt> Mean(List<Pt> from){
            for(int round=0;round<2;round++){
                token.ThrowIfCancellationRequested();
                var last=from;
                from=Enumerable.Range(0,n).Select(i=>{
                    int w=closed?Math.Min(wide,(n-1)/2):Math.Min(wide,Math.Min(i,n-1-i));
                    var sum=default(Pt);for(int k=-w;k<=w;k++)sum+=last[((i+k)%n+n)%n];
                    return sum*(1d/(2*w+1));
                }).ToList();
            }
            return from;
        }
        // A média encolhe a curva; a parte suave da diferença devolve a linha à distância certa.
        var soft=Mean(path);
        return soft.Zip(Mean(path.Zip(soft,(p,q)=>p-q).ToList()),(p,q)=>p+q).ToList();
    }

    /// <summary>Parte do fundo que encerra a procura do arranjo ordenado, e quanto ele pode perder para o arranjo solto.</summary>
    private const double Enough=.98,Slack=.02;
    /// <summary>Uma peça solta entra quando fecha pelo menos uma parte destas de uma lantejoula.</summary>
    private const int Loose=25;
    /// <summary>Maior vão aceito no arranjo ordenado, em parte da área de uma lantejoula.</summary>
    private const double Visible=.07;
    /// <summary>Maior vão com que o arranjo ordenado ainda vence um solto que cobre um pouco mais.</summary>
    private const double Notable=.12;
    /// <summary>Peso do maior vão na escolha: concentrado, ele aparece mais que a mesma área em frestas.</summary>
    private const int Heavy=3;

    /// <summary>Quanto vale uma peça fora do alinhamento na escolha entre fileiras e anéis, em peças descobertas.</summary>
    private const double Tidy=.15;
    /// <summary>Soma do desalinho: cada peça vale de 0, no passo e na curva da fileira, a 1. Uma peça solta, que fica por baixo, vale meia.</summary>
    private static double Uneven(List<List<Pt>> rows,double diameter)
    {
        double total=0;
        foreach(var row in rows){
            if(row.Count<3){total+=row.Count==1?.5:0;continue;}
            var turn=new double[row.Count];
            for(int i=1;i<row.Count-1;i++){var u=row[i]-row[i-1];var v=row[i+1]-row[i];turn[i]=Math.Atan2(u.X*v.Y-u.Y*v.X,u.X*v.X+u.Y*v.Y);}
            for(int i=1;i<row.Count-1;i++){
                // Num anel, a curva é a mesma da vizinha; numa fileira reta, é zero.
                double off=Math.Abs(turn[i]);
                if(off<Math.PI/3){if(i>1)off=Math.Min(off,Math.Abs(turn[i]-turn[i-1]));if(i<row.Count-2)off=Math.Min(off,Math.Abs(turn[i]-turn[i+1]));}
                double pace=Math.Abs(row[i].Distance(row[i-1])-row[i].Distance(row[i+1]))/diameter;
                total+=Math.Min(1,off*off*9+pace*pace*25);
            }
        }
        return total;
    }

    /// <summary>Ajusta fileiras ou anéis aos vãos: a fileira cede em conjunto, como um fio que se curva, e peças soltas entram onde
    /// ainda falta. <paramref name="stiff"/> é o custo de uma peça sair do alinhamento com as vizinhas, em peças descobertas por
    /// diâmetro ao quadrado; infinito mantém as fileiras no lugar. Devolve as fileiras na mesma ordem e, depois delas, as soltas.</summary>
    private static List<List<Pt>> Settle(List<List<Pt>> rows,Field field,Barrier barrier,double least,double diameter,double stiff,CancellationToken token)
    {
        var home=rows.SelectMany(c=>c).ToArray();var at=home.ToList();
        var cells=new Pieces(least);field.Clear();foreach(var p in at){cells.Put(p);field.Put(p);}
        // Vizinhas na fileira; um trecho interrompido pela borda ou por um buraco não puxa o outro.
        var before=new int[home.Length];var after=new int[home.Length];Array.Fill(before,-1);Array.Fill(after,-1);
        for(int r=0,i=0;r<rows.Count;i+=rows[r++].Count)for(int k=i+1;k<i+rows[r].Count;k++)
            if(home[k].Distance(home[k-1])<1.5*diameter){before[k]=k-1;after[k-1]=k;}
        var index=new Dictionary<(int,int),List<int>>();double whole=Math.Max(1,field.Whole);
        (int X,int Y) Key(Pt p)=>((int)Math.Floor(p.X/diameter),(int)Math.Floor(p.Y/diameter));
        void Enter(int i){if(!index.TryGetValue(Key(at[i]),out var cell))index[Key(at[i])]=cell=new();cell.Add(i);}
        for(int i=0;i<at.Count;i++)Enter(i);
        ulong state=0x9E3779B97F4A7C15UL;
        double Next(){state^=state<<13;state^=state>>7;state^=state<<17;return (state>>11)*(1d/(1UL<<53));}
        Pt Within(double radius){double angle=Next()*2*Math.PI,r=radius*Math.Sqrt(Next());return new(r*Math.Cos(angle),r*Math.Sin(angle));}
        // Quanto a peça quebra a fileira: a diferença entre o desvio dela e a média dos desvios das vizinhas.
        double Bent(int i){
            if(i<0||i>=home.Length)return 0;
            Pt Off(int k)=>at[k]-home[k];
            int a=before[i],b=after[i];
            var v=a<0&&b<0?default:a<0?(Off(i)-Off(b))*.5:b<0?(Off(i)-Off(a))*.5:Off(i)-(Off(a)+Off(b))*.5;
            return (v.X*v.X+v.Y*v.Y)/(diameter*diameter);
        }
        var near=new List<int>();var moved=new List<(int At,Pt From,Pt To)>();int tries=16_000+60*home.Length;
        for(int n=0;n<tries&&field.Open>0;n++){
            if((n&255)==0)token.ThrowIfCancellationRequested();
            double left=1-(double)n/tries,heat=whole*.03*left*left;
            var hole=field.Uncovered((int)(Next()*field.Open));
            if(Next()<.2){
                var place=hole+Within(diameter*.5);
                if(cells.Near(place,least)||field.Under(place,0)*Loose<whole||!barrier.Allows(place))continue;
                at.Add(place);Enter(at.Count-1);cells.Put(place);field.Put(place);continue;
            }
            near.Clear();var (x,y)=Key(hole);
            for(int i=x-2;i<=x+2;i++)for(int j=y-2;j<=y+2;j++)if(index.TryGetValue((i,j),out var cell))foreach(int k in cell)
                if(at[k].Distance(hole)<diameter*1.5&&(k>=home.Length||!double.IsInfinity(stiff)))near.Add(k);
            if(near.Count==0)continue;
            int one=near[(int)(Next()*near.Count)];
            var by=Next()<.4?(hole-at[one])*(Next()*.3):Within(diameter*(.02+.2*left));
            // As vizinhas acompanham, cada vez menos: a fileira se curva em vez de quebrar.
            moved.Clear();moved.Add((one,at[one],at[one]+by));
            if(one<home.Length){
                int reach=(int)(Next()*5);
                for(int k=1,i=before[one];k<=reach&&i>=0;k++,i=before[i])moved.Add((i,at[i],at[i]+by*Fade(k,reach)));
                for(int k=1,i=after[one];k<=reach&&i>=0&&i!=one;k++,i=after[i])moved.Add((i,at[i],at[i]+by*Fade(k,reach)));
            }
            if(moved.Any(m=>!barrier.Allows(m.To)))continue;
            double Shape(){double sum=0;int low=moved.Min(m=>m.At),high=moved.Max(m=>m.At);for(int i=low-1;i<=high+1;i++)sum+=Bent(i);return sum;}
            double bent=one<home.Length?Shape():0;int open=field.Open;
            foreach(var m in moved)cells.Remove(m.From);
            int put=0;
            for(;put<moved.Count&&!cells.Near(moved[put].To,least);put++)cells.Put(moved[put].To);
            if(put<moved.Count){
                for(int i=0;i<put;i++)cells.Remove(moved[i].To);
                foreach(var m in moved)cells.Put(m.From);
                continue;
            }
            foreach(var m in moved){field.Remove(m.From);at[m.At]=m.To;}
            foreach(var m in moved)field.Put(m.To);
            double change=open-field.Open-(one<home.Length?(Shape()-bent)*stiff*whole:0);
            if(change<0&&Next()>=Math.Exp(change/heat)){
                foreach(var m in moved){field.Remove(m.To);cells.Remove(m.To);at[m.At]=m.From;}
                foreach(var m in moved){field.Put(m.From);cells.Put(m.From);}
                continue;
            }
            foreach(var m in moved){index[Key(m.From)].Remove(m.At);Enter(m.At);}
        }
        int next=0;
        return [..rows.Select(c=>c.Select(_=>at[next++]).ToList()),..at.Skip(home.Length).Where(p=>field.Under(p,1)*2*Loose>whole).Select(p=>new List<Pt>{p})];
        static double Fade(int k,int reach){double t=(double)k/(reach+1);return (1-t*t)*(1-t*t);}
    }

    private static double Away(Pt p,Pt a,Pt b)=>p.Distance(Closest(p,a,b));

    /// <summary>Ponto do segmento mais próximo de p.</summary>
    private static Pt Closest(Pt p,Pt a,Pt b)
    {
        var v=b-a;var w=p-a;double length=v.X*v.X+v.Y*v.Y;
        return length==0?a:a+v*Math.Clamp((w.X*v.X+w.Y*v.Y)/length,0,1);
    }

    /// <summary>Pontos do fundo que as lantejoulas precisam cobrir e quantas cobrem cada um.</summary>
    private sealed class Field
    {
        private readonly int[] from;
        private readonly double radius,minX,minY;
        private readonly int across,up;
        private readonly int[] over,open,place;
        private int count;
        public Pt[] Points { get; }
        /// <summary>Quantos pontos nenhuma lantejoula cobre.</summary>
        public int Open => count;
        /// <summary>Pontos sob uma peça inteira.</summary>
        public double Whole { get; }
        public Field(Pt[] points,double pace,double radius){
            this.radius=radius;Whole=Math.PI*radius*radius/(pace*pace);
            if(points.Length>0){minX=points.Min(p=>p.X);minY=points.Min(p=>p.Y);}
            across=points.Length==0?1:(int)((points.Max(p=>p.X)-minX)/radius)+1;up=points.Length==0?1:(int)((points.Max(p=>p.Y)-minY)/radius)+1;
            // Pontos agrupados por célula: a contagem embaixo de uma peça lê só trechos seguidos da memória.
            int Cell(Pt p)=>(int)((p.Y-minY)/radius)*across+(int)((p.X-minX)/radius);
            Points=points.OrderBy(Cell).ToArray();
            from=new int[across*up+1];
            foreach(var p in Points)from[Cell(p)+1]++;
            for(int i=0;i<across*up;i++)from[i+1]+=from[i];
            over=new int[points.Length];open=new int[points.Length];place=new int[points.Length];
            Clear();
        }
        public void Clear(){count=Points.Length;for(int i=0;i<count;i++){over[i]=0;open[i]=place[i]=i;}}
        /// <summary>Área do maior vão que uma só peça fecharia, em pontos.</summary>
        public int Gap(){int most=0;for(int i=0;i<Open;i++)most=Math.Max(most,Under(Uncovered(i),0));return most;}
        public Pt Uncovered(int index)=>Points[open[index]];
        /// <summary>Pontos sob uma peça em <paramref name="p"/> que hoje têm exatamente <paramref name="times"/> peças.</summary>
        public int Under(Pt p,int times)=>Walk(p,times,0);
        public void Put(Pt p)=>Walk(p,-1,1);
        public void Remove(Pt p)=>Walk(p,-1,-1);
        private int Walk(Pt p,int times,int change){
            int x=(int)Math.Floor((p.X-minX)/radius),y=(int)Math.Floor((p.Y-minY)/radius),found=0;double limit=radius*radius;
            int left=Math.Max(0,x-1),right=Math.Min(across-1,x+1);
            if(left>right)return 0;
            for(int j=Math.Max(0,y-1);j<=Math.Min(up-1,y+1);j++)for(int n=from[j*across+left];n<from[j*across+right+1];n++){
                double dx=Points[n].X-p.X,dy=Points[n].Y-p.Y;
                if(dx*dx+dy*dy>=limit)continue;
                if(change==0){if(over[n]==times)found++;continue;}
                bool was=over[n]==0;over[n]+=change;
                if(was){int last=open[--count];open[place[n]]=last;place[last]=place[n];}
                else if(over[n]==0){open[count]=n;place[n]=count++;}
            }
            return found;
        }
        /// <summary>Quantos pontos estas cadeias cobrem.</summary>
        public int Seen(IEnumerable<Pt> pieces){Clear();foreach(var p in pieces)Put(p);return Points.Length-count;}
    }

    // Lantejoulas já postas, para achar depressa as vizinhas.
    private sealed class Pieces(double size)
    {
        private readonly Dictionary<(int,int),List<Pt>> cells=new();
        public int Count { get; private set; }
        private (int X,int Y) Key(Pt p)=>((int)Math.Floor(p.X/size),(int)Math.Floor(p.Y/size));
        public void Put(Pt p){if(!cells.TryGetValue(Key(p),out var cell))cells[Key(p)]=cell=new();cell.Add(p);Count++;}
        public void Remove(Pt p){if(cells[Key(p)].Remove(p))Count--;}
        public IEnumerable<Pt> All=>cells.Values.SelectMany(c=>c);
        public bool Near(Pt p,double radius){
            var (x,y)=Key(p);int n=(int)Math.Ceiling(radius/size);
            for(int i=x-n;i<=x+n;i++)for(int j=y-n;j<=y+n;j++)
                if(cells.TryGetValue((i,j),out var cell))foreach(var q in cell)if(q.Distance(p)<radius-1e-9)return true;
            return false;
        }
        public void Around(Pt p,double radius,List<Pt> found){
            found.Clear();var (x,y)=Key(p);int n=(int)Math.Ceiling(radius/size);
            for(int i=x-n;i<=x+n;i++)for(int j=y-n;j<=y+n;j++)
                if(cells.TryGetValue((i,j),out var cell))foreach(var q in cell)if(q.Distance(p)<radius)found.Add(q);
        }
    }

    /// <summary>Preenche avançando de uma ponta à outra, cada lantejoula o mais perto possível das anteriores. Em uma faixa
    /// estreita isso forma um ziguezague fechado, que as fileiras retas não conseguem.</summary>
    private static List<Pt> Advance((double Far,Pt At)[] places,double apart)
    {
        var pieces=new Pieces(apart);var result=new List<Pt>();
        foreach(var (_,p) in places)if(!pieces.Near(p,apart)){pieces.Put(p);result.Add(p);}
        return result;
    }

    /// <summary>Lugares em que cabe um furo, do mais próximo ao mais distante de uma ponta da peça, medindo por dentro dela.</summary>
    private static (double Far,Pt At)[] Places(double minX,double maxX,double minY,double maxY,double pace,Barrier barrier,Func<Pt,bool> inside,CancellationToken token)
    {
        var (at,free,across,up)=Raster(minX,maxX,minY,maxY,pace,barrier,inside,token);
        // Passos retos, diagonais e em L: a frente avança quase por igual em todas as direções.
        var moves=(from i in Enumerable.Range(-2,5) from j in Enumerable.Range(-2,5) where Math.Abs(i)+Math.Abs(j) is 1 or 3||i*i+j*j==2
            select (X:i,Y:j,Length:pace*Math.Sqrt(i*i+j*j))).ToArray();
        double[] Walk(int from,out int last){
            var far=new double[free.Length];Array.Fill(far,double.MaxValue);far[from]=0;last=from;
            var queue=new PriorityQueue<int,double>();queue.Enqueue(from,0);
            while(queue.TryDequeue(out int n,out double length)){
                if(length>far[n])continue;
                last=n;
                foreach(var (i,j,step) in moves){
                    int x=n%across+i,y=n/across+j;
                    if(x<0||y<0||x>=across||y>=up||!free[y*across+x]||far[y*across+x]<=length+step)continue;
                    far[y*across+x]=length+step;queue.Enqueue(y*across+x,length+step);
                }
            }
            return far;
        }
        var result=new List<(double,Pt)>();var done=new bool[free.Length];
        for(int n=0;n<free.Length;n++){
            if(!free[n]||done[n])continue;
            token.ThrowIfCancellationRequested();
            Walk(n,out int end);var far=Walk(end,out _);var part=new List<(double Far,Pt At)>();
            for(int k=0;k<free.Length;k++)if(far[k]<double.MaxValue){done[k]=true;part.Add((far[k],at[k]));}
            if(part.Count==0){done[n]=true;continue;}
            result.AddRange(part.OrderBy(e=>e.Far));
        }
        return result.ToArray();
    }

    /// <summary>Procura posições que cubram mais: põe, tira e move lantejoulas em volta dos vazios. No começo aceita perder um
    /// pouco para sair de um arranjo ruim; no fim, só melhora. A sequência de tentativas é fixa: a mesma arte dá o mesmo resultado.</summary>
    private static (List<Pt> Centers,int Seen) Improve(IEnumerable<Pt> start,Field field,Barrier barrier,double apart,double diameter,int tries,uint seed,CancellationToken token)
    {
        var pieces=new Pieces(apart);field.Clear();
        foreach(var p in start){pieces.Put(p);field.Put(p);}
        ulong state=seed*0x9E3779B97F4A7C15UL+1;
        double Next(){state^=state<<13;state^=state>>7;state^=state<<17;return (state>>11)*(1d/(1UL<<53));}
        Pt Within(double radius){double angle=Next()*2*Math.PI,r=radius*Math.Sqrt(Next());return new(r*Math.Cos(angle),r*Math.Sin(angle));}
        double whole=Math.Max(1,field.Whole);
        var around=new List<Pt>();
        for(int n=0;n<tries&&field.Open>0;n++){
            if((n&255)==0)token.ThrowIfCancellationRequested();
            double left=1-(double)n/tries,heat=whole*.03*left*left;
            var hole=field.Uncovered((int)(Next()*field.Open));double kind=Next();
            if(kind<.3){
                var place=hole+Within(diameter*.5);
                if(pieces.Near(place,apart)||field.Under(place,0)*50<whole||!barrier.Allows(place))continue;
                pieces.Put(place);field.Put(place);continue;
            }
            pieces.Around(hole,diameter*1.5,around);
            if(around.Count==0)continue;
            var from=around[(int)(Next()*around.Count)];
            Pt to=kind<.45?hole+Within(diameter*.5):kind<.65?from+(hole-from)*(Next()*.3):from+Within(diameter*(.02+.28*left));
            if(!barrier.Allows(to))continue;
            pieces.Remove(from);
            if(pieces.Near(to,apart)){pieces.Put(from);continue;}
            field.Remove(from);
            int change=field.Under(to,0)-field.Under(from,0);
            if(change<0&&Next()>=Math.Exp(change/heat)){pieces.Put(from);field.Put(from);continue;}
            pieces.Put(to);field.Put(to);
        }
        // Uma peça que não cobre nada sozinha só acrescenta trabalho à máquina.
        foreach(var p in pieces.All.OrderBy(p=>field.Under(p,1)).ThenBy(p=>p.X).ThenBy(p=>p.Y).ToArray())
            if(field.Under(p,1)*200<whole){pieces.Remove(p);field.Remove(p);}
        return (pieces.All.ToList(),field.Points.Length-field.Open);
    }

    /// <summary>Ordem em que a agulha prende todas as peças. É montada de trás para a frente: a última é uma que pode ser presa
    /// com todas as outras no lugar, e cada peça retirada deixa mais espaço para as anteriores.</summary>
    private static List<List<Pt>> Sequence(List<Pt> centers,List<List<Pt>> rows,Field field,double step,double diameter,CancellationToken token)
    {
        double clear=diameter/2+.2,reach=SequinPlan.Reach(diameter);
        var laid=new Pieces(clear);foreach(var p in centers)laid.Put(p);
        bool Clear(Pt p)=>!laid.Near(p,clear);
        Pt Way(Pt from,Pt to)=>(to-from)*(reach/from.Distance(to));
        var row=new Dictionary<Pt,(int Row,int At)>();
        for(int i=0;i<rows.Count;i++)for(int j=0;j<rows[i].Count;j++)row[rows[i][j]]=(i,j);
        // Seguir a fileira vale mais que qualquer outra vizinha: a sobreposição fica igual de ponta a ponta.
        double Beside(Pt p,Pt q){
            if(!row.TryGetValue(p,out var a)||!row.TryGetValue(q,out var b))return 0;
            // De uma fileira para a anterior, a agulha passa pela ponta mais próxima.
            return a.Row==b.Row&&b.At==a.At-1?200:a.Row==b.Row&&b.At==a.At+1?100:b.Row==a.Row-1&&a.At==0&&b.At==rows[b.Row].Count-1?50:0;
        }
        // As fileiras são desfeitas da última para a primeira; as soltas saem depois, porque ficam por baixo.
        int Late(Pt p)=>!row.TryGetValue(p,out var a)?0:rows[a.Row].Count==1?rows.Count+1:rows.Count-a.Row;
        var found=new List<Pt>();
        int Crowd(Pt p){laid.Around(p,diameter*1.1,found);return found.Count;}
        var near=new List<Pt>();
        // A vizinha que vem antes de p: a mais solta, para a borda ser desfeita primeiro.
        Pt? Before(Pt p,Pt? after){
            laid.Around(p,2*step,near);Pt? best=null;double least=double.MaxValue;
            foreach(var q in near.ToArray()){
                if(q==p)continue;
                var way=Way(q,p);
                // Sem peça depois, p é a última e é presa na mesma direção.
                if(after==null&&!Clear(p+way))continue;
                laid.Remove(q);bool fits=Clear(q+way);laid.Put(q);
                if(!fits)continue;
                double score=Crowd(q)+q.Distance(p)/diameter-Beside(p,q)+(rows.Count>0&&row.TryGetValue(q,out var own)&&rows[own.Row].Count==1?20:0);
                if(score<least){least=score;best=q;}
            }
            return best;
        }
        List<Pt> Back(Pt last){
            var chain=new List<Pt>{last};int kept=0;laid.Remove(last);
            if(Clear(last+new Pt(reach,0))&&Clear(last-new Pt(reach,0)))kept=1;
            for(;;){
                token.ThrowIfCancellationRequested();
                if(Before(chain[^1],chain.Count>1?chain[^2]:null) is not { } q)break;
                laid.Remove(q);chain.Add(q);
                // A entrada da cadeia fica do lado oposto ao da próxima peça.
                if(Clear(q-Way(q,chain[^2])))kept=chain.Count;
            }
            for(int i=kept;i<chain.Count;i++)laid.Put(chain[i]);
            chain.RemoveRange(kept,chain.Count-kept);
            return chain;
        }
        var chains=new List<List<Pt>>();var at=default(Pt);var wait=new List<Pt>(centers);
        while(laid.Count>0){
            token.ThrowIfCancellationRequested();
            wait=wait.Where(p=>{laid.Around(p,1e-6,found);return found.Count>0;}).ToList();
            var order=wait.Select(p=>(p,Crowd:Crowd(p))).OrderBy(e=>Late(e.p)).ThenBy(e=>rows.Count>0&&row.TryGetValue(e.p,out var a)?-a.At:0).ThenBy(e=>e.Crowd).ThenBy(e=>chains.Count==0?0:e.p.Distance(at)).ThenBy(e=>e.p.X).ThenBy(e=>e.p.Y).ToArray();
            List<Pt>? best=null;int looked=0;
            foreach(var (p,_) in order){
                var chain=Back(p);
                if(chain.Count==0)continue;
                foreach(var q in chain)laid.Put(q);
                if(best==null||chain.Count>best.Count)best=chain;
                if(++looked>=3||best.Count>40)break;
            }
            if(best==null){
                // Nenhuma pode ser a última: sai a que menos cobre.
                var spare=wait.MinBy(p=>field.Under(p,1));laid.Remove(spare);field.Remove(spare);continue;
            }
            foreach(var q in best)laid.Remove(q);
            at=best[^1];best.Reverse();chains.Add(best);
        }
        chains.Reverse();
        return chains;
    }

    /// <summary>Malha regular sobre uma peça do desenho: quais pontos ficam dentro dela e fora do raio dos obstáculos.</summary>
    private static (Pt[] At,bool[] Free,int Across,int Up) Raster(double minX,double maxX,double minY,double maxY,double pace,Barrier barrier,Func<Pt,bool> inside,CancellationToken token)
    {
        int across=(int)((maxX-minX)/pace)+1,up=(int)((maxY-minY)/pace)+1;
        var at=new Pt[across*up];var free=new bool[across*up];
        for(int j=0;j<up;j++){
            token.ThrowIfCancellationRequested();
            // Dois pontos seguidos longe das linhas estão do mesmo lado delas.
            bool? same=null;
            for(int i=0;i<across;i++){
                var p=new Pt((minX+maxX)/2+(i-(across-1)/2d)*pace,(minY+maxY)/2+(j-(up-1)/2d)*pace);at[j*across+i]=p;
                if(barrier.Allows(p))free[j*across+i]=same??=inside(p);else same=null;
            }
        }
        return (at,free,across,up);
    }

    /// <summary>Pontos de uma peça do desenho que as miçangas do contorno não cobrem.</summary>
    private static Pt[] Ground(double minX,double maxX,double minY,double maxY,double pace,Barrier bare,Func<Pt,bool> inside,CancellationToken token)
    {
        var (at,free,_,_)=Raster(minX,maxX,minY,maxY,pace,bare,inside,token);
        return at.Where((_,n)=>free[n]).ToArray();
    }

    private static int Covered(Pt[] sample,List<List<Pt>> rows,double radius,CancellationToken token)
    {
        var cells=new Dictionary<(long,long),List<Pt>>();
        foreach(var p in rows.SelectMany(r=>r))Put(cells,p,radius);
        int count=0;
        foreach(var p in sample){token.ThrowIfCancellationRequested();if(Near(cells,p,radius))count++;}
        return count;
    }

    /// <summary>Liga as fileiras numa cadeia só onde a fixação não atinge peça já colocada.</summary>
    private static List<List<Pt>> Join(List<List<Pt>> rows,double step,double diameter,CancellationToken token)
    {
        double clear=diameter/2+.2,reach=SequinPlan.Reach(diameter);
        var laid=new Dictionary<(long,long),List<Pt>>();
        bool Clear(Pt p)=>!Near(laid,p,clear);
        Pt Toward(Pt from,Pt to)=>from+(to-from)*(reach/from.Distance(to));
        var chains=new List<List<Pt>>();
        foreach(var p in rows.SelectMany(r=>r)){
            token.ThrowIfCancellationRequested();
            var last=chains.Count>0?chains[^1][^1]:default;
            if(chains.Count>0&&last.Distance(p)<2*step&&Clear(Toward(last,p))){Put(laid,last,clear);chains[^1].Add(p);continue;}
            if(chains.Count>0)Put(laid,last,clear);
            chains.Add([p]);
        }
        laid.Clear();
        foreach(var chain in chains){
            var side=chain.Count==1?new Pt(reach,0):Toward(chain[0],chain[1])-chain[0];
            // Entrada da cadeia e, na peça única, também a saída: uma peça que não pode ser presa fica de fora.
            while(chain.Count>0&&(!Clear(chain[0]-side)||(chain.Count==1&&!Clear(chain[0]+side)))){
                chain.RemoveAt(0);
                if(chain.Count>0)side=chain.Count==1?new Pt(reach,0):Toward(chain[0],chain[1])-chain[0];
            }
            // Depois da última peça, a fixação segue na mesma direção.
            while(chain.Count>1&&chain[^1]*2-Toward(chain[^1],chain[^2]) is var end&&
                (!Clear(end)||chain.SkipLast(1).Any(p=>p.Distance(end)<clear)))chain.RemoveAt(chain.Count-1);
            foreach(var p in chain)Put(laid,p,clear);
        }
        chains.RemoveAll(c=>c.Count==0);
        return chains;
    }

    /// <summary>Trechos da horizontal em <paramref name="y"/> fora do raio de todos os obstáculos.</summary>
    private static List<(double From,double To)> Free(Obstacle[] edges,double y,CancellationToken token)
    {
        var blocked=new List<(double From,double To)>();
        foreach(var (a,b,radius,_) in edges){
            token.ThrowIfCancellationRequested();
            if(y<=Math.Min(a.Y,b.Y)-radius||y>=Math.Max(a.Y,b.Y)+radius)continue;
            double from=double.MaxValue,to=double.MinValue;
            void Reach(double x){from=Math.Min(from,x);to=Math.Max(to,x);}
            foreach(var p in new[]{a,b})
                if(radius*radius-(y-p.Y)*(y-p.Y) is >0 and var rest){Reach(p.X-Math.Sqrt(rest));Reach(p.X+Math.Sqrt(rest));}
            double length=a.Distance(b);
            if(length>0&&a.Y!=b.Y)foreach(int side in new[]{-1,1}){
                var shift=new Pt(a.Y-b.Y,b.X-a.X)*(side*radius/length);
                double t=(y-a.Y-shift.Y)/(b.Y-a.Y);
                if(t is >=0 and <=1)Reach(a.X+shift.X+(b.X-a.X)*t);
            }
            if(from<to)blocked.Add((from,to));
        }
        blocked.Sort();
        var free=new List<(double,double)>();
        if(blocked.Count==0)return free;
        double end=blocked[0].To;
        foreach(var (from,to) in blocked){
            if(from>=end-1e-9)free.Add((Math.Min(end,from),Math.Max(end,from)));
            end=Math.Max(end,to);
        }
        return free;
    }

    private static bool Near(Dictionary<(long,long),List<Pt>> cells,Pt p,double radius)
    {
        long x=(long)Math.Floor(p.X/radius),y=(long)Math.Floor(p.Y/radius);
        for(long i=x-1;i<=x+1;i++)for(long j=y-1;j<=y+1;j++)
            if(cells.TryGetValue((i,j),out var near)&&near.Any(q=>q.Distance(p)<radius-1e-9))return true;
        return false;
    }
    private static void Put(Dictionary<(long,long),List<Pt>> cells,Pt p,double radius)
    {
        var key=((long)Math.Floor(p.X/radius),(long)Math.Floor(p.Y/radius));
        if(!cells.TryGetValue(key,out var cell))cells[key]=cell=new();
        cell.Add(p);
    }
    private static bool Take(Dictionary<(long,long),List<Pt>> cells,Pt p,double separation)
    {
        if(Near(cells,p,separation))return false;
        Put(cells,p,separation);return true;
    }

    /// <summary>Trechos em que ao menos um lado da linha será bordado. Os contornos escolhidos vêm primeiro.</summary>
    private static List<Line> Lines(Drawing drawing,IReadOnlySet<int>? chosen,CancellationToken token)
    {
        var rings=drawing.Contours.Select((c,i)=>(c,i)).Where(x=>x.c.Closed&&x.c.Points.Count>1)
            .OrderBy(x=>chosen?.Contains(x.i)==false).ThenBy(x=>x.i).ToArray();
        long edges=rings.Sum(x=>(long)x.c.Points.Count);
        if(edges*edges*2>MaxWork)throw new InvalidOperationException("Limite de cálculo excedido; simplifique a arte.");
        var owners=new ContourOwners(drawing);
        bool Filled(Pt p){
            token.ThrowIfCancellationRequested();
            return owners.Fills(p)&&(chosen==null||(owners.At(p) is int owner&&chosen.Contains(owner)));
        }
        var lines=new List<Line>();
        foreach(var (contour,index) in rings){
            var p=contour.Points.Where((q,i)=>q!=contour.Points[(i+1)%contour.Points.Count]).ToArray();
            if(p.Length<2)continue;
            var used=p.Select((a,i)=>{
                var b=p[(i+1)%p.Length];double length=a.Distance(b);
                var normal=new Pt(a.Y-b.Y,b.X-a.X)*(Side/length);var middle=(a+b)*.5;
                return Filled(middle+normal)||Filled(middle-normal);
            }).ToArray();
            if(used.All(u=>u)){lines.Add(new(index,p,true));continue;}
            for(int i=0;i<p.Length;i++){
                if(!used[i]||used[(i+p.Length-1)%p.Length])continue;
                var part=new List<Pt>{p[i]};
                for(int j=i;used[j%p.Length];j++)part.Add(p[(j+1)%p.Length]);
                lines.Add(new(index,part,false));
            }
        }
        return lines;
    }

    /// <summary>Percorre uma linha pela distância desde o primeiro ponto.</summary>
    private sealed class Walk
    {
        private readonly double[] at;
        public Line Line { get; }
        public int Edges { get; }
        public double Length => at[Edges];
        public double this[int vertex] => at[vertex];
        public Walk(Line line){
            Line=line;var p=line.Points;Edges=line.Closed?p.Count:p.Count-1;at=new double[Edges+1];
            for(int i=0;i<Edges;i++)at[i+1]=at[i]+p[i].Distance(p[(i+1)%p.Count]);
        }
        public double Wrap(double s)=>!Line.Closed?s:s<0?s+Length:s>=Length?s-Length:s;
        public Pt Point(double s,out int edge){
            s=Wrap(s);
            edge=Array.BinarySearch(at,s);
            edge=Math.Clamp(edge<0?~edge-1:edge,0,Edges-1);
            var a=Line.Points[edge];var b=Line.Points[(edge+1)%Line.Points.Count];
            double t=Math.Clamp((s-at[edge])/(at[edge+1]-at[edge]),0,1);
            return t==0?a:t==1?b:a+(b-a)*t;
        }
    }

    /// <summary>Encontra a linha em frente e ajusta a posição das miçangas nas partes estreitas. Onde não cabem duas
    /// fileiras, uma no meio cobre as duas linhas. Onde cabem duas, mas nenhuma lantejoula entre elas, as miçangas
    /// se afastam para abrir espaço ou se aproximam para fechar o vão, sempre sobre a linha.</summary>
    private sealed class Facing
    {
        private readonly Dictionary<(long,long),HashSet<(Pt A,Pt B)>> cells=new();
        // Folga além da largura exata, para a lantejoula caber em toda a faixa e não só em um ponto.
        private const double Ease=.4;
        /// <summary>Quanto as miçangas de uma faixa estreita saem da linha, em diâmetros: afastadas para a lantejoula caber ou próximas para fechar o vão.</summary>
        public const double Limit=.4;
        private readonly double reach,separation,room,limit;
        private readonly ContourOwners owners;
        private readonly IReadOnlySet<int>? chosen;
        public Facing(Drawing drawing,IReadOnlySet<int>? chosen,List<Line> lines,double diameter,double separation,double room,CancellationToken token){
            this.separation=separation;this.room=room;this.chosen=chosen;owners=new(drawing);
            reach=Math.Max(separation,room+(room>0?Ease:0));limit=diameter*Limit;long work=0;
            foreach(var line in lines)for(int i=0;i<(line.Closed?line.Points.Count:line.Points.Count-1);i++){
                token.ThrowIfCancellationRequested();
                var a=line.Points[i];var b=line.Points[(i+1)%line.Points.Count];
                double n=Math.Ceiling(a.Distance(b)/(reach/2))+1;
                if((work+=(long)Math.Min(n,MaxWork))>MaxWork/10)throw new InvalidOperationException("Limite de cálculo excedido; aumente o diâmetro da miçanga.");
                for(int k=0;k<=n;k++){
                    var key=Key(a+(b-a)*(k/n));
                    if(!cells.TryGetValue(key,out var cell))cells[key]=cell=new();
                    cell.Add((a,b));
                }
            }
        }
        private (long,long) Key(Pt p)=>((long)Math.Floor(p.X/reach),(long)Math.Floor(p.Y/reach));
        public Pt Middle(Walk walk,double s){
            var p=walk.Point(s,out int edge);
            var a=walk.Line.Points[edge];var b=walk.Line.Points[(edge+1)%walk.Line.Points.Count];
            var normal=new Pt(a.Y-b.Y,b.X-a.X)*(1/a.Distance(b));
            return p+normal*Shift(p,normal).Move;
        }
        /// <summary>Deslocamento da miçanga na direção da normal e quanto dele abre espaço para a lantejoula.</summary>
        private (double Move,double Opened,int? Owner) Shift(Pt p,Pt normal){
            double ahead=reach,behind=-reach;var (x,y)=Key(p);
            for(long i=x-2;i<=x+2;i++)for(long j=y-2;j<=y+2;j++){
                if(!cells.TryGetValue((i,j),out var cell))continue;
                foreach(var (c,d) in cell){
                    var v=d-c;double cross=normal.X*v.Y-normal.Y*v.X;
                    if(Math.Abs(cross)<1e-12)continue;
                    var w=c-p;double distance=(w.X*v.Y-w.Y*v.X)/cross,along=(w.X*normal.Y-w.Y*normal.X)/cross;
                    if(along is <0 or >1||Math.Abs(distance)<=1e-6)continue;
                    if(distance>0)ahead=Math.Min(ahead,distance-1e-9);else behind=Math.Max(behind,distance+1e-9);
                }
            }
            double best=ahead<=-behind?ahead:behind;
            // No vão vazio entre duas formas, a miçanga fica na linha: ir para o meio entortaria o contorno.
            if(Math.Abs(best)<separation)return (owners.Fills(p+normal*(best/2))?best/2:0,0,null);
            // Só dentro do bordado: o vão entre duas peças separadas não precisa de lantejoula.
            // Com larguras iguais dos dois lados, uma linha repetida em duas peças precisa dar a mesma resposta nos dois sentidos.
            bool front=Math.Abs(ahead+behind)>1e-6?ahead<-behind:normal.X>1e-9||Math.Abs(normal.X)<=1e-9&&normal.Y>0;
            foreach(double width in front?new[]{ahead,behind}:new[]{behind,ahead}){
                double size=Math.Abs(width);var middle=p+normal*(width/2);
                if(size>=room+Ease-1e-6||!owners.Fills(middle)||owners.At(middle) is not { } owner||chosen?.Contains(owner)==false)continue;
                double needed=(room-size)/2;
                // Com outra linha logo atrás, o afastamento maior tiraria o lugar das miçangas dela: ali vale só um quarto do diâmetro.
                // A folga é maior que a separação porque, em linhas curvas, a peça mais próxima não está em frente.
                double back=width==ahead?-behind:ahead,most=back>=reach?limit:Math.Clamp(back-1.1*separation,limit*(.25/Limit),limit);
                double wide=Math.Min(most,needed+Ease/2);
                // O espaço aberto conta um pouco menos que o deslocamento, para o arredondamento não aproximar a agulha.
                return needed<=most-1e-6?(-Math.Sign(width)*wide,wide-1e-6,owner):(Math.Sign(width)*Math.Min(limit,(size-separation)/2),0,null);
            }
            return (0,0,null);
        }
        /// <summary>Quanto as miçangas se afastam da peça no ponto <paramref name="at"/> do segmento, para a lantejoula caber.</summary>
        public (double Wide,int? Owner) Opened(Pt a,Pt b,double at){
            var (_,wide,owner)=Shift(a+(b-a)*at,new Pt(a.Y-b.Y,b.X-a.X)*(1/a.Distance(b)));return (wide,owner);
        }
    }

    /// <summary>Distância que os furos guardam das linhas, menor só onde as miçangas se afastaram delas.</summary>
    private static IEnumerable<Obstacle> Edges(Drawing drawing,Facing facing,IReadOnlyList<Pt> beads,double beside,double clearance,CancellationToken token)
    {
        var owners=new ContourOwners(drawing);
        var cells=new Dictionary<(long,long),List<Pt>>();foreach(var p in beads)Put(cells,p,beside);
        // Só contam as miçangas que ficam ao lado do ponto, a meio espaço mais o raio delas. Perto da ponta de uma cunha, uma miçanga pode ter ido para o meio: ali a distância da linha não diminui.
        bool Stayed(Pt a,Pt b,Pt at,int owner){
            long x=(long)Math.Floor(at.X/beside),y=(long)Math.Floor(at.Y/beside);
            for(long i=x-1;i<=x+1;i++)for(long j=y-1;j<=y+1;j++){
                if(!cells.TryGetValue((i,j),out var cell))continue;
                foreach(var q in cell)if(q.Distance(at)<=beside&&owners.At(q)==owner&&owners.Fills(q)&&
                    Math.Abs((b.X-a.X)*(q.Y-a.Y)-(b.Y-a.Y)*(q.X-a.X))>.05*a.Distance(b))return true;
            }
            return false;
        }
        foreach(var contour in drawing.Contours.Where(c=>c.Closed))for(int i=0;i<contour.Points.Count;i++){
            var a=contour.Points[i];var b=contour.Points[(i+1)%contour.Points.Count];double length=a.Distance(b);
            if(length==0){yield return new(a,b,clearance);continue;}
            int parts=(int)Math.Clamp(Math.Ceiling(length*2),1,10_000),from=0;
            (double Radius,int? Owner) At(int k){
                // Vale o menor afastamento entre as pontas: a distância nunca diminui mais que as miçangas se moveram.
                var one=facing.Opened(a,b,(double)k/parts);var two=facing.Opened(a,b,(k+1d)/parts);
                return one.Owner is not { } owner||owner!=two.Owner||Stayed(a,b,a+(b-a)*((k+.5)/parts),owner)?(clearance,null):(clearance-Math.Min(one.Wide,two.Wide),one.Owner);
            }
            var now=At(0);
            for(int k=1;k<=parts;k++){
                token.ThrowIfCancellationRequested();
                var next=k<parts?At(k):(double.NaN,null);
                if(Math.Abs(next.Item1-now.Radius)<1e-6&&next.Item2==now.Owner)continue;
                yield return new(a+(b-a)*((double)from/parts),a+(b-a)*((double)k/parts),now.Radius,now.Owner);
                from=k;now=next;
            }
        }
    }

    /// <summary>Quanto uma miçanga do contorno pode sair da linha para fechar um vão, em diâmetros. Mais que isso, o contorno fica tremido.</summary>
    private const double Aside=.1;
    /// <summary>Para abrir espaço a mais uma: quanto cada miçanga desliza, em diâmetros; maior distância entre vizinhas do
    /// contorno, em distâncias mínimas; e menor parte da área de uma peça que a mudança precisa cobrir.</summary>
    private const double Slide=1,Widest=1.6,Least=.1;
    /// <summary>A partir desta distância entre vizinhas do contorno, em distâncias mínimas, o vão entre elas aparece.</summary>
    private const double LooseGap=1.2;

    /// <summary>Depois das lantejoulas, aproxima miçangas do contorno dos vãos que sobraram, deslizando pela linha, e
    /// acrescenta outras onde nenhuma lantejoula cabe. As acrescentadas vêm por último, cada uma presa sozinha.</summary>
    public static SequinPlan Fillers(Drawing drawing,IReadOnlySet<int>? chosen,SequinPlan beads,SequinPlan sequins,double separation,double clearance,
        CancellationToken token=default)
    {
        double radius=beads.Diameter/2,reach=SequinPlan.Reach(beads.Diameter),point=sequins.Diameter/2+.25,clear=radius+.2;
        var owners=new ContourOwners(drawing);
        var centers=beads.Centers.ToList();var starts=beads.Starts!.ToList();var contours=beads.Contours!.ToList();
        var holes=new Pieces(clearance);foreach(var p in sequins.Centers)holes.Put(p);
        Obstacle[] Lines(double near)=>drawing.Contours.Where(c=>c.Closed).SelectMany(c=>c.Points.Select((a,i)=>new Obstacle(a,c.Points[(i+1)%c.Points.Count],near))).ToArray();
        var ground=new Barrier([..Lines(radius),..sequins.Centers.Select(p=>new Obstacle(p,p,sequins.Diameter/2))],token);
        var lines=Lines(0);
        var fields=new List<(Field Open,Func<Pt,bool> Inside,int Index)>();
        for(int i=0;i<drawing.Contours.Count;i++){
            int index=i;var contour=drawing.Contours[index];
            if(!contour.Closed||contour.Points.Count<3||chosen?.Contains(index)==false)continue;
            double minX=contour.Points.Min(p=>p.X),maxX=contour.Points.Max(p=>p.X),minY=contour.Points.Min(p=>p.Y),maxY=contour.Points.Max(p=>p.Y);
            double pace=Math.Max(beads.Diameter/16,Math.Sqrt((maxX-minX)*(maxY-minY)/150_000));
            bool Inside(Pt p)=>owners.At(p)==index&&owners.Fills(p);
            var open=new Field(Ground(minX,maxX,minY,maxY,pace,ground,Inside,token),pace,radius);
            foreach(var p in centers)open.Put(p);
            if(open.Open>0)fields.Add((open,Inside,index));
        }
        if(fields.Count==0)return beads;
        int First(int i){int k=starts.BinarySearch(i);return starts[k<0?~k-1:k];}
        int End(int i){int k=starts.BinarySearch(i);k=k<0?~k:k+1;return k<starts.Count?starts[k]:centers.Count;}
        IEnumerable<Pt> Fixing(int i){
            int first=First(i),end=End(i);
            var way=(end-first==1?new Pt(1,0):i+1<end?centers[i+1]-centers[i]:centers[i]-centers[i-1]);way=way*(reach/way.Distance(default));
            if(i==first)yield return centers[i]-way;
            yield return centers[i]+way;
        }
        // Vizinhas de cada miçanga, inclusive as que se aproximarem depois.
        var cells=new Dictionary<(int,int),List<int>>();double size=3*separation;
        (int,int) Key(Pt p)=>((int)Math.Floor(p.X/size),(int)Math.Floor(p.Y/size));
        void Enter(int i){if(!cells.TryGetValue(Key(centers[i]),out var cell))cells[Key(centers[i])]=cell=new();cell.Add(i);}
        for(int i=0;i<centers.Count;i++)Enter(i);
        bool Free(int i){
            var p=centers[i];var (x,y)=Key(p);
            var near=new List<int>();
            for(int a=x-1;a<=x+1;a++)for(int b=y-1;b<=y+1;b++)if(cells.TryGetValue((a,b),out var cell))near.AddRange(cell);
            if(near.Any(j=>j!=i&&centers[j].Distance(p)<separation-1e-9))return false;
            // Mudam junto o ponto da própria peça, o da anterior e, na penúltima da cadeia, o da última. Nenhum pode atingir peça já colocada.
            int first=First(i),end=End(i);
            for(int k=Math.Max(first,i-1);k<=(i+2==end?i+1:i);k++)foreach(var fix in Fixing(k))
                if(holes.Near(fix,point)||near.Any(j=>j<k&&centers[j].Distance(fix)<clear))return false;
            return !near.Any(j=>j>i&&Fixing(j).Any(fix=>fix.Distance(p)<clear));
        }
        void Add(double worth){
            var apart=new Pieces(separation);var laid=new Pieces(clear);foreach(var p in centers){apart.Put(p);laid.Put(p);}
            foreach(var (open,inside,index) in fields){
                bool Fixed(Pt p)=>!laid.Near(p,clear)&&!holes.Near(p,point);
                bool Fits(Pt p)=>!apart.Near(p,separation)&&!holes.Near(p,clearance)&&Fixed(p-new Pt(reach,0))&&Fixed(p+new Pt(reach,0))&&inside(p);
                // O centro pode ficar ao lado do vão, até junto da linha.
                IEnumerable<Pt> Around(Pt p)=>Enumerable.Range(0,25).Select(k=>k==0?p:p+new Pt(Math.Cos(k*Math.PI/6),Math.Sin(k*Math.PI/6))*(radius*(k<=12?.4:.8)));
                foreach(var (p,_) in Enumerable.Range(0,open.Open).Select(open.Uncovered).SelectMany(Around).Where(Fits).Select(p=>(p,Gain:open.Under(p,0)))
                    .Where(e=>e.Gain>=open.Whole*worth).OrderByDescending(e=>e.Gain).ToArray()){
                    token.ThrowIfCancellationRequested();
                    if(open.Under(p,0)<open.Whole*worth||!Fits(p))continue;
                    if(centers.Count>=MaxItems)throw new InvalidOperationException("Limite de miçangas excedido; aumente o diâmetro ou a folga.");
                    starts.Add(centers.Count);centers.Add(p);contours.Add(index);Enter(centers.Count-1);apart.Put(p);laid.Put(p);open.Put(p);
                }
            }
        }
        // Trechos de linha perto de cada célula: o contorno pode ter muitos milhares deles.
        var beside=new Dictionary<(int,int),List<int>>();
        for(int i=0;i<lines.Length;i++){
            token.ThrowIfCancellationRequested();
            var (a,b)=(lines[i].A,lines[i].B);var seen=new HashSet<(int,int)>();int parts=(int)Math.Ceiling(a.Distance(b)/separation)+1;
            for(int k=0;k<=parts;k++){
                var (x,y)=Key(a+(b-a)*((double)k/parts));
                for(int j=x-1;j<=x+1;j++)for(int n=y-1;n<=y+1;n++)if(seen.Add((j,n))){if(!beside.TryGetValue((j,n),out var cell))beside[(j,n)]=cell=new();cell.Add(i);}
            }
        }
        Obstacle[] Beside(Pt p)=>beside.TryGetValue(Key(p),out var cell)?cell.Select(i=>lines[i]).Where(o=>Away(p,o.A,o.B)<separation).ToArray():[];
        // Ao lado de um vão do contorno, a miçanga que se afastou à espera de uma lantejoula que não veio volta para a linha.
        for(int i=0;i<beads.Centers.Count;i++){
            token.ThrowIfCancellationRequested();
            var from=centers[i];
            bool Wide(int k)=>k>=First(i)&&k<End(i)&&centers[k].Distance(from)>LooseGap*separation;
            if(!Wide(i-1)&&!Wide(i+1))continue;
            var path=Beside(from);
            if(path.Length==0)continue;
            var foot=path.Select(o=>Closest(from,o.A,o.B)).MinBy(q=>q.Distance(from));double off=foot.Distance(from);
            if(off<=1e-6||off>beads.Diameter*Facing.Limit+1e-6||holes.Near(foot,clearance+beads.Diameter))continue;
            foreach(double part in new[]{0,.5}){
                var to=foot+(from-foot)*part;
                centers[i]=to;bool free=Free(i);centers[i]=from;
                if(!free)continue;
                int before=fields.Sum(f=>f.Open.Open);
                foreach(var f in fields){f.Open.Remove(from);f.Open.Put(to);}
                if(fields.Sum(f=>f.Open.Open)>before){foreach(var f in fields){f.Open.Remove(to);f.Open.Put(from);}continue;}
                cells[Key(from)].Remove(i);centers[i]=to;Enter(i);break;
            }
        }
        // Primeiro as que cobrem muito, depois o ajuste, e por fim os vãos que valem ao menos um quarto de peça.
        Add(.5);
        for(int round=0;round<3;round++){
            bool moved=false;
            for(int i=0;i<beads.Centers.Count;i++){
                token.ThrowIfCancellationRequested();
                var from=centers[i];
                var around=fields.Where(f=>f.Open.Under(from,1)>0||Enumerable.Range(0,8).Any(k=>f.Open.Under(from+new Pt(Math.Cos(k*Math.PI/4),Math.Sin(k*Math.PI/4))*(radius*.8),0)>0)).ToArray();
                if(around.Length==0)continue;
                // A miçanga desliza pela linha: o que passar do desvio permitido é trazido de volta.
                var path=Beside(from);
                if(path.Length==0)continue;
                foreach(var f in around)f.Open.Remove(from);
                double Gain(Pt p)=>around.Sum(f=>f.Open.Under(p,0)/f.Open.Whole);
                double most=Gain(from)+.02;var best=from;
                Pt Foot(Pt p)=>path.Select(o=>Closest(p,o.A,o.B)).MinBy(q=>q.Distance(p));
                double side=Math.Max(beads.Diameter*Aside,Foot(from).Distance(from));
                foreach(double move in new[]{.1,.2,.3,.4})for(int k=0;k<16;k++){
                    var to=from+new Pt(Math.Cos(k*Math.PI/8),Math.Sin(k*Math.PI/8))*(beads.Diameter*move);
                    var foot=Foot(to);
                    if(foot.Distance(to)>side)to=foot+(to-foot)*(side/foot.Distance(to));
                    double gain=Gain(to)-.05*move;
                    if(gain<=most||holes.Near(to,clearance))continue;
                    centers[i]=to;bool free=Free(i);centers[i]=from;
                    if(free){most=gain;best=to;}
                }
                if(best!=from){
                    // A célula acompanha a miçanga: na antiga, o passo seguinte não a encontraria.
                    cells[Key(from)].Remove(i);centers[i]=best;Enter(i);moved=true;
                }
                foreach(var f in around)f.Open.Put(best);
            }
            if(!moved)break;
        }
        Add(.25);
        // Onde falta pouco para caber mais uma, as vizinhas abrem espaço: as do contorno deslizam pela linha, as acrescentadas andam livres.
        // Todas as distâncias são conferidas no fim; se alguma não fecha, nada muda.
        bool Squeeze(Pt p,int field){
            var (open,inside,index)=fields[field];var (x,y)=Key(p);var near=new List<int>();
            for(int a=x-1;a<=x+1;a++)for(int b=y-1;b<=y+1;b++)if(cells.TryGetValue((a,b),out var cell))near.AddRange(cell);
            near.Sort();int own=near.Count;
            // A nova fica por último, também na ordem de fixação.
            var from=near.Select(i=>centers[i]).Append(p).ToArray();var at=from.ToArray();
            var free=from.Select(q=>q.Distance(p)<2.5*separation).ToArray();
            var path=near.Select((i,k)=>free[k]&&i<beads.Centers.Count?Beside(from[k]):[]).Append([]).ToArray();
            Pt Foot(int k,Pt q)=>path[k].Select(o=>Closest(q,o.A,o.B)).MinBy(z=>z.Distance(q));
            var side=from.Select((q,k)=>path[k].Length==0?0:Math.Max(beads.Diameter*Aside,Foot(k,q).Distance(q))).ToArray();
            var fixedAt=new List<Pt>();holes.Around(p,3*separation+clearance,fixedAt);
            bool calm=false;
            for(int round=0;round<250&&!calm;round++){
                calm=true;
                for(int k=0;k<=own;k++)for(int n=k+1;n<=own;n++){
                    if(!free[k]&&!free[n])continue;
                    var v=at[n]-at[k];double far=v.Distance(default);
                    if(far>=separation-1e-9)continue;
                    calm=false;v=far<1e-9?new Pt(1,0):v*(1/far);
                    double push=separation+1e-4-far,share=!free[k]?0:!free[n]?1:.5;
                    at[k]-=v*(push*share);at[n]+=v*(push*(1-share));
                }
                for(int k=0;k<=own;k++){
                    if(!free[k])continue;
                    foreach(var q in fixedAt){double far=q.Distance(at[k]);if(far<clearance-1e-9){calm=false;at[k]=far<1e-9?q+new Pt(clearance+1e-4,0):q+(at[k]-q)*((clearance+1e-4)/far);}}
                    if(path[k].Length==0)continue;
                    var foot=Foot(k,at[k]);double off=foot.Distance(at[k]);if(off>side[k])at[k]=foot+(at[k]-foot)*(side[k]/off);
                }
            }
            if(!calm||!inside(at[own]))return false;
            var moved=Enumerable.Range(0,own).Where(k=>at[k]!=from[k]).ToArray();
            if(moved.Any(k=>at[k].Distance(from[k])>beads.Diameter*Slide||near[k]>=beads.Centers.Count&&!inside(at[k])))return false;
            void Shift(Pt[] old,Pt[] now){
                foreach(int k in moved){
                    cells[Key(centers[near[k]])].Remove(near[k]);centers[near[k]]=now[k];Enter(near[k]);
                    foreach(var f in fields){f.Open.Remove(old[k]);f.Open.Put(now[k]);}
                }
            }
            // O contorno não pode abrir um vão onde a fileira era contínua.
            bool Parted(int k){
                int i=near[k];
                bool Wide(int a,int b)=>centers[a].Distance(centers[b])>Math.Max(separation*Widest,Old(a).Distance(Old(b))+1e-9);
                Pt Old(int j){int n=near.BinarySearch(j);return n<0?centers[j]:from[n];}
                return i<beads.Centers.Count&&(i>First(i)&&Wide(i-1,i)||i+1<End(i)&&Wide(i,i+1));
            }
            int before=fields.Sum(f=>f.Open.Open),added=centers.Count;
            Shift(from,at);
            starts.Add(added);centers.Add(at[own]);contours.Add(index);Enter(added);foreach(var f in fields)f.Open.Put(at[own]);
            if(before-fields.Sum(f=>f.Open.Open)>=open.Whole*Least&&Free(added)&&moved.All(k=>Free(near[k])&&!Parted(k)))return true;
            foreach(var f in fields)f.Open.Remove(at[own]);
            cells[Key(at[own])].Remove(added);starts.RemoveAt(starts.Count-1);centers.RemoveAt(added);contours.RemoveAt(added);
            Shift(at,from);
            return false;
        }
        for(int f=0;f<fields.Count;f++){
            var open=fields[f].Open;
            for(bool found=true;found;){
                found=false;var failed=new Pieces(radius/2);
                foreach(var (p,_) in Enumerable.Range(0,open.Open).Select(open.Uncovered).Select(p=>(p,Gain:open.Under(p,0))).Where(e=>e.Gain>=open.Whole*Least).OrderByDescending(e=>e.Gain).ToArray()){
                    token.ThrowIfCancellationRequested();
                    if(failed.Near(p,radius/2)||open.Under(p,0)<open.Whole*Least)continue;
                    if(centers.Count>=MaxItems)throw new InvalidOperationException("Limite de miçangas excedido; aumente o diâmetro ou a folga.");
                    if(Squeeze(p,f))found=true;else failed.Put(p);
                }
            }
        }
        return new(beads.Diameter,centers){Starts=starts,Contours=contours};
    }

    /// <summary>Pontas arredondadas: onde a linha vira muito no comprimento de uma peça e segue quase reta dos dois lados.</summary>
    private static List<double> Tips(Walk walk,double separation,CancellationToken token)
    {
        var found=new List<double>();double total=walk.Length;
        if(total<8*separation)return found;
        int count=(int)Math.Min(MaxItems,Math.Ceiling(total/separation*8));double pace=total/count;int near=(int)Math.Round(separation/pace);
        var at=Enumerable.Range(0,count+1).Select(i=>walk.Point(Math.Min(i*pace,total),out _)).ToArray();
        Pt? Place(int i)=>walk.Line.Closed?at[(i%count+count)%count]:i>=0&&i<=count?at[i]:null;
        var turn=new double[count];
        for(int i=0;i<count;i++){
            token.ThrowIfCancellationRequested();
            if(Place(i-near) is not { } before||Place(i+near) is not { } after)continue;
            var u=at[i]-before;var v=after-at[i];turn[i]=Math.Abs(Math.Atan2(u.X*v.Y-u.Y*v.X,u.X*v.X+u.Y*v.Y))*180/Math.PI;
        }
        double Turn(int i)=>walk.Line.Closed?turn[(i%count+count)%count]:i>=0&&i<count?turn[i]:0;
        for(int i=0;i<count;i++){
            if(turn[i]<TipDegrees||Turn(i-2*near)>turn[i]*.6||Turn(i+2*near)>turn[i]*.6)continue;
            if(Enumerable.Range(1,near).All(k=>Turn(i-k)<turn[i]+1e-6&&Turn(i+k)<=turn[i]+1e-6))found.Add(i*pace);
        }
        return found;
    }

    /// <summary>A mesma linha fechada, a partir de outro ponto.</summary>
    private static Run Turned(Run run,int from,double length)=>from==0||from==run.Path.Length-1?run:run with{
        Path=[..run.Path[from..^1],..run.Path[..(from+1)]],At=[..run.At[from..^1],..run.At[..(from+1)].Select(s=>s+length)]};

    private static List<Run> Runs(int index,Walk walk,Facing facing,double separation,CancellationToken token)
    {
        var line=walk.Line;var p=line.Points;double total=walk.Length;
        bool Corner(int i){
            if(!line.Closed&&i==0)return true;
            var u=p[i]-p[(i+p.Count-1)%p.Count];var v=p[(i+1)%p.Count]-p[i];
            return Math.Abs(Math.Atan2(u.X*v.Y-u.Y*v.X,u.X*v.X+u.Y*v.Y))*180/Math.PI>CornerDegrees;
        }
        // Cantos próximos demais, como a ponta reta de uma haste, dividem uma peça no meio deles.
        var groups=new List<(double From,double To,bool Tip)>();
        for(int i=0;i<walk.Edges;i++)if(Corner(i)){
            if(groups.Count>0&&walk[i]-groups[^1].From<separation)groups[^1]=(groups[^1].From,walk[i],false);
            else groups.Add((walk[i],walk[i],false));
        }
        if(line.Closed&&groups.Count>1&&groups[0].To+total-groups[^1].From<separation){
            groups[0]=(groups[^1].From-total,groups[0].To,false);groups.RemoveAt(groups.Count-1);
        }
        foreach(double s in Tips(walk,separation,token))
            if(!groups.Any(g=>{double gap=Math.Abs(s-(g.From+g.To)/2);return Math.Min(gap,line.Closed?total-gap:gap)<(g.To-g.From)/2+separation;}))groups.Add((s,s,true));
        groups.Sort((a,b)=>a.From.CompareTo(b.From));
        if(!line.Closed)while(groups.Count>1&&total-groups[^1].From<separation)groups.RemoveAt(groups.Count-1);
        var anchors=groups.Select(g=>line.Closed?(g.From+g.To)/2:g.From).ToList();var tips=groups.Select(g=>g.Tip).ToList();
        bool corners=anchors.Count>0;
        if(!corners)anchors.Add(0);
        // Em linha fechada, o último trecho volta ao primeiro canto.
        anchors.Add(line.Closed?anchors[0]+total:total);
        var runs=new List<Run>();
        for(int k=0;k+1<anchors.Count;k++){
            double from=anchors[k],length=anchors[k+1]-from;
            double fine=Math.Ceiling(length/separation*16);
            if(!(fine<MaxItems*16d))throw new InvalidOperationException("Limite de miçangas excedido; aumente o diâmetro ou a folga.");
            var path=new Pt[(int)Math.Max(1,fine)+1];var at=new double[path.Length];
            for(int n=0;n<path.Length;n++){
                token.ThrowIfCancellationRequested();
                at[n]=from+length*n/(path.Length-1);
                path[n]=corners&&(n==0||n==path.Length-1)?walk.Point(walk.Wrap(at[n]),out _):facing.Middle(walk,at[n]);
            }
            runs.Add(new(index,path,at,corners&&!tips[k],corners&&tips[k]));
        }
        return runs;
    }
}
