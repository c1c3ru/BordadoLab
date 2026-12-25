using System.Text;
using BordadoLab.Core;

/// <summary>BL-018: o arquivo gravado é relido e comparado com o plano antes de chegar ao destino.</summary>
internal static class DstVerificationTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Conferência DST: arquivo montado à mão corresponde ao plano", HandMade),
        ("Conferência DST: linha com buraco, coordenadas negativas e saltos longos", Line),
        ("Conferência DST: adorno único em todos os códigos e lados", Single),
        ("Conferência DST: combinação e plano misto", Combined),
        ("Conferência DST: medidas no meio do décimo não geram recusa falsa", Halves),
        ("Conferência DST: qualquer registro alterado é localizado", AnyRecord),
        ("Conferência DST: ponto alterado informa posição esperada e lida", ChangedStitch),
        ("Conferência DST: grupo de saltos zero alterado", ZeroJumps),
        ("Conferência DST: qualquer byte do cabeçalho alterado", Header),
        ("Conferência DST: seleção trocada, trajeto omitido e ordem invertida", OtherContent),
        ("Conferência DST: truncamento e dados após o fim", Ending),
        ("Conferência DST: seleção incompatível com o plano", Selection),
        ("Gravação DST: destino recebe os bytes conferidos", Saved),
        ("Gravação DST: divergência não cria destino", Divergent),
        ("Gravação DST: falha de gravação e cancelamento limpam o temporário", Interrupted),
        ("Gravação DST: colisão de nome preserva o arquivo existente", Collision),
        ("Gravação DST: nome sem identificação experimental é recusado", Name)
    };

    private static readonly DecorationSetting A=new(3,AnchorSide.North);
    private static readonly DecorationSetting B=new(2,AnchorSide.West);
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}

    private static Contour Rect(double x,double y,double w,double h)=>
        new("synthetic",new Pt[]{new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)},true);
    private static MaterialPlan Plan(bool thread,bool sequins,bool beads,double x=0,double y=0,double width=7,double height=3)=>
        MaterialPlan.Create(new Drawing(new[]{Rect(x,y,width,height)}),
            new(thread,sequins,beads,.5,2,2,2,.6,sequins||beads));
    private static MaterialPlan LinePlan()=>MaterialPlan.Create(
        new Drawing(new[]{Rect(-30.03,-20.07,12,9),Rect(-26,-17,4,3),Rect(25,31,3,2)}),
        new(true,false,false,.7,2.3,0,0,0));
    private static byte[] Encode(MaterialPlan plan,DecorationSetting? s=null,DecorationSetting? b=null)=>
        s==null&&b==null?DstExport.Encode(plan.Runs!):DstExport.EncodeDecorations(plan,s,b);
    private static void Verify(byte[] data,MaterialPlan plan,DecorationSetting? s=null,DecorationSetting? b=null)=>
        DstVerifier.Check(new MemoryStream(data,writable:false),plan,s,b);
    private static string Refused(byte[] data,MaterialPlan plan,DecorationSetting? s=null,DecorationSetting? b=null)
    {
        try{Verify(data,plan,s,b);}catch(FormatException ex){return ex.Message;}
        throw new Exception("arquivo divergente aceito");
    }
    private static byte[] Changed(byte[] data,int offset,params byte[] bytes)
    {
        var copy=(byte[])data.Clone();bytes.CopyTo(copy,offset);return copy;
    }
    private static int Records(byte[] data)=>(data.Length-512)/3;

    // Bytes escritos a partir da especificação DST, sem passar por DstExport.
    private static byte[] HandMadeBytes()
    {
        string header="LA:TESTE-ADORNOS   \rST:      7\rCO:  0\r+X:   12\r-X:    0\r+Y:   23\r-Y:    0\r"+
            "AX:+   12\rAY:+    1\rMX:+    0\rMY:+    0\rPD:******\r\u001a";
        byte[] body={
            0x44,0x61,0x83, // salto até (12, 23)
            0x00,0x00,0x03, // ponto de entrada
            0x00,0x00,0x43, // ativa o modo especial
            0x90,0x40,0x83, // centro (12, 12)
            0x00,0x00,0x83, // código 2: um salto zero
            0x90,0x40,0x03, // ponto oposto (12, 1)
            0x00,0x00,0x43, // desativa o modo
            0x00,0x00,0xf3};
        return Encoding.ASCII.GetBytes(header.PadRight(512)).Concat(body).ToArray();
    }
    private static void HandMade()
    {
        var plan=Plan(false,true,false,width:3);
        Verify(HandMadeBytes(),plan,new(2,AnchorSide.North));
        Refused(HandMadeBytes(),plan,new(2,AnchorSide.South));
        Refused(HandMadeBytes(),plan,new(1,AnchorSide.North));
    }
    private static void Line()
    {
        var plan=LinePlan();var data=Encode(plan);
        var doc=DstReader.Read(new MemoryStream(data));
        Check(doc.MinX<0&&doc.MinY<0&&doc.MaxX>0&&doc.Events.Count(e=>e.Kind==DstEventKind.Jump)>plan.Runs!.Count,
            "o caso precisa ter negativos e saltos divididos");
        Verify(data,plan);
    }
    private static void Single()
    {
        foreach(var side in Enum.GetValues<AnchorSide>())
        for(int code=1;code<=15;code++){
            var setting=new DecorationSetting(code,side);
            var sequins=Plan(false,true,false);var beads=Plan(false,false,true);
            Verify(Encode(sequins,setting),sequins,setting);
            Verify(Encode(beads,null,setting),beads,null,setting);
        }
    }
    private static void Combined()
    {
        var pair=Plan(false,true,true,width:10,height:6);
        Check(pair.Sequins!.Centers.Count>1&&pair.Beads!.Centers.Count>1,"o caso precisa alternar mais de um par");
        Verify(Encode(pair,A,B),pair,A,B);
        var mixed=Plan(true,true,true,-40.05,17.35,11,6);
        Verify(Encode(mixed,A,B),mixed,A,B);
    }
    private static void Halves()
    {
        // Centenas de posições sobre x,x5 mm, onde 0,1 mm não tem representação binária exata.
        for(int i=0;i<200;i++){
            double shift=(i-100)*.35+.05;
            var line=Plan(true,false,false,shift,-shift,width:4.15);
            Verify(Encode(line),line);
            var piece=Plan(false,true,false,shift,-shift);
            Verify(Encode(piece,A),piece,A);
        }
    }

    private static void AnyRecord()
    {
        var plan=Plan(true,true,true);var data=Encode(plan,A,B);
        for(int i=0;i<Records(data)-1;i++){
            // Alterna o bit de +1 em Y: sempre muda a posição ou invalida o registro.
            var bad=(byte[])data.Clone();bad[512+3*i]^=0x80;
            string message=Refused(bad,plan,A,B);
            Check(message.Contains($"registro {i+1}:")||message.Contains("Bits opostos"),$"registro {i+1}: {message}");
        }
    }
    private static void ChangedStitch()
    {
        // Largura 8 mm com ponto de 2 mm: um deslocamento de 2,0 mm passa a 2,1 mm.
        var plan=Plan(true,false,false,width:8);var data=Encode(plan);
        var events=DstReader.Read(new MemoryStream(data)).Events;
        int index=Enumerable.Range(1,events.Count-1).First(i=>events[i] is {Kind:DstEventKind.Stitch,Dx:20,Dy:0});
        // 20 = 27 - 9 + 3 - 1; trocar -1 por zero dá 21.
        var bad=(byte[])data.Clone();Check((bad[512+3*index]&2)==2,"codificação esperada de 20");
        bad[512+3*index]&=0xfd;
        string message=Refused(bad,plan);
        string expected=FormattableString.Invariant($"X={events[index].X/10m:F1}"),found=FormattableString.Invariant($"X={(events[index].X+1)/10m:F1}");
        Check(message.Contains($"registro {index+1}:")&&message.Contains(expected.Replace('.',','))&&message.Contains(found.Replace('.',',')),message);
    }
    private static void ZeroJumps()
    {
        var plan=Plan(false,true,false,width:3);var data=Encode(plan,A);
        var events=DstReader.Read(new MemoryStream(data)).Events;
        int zero=Enumerable.Range(0,events.Count).First(i=>events[i] is {Kind:DstEventKind.ModeJump,Dx:0,Dy:0});
        int at=512+3*zero;
        var missing=data.Take(at).Concat(data.Skip(at+3)).ToArray();
        var extra=data.Take(at).Concat(new byte[]{0,0,0x83}).Concat(data.Skip(at)).ToArray();
        Check(Refused(missing,plan,A).Contains($"registro {zero+2}:"),"salto zero removido");
        Check(Refused(extra,plan,A).Contains($"registro {zero+3}:"),"salto zero acrescentado");
        Check(Refused(Changed(data,at,0,0,3),plan,A).Contains($"registro {zero+1}:"),"salto zero virou ponto");
        Check(Refused(Changed(data,at,1,0,0x83),plan,A).Contains($"registro {zero+1}:"),"salto zero deslocado");
    }
    private static void Header()
    {
        var plan=Plan(true,true,true);var data=Encode(plan,A,B);
        for(int i=0;i<512;i++){
            var bad=(byte[])data.Clone();bad[i]=(byte)(bad[i]=='7'?'8':'7');
            Refused(bad,plan,A,B);
        }
        string text=Encoding.ASCII.GetString(data,0,512);
        foreach(string field in new[]{"ST","CO","+X","-X","+Y","-Y","AX","AY"}){
            int end=text.IndexOf('\r',text.IndexOf(field+":",StringComparison.Ordinal));
            var bad=(byte[])data.Clone();bad[end-1]=(byte)(bad[end-1]=='7'?'8':'7');
            Check(Refused(bad,plan,A,B).Contains($"cabeçalho, campo {field}:"),"campo "+field);
        }
    }
    private static void OtherContent()
    {
        var pair=Plan(false,true,true);
        Refused(Encode(pair,A,B),pair,B,A);
        Refused(Encode(pair,A,B),pair,A,new(B.Code+2,B.Side));
        var line=LinePlan();var runs=line.Runs!;
        Refused(DstExport.Encode(runs.Skip(1).ToArray()),line);
        Refused(DstExport.Encode(runs.SkipLast(1).ToArray()),line);
        Refused(DstExport.Encode(runs.Reverse().ToArray()),line);
        // Mesmos pontos sem os adornos do plano misto.
        var mixed=Plan(true,true,true);
        Refused(DstExport.Encode(mixed.Runs!),mixed,A,B);
    }
    private static void Ending()
    {
        var plan=Plan(true,false,false);var data=Encode(plan);
        Refused(data.SkipLast(3).ToArray(),plan);
        Refused(data.SkipLast(1).ToArray(),plan);
        Refused(data.Concat(new byte[]{0,0,0xf3}).ToArray(),plan);
        // O leitor aceita 0x1A opcional de outros programas; o perfil do aplicativo não o escreve.
        Refused(data.Append((byte)0x1a).ToArray(),plan);
        Refused(Array.Empty<byte>(),plan);
    }
    private static void Selection()
    {
        var plan=Plan(false,true,false);var data=Encode(plan,A);
        foreach(var (s,b) in new (DecorationSetting?,DecorationSetting?)[]{(null,null),(null,A),(A,B)}){
            try{Verify(data,plan,s,b);}catch(ArgumentException){continue;}
            throw new Exception("seleção incompatível aceita");
        }
    }

    private static void InDirectory(Action<string> run)
    {
        string directory=Directory.CreateTempSubdirectory("bordadolab-").FullName;
        try{
            File.WriteAllText(Path.Combine(directory,"cliente.dst"),"original");
            run(directory);
            Check(File.ReadAllText(Path.Combine(directory,"cliente.dst"))=="original","arquivo vizinho alterado");
        }finally{Directory.Delete(directory,recursive:true);}
    }
    private static string Target(string directory)=>Path.Combine(directory,"arte-experimental.dst");
    private static void OnlyExisting(string directory,params string[] names)=>
        Check(Directory.GetFileSystemEntries(directory).Select(p=>Path.GetFileName(p)!).Order(StringComparer.Ordinal)
            .SequenceEqual(names.Append("cliente.dst").Order(StringComparer.Ordinal)),
            "sobras: "+string.Join(", ",Directory.GetFileSystemEntries(directory).Select(Path.GetFileName)));
    private static void Fails<T>(Action action) where T:Exception
    {
        try{action();}catch(T){return;}
        throw new Exception($"Esperado {typeof(T).Name}");
    }

    private static void Saved()=>InDirectory(directory=>{
        var plan=Plan(true,true,true);var data=Encode(plan,A,B);
        DstFile.SaveNew(Target(directory),output=>output.Write(data),plan,A,B);
        Check(File.ReadAllBytes(Target(directory)).SequenceEqual(data),"bytes gravados");
        OnlyExisting(directory,"arte-experimental.dst");
    });
    private static void Divergent()=>InDirectory(directory=>{
        var plan=Plan(true,true,true);var data=Encode(plan,A,B);
        var changes=new[]{
            Changed(data,512+3*4,0,0,3),      // registro
            Changed(data,3,(byte)'X'),        // cabeçalho
            data.SkipLast(3).ToArray()};      // gravação incompleta
        foreach(var bad in changes){
            Fails<FormatException>(()=>DstFile.SaveNew(Target(directory),output=>output.Write(bad),plan,A,B));
            OnlyExisting(directory);
        }
    });
    private static void Interrupted()=>InDirectory(directory=>{
        var plan=Plan(true,false,false);var data=Encode(plan);
        Fails<IOException>(()=>DstFile.SaveNew(Target(directory),output=>{
            output.Write(data,0,600);throw new IOException("disco cheio");},plan));
        OnlyExisting(directory);
        Fails<OperationCanceledException>(()=>DstFile.SaveNew(Target(directory),output=>{
            output.Write(data);throw new OperationCanceledException();},plan));
        OnlyExisting(directory);
        Fails<DirectoryNotFoundException>(()=>DstFile.SaveNew(
            Path.Combine(directory,"ausente","arte-experimental.dst"),output=>output.Write(data),plan));
        OnlyExisting(directory);
    });
    private static void Collision()=>InDirectory(directory=>{
        var plan=Plan(true,false,false);var data=Encode(plan);
        File.WriteAllText(Target(directory),"anterior");
        bool wrote=false;
        Fails<IOException>(()=>DstFile.SaveNew(Target(directory),output=>{wrote=true;output.Write(data);},plan));
        Check(!wrote&&File.ReadAllText(Target(directory))=="anterior","arquivo anterior alterado");
        OnlyExisting(directory,"arte-experimental.dst");
        // Outro programa cria o mesmo nome durante a gravação.
        File.Delete(Target(directory));
        Fails<IOException>(()=>DstFile.SaveNew(Target(directory),output=>{
            output.Write(data);File.WriteAllText(Target(directory),"concorrente");},plan));
        Check(File.ReadAllText(Target(directory))=="concorrente","arquivo concorrente alterado");
        OnlyExisting(directory,"arte-experimental.dst");
    });
    private static void Name()=>InDirectory(directory=>{
        var plan=Plan(true,false,false);var data=Encode(plan);
        Fails<IOException>(()=>DstFile.SaveNew(Path.Combine(directory,"arte.dst"),output=>output.Write(data),plan));
        OnlyExisting(directory);
    });
}
