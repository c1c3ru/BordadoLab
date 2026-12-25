using BordadoLab.Core;
using System.Reflection;

internal static class DstCancellationTests
{
    internal static (string Name, Action Run)[] Cases=>new (string,Action)[]{
        ("Cancelamento DST: token cancelado recusa codificação e leitura", PreCancelled),
        ("Cancelamento DST: leitura interrompida durante registro", Reading),
        ("Cancelamento DST: verificação e revisão não publicam resultado cancelado", Review),
        ("Cancelamento DST: gravação cancelada remove temporário e preserva vizinho", Saving),
        ("Cancelamento DST: verificação interrompida após gravação limpa temporário", DuringVerification),
        ("Cancelamento DST: token ativo não modifica bytes e permite retentativa", Parity)
    };

    private static MaterialPlan Plan(bool decorated=false)=>MaterialPlan.Create(new Drawing(new[]{
        new Contour("synthetic",new Pt[]{new(0,0),new(10,0),new(10,10),new(0,10)},true)}),
        new(true,decorated,decorated,1,2,2,2,.5,decorated));
    private static readonly DecorationSetting A=new(1,AnchorSide.North),B=new(2,AnchorSide.West);
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static object? Invoke(Type type,string name,params object?[] args){
        var method=type.GetMethods().SingleOrDefault(m=>m.Name==name&&m.GetParameters().Length==args.Length&&m.GetParameters()[^1].ParameterType==typeof(CancellationToken));
        if(method==null)throw new Exception("Contrato de cancelamento ausente: "+type.Name+"."+name);
        try{return method.Invoke(null,args);}
        catch(TargetInvocationException e) when(e.InnerException!=null){
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();throw;
        }
    }
    private static void Cancelled(Action action,CancellationToken token){
        try{action();}catch(OperationCanceledException ex) when(ex.CancellationToken==token){return;}
        throw new Exception("Operação não reconheceu cancelamento.");
    }
    private static void PreCancelled(){
        var p=Plan();var q=Plan(true);var t=new CancellationToken(true);
        Cancelled(()=>Invoke(typeof(DstExport),"Encode",p.Runs,t),t);
        Cancelled(()=>Invoke(typeof(DstExport),"EncodeDecorations",q,A,B,t),t);
        using var stream=new MemoryStream(DstExport.Encode(p.Runs!));
        Cancelled(()=>Invoke(typeof(DstReader),"Read",stream,t),t);
        Check(stream.Position==0,"leitura iniciou apesar de token cancelado");
    }
    private sealed class CancelRead(byte[] data,CancellationTokenSource source):MemoryStream(data){
        public override int Read(Span<byte> buffer){
            int n=base.Read(buffer);if(Position>512)source.Cancel();return n;
        }
    }
    private static void Reading(){
        var p=Plan();using var source=new CancellationTokenSource();
        using var stream=new CancelRead(DstExport.Encode(p.Runs!),source);
        Cancelled(()=>Invoke(typeof(DstReader),"Read",stream,source.Token),source.Token);
        Check(stream.Position>512&&stream.Position<stream.Length,"cancelamento não interrompeu a leitura");
    }
    private static void Review(){
        var p=Plan();var data=DstExport.Encode(p.Runs!);var t=new CancellationToken(true);
        using var stream=new MemoryStream(data);
        Cancelled(()=>Invoke(typeof(DstVerifier),"Check",stream,p,null,null,t),t);
        Cancelled(()=>Invoke(typeof(HoopCheck),"Read",data,t),t);
        using var fresh=new MemoryStream(data);var document=DstReader.Read(fresh);
        Cancelled(()=>Invoke(typeof(DstSequenceReview),"Analyze",document,p,t),t);
    }
    private static void Saving(){
        var p=Plan();var bytes=DstExport.Encode(p.Runs!);
        var dir=Directory.CreateTempSubdirectory("dst-cancel-");
        try{
            string existing=Path.Combine(dir.FullName,"existing.dst"),target=Path.Combine(dir.FullName,"qa-experimental.dst");
            File.WriteAllText(existing,"original");
            using var source=new CancellationTokenSource();
            Action<Stream> write=stream=>{stream.Write(bytes);source.Cancel();};
            Cancelled(()=>Invoke(typeof(DstFile),"SaveNew",target,write,p,null,null,source.Token),source.Token);
            Check(!File.Exists(target)&&Directory.GetFiles(dir.FullName).SequenceEqual(new[]{existing})&&File.ReadAllText(existing)=="original","arquivo parcial ou original alterado");
            Action<Stream> retry=stream=>stream.Write(bytes);
            Invoke(typeof(DstFile),"SaveNew",target,retry,p,null,null,CancellationToken.None);
            Check(File.ReadAllBytes(target).SequenceEqual(bytes),"retentativa divergente");
        }finally{dir.Delete(true);}
    }
    private sealed class CancelPoints(IReadOnlyList<Pt> points,Action onRead):IReadOnlyList<Pt>{
        public int Count=>points.Count;
        public Pt this[int index]{get{if(index==1)onRead();return points[index];}}
        public IEnumerator<Pt> GetEnumerator(){for(int i=0;i<Count;i++)yield return this[i];}
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()=>GetEnumerator();
    }
    private static void DuringVerification(){
        var original=Plan();var data=DstExport.Encode(original.Runs!);
        var dir=Directory.CreateTempSubdirectory("dst-verification-cancel-");
        try{
            using var source=new CancellationTokenSource();bool staged=false;
            string path=Path.Combine(dir.FullName,"qa-experimental.dst");
            var runs=original.Runs!.ToArray();
            runs[0]=new(new CancelPoints(runs[0].Points,()=>{
                staged=Directory.GetFiles(dir.FullName,".bordadolab-*.tmp").Length==1;
                source.Cancel();
            }));
            var ctor=typeof(MaterialPlan).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single();
            var plan=(MaterialPlan)ctor.Invoke(new object?[]{runs,null,null,false});
            Cancelled(()=>DstFile.SaveNew(path,s=>s.Write(data),plan,cancellationToken:source.Token),source.Token);
            Check(staged&&!File.Exists(path)&&Directory.GetFiles(dir.FullName).Length==0,"verificação cancelada deixou arquivos");
        }finally{dir.Delete(true);}
    }
    private static void Parity(){
        foreach(bool decorated in new[]{false,true}){
            var p=Plan(decorated);
            var expected=decorated?DstExport.EncodeDecorations(p,A,B):DstExport.Encode(p.Runs!);
            using var source=new CancellationTokenSource();var t=source.Token;
            var actual=(byte[])(decorated?Invoke(typeof(DstExport),"EncodeDecorations",p,A,B,t):Invoke(typeof(DstExport),"Encode",p.Runs,t))!;
            Check(expected.SequenceEqual(actual),"bytes mudaram com token ativo");
            using var stream=new MemoryStream(actual);
            Invoke(typeof(DstVerifier),"Check",stream,p,decorated?A:null,decorated?B:null,t);
        }
    }
}
