using BordadoLab.Core;
internal static class SequenceOperationsTests
{
    internal static (string Name,Action Run)[] Cases=>new (string,Action)[]{
        ("Operações: linha com ilhas exige avaliar corte e arremate, sem presumi-los",Line),
        ("Operações: trajeto único só pede arremate do início e do fim",Single),
        ("Operações: plano misto pede troca de linha entre Tatami e adornos",Mixed),
        ("Operações: só adornos não presume troca de linha",Decorations),
        ("Operações: mudança de cor e sequência inconsistente pedem o operador",Uncertain)
    };
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Rect(double x,double y,double w,double h)=>new("synthetic",new Pt[]{
        new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)},true);
    private static MaterialPlan Plan(Drawing d,bool thread,bool seq,bool bead)=>
        MaterialPlan.Create(d,new(thread,seq,bead,1,2,2,2,.6,seq||bead));
    private static DstDocument Read(byte[] data)=>DstReader.Read(new MemoryStream(data));
    private static SequenceReport Decorated(bool thread){
        var p=Plan(new Drawing(new[]{Rect(0,0,7,3)}),thread,true,true);
        return DstSequenceReview.Analyze(Read(DstExport.EncodeDecorations(p,new(1,AnchorSide.North),new(2,AnchorSide.West))),p);
    }
    private static OperationStatus Of(SequenceReport r,SequenceOperation operation)=>r.Operations.Single(o=>o.Operation==operation);
    private static void Common(SequenceReport r){
        Check(r.Operations.Select(o=>o.Operation).SequenceEqual(Enum.GetValues<SequenceOperation>()),"todas as operações, uma vez");
        Check(r.Operations.All(o=>!o.IsApproved)&&!r.IsMachineApproved,"nenhuma operação homologada");
        Check(!Of(r,SequenceOperation.Trim).InFile&&!Of(r,SequenceOperation.TieOff).InFile,"corte e arremate não são gerados");
        Check(Of(r,SequenceOperation.Stitch).Count==r.StitchRecords&&Of(r,SequenceOperation.Jump).Count==r.Links.Count,"contagens");
        Check(r.NeedsOperator,"plano não pode parecer pronto");
    }
    private static void Line(){
        var p=Plan(new Drawing(new[]{Rect(0,0,10,10),Rect(3,3,4,4),Rect(40,0,8,8),Rect(75,5,6,4)}),true,false,false);
        var r=DstSequenceReview.Analyze(Read(DstExport.Encode(p.Runs!)),p);Common(r);
        Check(r.PotentialLinks>0&&Of(r,SequenceOperation.Trim) is {NeedsOperator:true} trim&&trim.Count==r.PotentialLinks,"cada ligação é avaliada");
        Check(Of(r,SequenceOperation.TieOff).Count==r.PotentialLinks+1,"trechos contínuos");
        Check(!Of(r,SequenceOperation.Decoration).InFile&&!Of(r,SequenceOperation.ThreadChange).NeedsOperator,"sem adornos nem troca");
    }
    private static void Single(){
        var p=Plan(new Drawing(new[]{Rect(0,0,.3,1)}),true,false,false);
        var r=DstSequenceReview.Analyze(Read(DstExport.Encode(p.Runs!)),p);Common(r);
        Check(Of(r,SequenceOperation.Trim) is {Count:0,NeedsOperator:false},"sem ligação, sem corte a avaliar");
        Check(Of(r,SequenceOperation.TieOff) is {Count:1,NeedsOperator:true},"um trecho");
    }
    private static void Mixed(){
        var r=Decorated(true);Common(r);
        Check(Of(r,SequenceOperation.Decoration) is {InFile:true,NeedsOperator:true},"adornos dependem do dosador");
        Check(Of(r,SequenceOperation.ThreadChange) is {InFile:false,Count:0,NeedsOperator:true},"troca não está no arquivo");
    }
    private static void Decorations(){
        var r=Decorated(false);Common(r);
        Check(r.Order==SequenceOrder.ConsistentWithDecorationProfile&&!Of(r,SequenceOperation.ThreadChange).NeedsOperator,"só adornos");
    }
    private static void Uncertain(){
        var p=Plan(new Drawing(new[]{Rect(0,0,7,3)}),true,true,true);
        var r=DstSequenceReview.Analyze(Read(DstExport.Encode(p.Runs!)),p);Common(r);
        Check(r.Order==SequenceOrder.Inconsistent&&Of(r,SequenceOperation.ThreadChange).NeedsOperator,"incerteza não dispensa a conferência");
        var line=Plan(new Drawing(new[]{Rect(0,0,.3,1)}),true,false,false);
        var colored=DstSequenceReview.Analyze(Read(DstExport.Encode(line.Runs!)),line) with {ColorChanges=1};
        Check(Of(colored,SequenceOperation.ThreadChange) is {InFile:true,Count:1,NeedsOperator:true},"mudança de cor registrada");
    }
}
