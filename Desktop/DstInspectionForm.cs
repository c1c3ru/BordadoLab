using System.ComponentModel;
using System.Drawing.Drawing2D;
using BordadoLab.Core;

namespace BordadoLab.Desktop;

internal sealed class DstInspectionForm : Form
{
    public DstInspectionForm(DstDocument document,string name)
    {
        Text="BordadoLab — inspeção DST (somente leitura)";
        Font=new Font("Segoe UI",10);MinimumSize=new Size(850,600);Size=new Size(1200,820);
        StartPosition=FormStartPosition.CenterParent;
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(12)};
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var header=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false};
        header.Controls.Add(new Label{Text=$"{Path.GetFileName(name)} — {document.Header.Label}",Font=new Font("Segoe UI",14,FontStyle.Bold),AutoSize=true});
        var counts=document.Events.GroupBy(e=>e.Kind).ToDictionary(g=>g.Key,g=>g.Count());
        int Count(DstEventKind k)=>counts.GetValueOrDefault(k);
        int zeroModeJumps=document.Events.Count(e=>e.Kind==DstEventKind.ModeJump&&e.Dx==0&&e.Dy==0);
        header.Controls.Add(new Label{Text=$"Dimensão observada: {(document.MaxX-document.MinX)/10.0:F1} × {(document.MaxY-document.MinY)/10.0:F1} mm | ST declarado: {document.Header.DeclaredCount?.ToString()??"—"} | registros físicos: {document.Events.Count:N0} (inclui fim)",AutoSize=true});
        header.Controls.Add(new Label{Text=$"Pontos: {Count(DstEventKind.Stitch):N0} | saltos: {Count(DstEventKind.Jump):N0} | saltos em modo especial: {Count(DstEventKind.ModeJump):N0} (zero: {zeroModeJumps:N0})",AutoSize=true});
        header.Controls.Add(new Label{Text=$"Alternâncias: {Count(DstEventKind.ModeToggle)} | cor: {Count(DstEventKind.ColorChange)} | fim: {Count(DstEventKind.End)} | CO declarado: {document.Header.DeclaredColors?.ToString()??"—"}",AutoSize=true});
        root.Controls.Add(header,0,0);
        var checks=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true};
        var showMoves=new CheckBox{Text="Mostrar saltos",Checked=false,AutoSize=true};
        var showSpecial=new CheckBox{Text="Mostrar saltos em modo especial",Checked=true,AutoSize=true};
        checks.Controls.Add(showMoves);checks.Controls.Add(showSpecial);
        root.Controls.Add(checks,0,1);
        var canvas=new DstPreviewCanvas(document){Dock=DockStyle.Fill,AccessibleName="Prévia DST somente leitura"};
        root.Controls.Add(canvas,0,2);
        var notes=new List<string>{
            $"Limites do cabeçalho: {Describe(document.BoundsMatch)}; posição final: {Describe(document.EndMatches)}.",
            "Verde: pontos com deslocamento; cinza tracejado: saltos; roxo: saltos em modo especial; círculos: alternâncias. Saltos zero são contados, não desenhados.",
            "A visualização não prova acionamento, número de lantejoulas, corte ou compatibilidade com a DAHAO."
        };
        if(document.CountDiffers)notes.Insert(0,"Atenção: ST não coincide com a contagem física (com/sem fim). Todos os registros foram preservados.");
        if(document.Events[^1].SpecialMode)notes.Insert(0,"Atenção: modo especial ainda ativo no fim.");
        if(document.Header.DeclaredColors is int co&&co!=Count(DstEventKind.ColorChange))notes.Insert(0,"Atenção: CO e registros de cor divergem.");
        var footer=new Label{Text=string.Join("\n",notes),AutoSize=true,ForeColor=Color.DarkSlateGray,MaximumSize=new Size(1000,0)};
        root.Controls.Add(footer,0,3);Controls.Add(root);
        showMoves.CheckedChanged+=(_,_)=>{canvas.ShowJumps=showMoves.Checked;canvas.Invalidate();};
        showSpecial.CheckedChanged+=(_,_)=>{canvas.ShowSpecial=showSpecial.Checked;canvas.Invalidate();};
        root.SizeChanged+=(_,_)=>{
            int width=Math.Max(100,root.ClientSize.Width-32);
            footer.MaximumSize=new Size(width,0);
            foreach(var label in header.Controls.OfType<Label>())label.MaximumSize=new Size(width,0);
        };
    }
    private static string Describe(bool? value)=>value is true?"coincidem":value is false?"divergem":"não declarados";
}

internal sealed class DstPreviewCanvas : Control
{
    private readonly DstDocument document;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowJumps {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowSpecial {get;set;}=true;
    public DstPreviewCanvas(DstDocument document){
        this.document=document;DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.White;
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);if(Width<80||Height<80)return;
        double w=Math.Max(1,document.MaxX-document.MinX),h=Math.Max(1,document.MaxY-document.MinY);
        double scale=Math.Min((Width-64)/w,(Height-64)/h);
        double ox=(Width-w*scale)/2,oy=(Height-h*scale)/2;
        PointF Map(int x,int y)=>new((float)(ox+(x-document.MinX)*scale),(float)(oy+(document.MaxY-y)*scale));
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using var stitches=new GraphicsPath();using var jumps=new GraphicsPath();using var special=new GraphicsPath();
        using var modePen=new Pen(Color.DarkViolet,1.4f);
        using var stitchPen=new Pen(Color.Teal,1);
        using var jumpPen=new Pen(Color.DarkGray,1){DashStyle=DashStyle.Dash};
        using var specialPen=new Pen(Color.DarkViolet,1.2f){DashStyle=DashStyle.Dot};
        foreach(var item in document.Events){
            var p=Map(item.X,item.Y);
            if(item.Kind==DstEventKind.ModeToggle){
                g.DrawEllipse(modePen,p.X-2,p.Y-2,4,4);continue;
            }
            if(item.Dx==0&&item.Dy==0)continue;
            GraphicsPath? path=item.Kind switch{
                DstEventKind.Stitch=>stitches,
                DstEventKind.Jump when ShowJumps=>jumps,
                DstEventKind.ModeJump when ShowSpecial=>special,
                _=>null
            };
            if(path==null)continue;
            path.StartFigure();path.AddLine(Map(item.X-item.Dx,item.Y-item.Dy),p);
        }
        if(jumps.PointCount>0)g.DrawPath(jumpPen,jumps);
        if(stitches.PointCount>0)g.DrawPath(stitchPen,stitches);
        if(special.PointCount>0)g.DrawPath(specialPen,special);
        double ruler=100;
        if(ruler*scale>Width/3)ruler=10;if(ruler*scale>Width/3)ruler=1;
        float len=(float)(ruler*scale);
        g.DrawLine(Pens.Gray,16,Height-18,16+len,Height-18);
        g.DrawString($"{ruler/10:g} mm",Font,Brushes.DimGray,16,Height-38);
    }
}
