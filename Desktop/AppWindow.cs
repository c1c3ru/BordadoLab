namespace BordadoLab.Desktop;

/// <summary>Base das janelas. As medidas do código valem em 100% e acompanham a escala do Windows;
/// a janela nunca abre maior que a área útil da tela.</summary>
internal class AppWindow : Form
{
    private Action? wrap;

    internal AppWindow()
    {
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        Font=new Font("Segoe UI",10);
    }

    /// <summary>Quebra os textos de <paramref name="content"/> na largura de <paramref name="area"/>.</summary>
    protected void WrapText(Control area,Control content)
    {
        void Apply()
        {
            int width=area.ClientSize.Width-area.Padding.Horizontal;
            // Reservar a barra evita que o texto alterne entre caber e não caber.
            if(area is ScrollableControl{AutoScroll:true})width=area.Width-area.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth;
            Limit(content,width);
        }
        area.SizeChanged+=(_,_)=>Apply();
        wrap+=Apply;
    }
    private static void Limit(Control parent,int width)
    {
        foreach(Control child in parent.Controls){
            int available=Math.Max(80,width-child.Margin.Horizontal);
            if(child is Label or CheckBox or FlowLayoutPanel{WrapContents:true})child.MaximumSize=new Size(available,0);
            if(child is Panel)Limit(child,available-child.Padding.Horizontal);
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var screen=Screen.FromControl(this).WorkingArea;
        if(AutoSize){
            // Diálogo que cresce com o conteúdo: passar a rolar quando atingir a tela.
            Padding=new Padding(0,0,SystemInformation.VerticalScrollBarWidth,0);
            MaximumSize=screen.Size;AutoScroll=true;
            SizeChanged+=(_,_)=>KeepVisible();
        }else{
            MinimumSize=new Size(Math.Min(MinimumSize.Width,screen.Width),Math.Min(MinimumSize.Height,screen.Height));
            Size=new Size(Math.Min(Width,screen.Width),Math.Min(Height,screen.Height));
        }
        wrap?.Invoke();
        KeepVisible();
    }
    protected override void OnShown(EventArgs e){KeepVisible();base.OnShown(e);}

    private void KeepVisible()
    {
        if(WindowState!=FormWindowState.Normal)return;
        var screen=Screen.FromControl(this).WorkingArea;
        Location=new Point(Math.Max(screen.Left,Math.Min(Left,screen.Right-Width)),
            Math.Max(screen.Top,Math.Min(Top,screen.Bottom-Height)));
    }
}
