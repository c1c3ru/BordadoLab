using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using BordadoLab.Core;

namespace BordadoLab.UiTests;

internal static partial class Program
{
    /// <summary>GitHub simulado: nenhuma consulta sai do processo.</summary>
    private sealed class FakeReleases(string json,byte[] file) : HttpMessageHandler
    {
        public bool Offline,Hold;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
            if(Offline)throw new HttpRequestException("offline");
            bool list=request.RequestUri!.Host=="api.github.com";
            if(!list&&Hold)await Task.Delay(Timeout.Infinite,token);
            return new(HttpStatusCode.OK){Content=list?new StringContent(json):new ByteArrayContent(file)};
        }
    }

    // Último cenário: ao concluir, a janela é fechada de verdade.
    private static async Task ExerciseUpdate(Form form,string path)
    {
        void Set(string field,object? value)=>form.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(form,value);
        bool Says(string text)=>Descendants(form).OfType<Label>().Any(l=>l.Visible&&l.Text.Contains(text,StringComparison.Ordinal));
        var search=Find<Button>(form,"Procurar atualização");
        var cancel=Find<Button>(form,"Cancelar operação");
        Button? Offer()=>Descendants(form).OfType<Button>().SingleOrDefault(b=>b.Visible&&b.Text.StartsWith("Atualizar para a versão",StringComparison.Ordinal));
        async Task Search(){search.PerformClick();await Wait(()=>search.Enabled,"search for updates");}

        var file=new byte[300_000];new Random(28).NextBytes(file);
        const string name="BordadoLab-99.0.0-win-x64.exe";
        string Json(string tag)=>$$"""[{"tag_name":"{{tag}}","draft":false,"body":"- Novidade sintética","assets":[{"name":"{{name}}","size":{{file.Length}},"digest":"sha256:{{Convert.ToHexString(SHA256.HashData(file))}}","browser_download_url":"https://github.com/c1c3ru/BordadoLab/releases/download/v99.0.0/{{name}}"}]}]""";
        string app=Path.Combine(Directory.CreateDirectory(Path.Combine(path,"instalado")).FullName,"BordadoLab.exe");
        File.WriteAllText(app,"antigo");
        string? reopened=null;
        Set("program",app);Set("reopen",new Action<string>(p=>reopened=p));

        Set("updates",new UpdateClient(new FakeReleases(Json("v0.0.1"),file)));
        await Search();
        Check(Offer()==null&&Says("última versão publicada"),"Up-to-date message.");
        var server=new FakeReleases(Json("v99.0.0"),file){Offline=true};
        Set("updates",new UpdateClient(server));
        await (Task)form.GetType().GetMethod("LookForUpdate",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(form,null)!;
        Check(Offer()==null&&Says("última versão publicada"),"An offline start must stay silent.");
        await Search();
        Check(Offer()==null&&Says("Confira a internet")&&Says("✕"),"Offline search message.");

        server.Offline=false;
        await (Task)form.GetType().GetMethod("LookForUpdate",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(form,null)!;
        var offer=Offer();
        Check(offer is {Enabled:true}&&offer.Text.Contains("99.0.0"),"The start must offer the new version.");
        NamedAndTabbable(offer!);
        AnswerUpdate(form,offer!,"Agora não");
        Check(search.Enabled&&File.ReadAllText(app)=="antigo"&&Says("Atualização adiada."),"Declining must change nothing.");

        server.Hold=true;
        AnswerUpdate(form,offer!,"Atualizar agora");
        await Wait(()=>cancel.Enabled,"download start");
        cancel.PerformClick();
        await Wait(()=>search.Enabled,"cancel download");
        Check(File.ReadAllText(app)=="antigo"&&Directory.GetFiles(Path.GetDirectoryName(app)!).Length==1&&reopened==null
            &&Says("o programa não mudou"),"Cancelling must leave the program untouched.");

        server.Hold=false;
        bool closed=false;form.FormClosed+=(_,_)=>closed=true;
        AnswerUpdate(form,offer!,"Atualizar agora");
        await Wait(()=>closed,"install and reopen");
        Check(File.ReadAllBytes(app).SequenceEqual(file)&&reopened==app
            &&Directory.GetFiles(Path.GetDirectoryName(app)!,"*-anterior.exe").Length==1,"The new version must replace the old one, which is kept.");
        Console.WriteLine("PASS update offer, offline start, decline, cancel, install and reopen");
    }

    private static void AnswerUpdate(Form owner,Button offer,string answer)
    {
        bool saw=false;Exception? error=null;
        using var timer=new System.Windows.Forms.Timer{Interval=30};
        timer.Tick+=(_,_)=>{
            var modal=Application.OpenForms.Cast<Form>().SingleOrDefault(f=>f!=owner&&f.Modal);
            if(modal==null)return;
            timer.Stop();saw=true;
            try{
                Check(modal.Text=="Atualizar o BordadoLab"&&Descendants(modal).OfType<TextBox>().Single().Text.Contains("Novidade sintética"),"Unexpected update dialog.");
                Find<Button>(modal,answer).PerformClick();
            }catch(Exception ex){error=ex;modal.DialogResult=DialogResult.Cancel;modal.Close();}
        };
        timer.Start();offer.PerformClick();timer.Stop();
        if(error!=null)throw error;
        Check(saw,"The update dialog did not open.");
    }
}
