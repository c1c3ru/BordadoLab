using BordadoLab.Core;

internal static class DstResolutionTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Resolução DST: 0,05 mm sobrepõe trajetos e mantém CSV", Dense),
        ("Resolução DST: 0,1 mm preserva dez linhas quantizadas", Normal),
        ("Resolução DST: sobreposição parcial com sinais negativos", NegativeOverlap),
        ("Resolução DST: sobreposição de segmentos diagonais distintos", DiagonalOverlap),
        ("Resolução DST: extremos em contato e reversão do próprio trajeto", Contacts),
        ("Resolução DST: colapso e deslocamentos 12,1/12,2 mm", Displacement),
        ("Resolução DST: peça 25 mm com reserva é recusada com medida", LargeDecoration),
        ("Resolução DST: impede sobreposição também no plano misto", Mixed)
    };
    private static TatamiRun Run(params Pt[] pts)=>new(pts);
    private static Drawing Rect(double width,double height)=>new(new[]{new Contour("synthetic",
        new Pt[]{new(0,0),new(width,0),new(width,height),new(0,height)},true)});
    private static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    private static void Reject(Action action,string expected)
    {
        try { action(); }
        catch(ArgumentException ex) {
            Check(ex.Message.Contains(expected,StringComparison.OrdinalIgnoreCase),"mensagem não explica: "+ex.Message);
            return;
        }
        catch(InvalidOperationException ex) {
            Check(ex.Message.Contains(expected,StringComparison.OrdinalIgnoreCase),"mensagem não explica: "+ex.Message);
            return;
        }
        throw new Exception("DST incompatível aceito");
    }
    private static DstDocument Read(byte[] data)=>DstReader.Read(new MemoryStream(data));
    private static void Dense(){
        var plan=MaterialPlan.Create(Rect(10,1),new(true,false,false,.05,2,2,2,.4));
        Check(plan.Runs!.Count==20,"vinte linhas no plano geométrico");
        Reject(()=>DstExport.Encode(plan.Runs),"sobreposição");
        using var csv=new StringWriter();plan.WriteCsv(csv);
        Check(csv.ToString().Contains("tatami"),"CSV não disponível");
    }
    private static void Normal(){
        var plan=FillPlanner.Tatami(Rect(10,1),.1,2);
        var doc=Read(DstExport.Encode(plan));
        var stitches=doc.Events.Where(e=>e.Kind==DstEventKind.Stitch).ToArray();
        Check(stitches.Select(e=>e.Y).Distinct().Count()==10,"linhas fundidas");
        var expected=Enumerable.Range(1,10).SelectMany(y=>Enumerable.Range(0,6)
            .Select(x=>(X:y%2==1?x*20:(5-x)*20,Y:y))).ToArray();
        Check(stitches.Select(e=>(e.X,e.Y)).SequenceEqual(expected),"coordenadas quantizadas ou ordem");
        Check(stitches.Length==60 && doc.BoundsMatch==true && doc.EndMatches==true,"contagem ou limites");
    }
    private static void NegativeOverlap()=>Reject(()=>DstExport.Encode(new[]{
        Run(new(-4,-1.01),new(-1,-1.01)),Run(new(-2,-.99),new(0,-.99))}),"sobreposição");
    private static void DiagonalOverlap()=>Reject(()=>DstExport.Encode(new[]{
        Run(new(0,0),new(2,2)),Run(new(1,1),new(3,3))}),"sobreposição");
    private static void Contacts(){
        var bytes=DstExport.Encode(new[]{Run(new(0,0),new(1,0),new(0,0)),Run(new(1,0),new(2,0))});
        Check(Read(bytes).Events.Count(e=>e.Kind==DstEventKind.Stitch)==5,"contato/reversão alterados");
    }
    private static void Displacement(){
        Reject(()=>DstExport.Encode(new[]{Run(new(0,0),new(.01,.01))}),"0,1 mm");
        var valid=Read(DstExport.Encode(new[]{Run(new(0,0),new(12.1,0))}));
        Check(valid.Events.Any(e=>e.Dx==121),"12,1 mm rejeitado");
        Reject(()=>DstExport.Encode(new[]{Run(new(0,0),new(12.2,0))}),"12,1 mm");
    }
    private static void LargeDecoration(){
        var plan=MaterialPlan.Create(Rect(32,32),new(false,true,false,.5,2,25,2,.6,true));
        Reject(()=>DstExport.EncodeDecorations(plan,new(1,AnchorSide.North),null),"12,1 mm");
        using var csv=new StringWriter();plan.WriteCsv(csv);Check(csv.ToString().Contains("lantejoula"),"CSV não disponível");
    }
    private static void Mixed(){
        var plan=MaterialPlan.Create(Rect(10,3),new(true,true,true,.05,2,2,2,.4,true));
        Check(plan.CanExportDecorations,"plano geométrico misto não disponível");
        Reject(()=>DstExport.EncodeDecorations(plan,new(1,AnchorSide.North),new(2,AnchorSide.West)),"sobreposição");
    }
}
