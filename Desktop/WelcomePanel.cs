using System.Drawing.Drawing2D;

namespace BordadoLab.Desktop;

/// <summary>Instruções na área da prévia enquanto não há desenho aberto. Não abre janela nem bloqueia o uso.</summary>
internal sealed class WelcomePanel : Panel
{
    internal ActionButton OpenArt {get;}=new(primary:true){Text="Abrir meu desenho…"};
    internal ActionButton OpenSample {get;}=new(){Text="Testar com o exemplo"};
    /// <summary>Volta à arte quando as instruções foram abertas pelo menu.</summary>
    internal ActionButton Back {get;}=new(){Text="Voltar ao desenho",Visible=false};
    private readonly TableLayoutPanel content=new(){Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,Padding=new Padding(12)};

    internal WelcomePanel()
    {
        AutoScroll=true;BackColor=Theme.Surface;ForeColor=Theme.Text;AccessibleName="Como usar o BordadoLab";
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        var zone=new DropZone();
        zone.Controls.Add(Words("Arraste seu desenho para cá",17,FontStyle.Bold));
        zone.Controls.Add(Words("CorelDRAW (.cdr), .dxf ou .plt",11));
        var actions=new FlowLayoutPanel{AutoSize=true,WrapContents=true,Anchor=AnchorStyles.None,Margin=new Padding(0,14,0,0)};
        actions.Controls.AddRange([OpenArt,OpenSample,Back]);zone.Controls.Add(actions);
        content.Controls.Add(zone);
        var tips=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true,Margin=new Padding(0,16,0,0)};
        tips.Controls.Add(Tip("Marque os materiais","Linha, lantejoulas ou miçangas, com as medidas em mm."));
        tips.Controls.Add(Tip("Converta e confira","Revise a prévia, a cobertura e o bastidor e salve o DST."));
        tips.Controls.Add(Tip("Vem do CorelDRAW?","Selecione tudo, desagrupe (Ctrl+U) e converta em curvas (Ctrl+Q) antes de salvar. Se o arquivo for recusado, exporte em DXF, em milímetros."));
        content.Controls.Add(tips);Controls.Add(content);
        SizeChanged+=(_,_)=>Center();content.SizeChanged+=(_,_)=>Center();
    }
    private void Center()
    {
        int top=Math.Max(0,(ClientSize.Height-content.Height)/2);
        if(Padding.Top!=top)Padding=new Padding(0,top,0,0);
    }
    private static Label Words(string text,float size,FontStyle style=FontStyle.Regular)=>
        new(){Text=text,AutoSize=true,Font=new Font("Segoe UI",size,style),Anchor=AnchorStyles.None,TextAlign=ContentAlignment.MiddleCenter,
            ForeColor=style==FontStyle.Bold?Theme.Text:Theme.Muted,Margin=new Padding(3,4,3,4)};
    private static TableLayoutPanel Tip(string title,string text)
    {
        var tip=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,Margin=new Padding(0,0,12,10)};
        tip.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,225));
        tip.Controls.Add(new Label{Text=title,AutoSize=true,Font=new Font("Segoe UI",10,FontStyle.Bold)});
        tip.Controls.Add(new Label{Text=text,AutoSize=true,ForeColor=Theme.Muted,Margin=new Padding(3,2,3,0)});
        return tip;
    }

    /// <summary>Área tracejada com o símbolo de enviar arquivo.</summary>
    private sealed class DropZone : TableLayoutPanel
    {
        internal DropZone()
        {
            Dock=DockStyle.Fill;AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;ColumnCount=1;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            BackColor=Theme.Back;Padding=new Padding(16,76,16,24);DoubleBuffered=true;ResizeRedraw=true;
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g=e.Graphics;Theme.Fill(g,this,Parent?.BackColor??Theme.Surface);g.SmoothingMode=SmoothingMode.AntiAlias;
            using var path=Theme.Rounded(ClientRectangle,LogicalToDeviceUnits(10));
            using var fill=new SolidBrush(BackColor);using var dash=new Pen(Theme.Outline,LogicalToDeviceUnits(1)){DashStyle=DashStyle.Dash};
            g.FillPath(fill,path);g.DrawPath(dash,path);
            float s=LogicalToDeviceUnits(34),x=(Width-s)/2f,y=LogicalToDeviceUnits(30),mid=x+s/2;
            using var pen=new Pen(Theme.Accent,LogicalToDeviceUnits(3)){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
            g.DrawLine(pen,mid,y,mid,y+s*.62f);
            g.DrawLines(pen,new PointF[]{new(mid-s*.26f,y+s*.26f),new(mid,y),new(mid+s*.26f,y+s*.26f)});
            g.DrawLines(pen,new PointF[]{new(x,y+s*.68f),new(x,y+s),new(x+s,y+s),new(x+s,y+s*.68f)});
        }
    }
}
