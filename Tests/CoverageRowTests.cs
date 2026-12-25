using BordadoLab.Core;

internal static class CoverageRowTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Cobertura: linha que tangencia o anel interno não impede a classificação", TangentRow),
        ("Cobertura: linha sobre a borda de um buraco segue a paridade do Tatami", EdgeRow),
        ("Cobertura: moldura do exemplo classificada em todos os espaçamentos", Sample)
    };
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Contour Ring(double radius,int points)=>new("synthetic",Enumerable.Range(0,points)
        .Select(i=>new Pt(radius*Math.Cos(2*Math.PI*i/points),radius*Math.Sin(2*Math.PI*i/points))).ToArray(),true);
    private static Contour Rect(double x,double y,double w,double h)=>new("synthetic",
        new Pt[]{new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)},true);
    private static void Classified(Drawing drawing,double spacing,string name){
        var plan=MaterialPlan.Create(drawing,new(true,false,false,spacing,3,3,2,.4));
        var report=CoverageAnalyzer.Analyze(drawing,plan);
        Check(report.Contours[0] is { Role:CoverageRole.Fillable, Missing:FillMaterial.None }&&
            report.Contours[1].Role==CoverageRole.Hole&&!report.HasWarnings,name+": anel válido sem classificação");
        Check(report.Contours[0].ThreadPositions==plan.Runs!.Sum(run=>run.Points.Count),name+": contagem de posições");
    }
    private static void TangentRow()=>Classified(new(new[]{Ring(30,72),Ring(15,72)}),.4,"72 pontos");
    private static void EdgeRow(){
        // Linhas em y = 0,5, 1,5... passam exatamente pelas bordas inferior e superior do buraco.
        var art=new Drawing(new[]{Rect(0,0,20,20),Rect(6,4.5,8,10)});
        var rows=FillPlanner.Tatami(art,1,3).Select(run=>run.Points[0].Y).ToArray();
        Check(rows.Contains(4.5)&&rows.Contains(14.5),"o caso precisa passar pelas bordas");
        Classified(art,1,"bordas");
    }
    private static void Sample(){
        // Mesmos contornos de samples/example.plt.
        var art=new Drawing(new[]{Rect(0,0,60,40),Rect(15,10,30,20)});
        foreach(double spacing in new[]{.3,.4,.5,.6,.7,.8,.9,1,1.2,1.5,2})Classified(art,spacing,$"espaçamento {spacing}");
    }
}
