using BordadoLab.Core;

internal static class HoopTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Bastidor: mesma arte na origem e deslocada", Translation),
        ("Bastidor: bordas inclusivas, negativos e excesso de um décimo", Boundary),
        ("Bastidor: origem externa antes do primeiro registro", Origin),
        ("Bastidor: somente a fixação ultrapassa o limite", Fixing),
        ("Bastidor: primeiro salto intermediário fora da área", Jump),
        ("Bastidor: medidas ausentes, parciais e separadores decimais", Input),
        ("Bastidor: percurso quantizado prevalece sobre cabeçalho", Quantized)
    };

    private static void Check(bool ok,string message){
        if(!ok)throw new Exception(message);
    }

    private static byte[] Line(double x,double y,double endX,double endY) =>
        DstExport.Encode(new[]{new TatamiRun(new[]{new Pt(x,y),new Pt(endX,endY)})});

    private static void Translation(){
        static HoopCheck Square(int offset){
            var d=new Drawing(new[]{new Contour("test",new Pt[]{
                new(offset,offset),new(offset+10,offset),new(offset+10,offset+10),new(offset,offset+10)},true)});
            Check(DrawingBounds.From(d).Width==10,"largura da arte");
            return HoopCheck.Read(DstExport.Encode(FillPlanner.Tatami(d,1,3)));
        }
        var area=HoopArea.Parse("10","10","0","0");
        var original=Square(0);
        var moved=Square(500);
        Check(original.Evaluate(area).State==HoopState.Inside,"arte na origem");
        Check(moved.Evaluate(area).State==HoopState.Outside,"percurso deslocado");
        Check(moved.Document.MinX==0 && moved.Document.MaxX==5100,"origem ou extremo perdido");
        Check(moved.FirstStitch.X==5000 && moved.FirstStitch.Y==5005,"posição inicial");
        Check(moved.Document.Events[^1].X==5000 && moved.Document.Events[^1].Y==5095,"posição final");
    }

    private static void Boundary(){
        var area=HoopArea.Parse("10","8","6","3");
        var exact=HoopCheck.Read(Line(-6,-3,4,5));
        Check(exact.Evaluate(area).State==HoopState.Inside,"limite inclusivo");
        var beyond=HoopCheck.Read(Line(-6,-3,4.1,5)).Evaluate(area);
        Check(beyond.FirstOutside is { Number:3, Kind:DstEventKind.Stitch, X:4.1m, Y:5m },"excesso positivo");
        Check(HoopCheck.Read(Line(-6.1,-3,4,5)).Evaluate(area).FirstOutside is
            { Number:1, Kind:DstEventKind.Jump, X:-6.1m },"excesso negativo");
    }

    private static void Origin(){
        var path=HoopCheck.Read(Line(1,1,2,2));
        Check(path.Evaluate(HoopArea.Parse("10","10","-1","0")).FirstOutside is
            { Number:0, Kind:null, X:0m, Y:0m },"origem não conferida");
    }

    private static void Fixing(){
        var bytes=DecorationTests.Fixture();
        var copy=bytes.ToArray();
        var path=HoopCheck.Read(bytes);
        Check(path.Evaluate(HoopArea.Parse("5,3","2.3","0","0")).State==HoopState.Inside,"fixações exatas");
        var result=path.Evaluate(HoopArea.Parse("5,2","2.3","0","0"));
        Check(result.FirstOutside is { Number:12, Kind:DstEventKind.Stitch, X:5.3m, Y:1.2m },"fixação de saída");
        Check(path.Document.Events.Where(e=>e.Kind==DstEventKind.ModeJump).All(e=>e.X<=52),"centro excedeu");
        Check(copy.SequenceEqual(bytes),"arquivo transformado");
    }

    private static void Jump(){
        var path=HoopCheck.Read(Line(30,0,31,0));
        var result=path.Evaluate(HoopArea.Parse("15","5","0","0"));
        Check(result.FirstOutside is { Number:2, Kind:DstEventKind.Jump, X:20m },"salto intermediário");
    }

    private static void Input(){
        var path=HoopCheck.Read(Line(0,0,2,1));
        Check(path.Evaluate(HoopArea.Parse("",""," ","")).State==HoopState.Unknown,"limites presumidos");
        var area=HoopArea.Parse("10,25","7.50","+0,25","3")!;
        Check(area.MinX==-.25m && area.MaxX==10m && area.MinY==-3m && area.MaxY==4.5m,"referência incorreta");
        foreach(string value in new[]{"","0","-1","NaN","1e3","2,2.5","1.234","0,001","+"}){
            try{HoopArea.Parse(value,"5","1","1");}
            catch(FormatException){continue;}
            throw new Exception("largura inválida aceita "+value);
        }
    }

    private static void Quantized(){
        byte[] data=Line(0,0,4.05,1);
        int at=System.Text.Encoding.ASCII.GetString(data,0,512).IndexOf("+X:",StringComparison.Ordinal);
        data[at+7]=(byte)'0';
        var path=HoopCheck.Read(data);
        Check(path.Document.BoundsMatch==false,"cabeçalho divergente esperado");
        var result=path.Evaluate(HoopArea.Parse("4","2","0","0"));
        Check(result.FirstOutside is { X:4.1m },"arredondamento ou confiança no cabeçalho");
    }
}
