using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace BordadoLab.Desktop;

/// <summary>Cartão de cantos arredondados que organiza o conteúdo em linhas e colunas.</summary>
internal sealed class Card : TableLayoutPanel
{
    private Color border=Theme.Border;
    internal Card()
    {
        AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;Dock=DockStyle.Fill;ColumnCount=1;
        BackColor=Theme.Surface;Padding=new Padding(14,10,14,10);Margin=new Padding(0,0,0,8);
        DoubleBuffered=true;ResizeRedraw=true;
    }
    internal void Recolor(Color back,Color line){BackColor=back;border=line;Invalidate();}
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        Theme.Fill(e.Graphics,this,Parent?.BackColor??Theme.Back);
        Theme.Box(e.Graphics,ClientRectangle,LogicalToDeviceUnits(8),BackColor,border);
    }
}

/// <summary>Botão da janela principal. Com um menu em <see cref="Control.ContextMenuStrip"/>, o clique o abre.</summary>
internal sealed class ActionButton : Button
{
    private readonly bool primary;
    private bool hover,pressed;
    internal ActionButton(bool primary=false)
    {
        this.primary=primary;AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;Margin=new Padding(3);
        if(primary)Font=new Font("Segoe UI",11,FontStyle.Bold);
    }
    private int Arrow=>ContextMenuStrip==null?0:LogicalToDeviceUnits(18);
    public override Size GetPreferredSize(Size proposed)
    {
        var text=TextRenderer.MeasureText(Text,Font);
        return Theme.Fit(this,new(text.Width+LogicalToDeviceUnits(18)+Arrow,text.Height+LogicalToDeviceUnits(12)));
    }
    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if(ContextMenuStrip is not { } menu)return;
        menu.Font=Font;menu.ShowImageMargin=false;
        // Sem espaço embaixo, abrir para cima em vez de cobrir o botão.
        bool below=PointToScreen(new Point(0,Height)).Y+menu.PreferredSize.Height<=Screen.FromControl(this).WorkingArea.Bottom;
        menu.Show(this,new Point(0,below?Height:0),below?ToolStripDropDownDirection.BelowRight:ToolStripDropDownDirection.AboveRight);
        // Aberto pelo teclado, o menu já nasce com o primeiro comando disponível marcado.
        if(ShowFocusCues)menu.Items.OfType<ToolStripMenuItem>().FirstOrDefault(i=>i.Enabled)?.Select();
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=true;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;Theme.Fill(g,this,Parent?.BackColor??Theme.Back);
        bool strong=primary&&Enabled,contrast=SystemInformation.HighContrast;
        Color fill=strong?Theme.Accent:Enabled?Theme.Surface:Theme.Back;
        if(!contrast&&Enabled&&(hover||pressed))fill=strong?ControlPaint.Dark(fill,pressed?.08f:0f):Color.FromArgb(pressed?222:234,pressed?230:239,pressed?241:247);
        Color text=strong?Theme.OnAccent:Enabled?Theme.Text:Theme.Disabled;
        Theme.Box(g,ClientRectangle,LogicalToDeviceUnits(6),fill,strong?fill:Enabled?Theme.Outline:Theme.Border);
        var area=ClientRectangle;area.Width-=Arrow;
        TextRenderer.DrawText(g,Text,Font,area,text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        if(Arrow>0){
            float size=LogicalToDeviceUnits(4),x=area.Right+size,y=Height/2f;
            using var brush=new SolidBrush(text);
            g.FillPolygon(brush,new PointF[]{new(x-size,y-size/2),new(x+size,y-size/2),new(x,y+size/2+1)});
        }
        if(Focused&&ShowFocusCues){
            int inset=LogicalToDeviceUnits(3);
            using var ring=Theme.Rounded(RectangleF.Inflate(ClientRectangle,-inset,-inset),LogicalToDeviceUnits(4));
            using var pen=new Pen(strong?Theme.OnAccent:Theme.Accent,LogicalToDeviceUnits(2));
            g.SmoothingMode=SmoothingMode.AntiAlias;g.DrawPath(pen,ring);
        }
    }
}

/// <summary>Caixa de seleção com aparência de chave. A posição e o ✓ indicam o estado, além da cor.</summary>
internal sealed class Switch : CheckBox
{
    private readonly Mark mark;
    internal Switch(Mark mark=Mark.None){this.mark=mark;AutoSize=true;Dock=DockStyle.Fill;Margin=new Padding(0,2,0,2);}
    private int Indent=>mark==Mark.None?0:LogicalToDeviceUnits(24);
    private Size Track=>new(LogicalToDeviceUnits(40),LogicalToDeviceUnits(22));
    public override Size GetPreferredSize(Size proposed)
    {
        var text=TextRenderer.MeasureText(Text,Font);
        return Theme.Fit(this,new(Indent+text.Width+LogicalToDeviceUnits(10)+Track.Width,Math.Max(text.Height,Track.Height)+LogicalToDeviceUnits(4)));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;Theme.Fill(g,this,BackColor);
        int icon=LogicalToDeviceUnits(14);
        if(mark!=Mark.None)Theme.Draw(g,mark,new(0,(Height-icon)/2f,icon,icon));
        Color text=Enabled?Theme.Text:Theme.Disabled;
        int width=Width-Indent-Track.Width-LogicalToDeviceUnits(8);
        int height=TextRenderer.MeasureText(Text,Font,new(width,0),TextFormatFlags.WordBreak).Height;
        var words=new Rectangle(Indent,Math.Max(0,(Height-height)/2),width,height);
        TextRenderer.DrawText(g,Text,Font,words,text,TextFormatFlags.WordBreak);
        var track=new RectangleF(Width-Track.Width-1,(Height-Track.Height)/2f,Track.Width,Track.Height);
        Color line=Enabled?Theme.Outline:Theme.Border;
        Theme.Box(g,track,track.Height/2,Checked&&Enabled?Theme.Accent:Theme.Surface,Checked&&Enabled?Theme.Accent:line,LogicalToDeviceUnits(1));
        float gap=LogicalToDeviceUnits(4),knob=track.Height-2*gap;
        using var brush=new SolidBrush(Checked&&Enabled?Theme.OnAccent:line);
        g.FillEllipse(brush,Checked?track.Right-gap-knob:track.X+gap,track.Y+gap,knob,knob);
        if(Checked)Theme.Check(g,new(track.X+gap,track.Y+gap/2,track.Height-gap,track.Height-gap),Enabled?Theme.OnAccent:line,LogicalToDeviceUnits(2));
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(words,0,LogicalToDeviceUnits(1)),text,BackColor);
    }
}

internal enum StepState { Pending, Current, Done }

/// <summary>Etapa da barra superior: número, ou ✓ quando concluída, nome e ligação com a próxima.</summary>
internal sealed class StepLabel : Label
{
    private readonly int number;
    private readonly bool last;
    private StepState state;
    internal StepLabel(int number,string name,bool last)
    {
        this.number=number;this.last=last;Text=name;AutoSize=true;Margin=new Padding(0);UseMnemonic=false;
        Font=new Font("Segoe UI",10,FontStyle.Bold);Mark(StepState.Pending);
    }
    internal void Mark(StepState value)
    {
        state=value;Invalidate();
        AccessibleName=$"{number}. {Text}: {value switch{StepState.Done=>"concluída",StepState.Current=>"etapa atual",_=>"pendente"}}";
    }
    private int Circle=>LogicalToDeviceUnits(24);
    private int Space=>LogicalToDeviceUnits(6);
    public override Size GetPreferredSize(Size proposed)
    {
        var text=TextRenderer.MeasureText(Text,Font);
        return new(Circle+Space+text.Width+(last?0:LogicalToDeviceUnits(36)),Math.Max(Circle,text.Height)+LogicalToDeviceUnits(4));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        var circle=new RectangleF(0,(Height-Circle)/2f,Circle,Circle);
        var (fill,line,sign,name)=state switch{
            StepState.Done=>(Theme.GoodBack,Theme.Good,Theme.Good,Theme.Good),
            StepState.Current=>(Theme.Accent,Theme.Accent,Theme.OnAccent,Theme.Text),
            _=>(Theme.Surface,Theme.Outline,Theme.Muted,Theme.Muted)};
        Theme.Box(g,circle,Circle/2f,fill,line);
        if(state==StepState.Done)Theme.Check(g,circle,sign,LogicalToDeviceUnits(2));
        else TextRenderer.DrawText(g,number.ToString(),Font,Rectangle.Round(circle),sign,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
        int width=TextRenderer.MeasureText(Text,Font).Width;
        TextRenderer.DrawText(g,Text,Font,new Rectangle(Circle+Space,0,width,Height),name,TextFormatFlags.VerticalCenter);
        if(last)return;
        using var pen=new Pen(Theme.Border);
        g.DrawLine(pen,Circle+Space+width+Space,Height/2,Width-Space*2,Height/2);
    }
}

/// <summary>Item da legenda, com o mesmo símbolo usado no material.</summary>
internal sealed class MarkLabel : Label
{
    private readonly Mark mark;
    internal MarkLabel(Mark mark,string text)
    {
        this.mark=mark;Text=text;AutoSize=true;Margin=new Padding(3,2,10,2);
    }
    /// <summary>Mostra o símbolo como a peça aparece na visão realista da prévia.</summary>
    internal void Realistic(bool value){if(real==value)return;real=value;Invalidate();}
    private bool real;
    private int Space=>LogicalToDeviceUnits(18);
    public override Size GetPreferredSize(Size proposed){var text=TextRenderer.MeasureText(Text,Font);return new(text.Width+Space,text.Height+LogicalToDeviceUnits(2));}
    protected override void OnPaint(PaintEventArgs e)
    {
        int size=LogicalToDeviceUnits(12);
        if(real&&mark is (Mark.Sequin or Mark.Bead)){
            e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            RealisticPieces.Piece(e.Graphics,mark==Mark.Bead,new(1+size/2f,Height/2f),new(1,0),size/2f);
        }
        else Theme.Draw(e.Graphics,mark,new(1,(Height-size)/2f,size,size));
        TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(Space,0,Width-Space,Height),Theme.Muted,TextFormatFlags.VerticalCenter);
    }
}

/// <summary>Barra em centésimos de mm ligada a um campo de número. A barra alcança só a faixa de uso; o campo aceita o resto.</summary>
internal sealed class Slider : TrackBar
{
    private readonly NumericUpDown input;
    internal Slider(NumericUpDown input,decimal least,decimal most)
    {
        this.input=input;AutoSize=false;TickStyle=TickStyle.None;Anchor=AnchorStyles.Left|AnchorStyles.Right;
        Height=28;Margin=new Padding(0);BackColor=Theme.Surface;SmallChange=5;LargeChange=25;
        Reach(least,most);
        input.ValueChanged+=(_,_)=>Follow();
        // Só o operador dispara este evento: acompanhar o campo não o altera de volta.
        Scroll+=(_,_)=>input.Value=Math.Clamp(Value/100m,input.Minimum,input.Maximum);
    }
    /// <summary>Muda a faixa da barra. O começo é arredondado para cima: ela nunca oferece menos que o mínimo.</summary>
    internal void Reach(decimal least,decimal most){SetRange((int)Math.Ceiling(least*100),(int)Math.Floor(most*100));Follow();}
    private void Follow()=>Value=Math.Clamp((int)Math.Round(input.Value*100),Minimum,Maximum);
    protected override void WndProc(ref Message m){if(!Wheel.Passed(this,ref m))base.WndProc(ref m);}
}

/// <summary>Menu de uma escolha entre as opções dadas, na ordem da enumeração ou da lista.</summary>
internal sealed class Choice : ComboBox
{
    internal Choice(string name,params string[] options)
    {
        AccessibleName=name;DropDownStyle=ComboBoxStyle.DropDownList;Anchor=AnchorStyles.Left|AnchorStyles.Right;Margin=new Padding(3);
        Items.AddRange(options);SelectedIndex=0;
    }
    protected override void WndProc(ref Message m){if(!Wheel.Passed(this,ref m))base.WndProc(ref m);}
}

/// <summary>Rolar o painel com o ponteiro sobre um campo não pode mudar uma medida: sem foco, a roda vai para o painel.</summary>
internal static class Wheel
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window,int message,IntPtr key,IntPtr data);
    internal static bool Passed(Control control,ref Message m)
    {
        const int MouseWheel=0x20A;
        if(m.Msg!=MouseWheel||control.Focused||control.Parent is not { } parent)return false;
        m.Result=SendMessage(parent.Handle,m.Msg,m.WParam,m.LParam);return true;
    }
}
