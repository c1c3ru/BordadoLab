using System.IO.Compression;
using System.Text;

namespace BordadoLab.Tests;

/// <summary>Monta um CDR mínimo (ZIP com RIFF) só com formas sintéticas, para testes.</summary>
internal sealed class SyntheticCdr
{
    public const uint NormalLayer=0x98000000;
    private const uint Inline=0xFFFFFFFF;
    private readonly MemoryStream page=new();
    private readonly List<byte[]> objects=new();
    public uint LayerFlags {get;set;}=NormalLayer;
    public int DrawingPages {get;set;}=1;
    public bool ObjectsOnMasterPage {get;set;}
    public string? WrapperList {get;set;}
    /// <summary>Aumenta a medida da página, como se um objeto não tivesse sido lido (mm).</summary>
    public double PageExcess {get;set;}
    private double minX=double.MaxValue,minY=double.MaxValue,maxX=double.MinValue,maxY=double.MinValue;

    /// <summary>Curva (tipo 3): pontos em unidades de 0,1 µm e um byte de tipo por ponto.</summary>
    public SyntheticCdr Curve((int X,int Y)[] points,byte[] types,(double MinX,double MaxY,double MaxX,double MinY) box,double[]? matrix=null)
    {
        var data=new MemoryStream();var w=new BinaryWriter(data);
        w.Write(points.Length);foreach(var p in points){w.Write(p.X);w.Write(p.Y);}w.Write(types);
        return Add(3,new[]{(0x1Eu,data.ToArray())},null,box,matrix);
    }
    /// <summary>B-spline cúbica uniforme (tipo 38): o marcador 1 indica canto.</summary>
    public SyntheticCdr BSpline((int X,int Y)[] points,uint[] corners,(double MinX,double MaxY,double MaxX,double MinY) box,double[]? matrix=null,uint closed=1)
    {
        var data=new MemoryStream();var w=new BinaryWriter(data);
        w.Write((ushort)points.Length);w.Write(closed);
        foreach(var p in points){w.Write(p.X);w.Write(p.Y);}foreach(uint c in corners)w.Write(c);
        return Add(38,Array.Empty<(uint,byte[])>(),data.ToArray(),box,matrix);
    }
    public SyntheticCdr Other(uint type)=>Add(type,Array.Empty<(uint,byte[])>(),null,(0,1,1,0),null);

    /// <summary>Quadrado de cantos retos, com o lado e a origem em mm.</summary>
    public SyntheticCdr Square(double x,double y,double side)
    {
        int U(double mm)=>(int)Math.Round(mm*10000);
        var p=new[]{(U(x),U(y)),(U(x+side),U(y)),(U(x+side),U(y+side)),(U(x),U(y+side)),(U(x),U(y))};
        return Curve(p,new byte[]{0x0C,0x44,0x44,0x44,0x48},(x,y+side,x+side,y));
    }

    private SyntheticCdr Add(uint type,(uint Id,byte[] Data)[] arguments,byte[]? spline,(double MinX,double MaxY,double MaxX,double MinY) box,double[]? matrix)
    {
        var args=arguments.Append((Id:0x64u,Data:new byte[4])).ToArray();
        var loda=new MemoryStream();var w=new BinaryWriter(loda);
        int start=20,types=start+4*args.Length,offset=types+4*args.Length;
        w.Write(offset+args.Sum(a=>a.Data.Length));w.Write(args.Length);w.Write(start);w.Write(types);w.Write(type);
        foreach(var a in args){w.Write(offset);offset+=a.Data.Length;}
        foreach(var a in args.Reverse())w.Write(a.Id);   // A lista de tipos é gravada na ordem inversa.
        foreach(var a in args)w.Write(a.Data);
        var m=matrix??new double[]{1,0,0,0,1,0};
        var transform=new MemoryStream();w=new BinaryWriter(transform);
        foreach(int v in new[]{96,1,16,0xFFFF,24,96,1740,56})w.Write(v);
        w.Write(8L);foreach(double v in m)w.Write(v);w.Write(0L);
        minX=Math.Min(minX,box.MinX);minY=Math.Min(minY,box.MinY);maxX=Math.Max(maxX,box.MaxX);maxY=Math.Max(maxY,box.MaxY);
        var children=new List<byte[]>{Chunk("flgs",Inline,4,0x08000200),Stored("bbox",Bounds(box.MinX,box.MaxY,box.MaxX,box.MinY)),
            List("lgob",Stored("loda",loda.ToArray()),List("trfl",Stored("trfd",transform.ToArray())))};
        if(spline!=null)children.Add(List("npps",Stored("ppdt",spline)));
        objects.Add(List("obj ",children.ToArray()));
        return this;
    }
    private static byte[] Bounds(params double[] mm)
    {
        var s=new MemoryStream();var w=new BinaryWriter(s);
        foreach(double v in mm)w.Write((int)Math.Round(v*10000));
        return s.ToArray();
    }
    private byte[] Stored(string id,byte[] data)
    {
        uint offset=(uint)page.Length;page.Write(data);return Chunk(id,1,(uint)data.Length,offset);
    }
    private static byte[] Chunk(string id,uint file,uint length,uint offset)
    {
        var s=new MemoryStream();var w=new BinaryWriter(s);
        w.Write(Encoding.ASCII.GetBytes(id));w.Write(16);w.Write(file);w.Write(length);w.Write(offset);w.Write(0);
        return s.ToArray();
    }
    private static byte[] List(string id,params byte[][] children)=>Container("LIST",id,children);
    private static byte[] Container(string kind,string id,byte[][] children)
    {
        var s=new MemoryStream();var w=new BinaryWriter(s);
        w.Write(Encoding.ASCII.GetBytes(kind));w.Write(4+children.Sum(c=>c.Length));w.Write(Encoding.ASCII.GetBytes(id));
        foreach(var c in children)w.Write(c);
        return s.ToArray();
    }
    public byte[] Root()
    {
        byte[] Layer(IEnumerable<byte[]> content)=>List("layr",new[]{Chunk("flgs",Inline,4,LayerFlags)}.Concat(content).ToArray());
        var art=WrapperList==null?objects.ToArray():new[]{List(WrapperList,objects.ToArray())};
        var size=objects.Count==0?Chunk("bbox",Inline,4,0):Stored("bbox",Bounds(minX,maxY,maxX+PageExcess,minY));
        byte[] Page(IEnumerable<byte[]> content,uint file)=>List("page",Chunk("spid",file,0,0),size,List("gobj",Layer(content)));
        var pages=new List<byte[]>{Page(ObjectsOnMasterPage?art:Array.Empty<byte[]>(),0)};
        for(int i=0;i<DrawingPages;i++)pages.Add(Page(ObjectsOnMasterPage?Array.Empty<byte[]>():art,1));
        return Container("RIFF","CDRP",new[]{Chunk("vrsn",Inline,2,2400)}.Concat(pages).ToArray());
    }
    public byte[] Build(byte[]? root=null)
    {
        root??=Root();
        var output=new MemoryStream();
        using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true)){
            void Entry(string name,byte[] data){using var s=zip.CreateEntry(name).Open();s.Write(data);}
            Entry("mimetype",Encoding.ASCII.GetBytes("application/x-vnd.corel.zcf.draw.document+zip"));
            Entry("content/dataFileList.dat",Encoding.ASCII.GetBytes("masterPage.dat\npage1.dat"));
            Entry("content/data/masterPage.dat",Array.Empty<byte>());
            Entry("content/data/page1.dat",page.ToArray());
            Entry("content/root.dat",root);
        }
        return output.ToArray();
    }
}
