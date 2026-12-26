using System.Net;
using System.Security.Cryptography;
using System.Text;
using BordadoLab.Core;

internal static class AppUpdateTests
{
    internal static (string Name,Action Run)[] Cases => new (string,Action)[] {
        ("Atualização: escolhe a maior versão publicada acima da atual",Choice),
        ("Atualização: ignora rascunho, nome, endereço ou soma inesperados",Untrusted),
        ("Atualização: consulta não envia dados e explica falta de internet",Offline),
        ("Atualização: baixa, informa o andamento e confere tamanho e SHA-256",Download),
        ("Atualização: arquivo alterado, incompleto ou cancelado não fica no disco",BadDownload),
        ("Atualização: troca no mesmo lugar e guarda a versão anterior",Install),
        ("Atualização: falha na troca restaura o programa",Rollback)
    };
    private static readonly Version Current=new(0,3,0);
    private static readonly byte[] Program=Encoding.ASCII.GetBytes(new string('n',200_000));
    private static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    private static T Throws<T>(Action act) where T:Exception{try{act();}catch(T ex){return ex;}throw new Exception("Esperado "+typeof(T).Name);}
    private static string Sha(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    private static string Release(string version,bool draft=false,string? name=null,string? url=null,string? digest=null,long? size=null)=>
        $$"""{"tag_name":"v{{version}}","draft":{{(draft?"true":"false")}},"prerelease":true,"body":"Notas {{version}}","assets":[{"name":"LICENCAS.txt"},{"name":"{{name??$"BordadoLab-{version}-win-x64.exe"}}","size":{{size??Program.Length}},"digest":{{(digest==""?"null":$"\"{digest??"sha256:"+Sha(Program)}\"")}},"browser_download_url":"{{url??$"https://github.com/c1c3ru/BordadoLab/releases/download/v{version}/BordadoLab-{version}-win-x64.exe"}}"}]}""";
    private static UpdateInfo? Latest(params string[] releases)=>UpdateClient.Latest("["+string.Join(",",releases)+"]",Current);

    private sealed class Server(Func<HttpRequestMessage,HttpResponseMessage> reply) : HttpMessageHandler
    {
        public HttpRequestMessage? Last;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
            Last=request;token.ThrowIfCancellationRequested();return Task.FromResult(reply(request));
        }
    }
    private sealed class DroppedStream : MemoryStream
    {
        public DroppedStream():base(Program[..1000]){}
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer,CancellationToken token=default)=>
            await base.ReadAsync(buffer,token) is >0 and var read?read:throw new IOException("conexão encerrada");
    }
    private static HttpResponseMessage Ok(byte[] data)=>new(HttpStatusCode.OK){Content=new ByteArrayContent(data)};
    private static void InFolder(Action<string> act){
        var folder=Directory.CreateTempSubdirectory("bordadolab-update-");
        try{act(folder.FullName);}finally{folder.Delete(true);}
    }

    private static void Choice(){
        var found=Latest(Release("0.2.0"),Release("0.4.0"),Release("0.10.0"),Release("0.3.0"));
        Check(found is {Notes:"Notas 0.10.0"}&&found.Version==new Version(0,10,0),"maior versão numérica");
        Check(Latest(Release("0.3.0"),Release("0.2.9"))==null&&Latest()==null,"sem novidade");
    }
    private static void Untrusted(){
        Check(Latest(Release("0.4.0",draft:true))==null,"rascunho");
        Check(Latest(Release("0.4.0",name:"outro.exe"))==null,"nome");
        Check(Latest(Release("0.4.0",url:"https://exemplo.invalid/BordadoLab-0.4.0-win-x64.exe"))==null,"endereço");
        Check(Latest(Release("0.4.0",digest:""))==null&&Latest(Release("0.4.0",digest:"sha256:123"))==null,"soma ausente");
        Check(Latest(Release("0.4.0",size:0))==null&&Latest(Release("0.4.0",size:long.MaxValue))==null,"tamanho");
        Check(Latest(Release("0.4.0-beta"),Release("0.4"),Release("00.4.0"))==null,"versão fora do padrão");
        foreach(string bad in new[]{"","{}","[1]","[{\"tag_name\":5}]","[{\"tag_name\":\"v0.4.0\",\"assets\":7}]"})
            Throws<UpdateException>(()=>UpdateClient.Latest(bad,Current));
    }
    private static void Offline(){
        var server=new Server(_=>Ok(Encoding.UTF8.GetBytes("["+Release("0.4.0")+"]")));
        var found=new UpdateClient(server).CheckAsync(Current).GetAwaiter().GetResult();
        Check(found?.Version==new Version(0,4,0),"consulta");
        Check(server.Last!.RequestUri!.AbsoluteUri=="https://api.github.com/repos/c1c3ru/BordadoLab/releases?per_page=30"
            &&server.Last.Headers.UserAgent.ToString()=="BordadoLab"&&server.Last.Content==null,"dados enviados");
        var offline=new UpdateClient(new Server(_=>throw new HttpRequestException("dns")));
        Check(Throws<UpdateException>(()=>offline.CheckAsync(Current).GetAwaiter().GetResult()).Message.Contains("internet"),"sem internet");
        var limited=new UpdateClient(new Server(_=>new(HttpStatusCode.Forbidden)));
        Throws<UpdateException>(()=>limited.CheckAsync(Current).GetAwaiter().GetResult());
    }
    private static void Download()=>InFolder(folder=>{
        var info=Latest(Release("0.4.0"))!;double last=0;int calls=0;
        var path=new UpdateClient(new Server(_=>Ok(Program))).DownloadAsync(info,folder,p=>{Check(p>=last,"andamento");last=p;calls++;}).GetAwaiter().GetResult();
        Check(File.ReadAllBytes(path).SequenceEqual(Program)&&last==1&&calls>1&&Directory.GetFiles(folder).Length==1,"arquivo");
    });
    private static void BadDownload()=>InFolder(folder=>{
        var info=Latest(Release("0.4.0"))!;var changed=(byte[])Program.Clone();changed[5]^=1;
        foreach(var data in new[]{changed,Program[..^1],Program.Append((byte)0).ToArray(),Array.Empty<byte>()})
            Throws<UpdateException>(()=>new UpdateClient(new Server(_=>Ok(data))).DownloadAsync(info,folder,null).GetAwaiter().GetResult());
        var dropped=new HttpResponseMessage(HttpStatusCode.OK){Content=new StreamContent(new DroppedStream())};
        Check(Throws<UpdateException>(()=>new UpdateClient(new Server(_=>dropped)).DownloadAsync(info,folder,null).GetAwaiter().GetResult())
            .Message.Contains("internet"),"queda no meio do download");
        using var source=new CancellationTokenSource();
        Throws<OperationCanceledException>(()=>new UpdateClient(new Server(_=>Ok(Program))).DownloadAsync(info,folder,_=>source.Cancel(),source.Token).GetAwaiter().GetResult());
        Check(Directory.GetFiles(folder).Length==0,"sobra no disco");
    });
    private static void Install()=>InFolder(folder=>{
        string app=Path.Combine(folder,"BordadoLab.exe"),next=Path.Combine(folder,"baixado");
        for(int round=1;round<=2;round++){
            File.WriteAllText(app,"antigo "+round);File.WriteAllText(next,"novo");
            string kept=UpdateClient.Install(next,app,Current);
            Check(File.ReadAllText(app)=="novo"&&File.ReadAllText(kept)=="antigo "+round&&!File.Exists(next),"troca "+round);
        }
        Check(Directory.GetFiles(folder).Length==3,"uma versão anterior foi sobrescrita");
    });
    private static void Rollback()=>InFolder(folder=>{
        string app=Path.Combine(folder,"BordadoLab.exe");File.WriteAllText(app,"antigo");
        Throws<UpdateException>(()=>UpdateClient.Install(Path.Combine(folder,"ausente"),app,Current));
        Check(File.ReadAllText(app)=="antigo"&&Directory.GetFiles(folder).Length==1,"programa não restaurado");
    });
}
