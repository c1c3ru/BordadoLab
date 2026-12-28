using System.ComponentModel;
using System.Diagnostics;
using BordadoLab.Core;

namespace BordadoLab.Desktop;

/// <summary>Aviso e instalação da última release publicada (BL-028).</summary>
internal sealed partial class MainForm
{
    private readonly ToolStripMenuItem findUpdate=new("Procurar atualização");
    private readonly ActionButton updateNow=new(){Visible=false,Margin=new Padding(0,0,0,8)};
    private readonly CancellationTokenSource closing=new();
    private readonly Version current=Version.Parse(Application.ProductVersion.Split('+','-')[0]);
    // Substituídos nos testes de janela, que não usam rede nem trocam o programa.
    private UpdateClient updates=new();
    private string? program=SingleFile();
    private Action<string> reopen=path=>{using var started=Process.Start(new ProcessStartInfo(path){UseShellExecute=true});};
    private UpdateInfo? update;

    // Só o executável único da release pode ser trocado; as outras montagens têm vários arquivos.
    private static string? SingleFile()=>Environment.ProcessPath is { } path&&
        !Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory).Equals(Path.GetDirectoryName(path),StringComparison.OrdinalIgnoreCase)?path:null;

    private void ShowUpdate(UpdateInfo? found){
        update=found;updateNow.Text=found==null?"":$"Atualizar para a versão {found.Version}…";updateNow.Visible=found!=null;
    }
    /// <summary>Consulta ao abrir: não ocupa a janela e, sem internet, não incomoda.</summary>
    internal async Task LookForUpdate(){
        try{
            var found=await updates.CheckAsync(current,closing.Token);
            if(!closing.IsCancellationRequested&&found!=null)ShowUpdate(found);
        }catch(Exception ex) when(ex is UpdateException or OperationCanceledException){}
    }
    private async Task FindUpdate(){
        if(busy)return;
        CancellationToken token=BeginWork();status.Text="Procurando atualização…";
        try{
            var found=await updates.CheckAsync(current,token);
            token.ThrowIfCancellationRequested();
            ShowUpdate(found);
            Say(Tone.Done,found==null?$"Você já usa a última versão publicada ({current}).":
                $"Versão {found.Version} disponível. Use o botão Atualizar no alto do painel.");
        }catch(OperationCanceledException){status.Text="Busca de atualização cancelada.";}
        catch(UpdateException ex){Say(Tone.Error,ex.Message);}
        finally{EndWork();}
    }
    private async Task InstallUpdate(){
        if(busy||update is not { } next)return;
        if(program is not { } path){
            Say(Tone.Warning,$"Esta cópia não é o executável único. Baixe a versão {next.Version} em {UpdateClient.ReleasesPage}.");return;
        }
        using(var dialog=new UpdateDialog(next,current))
            if(dialog.ShowDialog(this)!=DialogResult.OK){status.Text="Atualização adiada.";return;}
        CancellationToken token=BeginWork();status.Text=$"Baixando a versão {next.Version}…";
        progress.Style=ProgressBarStyle.Continuous;progress.Value=0;
        bool installed=false;string? file=null;
        try{
            // Chamado em outra linha de execução; só avisa quando a porcentagem muda.
            int shown=0;
            file=await Task.Run(()=>updates.DownloadAsync(next,Path.GetDirectoryName(path)!,done=>{
                int percent=(int)(done*100);
                if(percent==shown)return;
                shown=percent;BeginInvoke(()=>{
                    if(token.IsCancellationRequested||!busy)return;
                    progress.Value=percent;status.Text=$"Baixando a versão {next.Version}: {percent}%";
                });
            },token));
            token.ThrowIfCancellationRequested();
            status.Text="Instalando a atualização…";
            UpdateClient.Install(file,path,current);installed=true;
            ShowUpdate(null);
            Say(Tone.Done,$"Versão {next.Version} instalada. Feche e abra o programa para usá-la.");
        }catch(OperationCanceledException){status.Text="Atualização cancelada; o programa não mudou.";}
        catch(UpdateException ex){Say(Tone.Error,ex.Message);}
        finally{if(!installed&&file!=null)UpdateClient.Discard(file);EndWork();}
        if(!installed)return;
        // Se a versão nova não abrir sozinha, a mensagem acima já diz o que fazer.
        try{reopen(path);}catch(Exception ex) when(ex is Win32Exception or IOException){return;}
        Close();
    }
}
