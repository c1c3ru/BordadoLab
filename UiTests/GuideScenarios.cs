namespace BordadoLab.UiTests;

internal static partial class Program
{
    /// <summary>Boas-vindas, etapas, retorno das mensagens e conversão em um clique.</summary>
    private static async Task ExerciseGuide(Form form,string path)
    {
        var sample=Item(form,"Abrir exemplo");
        var convert=Find<Button>(form,"Converter para bordadeira…");
        var help=Item(form,"Como usar");
        var start=Find<Button>(form,"Testar com o exemplo");
        var line=Item(form,"Salvar DST experimental (linha)…");
        var decorations=Item(form,"Salvar DST de adornos (teste)…");
        var thread=Find<CheckBox>(form,"Linha (Tatami)");
        var sequin=Find<CheckBox>(form,"Lantejoulas");
        var bead=Find<CheckBox>(form,"Miçangas");
        var reserve=Find<CheckBox>(form,"Reservar 0,2 mm por lado para DST");
        var preview=Descendants(form).Single(c=>c.AccessibleName=="Prévia do desenho");
        bool Says(string text)=>Descendants(form).OfType<Label>().Any(l=>l.Visible&&l.Text.Contains(text,StringComparison.Ordinal));
        void Steps(string expected){
            string actual=string.Join("|",Descendants(form).OfType<Label>().Where(l=>l.AccessibleName?.Contains(". ")==true)
                .Select(l=>l.AccessibleName!.Split(": ")).OrderBy(n=>n[0]).Select(n=>n[1]));
            Check(actual==expected,$"Steps: {actual}; expected {expected}");
        }

        string invalid=Path.Combine(path,"guide-invalid.plt");
        File.WriteAllText(invalid,"IN;UNSUPPORTED;");
        await LoadSelectedFile(form,invalid);
        Check(Says("✕ Não foi possível concluir")&&Says("Importação recusada"),"An error must have its own heading.");
        Check(start.Visible&&start.Enabled&&!preview.Visible&&!help.Enabled&&!convert.Enabled,"Welcome must replace the empty preview.");
        Steps("etapa atual|pendente|pendente|pendente");

        start.PerformClick();
        await Wait(()=>sample.Enabled&&thread.Enabled,"sample from the welcome area");
        Check(!start.Visible&&preview.Visible&&Says("✓ Pronto"),"Welcome must give way to the art.");
        Steps("concluída|etapa atual|pendente|pendente");
        help.PerformClick();
        Check(start.Visible&&!preview.Visible&&help.Text=="Voltar ao desenho","Instructions must be available later.");
        help.PerformClick();
        Check(!start.Visible&&preview.Visible&&thread.Enabled,"Returning must keep the art.");
        help.PerformClick();
        var back=Find<Button>(form,"Voltar ao desenho");NamedAndTabbable(back);back.PerformClick();
        Check(!start.Visible&&preview.Visible,"The instructions need their own way back.");

        // Linha: um clique simula e chega à revisão de cobertura; cancelar mantém o resultado.
        thread.Checked=true;
        Steps("concluída|concluída|etapa atual|pendente");
        await ConvertAndCancel(form,convert);
        await Wait(()=>sample.Enabled&&line.Enabled,"line conversion");
        Steps("concluída|concluída|etapa atual|pendente");
        // Conferir só termina quando o operador fecha a revisão de cobertura, não ao simular.
        form.BeginInvoke(Find<Button>(form,"Revisar cobertura…").PerformClick);
        Find<Button>(await Modal(form,"Cobertura da arte"),"Fechar").PerformClick();
        await Wait(()=>form.CanFocus,"close the coverage review");
        Steps("concluída|concluída|concluída|etapa atual");

        // Adornos: a reserva obrigatória é marcada à vista, e o mapeamento continua exigido.
        thread.Checked=false;sequin.Checked=bead.Checked=true;reserve.Checked=false;
        Steps("concluída|concluída|etapa atual|pendente");
        await ConvertAndCancel(form,convert);
        await Wait(()=>sample.Enabled&&decorations.Enabled,"decoration conversion");
        Check(reserve.Checked,"Conversion must show the required reserve.");
        CancelDecoration(form,convert.PerformClick);
        Check(decorations.Enabled,"Canceling the mapping must preserve the plan.");
        Console.WriteLine("PASS welcome area, step states, message headings and one-click conversion");
    }

    // A simulação é assíncrona: a revisão só aparece depois que o clique retorna.
    private static async Task ConvertAndCancel(Form owner,Button convert)
    {
        bool saw=false;Exception? error=null;
        using var timer=new System.Windows.Forms.Timer{Interval=30};
        timer.Tick+=(_,_)=>{
            var modal=Application.OpenForms.Cast<Form>().SingleOrDefault(f=>f!=owner&&f.Modal);
            if(modal==null)return;
            timer.Stop();
            try{
                Check(modal.Text.StartsWith("Cobertura da arte",StringComparison.Ordinal),"Unexpected first dialog: "+modal.Text);
                Find<Button>(modal,"Cancelar e revisar").PerformClick();
            }catch(Exception ex){error=ex;modal.DialogResult=DialogResult.Cancel;modal.Close();}
            saw=true;
        };
        timer.Start();convert.PerformClick();
        await Wait(()=>saw,"coverage review from the conversion");
        if(error!=null)throw error;
    }
}
