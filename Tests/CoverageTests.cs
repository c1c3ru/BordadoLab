using BordadoLab.Core;

internal static class CoverageTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Cobertura: região pequena sem lantejoulas é localizada", SmallRegion),
        ("Cobertura: moldura, buraco e ilha têm papéis distintos", HoleAndIsland),
        ("Cobertura: coincidência, toque e cruzamento não ganham classificação inventada", Ambiguous),
        ("Cobertura: por material, adornos alternados podem omitir uma região", Mixed),
        ("Cobertura: artes DXF e PLT com caminhos abertos preservados", Imported),
        ("Cobertura: orçamento excedido não presume cobertura completa", Budget)
    };
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Rect(double x,double y,double w,double h)=>new("synthetic",
        new Pt[]{new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)},true);
    private static Drawing Art(params Contour[] rings)=>new(rings);
    private static MaterialPlan Plan(Drawing d,bool thread=true,bool seq=true,bool beads=false,double diameter=3,double gap=.4)=>
        MaterialPlan.Create(d,new(thread,seq,beads,1,3,diameter,diameter,gap));
    private static void SmallRegion(){
        var d=Art(Rect(0,0,10,10),Rect(20,0,2,2));
        var p=Plan(d);
        using var before=new StringWriter();p.WriteCsv(before);
        var r=CoverageAnalyzer.Analyze(d,p);
        Check(r.Contours[0] is { Role:CoverageRole.Fillable, ThreadPositions:>0, SequinPositions:>0, Missing:FillMaterial.None },"região grande");
        Check(r.Contours[1] is { Role:CoverageRole.Fillable, ThreadPositions:>0, SequinPositions:0, Missing:FillMaterial.Sequins }&&r.HasWarnings,"região pequena");
        using var after=new StringWriter();p.WriteCsv(after);
        Check(before.ToString()==after.ToString()&&d.Contours.Count==2,"plano ou arte alterados");
    }
    private static void HoleAndIsland(){
        var d=Art(Rect(0,0,20,20),Rect(4,4,12,12),Rect(8,8,4,4));
        var p=Plan(d,diameter:1);
        var r=CoverageAnalyzer.Analyze(d,p);
        Check(r.Contours[0] is { Role:CoverageRole.Fillable, ThreadPositions:>0, SequinPositions:>0 },"moldura não preenchida");
        Check(r.Contours[1] is { Role:CoverageRole.Hole, Missing:FillMaterial.None },"buraco não é omissão");
        Check(r.Contours[2] is { Role:CoverageRole.Fillable, ThreadPositions:>0, SequinPositions:>0 }&&!r.HasWarnings,"ilha não reconhecida");
        Check(r.Contours.Sum(c=>c.ThreadPositions)==p.Runs!.Sum(run=>run.Points.Count),"contagem de posições de linha");
        Check(r.Contours.Sum(c=>c.SequinPositions)==p.Sequins!.Centers.Count,"contagem de centros");
    }
    private static void Ambiguous(){
        foreach(var pair in new[]{new[]{Rect(0,0,5,5),Rect(0,0,5,5)},
                                   new[]{Rect(0,0,5,5),Rect(5,0,5,5)},
                                   new[]{Rect(0,0,5,5),Rect(3,2,5,5)}}){
            var d=Art(pair[0],pair[1],Rect(30,0,10,10));
            var r=CoverageAnalyzer.Analyze(d,Plan(d,seq:false));
            Check(r.Contours.Take(2).All(c=>c.Role==CoverageRole.Ambiguous)&&r.HasWarnings,"relação ambígua");
            Check(r.Contours[2] is { Role:CoverageRole.Fillable, ThreadPositions:>0 },"região disjunta verificável");
        }
    }
    private static void Mixed(){
        var d=Art(Rect(0,0,10,10),Rect(20,0,3,3));
        var r=CoverageAnalyzer.Analyze(d,Plan(d,false,true,true,2,.6));
        Check(r.Contours[0] is { Role:CoverageRole.Fillable, SequinPositions:>0, BeadPositions:>0 },"materiais na região grande");
        var small=r.Contours[1];
        Check(small.SequinPositions+small.BeadPositions==1&&(small.Missing==FillMaterial.Sequins||small.Missing==FillMaterial.Beads),"uma peça não garante ambos os materiais");
    }
    private static void Imported(){
        const string dxf="0\nSECTION\n2\nHEADER\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n0\nLWPOLYLINE\n90\n4\n70\n1\n10\n0\n20\n0\n10\n10\n20\n0\n10\n10\n20\n10\n10\n0\n20\n10\n0\nLINE\n10\n20\n20\n0\n11\n22\n21\n2\n0\nENDSEC\n0\nEOF\n";
        const string plt="IN;SP1;PU0,0;PD400,0,400,400,0,400,0,0;PU800,0;PD880,80;PU;SP0;";
        foreach(var d in new[]{new DxfImporter().Read(new StringReader(dxf)),new PltImporter().Read(new StringReader(plt))}){
            var r=CoverageAnalyzer.Analyze(d,Plan(d));
            Check(r.Contours[0].Role==CoverageRole.Fillable&&r.Contours[1].Role==CoverageRole.OpenExcluded&&r.HasWarnings,"caminho aberto omitido sem aviso");
            Check(!d.Contours[1].Closed&&d.Contours[1].Points.Count==2,"caminho aberto não modificado");
        }
    }
    private static void Budget(){
        var d=Art(Rect(0,0,10,10),new Contour("line",new Pt[]{new(12,0),new(14,0)},false));
        var r=CoverageAnalyzer.Analyze(d,Plan(d),workLimit:1);
        Check(r.BudgetExceeded&&r.HasWarnings&&r.Contours[0].Role==CoverageRole.Unresolved&&r.Contours[1].Role==CoverageRole.OpenExcluded,"orçamento presumiu cobertura");
    }
}
