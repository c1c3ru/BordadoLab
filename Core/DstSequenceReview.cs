namespace BordadoLab.Core;

/// <summary>Conferência digital da ordem esperada; não é validação física.</summary>
public enum SequenceOrder { Inconsistent,ConsistentWithLineProfile,ConsistentWithDecorationProfile,ConsistentWithMixedProfile }
public enum SequenceOperation { Stitch,Jump,Decoration,Trim,TieOff,ThreadChange }
/// <summary>O que o arquivo contém e o que fica com o operador. Nenhuma operação tem evidência física registrada (#6).</summary>
public sealed record OperationStatus(SequenceOperation Operation,bool InFile,int Count,bool NeedsOperator)
{
    public bool IsApproved=>false;
}
public sealed record SequenceLink(int FirstRecord,int RecordCount,Pt From,Pt To,double LengthMm,bool AfterStitch);
public sealed record SequenceReport(int StitchRecords,double StitchLengthMm,int ConventionalJumpRecords,int ModeJumpRecords,
    int ModeToggles,int ColorChanges,int FirstSpecialRecord,Pt? FirstStitch,Pt? LastStitch,
    SequenceOrder Order,IReadOnlyList<SequenceLink> Links)
{
    public bool IsMachineApproved=>false;
    /// <summary>Peças do plano; em cadeia, uma alternância de modo cobre várias.</summary>
    public int? Pieces {get;init;}
    public int PotentialLinks=>Links.Count(l=>l.AfterStitch&&l.LengthMm>0);
    public double TotalJumpLengthMm=>Links.Sum(l=>l.LengthMm);
    public bool NeedsOperator=>Operations.Any(o=>o.NeedsOperator);
    /// <summary>Corte e arremate nunca são gerados: a contagem é de locais a avaliar, não de comandos.</summary>
    public IReadOnlyList<OperationStatus> Operations
    {
        get{
            int links=PotentialLinks;
            bool special=FirstSpecialRecord>0;
            // Só um perfil reconhecido de um único material dispensa conferir a troca entre Tatami e adornos.
            bool change=ColorChanges>0||Order is SequenceOrder.Inconsistent or SequenceOrder.ConsistentWithMixedProfile;
            return new OperationStatus[]{
                new(SequenceOperation.Stitch,StitchRecords>0,StitchRecords,false),
                new(SequenceOperation.Jump,Links.Count>0,Links.Count,false),
                new(SequenceOperation.Decoration,special,Pieces??ModeToggles/2,special),
                new(SequenceOperation.Trim,false,links,links>0),
                new(SequenceOperation.TieOff,false,StitchRecords>0?links+1:0,StitchRecords>0),
                new(SequenceOperation.ThreadChange,ColorChanges>0,ColorChanges,change)
            };
        }
    }
}

/// <summary>Avalia os registros emitidos; saltos não implicam corte ou mudança de agulha.</summary>
public static class DstSequenceReview
{
    private static double Length(DstEvent e)=>Math.Sqrt((double)e.Dx*e.Dx+(double)e.Dy*e.Dy)/10;
    private static Pt Position(DstEvent e)=>new(e.X/10d,e.Y/10d);
    private static (double X,double Y) Grid(Pt p)=>(Math.Round(p.X*10,MidpointRounding.AwayFromZero),
        Math.Round(p.Y*10,MidpointRounding.AwayFromZero));

    private static int ExpectedThreadPositions(MaterialPlan plan,CancellationToken token)
    {
        int total=0;
        if(plan.Runs==null)return 0;
        foreach(var run in plan.Runs){
            token.ThrowIfCancellationRequested();
            if(run.Points.Count==0)continue;
            var previous=Grid(run.Points[0]);total++;
            for(int i=1;i<run.Points.Count;i++){
                token.ThrowIfCancellationRequested();
                var current=Grid(run.Points[i]);
                if(current!=previous){total++;previous=current;}
            }
        }
        return total;
    }

    public static SequenceReport Analyze(DstDocument document,MaterialPlan plan,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(document);ArgumentNullException.ThrowIfNull(plan);
        var links=new List<SequenceLink>();
        int stitches=0,jumps=0,modeJumps=0,toggles=0,colors=0,firstSpecial=0,beforeSpecial=0;
        double stitchLength=0;
        Pt? first=null,last=null;
        var events=document.Events;
        for(int i=0;i<events.Count;i++){
            cancellationToken.ThrowIfCancellationRequested();
            var e=events[i];
            switch(e.Kind){
                case DstEventKind.Stitch:
                    stitches++;stitchLength+=Length(e);
                    if(firstSpecial==0)beforeSpecial++;
                    first??=Position(e);last=Position(e);
                    break;
                case DstEventKind.Jump:
                    int start=i,count=0;double length=0;
                    var from=new Pt((e.X-e.Dx)/10d,(e.Y-e.Dy)/10d);
                    var to=Position(e);
                    while(i<events.Count&&events[i].Kind==DstEventKind.Jump){
                        cancellationToken.ThrowIfCancellationRequested();
                        var jump=events[i];length+=Length(jump);to=Position(jump);count++;i++;
                    }
                    i--;jumps+=count;
                    links.Add(new(start+1,count,from,to,length,first.HasValue));
                    break;
                case DstEventKind.ModeToggle:
                    if(firstSpecial==0)firstSpecial=i+1;
                    toggles++;break;
                case DstEventKind.ModeJump:
                    if(firstSpecial==0)firstSpecial=i+1;
                    modeJumps++;break;
                case DstEventKind.ColorChange:colors++;break;
            }
        }
        int expectedThread=ExpectedThreadPositions(plan,cancellationToken);
        int decorations=(plan.Sequins?.Centers.Count??0)+(plan.Beads?.Centers.Count??0);
        // Fixação isolada: cada peça é uma cadeia de um elemento.
        int chains=plan.IsChained?(plan.Sequins?.Starts?.Count??0)+(plan.Beads?.Starts?.Count??0):decorations;
        int fixing=plan.IsChained?chains+2*decorations:2*decorations;
        var order=SequenceOrder.Inconsistent;
        if(colors==0&&events.Count>0&&events[^1].Kind==DstEventKind.End&&!events[^1].SpecialMode){
            if(decorations==0&&firstSpecial==0&&stitches==expectedThread)
                order=SequenceOrder.ConsistentWithLineProfile;
            // O perfil existente emite o ponto de entrada da primeira fixação
            // antes da primeira alternância. A contagem não valida todos os
            // bytes, códigos ou materiais: a comparação completa é BL-018.
            else if(decorations>0&&firstSpecial>0&&beforeSpecial==expectedThread+1&&
                toggles==2*chains&&modeJumps>=decorations&&stitches==expectedThread+fixing)
                order=expectedThread>0?SequenceOrder.ConsistentWithMixedProfile:SequenceOrder.ConsistentWithDecorationProfile;
        }
        cancellationToken.ThrowIfCancellationRequested();
        return new(stitches,stitchLength,jumps,modeJumps,toggles,colors,firstSpecial,first,last,order,links.AsReadOnly())
            {Pieces=plan.IsChained&&order!=SequenceOrder.Inconsistent?decorations:null};
    }
}
