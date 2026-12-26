using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BordadoLab.Core;

public sealed record UpdateInfo(Version Version,string Notes,Uri Download,long Size,string Sha256);
public sealed class UpdateException(string message,Exception? inner=null) : Exception(message,inner);

/// <summary>Procura, baixa e instala a última release publicada do projeto. Só lê do GitHub; não envia dados do operador.</summary>
public sealed partial class UpdateClient(HttpMessageHandler? handler=null)
{
    public const string ReleasesPage="https://github.com/c1c3ru/BordadoLab/releases";
    private const string Api="https://api.github.com/repos/c1c3ru/BordadoLab/releases?per_page=30";
    private const long MaxSize=300L*1024*1024;
    private static readonly TimeSpan Stall=TimeSpan.FromSeconds(30);
    private readonly HttpClient http=Create(handler);

    private static HttpClient Create(HttpMessageHandler? handler){
        // O limite de tempo é por espera, não pelo download inteiro: uma conexão lenta ainda termina.
        var client=handler==null?new HttpClient():new HttpClient(handler);
        client.Timeout=Timeout.InfiniteTimeSpan;client.MaxResponseContentBufferSize=4*1024*1024;
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(new ProductHeaderValue("BordadoLab")));
        return client;
    }
    [GeneratedRegex(@"\Av((?:0|[1-9][0-9]{0,5})(?:\.(?:0|[1-9][0-9]{0,5})){2})\z")] private static partial Regex Tag();
    [GeneratedRegex(@"\Asha256:([0-9a-fA-F]{64})\z")] private static partial Regex Digest();

    public async Task<UpdateInfo?> CheckAsync(Version current,CancellationToken token=default)
    {
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(token);limit.CancelAfter(Stall);
        try{
            using var response=await http.GetAsync(Api,limit.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            return Latest(await response.Content.ReadAsStringAsync(limit.Token).ConfigureAwait(false),current);
        }catch(Exception ex) when(Network(ex,token)){throw NoConnection(ex);}
    }

    /// <summary>Maior versão publicada acima da atual que tenha executável com endereço, tamanho e soma esperados.</summary>
    public static UpdateInfo? Latest(string json,Version current)
    {
        try{
            using var document=JsonDocument.Parse(json);
            UpdateInfo? best=null;
            foreach(var release in document.RootElement.EnumerateArray()){
                var tag=Tag().Match(release.GetProperty("tag_name").GetString()??"");
                if(!tag.Success||release.GetProperty("draft").GetBoolean())continue;
                string text=tag.Groups[1].Value;var version=Version.Parse(text);
                if(version<=current||version<=best?.Version)continue;
                string name=$"BordadoLab-{text}-win-x64.exe",url=$"{ReleasesPage}/download/v{text}/{name}";
                foreach(var asset in release.GetProperty("assets").EnumerateArray()){
                    if(asset.GetProperty("name").GetString()!=name||asset.GetProperty("browser_download_url").GetString()!=url)continue;
                    var digest=Digest().Match(asset.TryGetProperty("digest",out var d)?d.GetString()??"":"");
                    long size=asset.GetProperty("size").GetInt64();
                    if(digest.Success&&size is >0 and <=MaxSize)
                        best=new(version,release.TryGetProperty("body",out var body)?body.GetString()??"":"",new Uri(url),size,digest.Groups[1].Value);
                }
            }
            return best;
        }catch(Exception ex) when(ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException){
            throw new UpdateException("O GitHub respondeu em um formato inesperado. Tente mais tarde.",ex);
        }
    }

    /// <summary>Baixa para um arquivo novo em <paramref name="folder"/> e só o devolve se o conteúdo conferir.</summary>
    public async Task<string> DownloadAsync(UpdateInfo update,string folder,Action<double>? progress,CancellationToken token=default)
    {
        string path=Path.Combine(folder,$"BordadoLab-{update.Version}-{Guid.NewGuid():N}.baixando");
        bool complete=false;
        try{
            using var limit=CancellationTokenSource.CreateLinkedTokenSource(token);limit.CancelAfter(Stall);
            using var response=await http.GetAsync(update.Download,HttpCompletionOption.ResponseHeadersRead,limit.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long total=0;
            await using(var source=await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false))
            await using(var target=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                var buffer=new byte[81920];int read;
                while((read=await Receive(source,buffer,limit.Token).ConfigureAwait(false))>0){
                    limit.CancelAfter(Stall);
                    if((total+=read)>update.Size)break;
                    hash.AppendData(buffer,0,read);
                    await target.WriteAsync(buffer.AsMemory(0,read),limit.Token).ConfigureAwait(false);
                    progress?.Invoke((double)total/update.Size);
                }
            }
            token.ThrowIfCancellationRequested();
            if(total!=update.Size||!Convert.ToHexString(hash.GetHashAndReset()).Equals(update.Sha256,StringComparison.OrdinalIgnoreCase))
                throw new UpdateException("O arquivo baixado não confere com o publicado e foi descartado. Tente de novo.");
            complete=true;return path;
        }
        catch(Exception ex) when(Network(ex,token)){throw NoConnection(ex);}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){throw NoAccess(ex);}
        finally{if(!complete)Discard(path);}
    }

    /// <summary>Troca o executável no mesmo lugar e devolve o caminho em que a versão anterior ficou guardada.</summary>
    public static string Install(string downloaded,string executable,Version current)
    {
        string folder=Path.GetDirectoryName(Path.GetFullPath(executable))!,kept;
        for(int i=1;;i++){
            kept=Path.Combine(folder,$"BordadoLab-{current}-anterior{(i==1?"":"-"+i.ToString(CultureInfo.InvariantCulture))}.exe");
            if(!File.Exists(kept))break;
        }
        try{
            // O Windows permite renomear um executável em uso, mas não substituí-lo.
            File.Move(executable,kept);
            try{File.Move(downloaded,executable);}
            catch{File.Move(kept,executable);throw;}
            return kept;
        }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){throw NoAccess(ex);}
    }
    public static void Discard(string path){
        try{File.Delete(path);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){}
    }

    // Conexão que cai no meio é falha de rede, não de gravação no disco.
    private static async Task<int> Receive(Stream source,byte[] buffer,CancellationToken token){
        try{return await source.ReadAsync(buffer,token).ConfigureAwait(false);}
        catch(IOException ex){throw new HttpRequestException("Conexão interrompida.",ex);}
    }
    // Cancelar pelo operador não é falha de rede; expirar a espera é.
    private static bool Network(Exception ex,CancellationToken token)=>
        ex is HttpRequestException or HttpIOException||ex is OperationCanceledException&&!token.IsCancellationRequested;
    private static UpdateException NoConnection(Exception ex)=>
        new("Sem resposta do GitHub. Confira a internet e tente de novo; o programa continua funcionando.",ex);
    private static UpdateException NoAccess(Exception ex)=>
        new($"Não foi possível gravar na pasta do programa. Mova-o para uma pasta sua ou baixe a versão nova em {ReleasesPage}.",ex);
}
