namespace BordadoLab.Desktop;

/// <summary>Instruções na área da prévia enquanto não há desenho aberto. Não abre janela nem bloqueia o uso.</summary>
internal sealed class WelcomePanel : FlowLayoutPanel
{
    internal Button OpenArt {get;}=new(){Text="Abrir meu desenho…",AutoSize=true};
    internal Button OpenSample {get;}=new(){Text="Testar com o exemplo",AutoSize=true};

    internal WelcomePanel()
    {
        FlowDirection=FlowDirection.TopDown;WrapContents=false;AutoScroll=true;
        BackColor=SystemColors.Window;ForeColor=SystemColors.WindowText;Padding=new Padding(20);
        AccessibleName="Como usar o BordadoLab";
        Add("Do desenho ao bordado em 4 passos",15,FontStyle.Bold);
        Add("1. Abra ou arraste para esta janela um desenho CDR (CorelDRAW), DXF ou PLT.");
        Add("2. Marque os materiais: linha, lantejoulas ou miçangas.");
        Add("3. Clique em Converter para bordadeira e confira a prévia.");
        Add("4. Revise a cobertura e o bastidor e salve o arquivo DST.");
        var actions=new FlowLayoutPanel{AutoSize=true,WrapContents=true,Margin=new Padding(0,12,0,12)};
        actions.Controls.Add(OpenArt);actions.Controls.Add(OpenSample);Controls.Add(actions);
        Add("Vem do CorelDRAW?",10,FontStyle.Bold);
        Add("Antes de salvar o CDR, selecione tudo, desagrupe (Ctrl+U) e converta em curvas (Ctrl+Q). Se o arquivo for recusado, exporte em DXF, em milímetros.");
        Add("O DST gerado ainda é experimental: use para análise, não na máquina.");
    }
    private void Add(string text,float size=10,FontStyle style=FontStyle.Regular)=>
        Controls.Add(new Label{Text=text,AutoSize=true,Font=new Font("Segoe UI",size,style),Margin=new Padding(3,4,3,6)});
}
