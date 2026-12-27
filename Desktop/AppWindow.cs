namespace BordadoLab.Desktop;

/// <summary>Base das janelas. As medidas do código valem em 100% e acompanham a escala do Windows;
/// a janela nunca abre maior que a área útil da tela.</summary>
internal class AppWindow : Form
{
    protected static readonly Color Accent=Color.FromArgb(45,91,151);
    private Action? wrap;

    internal AppWindow()
    {
        // A escala é aplicada uma única vez em OnLoad, com todos os controles já criados.
        AutoScaleMode=AutoScaleMode.None;
        Font=new Font("Segoe UI",10);
    }

    /// <summary>Destaca a ação principal; em alto contraste, mantém as cores do Windows.</summary>
    protected static void Highlight(Button button){
        if(SystemInformation.HighContrast)return;
        button.FlatStyle=button.Enabled?FlatStyle.Flat:FlatStyle.Standard;
        button.BackColor=button.Enabled?Accent:Color.Empty;
        button.ForeColor=button.Enabled?Color.White:Color.Empty;
        button.UseVisualStyleBackColor=!button.Enabled;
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
            if(child is Label or FlowLayoutPanel{WrapContents:true})child.MaximumSize=new Size(available,0);
            if(child is CheckBox box)Limit(box,available);
            if(child is Panel)Limit(child,available-child.Padding.Horizontal);
        }
    }

    // A caixa de seleção limitada em largura quebra o texto, mas não aumenta a própria altura.
    private static void Limit(CheckBox box,int available)
    {
        box.MinimumSize=box.MaximumSize=Size.Empty;
        var line=box.GetPreferredSize(Size.Empty);
        if(line.Width<=available)return;
        var text=TextRenderer.MeasureText(box.Text,box.Font);
        int width=available-(line.Width-text.Width);
        int height=TextRenderer.MeasureText(box.Text,box.Font,new Size(width,0),TextFormatFlags.WordBreak).Height;
        box.MaximumSize=new Size(available,0);
        box.MinimumSize=new Size(available,line.Height-text.Height+height);
    }
    protected void RefreshWrap()=>wrap?.Invoke();

    private static IEnumerable<ColumnHeader> Columns(Control parent)=>parent.Controls.Cast<Control>()
        .SelectMany(c=>c is ListView list?list.Columns.Cast<ColumnHeader>():Columns(c));
    // O conteúdo automático já nasce com a fonte ampliada; sem encolher, seria ampliado duas vezes.
    private static void ShrinkToContent(Control parent)
    {
        foreach(Control child in parent.Controls){
            if(child is Button{AutoSize:true} button)button.AutoSizeMode=AutoSizeMode.GrowAndShrink;
            if(child is FlowLayoutPanel{AutoSize:true} panel)panel.AutoSizeMode=AutoSizeMode.GrowAndShrink;
            ShrinkToContent(child);
        }
    }
    private void ApplyScale()
    {
        float factor=DeviceDpi/96f;
        if(factor==1)return;
        ShrinkToContent(this);
        var columns=Columns(this).Select(c=>(Column:c,c.Width)).ToArray();
        Scale(new SizeF(factor,factor));
        foreach(var (column,width) in columns)column.Width=(int)Math.Round(width*factor);
        if(StartPosition==FormStartPosition.CenterScreen)CenterToScreen();
    }

    protected override void OnLoad(EventArgs e)
    {
        ApplyScale();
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
