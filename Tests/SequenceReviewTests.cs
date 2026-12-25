using BordadoLab.Core;
internal static class SequenceReviewTests
{
    internal static (string Name,Action Run)[] Cases=>new (string,Action)[]{
        ("Sequência: ilhas/moldura distinguem ligações sem presumir corte", Islands),
        ("Sequência: salto longo subdividido é uma aproximação", LongJump),
        ("Sequência: trajeto curto sem ligação", Short),
        ("Sequência: Tatami antecede grupo especial, sem inferir dosador", Mixed),
        ("Sequência: plano e modo incompatíveis permanecem incertos", Mismatch)
    };
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Rect(double x,double y,double w,double h)=>new("synthetic",new Pt[]{
        new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)},true);
    private static MaterialPlan Plan(Drawing d,bool thread=true,bool seq=false,bool bead=false)=>
        MaterialPlan.Create(d,new(thread,seq,bead,1,2,2,2,.6,seq||bead));
    private static DstDocument Read(byte[] data)=>DstReader.Read(new MemoryStream(data));
    private static void Islands(){
        var p=Plan(new Drawing(new[]{Rect(0,0,10,10),Rect(3,3,4,4),Rect(40,0,8,8),Rect(75,5,6,4)}));
        var doc=Read(DstExport.Encode(p.Runs!));var r=DstSequenceReview.Analyze(doc,p);
        Check(r.ConventionalJumpRecords==doc.Events.Count(e=>e.Kind==DstEventKind.Jump),"saltos");
        Check(r.Links.Any(l=>l.AfterStitch&&l.LengthMm>20),"ligação das ilhas");
        Check(r.Links.Count(l=>l.AfterStitch)>0&&r.ModeJumpRecords==0,"separação");
        Check(!r.IsMachineApproved,"não pode indicar homologação");
    }
    private static void LongJump(){
        var p=Plan(new Drawing(new[]{Rect(100,-50,3,2)}));
        var doc=Read(DstExport.Encode(p.Runs!));var r=DstSequenceReview.Analyze(doc,p);
        var first=r.Links.First();
        Check(!first.AfterStitch&&first.RecordCount>1&&first.FirstRecord==1,"salto inicial agrupado");
        Check(first.From==new Pt(0,0)&&first.LengthMm>100,"origem/comprimento");
    }
    private static void Short(){
        var d=new Drawing(new[]{Rect(0,0,.3,1)});
        var p=Plan(d);
        var doc=Read(DstExport.Encode(p.Runs!));var r=DstSequenceReview.Analyze(doc,p);
        Check(r.Links.Count(l=>l.AfterStitch)==0,"ligação indevida");
        Check(r.StitchRecords==2&&r.FirstStitch!=null&&r.LastStitch!=null,"entrada/saída");
    }
    private static void Mixed(){
        var p=Plan(new Drawing(new[]{Rect(0,0,7,3)}),true,true,true);
        var doc=Read(DstExport.EncodeDecorations(p,new(1,AnchorSide.North),new(2,AnchorSide.West)));
        var r=DstSequenceReview.Analyze(doc,p);
        Check(r.Order==SequenceOrder.ConsistentWithMixedProfile&&r.FirstSpecialRecord>0,"ordem mista");
        Check(r.ModeJumpRecords==doc.Events.Count(e=>e.Kind==DstEventKind.ModeJump)&&r.ModeToggles==4,"eventos especiais");
        Check(r.ColorChanges==0&&!r.IsMachineApproved,"trocas/homologação não presumidas");
    }
    private static void Mismatch(){
        var p=Plan(new Drawing(new[]{Rect(0,0,7,3)}),true,true,true);
        var doc=Read(DstExport.Encode(p.Runs!));var r=DstSequenceReview.Analyze(doc,p);
        Check(r.Order==SequenceOrder.Inconsistent&&!r.IsMachineApproved,"modo ausente não é comprovado");
    }
}
