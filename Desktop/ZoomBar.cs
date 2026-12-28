namespace BordadoLab.Desktop;

/// <summary>Botões de zoom. Com mais de uma prévia, todas mostram sempre a mesma parte do desenho.</summary>
internal sealed class ZoomBar : FlowLayoutPanel
{
    private readonly Label hint=new(){Text="Roda do mouse: zoom. Arraste para mover.",AutoSize=true,ForeColor=Color.DimGray,Margin=new Padding(6,8,3,3)};
    /// <summary>Em uma barra com largura definida pela janela, esconde a dica em vez de tomar outra linha da prévia.</summary>
    internal void FitHint()
    {
        int needed=Controls.Cast<Control>().Where(c=>c==hint||c.Visible).Sum(c=>c.PreferredSize.Width+c.Margin.Horizontal);
        hint.Visible=needed<=ClientSize.Width;
    }
    internal ZoomBar(params CachedPreview[] previews)
    {
        AutoSize=true;Margin=new Padding(0);
        var percent=new Label{Text="100%",AutoSize=true,MinimumSize=new Size(52,0),TextAlign=ContentAlignment.MiddleCenter,
            Margin=new Padding(3,8,3,3),AccessibleName="Zoom atual"};
        Controls.Add(Command("−","Diminuir zoom",()=>previews[0].ZoomBy(1/CachedPreview.ZoomStep)));
        Controls.Add(percent);
        Controls.Add(Command("+","Aumentar zoom",()=>previews[0].ZoomBy(CachedPreview.ZoomStep)));
        Controls.Add(Command("Ajustar à tela","Ajustar o desenho à tela",()=>previews[0].ResetView()));
        Controls.Add(hint);
        foreach(var source in previews)source.ViewChanged+=(_,_)=>{
            foreach(var other in previews)if(other!=source)other.SetView(source.View);
            percent.Text=$"{previews[0].View.Zoom*100:F0}%";
        };
    }
    private static Button Command(string text,string name,Action action)
    {
        var button=new ActionButton{Text=text,AccessibleName=name,MinimumSize=new Size(32,0)};
        button.Click+=(_,_)=>action();
        return button;
    }
}
