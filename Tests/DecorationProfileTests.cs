using BordadoLab.Core;

internal static class DecorationProfileTests
{
    internal static (string Name,Action Run)[] Cases=>new (string,Action)[] {
        ("Perfil: sem evidência ou identificação não comprova mapeamento", MissingEvidence),
        ("Perfil: códigos iguais recusados e compartilhamento explícito", CodeOverlap),
        ("Perfil: evidência exata apenas corresponde ao escopo", ExactScope),
        ("Perfil: mudança de firmware ou dosador invalida correspondência", EquipmentChanges),
        ("Perfil: trocar material, diâmetro, lado ou geometria invalida", MaterialsChange),
        ("Perfil: operação isolada não corresponde à combinação", SingleAndMixed)
    };
    private static readonly DecorationSetting A=new(1,AnchorSide.North);
    private static readonly DecorationSetting B=new(3,AnchorSide.West);
    private static MaterialPlan Plan(bool beads=true,bool thread=false,double d=2){
        var art=new Drawing(new[]{new Contour("synthetic",new Pt[]{
            new(0,0),new(12,0),new(12,8),new(0,8)},true)});
        return MaterialPlan.Create(art,new(thread,true,beads,.5,2,d,2,.6,true));
    }
    private static DecorationProfile Scope(bool beads=true,bool thread=false,double d=2)=>
        DecorationProfile.FromPlan(Plan(beads,thread,d),"qa machine","qa firmware","qa feeder",A,beads?B:null);
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static void Reject(Action a){try{a();}catch(ArgumentException){return;}throw new Exception("mapeamento inválido aceito");}
    private static void MissingEvidence(){
        var scope=Scope();
        Check(scope.Compare(null)==DecorationEvidenceState.NotRecorded,"declaração não é evidência");
        var incomplete=scope with {Firmware=""};
        Check(incomplete.Compare(new(incomplete,"caso sintético"))==DecorationEvidenceState.Incomplete,"identificação ausente");
        Check(scope.Compare(new(scope," "))==DecorationEvidenceState.NotRecorded,"referência vazia");
    }
    private static void CodeOverlap(){
        Reject(()=>DecorationProfile.FromPlan(Plan(),"","","",A,A));
        Reject(()=>DecorationProfile.FromPlan(Plan(),"","","",A,null));
        Reject(()=>DecorationProfile.FromPlan(Plan(false),"","","",A,B));
        var p=Scope();
        Check(p.SharedLetters=="A","canal compartilhado");
        Check(DecorationProfile.Letters(3)=="A+B","letras");
        Check(p.Compare(null)==DecorationEvidenceState.NotRecorded,"código confirmado não homologa");
    }
    private static void ExactScope(){
        var p=Scope();var evidence=new DecorationEvidence(p,"caso sintético");
        Check(p.Compare(evidence)==DecorationEvidenceState.MatchingScope,"escopo não corresponde");
        Check(p.Compare(new(p with {Equipment="outro"},"caso sintético"))==DecorationEvidenceState.DifferentScope,"equipamento trocado");
    }
    private static void EquipmentChanges(){
        var p=Scope();var e=new DecorationEvidence(p,"caso sintético");
        Check((p with {Firmware="outro"}).Compare(e)==DecorationEvidenceState.DifferentScope,"firmware trocado");
        Check((p with {Dispenser="outro"}).Compare(e)==DecorationEvidenceState.DifferentScope,"dosador trocado");
    }
    private static void MaterialsChange(){
        var p=Scope();var e=new DecorationEvidence(p,"caso sintético");
        var swapped=p with {Sequins=p.Beads,Beads=p.Sequins};
        Check(swapped.Compare(e)==DecorationEvidenceState.DifferentScope,"códigos trocados");
        Check(Scope(d:3).Compare(e)==DecorationEvidenceState.DifferentScope,"diâmetro trocado");
        var side=p with {Sequins=p.Sequins! with {Setting=A with {Side=AnchorSide.South}}};
        Check(side.Compare(e)==DecorationEvidenceState.DifferentScope,"lado trocado");
        Check((p with {FixationGeometry="outra"}).Compare(e)==DecorationEvidenceState.DifferentScope,"geometria trocada");
    }
    private static void SingleAndMixed(){
        var p=Scope(false);var e=new DecorationEvidence(p,"caso sintético");
        Check(Scope().Compare(e)==DecorationEvidenceState.DifferentScope,"mistura não testada");
        Check(Scope(false,true).Compare(e)==DecorationEvidenceState.DifferentScope,"base Tatami alterada");
    }
}
