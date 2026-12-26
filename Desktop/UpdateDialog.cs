using BordadoLab.Core;

namespace BordadoLab.Desktop;

/// <summary>Mostra o que muda antes de baixar e trocar o programa.</summary>
internal sealed class UpdateDialog : AppWindow
{
    public UpdateDialog(UpdateInfo update,Version current)
    {
        Text="Atualizar o BordadoLab";StartPosition=FormStartPosition.CenterParent;
        AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;FormBorderStyle=FormBorderStyle.FixedDialog;
        MinimizeBox=MaximizeBox=false;
        var panel=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(14)};
        void Add(string text,FontStyle style=FontStyle.Regular)=>panel.Controls.Add(new Label{Text=text,AutoSize=true,
            MaximumSize=new Size(460,0),Font=new Font("Segoe UI",10,style),Margin=new Padding(3,3,3,8)});
        Add($"Versão {update.Version} disponível",FontStyle.Bold);
        Add($"Você usa a {current}. O download tem {Math.Max(1,Math.Round(update.Size/1048576d)):N0} MB. O que mudou:");
        panel.Controls.Add(new TextBox{Text=update.Notes.Replace("**","").ReplaceLineEndings(),AccessibleName="Novidades da versão",
            Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Size=new Size(460,180),BackColor=SystemColors.Window});
        Add("O programa será reaberto ao terminar e o desenho atual será fechado. A versão anterior fica guardada na mesma pasta.");
        var ok=new Button{Text="Atualizar agora",AutoSize=true,DialogResult=DialogResult.OK};
        var cancel=new Button{Text="Agora não",AutoSize=true,DialogResult=DialogResult.Cancel};
        var actions=new FlowLayoutPanel{AutoSize=true,WrapContents=false};
        actions.Controls.Add(ok);actions.Controls.Add(cancel);panel.Controls.Add(actions);
        Controls.Add(panel);AcceptButton=ok;CancelButton=cancel;ActiveControl=ok;
    }
}
