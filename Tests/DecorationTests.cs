using BordadoLab.Core;

internal static class DecorationTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Adornos: dois centros, dois códigos e fixação", Pair),
        ("Adornos: todos os códigos e quatro direções", Codes),
        ("Adornos: Tatami preservado antes dos dois materiais", WithThread),
        ("Adornos: rejeitar perfil ambíguo e malha sem reserva", Invalid),
        ("Adornos: respeitar limites de deslocamento e registros", Limits)
    };

    // 7 x 3 mm, Ø 2 + reserva de 0,4 mm e folga de 0,6 mm.
    private static MaterialPlan Plan(bool thread=false,bool sequins=true,bool beads=true,
        bool reserve=true,double diameter=2,int width=7,int height=3){
        var d=new Drawing(new[]{new Contour("synthetic",new Pt[]{
            new(0,0),new(width,0),new(width,height),new(0,height)},true)});
        return MaterialPlan.Create(d,new(thread,sequins,beads,.5,2,diameter,diameter,.6,reserve));
    }
    private static readonly DecorationSetting A=new(1,AnchorSide.North);
    private static readonly DecorationSetting B=new(2,AnchorSide.West);
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static void Reject(Action action){
        try{action();}
        catch(ArgumentException){return;}
        catch(InvalidOperationException){return;}
        throw new Exception("Exportação inválida aceita.");
    }
    internal static byte[] Fixture()=>DstExport.EncodeDecorations(Plan(),A,B);
    private static DstDocument Read(byte[] data)=>DstReader.Read(new MemoryStream(data));
    private static void Pair(){
        var doc=Read(Fixture());
        Check(!doc.CountDiffers && doc.EndMatches==true && doc.BoundsMatch==true,"cabeçalho");
        var special=doc.Events.Where(e=>e.Kind==DstEventKind.ModeJump).Select(e=>(e.X,e.Y)).ToArray();
        Check(special.SequenceEqual(new[]{(12,12),(42,12),(42,12)}),"centros ou códigos");
        var stitches=doc.Events.Where(e=>e.Kind==DstEventKind.Stitch).Select(e=>(e.X,e.Y));
        Check(stitches.SequenceEqual(new[]{(12,23),(12,1),(31,12),(53,12)}),"fixação");
        Check(doc.Events.Count(e=>e.Kind==DstEventKind.ModeToggle)==4 && !doc.Events[^1].SpecialMode,"modo");
        Check(Fixture().SequenceEqual(Fixture()),"resultado instável");
    }
    private static void Codes(){
        foreach(var side in Enum.GetValues<AnchorSide>())
        for(int code=1;code<=15;code++){
            var setting=new DecorationSetting(code,side);
            bool sequin=code%2==0;
            var plan=Plan(sequins:sequin,beads:!sequin,width:3);
            var doc=Read(DstExport.EncodeDecorations(plan,sequin?setting:null,sequin?null:setting));
            Check(doc.Events.Count(e=>e.Kind==DstEventKind.ModeJump)==code,"número de saltos");
            Check(doc.Events.Count(e=>e.Kind==DstEventKind.ModeJump&&(e.Dx!=0||e.Dy!=0))==1,"centro duplicado");
            var first=doc.Events.First(e=>e.Kind==DstEventKind.Stitch);
            var expected=side switch {
                AnchorSide.North=>(12,23), AnchorSide.South=>(12,1),
                AnchorSide.West=>(1,12), AnchorSide.East=>(23,12),
                _=>throw new Exception("orientação")
            };
            Check((first.X,first.Y)==expected,"orientação incorreta");
            Check(doc.Events.All(e=>e.X>=0&&e.X<=30&&e.Y>=0&&e.Y<=30),"fixação fora da área");
        }
    }
    private static void WithThread(){
        var plan=Plan(thread:true,width:35);
        var original=DstExport.Encode(plan.Runs!);
        var data=DstExport.EncodeDecorations(plan,A,B);
        Check(data.Skip(512).Take(original.Length-515).SequenceEqual(original.Skip(512).SkipLast(3)),"Tatami alterado");
        var doc=Read(data);
        Check(doc.Events.Count(e=>e.Kind==DstEventKind.ModeToggle)==
            2*(plan.Sequins!.Centers.Count+plan.Beads!.Centers.Count),"centros omitidos");
        Check(doc.Events.All(e=>Math.Abs(e.Dx)<=121 && Math.Abs(e.Dy)<=121),"salto longo");
    }
    private static void Invalid(){
        Reject(()=>DstExport.EncodeDecorations(Plan(),null,B));
        Reject(()=>DstExport.EncodeDecorations(Plan(),A,null));
        Reject(()=>DstExport.EncodeDecorations(Plan(),A,A));
        Reject(()=>DstExport.EncodeDecorations(Plan(),A,new(16,AnchorSide.South)));
        Reject(()=>DstExport.EncodeDecorations(Plan(),A,new(0,AnchorSide.East)));
        Reject(()=>DstExport.EncodeDecorations(Plan(),new(1,(AnchorSide)99),B));
        Reject(()=>DstExport.EncodeDecorations(Plan(reserve:false),A,B));
        Reject(()=>DstExport.EncodeDecorations(Plan(beads:false),A,B));
        Reject(()=>DstExport.EncodeDecorations(Plan(true,false,false),null,null));
    }
    private static void Limits(){
        var large=Plan(beads:false,diameter:25,width:32,height:32);
        Reject(()=>DstExport.EncodeDecorations(large,A,null));
        var many=Plan(beads:false,width:600,height:600);
        Reject(()=>DstExport.EncodeDecorations(many,new(15,AnchorSide.North),null));
    }
}
