using System.IO.Compression;
using BordadoLab.Core;
using BordadoLab.Tests;

internal static class CdrImportTests
{
    internal static (string Name,Action Run)[] Cases => new (string,Action)[] {
        ("CDR: quadrado em mm, fechado e preenchível",Square),
        ("CDR: Bézier respeita 0,01 mm e a posição do objeto",Bezier),
        ("CDR: trajeto composto mantém a abertura e o contorno aberto",Compound),
        ("CDR: B-spline sem cantos é suave e periódica",SmoothSpline),
        ("CDR: B-spline com cantos passa pelos cantos e mantém lados retos",CornerSpline),
        ("CDR: medidas diferentes das gravadas são recusadas",WrongBounds),
        ("CDR: página com mais desenho do que o lido é recusada",MissingObject),
        ("CDR: objetos que não são curvas são recusados com orientação",Unsupported),
        ("CDR: grupo, camada especial e outras páginas não são ignorados",HiddenContent),
        ("CDR: arquivo antigo, corrompido ou truncado é recusado",Broken),
        ("CDR: cancelamento interrompe a leitura",Cancelled)
    };
    private const byte Move=0x0C,Curve=0xA4,Control=0xC0,CurveEnd=0x88;
    private static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    private static Drawing Read(byte[] data)=>CdrImporter.Read(new MemoryStream(data));
    private static void Refused(byte[] data,string expected){
        try{Read(data);}catch(FormatException ex){Check(ex.Message.Contains(expected,StringComparison.OrdinalIgnoreCase),"motivo: "+ex.Message);return;}
        throw new Exception("arquivo aceito: "+expected);
    }
    private static (double W,double H) Size(Drawing d){var b=DrawingBounds.From(d);return (b.Width,b.Height);}

    private static void Square(){
        var d=Read(new SyntheticCdr().Square(10,-5,20).Build());
        Check(d.ClosedCount==1&&d.OpenCount==0&&d.Contours[0].Points.Count==4,"contorno");
        Check(d.Contours[0].Points.Contains(new Pt(10,-5))&&d.Contours[0].Points.Contains(new Pt(30,15)),"coordenadas");
        var plan=MaterialPlan.Create(d,new MaterialOptions(true,false,false,.4,3,3,2,.4));
        Check(plan.Runs!.Count>40&&DstExport.Encode(plan.Runs).Length>512,"conversão para DST");
    }
    private static void Bezier(){
        // Círculo de raio 10 mm em quatro curvas, ampliado 2× e deslocado para (100; 50) mm.
        const int r=100000,k=55228;
        var p=new[]{(r,0),(r,k),(k,r),(0,r),(-k,r),(-r,k),(-r,0),(-r,-k),(-k,-r),(0,-r),(k,-r),(r,-k),(r,0)};
        var t=new byte[]{Move,Control,Control,Curve,Control,Control,Curve,Control,Control,Curve,Control,Control,CurveEnd};
        var d=Read(new SyntheticCdr().Curve(p,t,(80,70,120,30),new[]{2.0,0,1_000_000,0,2.0,500_000}).Build());
        var c=d.Contours.Single();var center=new Pt(100,50);
        Check(c.Closed&&c.Points.All(q=>Math.Abs(q.Distance(center)-20)<.02),"raio");
        for(int i=0;i<c.Points.Count;i++)
            Check(((c.Points[i]+c.Points[(i+1)%c.Points.Count])*.5).Distance(center)>20-.021,"corda fora da tolerância");
    }
    private static void Compound(){
        int U(double mm)=>(int)(mm*10000);
        (int,int)[] Box(double a,double b)=>new[]{(U(a),U(a)),(U(b),U(a)),(U(b),U(b)),(U(a),U(b)),(U(a),U(a))};
        var types=new byte[]{0x0C,0x44,0x44,0x44,0x48};
        var line=new[]{(U(12),U(0)),(U(15),U(4))};
        var d=Read(new SyntheticCdr().Curve(Box(0,10).Concat(Box(3,7)).Concat(line).ToArray(),
            types.Concat(types).Concat(new byte[]{0x04,0x44}).ToArray(),(0,10,15,0)).Build());
        Check(d.ClosedCount==2&&d.OpenCount==1,"subtrajetos");
        var plan=MaterialPlan.Create(d,new MaterialOptions(true,false,false,.4,3,3,2,.4));
        Check(plan.Runs!.All(r=>!(r.Points[0].X<5&&r.Points[^1].X>5&&r.Points[0].Y is >3 and <7)),"abertura preenchida");
    }
    private static void SmoothSpline(){
        // Quatro pontos de controle em quadrado de lado 12: a curva passa em (P0+4P1+P2)/6.
        int s=120000;var p=new[]{(0,0),(s,0),(s,s),(0,s)};
        var d=Read(new SyntheticCdr().BSpline(p,new uint[4],(0.5,11.5,11.5,0.5)).Build());
        var c=d.Contours.Single();
        Check(c.Closed&&c.Points.Any(q=>q.Distance(new Pt(10,2))<1e-6)&&c.Points.Any(q=>q.Distance(new Pt(2,10))<1e-6),"nós da curva");
        Check(Math.Abs(Size(d).W-11)<.02&&Math.Abs(Size(d).H-11)<.02,"tamanho");
    }
    private static void CornerSpline(){
        // Fatia: base reta entre dois cantos e topo curvo, começando num ponto que não é canto.
        int U(double mm)=>(int)(mm*10000);
        var p=new[]{(U(10),U(12)),(U(0),U(0)),(U(10),U(0)),(U(20),U(0))};
        // Topo: B-spline de (20;0) a (0;0) com um único controle em (10;12); altura máxima 8 mm.
        var d=Read(new SyntheticCdr().BSpline(p,new uint[]{0,1,0,1},(0,8,20,0)).Build());
        var c=d.Contours.Single();
        Check(c.Points.Any(q=>q.Distance(new Pt(0,0))<1e-6)&&c.Points.Any(q=>q.Distance(new Pt(20,0))<1e-6),"cantos perdidos");
        Check(c.Points.Where(q=>q.Y<1e-6).All(q=>q.X is >=-1e-6 and <=20.000001)&&c.Points.Min(q=>q.Y)>=-1e-6,"base deformada");
        Check(Math.Abs(c.Points.Max(q=>q.Y)-8)<.01&&Math.Abs(Size(d).W-20)<1e-6,"altura do topo");
    }
    private static void WrongBounds(){
        var p=new[]{(0,0),(100000,0),(100000,100000),(0,100000),(0,0)};var t=new byte[]{0x0C,0x44,0x44,0x44,0x48};
        Refused(new SyntheticCdr().Curve(p,t,(0,10,10.05,0)).Build(),"medidas");
        Refused(new SyntheticCdr().Square(0,0,5).Curve(p,t,(0,16.5,10,0)).Build(),"DXF");
        Refused(new SyntheticCdr().Curve(p,t,(0,10,10,0),new[]{double.NaN,0,0,0,1,0}).Build(),"DXF");
    }
    private static void MissingObject()=>
        Refused(new SyntheticCdr{PageExcess=3}.Square(0,0,5).Build(),"não foi lida por inteiro");
    private static void Unsupported(){
        foreach(var (type,name) in new[]{(1u,"retângulo"),(2u,"elipse"),(4u,"texto"),(5u,"imagem"),(6u,"texto"),(20u,"polígono"),(77u,"tipo 77")})
            Refused(new SyntheticCdr().Square(0,0,5).Other(type).Build(),name);
        Refused(new SyntheticCdr().Other(1).Build(),"Ctrl+Q");
        Refused(new SyntheticCdr().BSpline(new[]{(0,0),(9,0),(9,9)},new uint[3],(0,1,1,0),closed:0).Build(),"DXF");
        Refused(new SyntheticCdr().Build(),"não há curvas");
    }
    private static void HiddenContent(){
        Refused(new SyntheticCdr{WrapperList="grp "}.Square(0,0,5).Build(),"Ctrl+U");
        Refused(new SyntheticCdr{WrapperList="xyz "}.Square(0,0,5).Build(),"DXF");
        Refused(new SyntheticCdr{LayerFlags=0x98000008}.Square(0,0,5).Build(),"camada");
        Refused(new SyntheticCdr{DrawingPages=2}.Square(0,0,5).Build(),"página");
        Refused(new SyntheticCdr{ObjectsOnMasterPage=true}.Square(0,0,5).Build(),"página");
    }
    private static void Broken(){
        var cdr=new SyntheticCdr().Square(0,0,5);var good=cdr.Build();var root=cdr.Root();
        Refused("RIFF0000CDR9vrsn"u8.ToArray(),"versão antiga");
        Refused("nada parecido"u8.ToArray(),"CDR");
        Refused(Array.Empty<byte>(),"CDR");
        Refused(good[..(good.Length/2)],"corrompido");
        using(var empty=new MemoryStream()){
            using(new ZipArchive(empty,ZipArchiveMode.Create,true)){}
            Refused(empty.ToArray(),"CDR");
        }
        // Qualquer corte ou byte trocado: recusar ou ler, mas nunca outro tipo de erro nem laço.
        for(int cut=0;cut<root.Length;cut+=3)Tolerates(cdr.Build(root[..cut]));
        for(int i=0;i<root.Length;i++){var bad=(byte[])root.Clone();bad[i]^=0xFF;Tolerates(cdr.Build(bad));}
        static void Tolerates(byte[] data){try{Read(data);}catch(FormatException){}}
    }
    private static void Cancelled(){
        using var source=new CancellationTokenSource();source.Cancel();
        try{CdrImporter.Read(new MemoryStream(new SyntheticCdr().Square(0,0,5).Build()),source.Token);}
        catch(OperationCanceledException){return;}
        throw new Exception("cancelamento ignorado");
    }
}
