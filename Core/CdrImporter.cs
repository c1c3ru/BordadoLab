using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace BordadoLab.Core;

/// <summary>
/// Lê as curvas de um CDR do CorelDRAW em ZIP. O formato não tem especificação pública:
/// tudo que não foi observado é recusado, e cada objeto precisa ter as medidas gravadas no arquivo.
/// </summary>
public static class CdrImporter
{
    /// <summary>Diferença máxima, em mm, entre o objeto lido e a caixa gravada pelo CorelDRAW.</summary>
    public const double BoundsTolerance=0.02;
    private const double CurveTolerance=0.01, UnitsPerMm=10_000;
    private const int MaxVertices=100_000, MaxBytes=64*1024*1024, MaxChunks=200_000, MaxNesting=32, MaxDepth=32;
    private const uint Inline=0xFFFFFFFF, NormalLayer=0x98000000;
    private const uint CurveObject=3, SplineObject=38, CoordinatesArgument=0x1E;
    private const string UseDxf=" Exporte o desenho em DXF (milímetros) e abra o DXF.";

    private sealed record Node(string Id,byte[] Data,uint Value,IReadOnlyList<Node>? Children)
    {
        public IEnumerable<Node> All(string id)=>Children?.Where(c=>c.Id==id)??Array.Empty<Node>();
        public Node One(string id){
            var found=All(id).Take(2).ToArray();
            return found.Length==1?found[0]:throw Corrupt($"bloco {id.Trim()} ausente ou repetido");
        }
    }
    private readonly record struct Matrix(double A,double B,double X,double C,double D,double Y)
    {
        public Pt Map(double x,double y){
            double px=(A*x+B*y+X)/UnitsPerMm,py=(C*x+D*y+Y)/UnitsPerMm;
            if(!(Math.Abs(px)<=100_000&&Math.Abs(py)<=100_000))throw Corrupt("coordenada fora de +/-100.000 mm");
            return new Pt(px,py);
        }
    }

    public static Drawing Read(Stream stream,CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        cancellationToken.ThrowIfCancellationRequested();
        var (root,files)=Open(stream,cancellationToken);
        int chunks=0;
        var top=Parse(root,0,root.Length,files,0,ref chunks,cancellationToken);
        if(top.Count!=1||top[0].Id!="CDRP")throw Corrupt("estrutura principal desconhecida");
        var pages=top[0].All("page").ToArray();
        if(pages.Length<2)throw Corrupt("página de desenho ausente");
        // A primeira página é a mestra; as demais são as páginas do desenho.
        var art=pages.Select(p=>(Page:p,Items:Objects(p).ToArray())).ToArray();
        if(art[0].Items.Length>0)throw new FormatException("O CDR tem objetos na página mestra. Mova-os para a página do desenho e salve de novo.");
        var drawn=art.Skip(1).Where(a=>a.Items.Length>0).ToArray();
        if(drawn.Length==0)throw new FormatException("Não há curvas no CDR.");
        if(drawn.Length>1)throw new FormatException("O CDR tem desenho em mais de uma página. Salve um arquivo por página.");
        var contours=new List<Contour>();int total=0;
        foreach(var item in drawn[0].Items){
            cancellationToken.ThrowIfCancellationRequested();
            var read=ReadObject(item,ref total,cancellationToken);
            if(!SameBounds(item,read))
                throw new FormatException("As medidas de um objeto não conferem com as gravadas no CDR; o desenho poderia sair deformado."+UseDxf);
            contours.AddRange(read);
        }
        if(!SameBounds(drawn[0].Page,contours))
            throw new FormatException("A página do CDR não foi lida por inteiro: a medida do desenho não confere com a gravada."+UseDxf);
        return new Drawing(contours);
    }

    private static FormatException Corrupt(string detail)=>new($"CDR corrompido ou com estrutura desconhecida ({detail})."+UseDxf);

    private static (byte[] Root,byte[][] Files) Open(Stream stream,CancellationToken token)
    {
        using var copy=new MemoryStream();
        Copy(stream,copy,MaxBytes,token);
        var head=copy.GetBuffer().AsSpan(0,(int)Math.Min(4,copy.Length));
        if(head.SequenceEqual("RIFF"u8))
            throw new FormatException("CDR de versão antiga do CorelDRAW. Salve de novo em uma versão recente ou exporte em DXF (milímetros).");
        if(!head.SequenceEqual("PK\u0003\u0004"u8))throw new FormatException("O arquivo não é um CDR do CorelDRAW.");
        try{
            copy.Position=0;
            using var zip=new ZipArchive(copy,ZipArchiveMode.Read);
            int left=MaxBytes;
            byte[] Entry(string name){
                var matches=zip.Entries.Where(e=>e.FullName==name).Take(2).ToArray();
                if(matches.Length!=1)throw new FormatException("O arquivo não é um CDR do CorelDRAW em formato conhecido."+UseDxf);
                using var source=matches[0].Open();using var data=new MemoryStream();
                Copy(source,data,left,token);left-=(int)data.Length;
                return data.ToArray();
            }
            var root=Entry("content/root.dat");
            var names=Encoding.ASCII.GetString(Entry("content/dataFileList.dat")).Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
            if(names.Length>1000)throw Corrupt("arquivos internos demais");
            return (root,names.Select(n=>Entry("content/data/"+n)).ToArray());
        }catch(InvalidDataException){throw Corrupt("ZIP inválido");}
    }
    private static void Copy(Stream source,Stream target,int limit,CancellationToken token)
    {
        var buffer=new byte[81920];int read;long total=0;
        while((read=source.Read(buffer))>0){
            token.ThrowIfCancellationRequested();
            if((total+=read)>limit)throw new FormatException("CDR maior que o limite de leitura. Remova imagens do arquivo ou exporte em DXF (milímetros).");
            target.Write(buffer,0,read);
        }
    }

    // RIFF em que cada bloco de 16 bytes aponta para um trecho de um arquivo interno.
    private static List<Node> Parse(byte[] data,int start,int end,byte[][] files,int depth,ref int chunks,CancellationToken token)
    {
        if(depth>MaxNesting)throw Corrupt("blocos aninhados demais");
        var nodes=new List<Node>();
        for(int at=start;at<end;){
            token.ThrowIfCancellationRequested();
            if(++chunks>MaxChunks)throw Corrupt("blocos demais");
            if(end-at<8)throw Corrupt("bloco truncado");
            string id=Name(data,at);uint size=U32(data,at+4);at+=8;
            if(size>end-at)throw Corrupt("bloco maior que o arquivo");
            int next=at+(int)size;
            if(id is "RIFF" or "LIST"){
                if(size<4)throw Corrupt("lista truncada");
                nodes.Add(new(Name(data,at),Array.Empty<byte>(),0,Parse(data,at+4,next,files,depth+1,ref chunks,token)));
            }else{
                if(size!=16)throw Corrupt($"bloco {id.Trim()} com tamanho inesperado");
                uint file=U32(data,at),length=U32(data,at+4),offset=U32(data,at+8);
                if(file==Inline)nodes.Add(new(id,Array.Empty<byte>(),offset,null));
                else{
                    if(file>=files.Length||offset>files[file].Length||length>files[file].Length-offset)
                        throw Corrupt($"bloco {id.Trim()} aponta para fora do arquivo");
                    // Só os blocos usados são copiados. O tamanho entra na conta para que muitos
                    // blocos apontando para o mesmo trecho não esgotem a memória.
                    bool used=id is "loda" or "trfd" or "ppdt" or "bbox";
                    if(used&&(chunks+=(int)(length/1024))>MaxChunks)throw Corrupt("dados demais");
                    nodes.Add(new(id,used?files[file].AsSpan((int)offset,(int)length).ToArray():Array.Empty<byte>(),0,null));
                }
            }
            at=next+(int)(size&1);
        }
        return nodes;
    }

    private static IEnumerable<Node> Objects(Node page)
    {
        if(page.Children!.FirstOrDefault(n=>n.Children!=null&&n.Id is not ("gobj" or "lgob")) is { } extra)throw Unknown(extra.Id);
        foreach(var layer in page.One("gobj").Children!){
            if(layer.Children==null)continue;
            if(layer.Id=="lgob")continue; // Propriedades da página, sem desenho.
            if(layer.Id!="layr")throw Unknown(layer.Id);
            var content=layer.Children.Where(n=>n.Children!=null&&n.Id!="lgob").ToArray();
            if(content.Length==0)continue;
            if(layer.One("flgs").Value!=NormalLayer)
                throw new FormatException("O CDR tem objetos em camada especial (guias, oculta, bloqueada ou que não imprime). Mova o desenho para uma camada normal e salve de novo.");
            foreach(var item in content)yield return item.Id=="obj "?item:throw Unknown(item.Id);
        }
    }
    private static FormatException Unknown(string id)=>id=="grp "?
        new("O CDR tem objetos agrupados. No CorelDRAW, selecione tudo, desagrupe (Ctrl+U) e salve de novo."):
        new($"O CDR tem efeito ou conteúdo não suportado ({Printable(id)}). No CorelDRAW, converta tudo em curvas (Ctrl+Q) e salve de novo, ou exporte em DXF (milímetros).");

    private static List<Contour> ReadObject(Node item,ref int total,CancellationToken token)
    {
        if(item.Children!.FirstOrDefault(n=>n.Children!=null&&n.Id is not ("lgob" or "npps")) is { } extra)throw Unknown(extra.Id);
        var body=item.One("lgob");
        if(body.Children!.FirstOrDefault(n=>n.Children!=null&&n.Id!="trfl") is { } effect)throw Unknown(effect.Id);
        byte[] data=body.One("loda").Data;
        int count=Int(data,4),offsets=Int(data,8),kinds=Int(data,12);uint type=U32(data,16);
        if(count>1000||U32(data,0)!=data.Length)throw Corrupt("objeto inconsistente");
        if(type is not (CurveObject or SplineObject)){
            string name=type switch{1=>"retângulo",2=>"elipse",4 or 6=>"texto",5=>"imagem",20=>"polígono",_=>$"objeto do tipo {type}"};
            throw new FormatException($"O CDR contém {name}, que ainda não é lido direto. No CorelDRAW, "+
                (type==5?"remova a imagem ou vetorize o desenho":"selecione tudo, converta em curvas (Ctrl+Q)")+" e salve de novo.");
        }
        var matrix=ReadTransform(body.One("trfl").One("trfd").Data);
        if(type==SplineObject)return new(){Spline(item.One("npps").One("ppdt").Data,matrix,ref total,token)};
        for(int i=0;i<count;i++)
            // Os tipos dos campos ficam na ordem inversa à dos deslocamentos.
            if(U32(data,checked(kinds+4*(count-1-i)))==CoordinatesArgument)
                return Curves(data,Int(data,checked(offsets+4*i)),matrix,ref total,token);
        throw Corrupt("curva sem coordenadas");
    }
    private static Matrix ReadTransform(byte[] d)
    {
        if(Int(d,4)!=1)throw new FormatException("O CDR tem objeto com efeito ou transformação não suportada. No CorelDRAW, converta em curvas (Ctrl+Q) e salve de novo.");
        int at=Int(d,Int(d,8));
        if(U32(d,checked(at+4))!=56||U32(d,checked(at+8))!=8)throw Corrupt("transformação desconhecida");
        double V(int i)=>BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(Slice(d,at+16+8*i,8)));
        var m=new Matrix(V(0),V(1),V(2),V(3),V(4),V(5));
        if(!double.IsFinite(m.A+m.B+m.X+m.C+m.D+m.Y))throw Corrupt("transformação inválida");
        return m;
    }

    private static List<Contour> Curves(byte[] d,int at,Matrix matrix,ref int total,CancellationToken token)
    {
        int n=Int(d,at);
        if(n<2||n>MaxVertices)throw Corrupt("quantidade de pontos inválida");
        at+=4;Slice(d,at,9*n);
        var result=new List<Contour>();var path=new List<Pt>();var handles=new List<Pt>();bool closed=false;
        for(int i=0;i<n;i++){
            token.ThrowIfCancellationRequested();
            var p=matrix.Map(I32(d,at+8*i),I32(d,at+8*i+4));byte kind=d[at+8*n+i];
            int step=kind>>6; // 0 início, 1 reta, 2 fim de curva, 3 ponto de controle.
            if(step==3){handles.Add(p);if(handles.Count>2)throw Corrupt("pontos de controle em excesso");continue;}
            if(handles.Count!=(step==2?2:0)||step!=0&&path.Count==0)throw Corrupt("sequência de pontos inválida");
            if(step==0){
                if(path.Count>0)result.Add(Finish(path,closed));
                path=new(){p};closed=(kind&8)!=0;continue;
            }
            if(step==1)Append(path,p,ref total);
            else Flatten(path,path[^1],handles[0],handles[1],p,0,ref total,token);
            handles.Clear();
        }
        if(handles.Count>0||path.Count==0)throw Corrupt("trajeto incompleto");
        result.Add(Finish(path,closed));
        return result;
    }

    // B-spline cúbica uniforme e periódica. Um canto equivale a repetir o ponto três vezes,
    // o que prende a curva nele e deixa retos os lados entre dois cantos.
    private static Contour Spline(byte[] d,Matrix matrix,ref int total,CancellationToken token)
    {
        int n=BinaryPrimitives.ReadUInt16LittleEndian(Slice(d,0,2));
        if(n<3||d.Length!=6+12*n)throw Corrupt("curva B-spline inconsistente");
        if(U32(d,2)!=1)throw new FormatException("O CDR tem uma curva B-spline aberta, que ainda não é lida direto. No CorelDRAW, converta em curvas (Ctrl+Q) e salve de novo, ou exporte em DXF (milímetros).");
        var control=new List<Pt>();
        for(int i=0;i<n;i++){
            var p=matrix.Map(I32(d,6+8*i),I32(d,10+8*i));uint corner=U32(d,6+8*n+4*i);
            if(corner>1)throw Corrupt("marcador de canto desconhecido");
            control.Add(p);if(corner==1){control.Add(p);control.Add(p);}
        }
        var path=new List<Pt>();int m=control.Count;
        for(int i=0;i<m;i++){
            token.ThrowIfCancellationRequested();
            Pt a=control[i],b=control[(i+1)%m],c=control[(i+2)%m],e=control[(i+3)%m];
            var start=(a+b*4+c)*(1/6.0);
            if(path.Count==0)path.Add(start);
            Flatten(path,path[^1],(b*2+c)*(1/3.0),(b+c*2)*(1/3.0),(b+c*4+e)*(1/6.0),0,ref total,token);
        }
        return Finish(path,true);
    }

    // A curva fica no fecho convexo dos pontos de controle: se ambos distam da corda no
    // máximo a tolerância, a curva também dista.
    private static void Flatten(List<Pt> path,Pt a,Pt b,Pt c,Pt d,int depth,ref int total,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if(Near(b)&&Near(c)){Append(path,d,ref total);return;}
        if(depth==MaxDepth)throw new FormatException("Curva do CDR não pôde ser aproximada em 0,01 mm."+UseDxf);
        Pt ab=Mid(a,b),bc=Mid(b,c),cd=Mid(c,d),abc=Mid(ab,bc),bcd=Mid(bc,cd),middle=Mid(abc,bcd);
        Flatten(path,a,ab,abc,middle,depth+1,ref total,token);
        Flatten(path,middle,bcd,cd,d,depth+1,ref total,token);

        static Pt Mid(Pt p,Pt q)=>(p+q)*.5;
        bool Near(Pt p){
            Pt chord=d-a,v=p-a;double length=chord.X*chord.X+chord.Y*chord.Y;
            double t=length==0?0:Math.Clamp((v.X*chord.X+v.Y*chord.Y)/length,0,1);
            return v.Distance(chord*t)<=CurveTolerance;
        }
    }
    private static void Append(List<Pt> path,Pt p,ref int total)
    {
        if(++total>MaxVertices)throw new FormatException("CDR excede o limite de 100.000 vértices. Simplifique o desenho.");
        if(path[^1].Distance(p)>1e-9)path.Add(p);
    }
    private static Contour Finish(List<Pt> path,bool closed)
    {
        if(closed&&path[0].Distance(path[^1])>1/UnitsPerMm*2)throw Corrupt("curva fechada com lacuna");
        if(closed&&path.Count>1)path.RemoveAt(path.Count-1);
        if(path.Count<(closed?3:2))throw new FormatException("O CDR tem um objeto sem comprimento ou sem área. Remova-o e salve de novo.");
        if(closed){
            var origin=path[0];double area=0;
            for(int i=1;i<path.Count-1;i++){Pt p=path[i]-origin,q=path[i+1]-origin;area+=p.X*q.Y-q.X*p.Y;}
            if(Math.Abs(area)<1e-8)throw new FormatException("O CDR tem um objeto sem área. Remova-o e salve de novo.");
        }
        return new Contour("CDR",path.ToArray(),closed);
    }

    private static bool SameBounds(Node item,List<Contour> read)
    {
        byte[] box=item.One("bbox").Data;
        if(box.Length!=16)throw Corrupt("medidas ausentes");
        double V(int i)=>I32(box,4*i)/UnitsPerMm;
        var actual=DrawingBounds.From(new Drawing(read));
        bool Same(double value,double expected)=>Math.Abs(value-expected)<=BoundsTolerance;
        return Same(actual.MinX,Math.Min(V(0),V(2)))&&Same(actual.MaxX,Math.Max(V(0),V(2)))&&
               Same(actual.MinY,Math.Min(V(1),V(3)))&&Same(actual.MaxY,Math.Max(V(1),V(3)));
    }

    private static ReadOnlySpan<byte> Slice(byte[] d,int at,int length)=>
        at>=0&&length>=0&&at<=d.Length-length?d.AsSpan(at,length):throw Corrupt("dados truncados");
    private static uint U32(byte[] d,int at)=>BinaryPrimitives.ReadUInt32LittleEndian(Slice(d,at,4));
    private static int I32(byte[] d,int at)=>BinaryPrimitives.ReadInt32LittleEndian(Slice(d,at,4));
    private static int Int(byte[] d,int at)=>U32(d,at) is var v&&v<=MaxBytes?(int)v:throw Corrupt("valor fora do limite");
    private static string Name(byte[] d,int at)=>Encoding.Latin1.GetString(Slice(d,at,4));
    private static string Printable(string id)=>new(id.Trim().Select(c=>c is >' ' and <(char)127?c:'?').ToArray());
}
