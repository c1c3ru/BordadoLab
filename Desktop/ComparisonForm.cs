using BordadoLab.Core;

namespace BordadoLab.Desktop;

internal sealed class ComparisonForm : Form
{
    private readonly DrawingComparison comparison;
    private readonly PreviewCanvas dxf=new(){Dock=DockStyle.Fill};
    private readonly PreviewCanvas plt=new(){Dock=DockStyle.Fill};
    private readonly ComboBox mode=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=150};
    private readonly Label delta=new(){AutoSize=true};

    public ComparisonForm(DrawingComparison comparison,string dxfName,string pltName,
        double spacing,double length,double diameter,double gap)
    {
        this.comparison=comparison;
        Text="BordadoLab — comparação DXF / PLT";
        Font=new Font("Segoe UI",10);
        MinimumSize=new Size(860,600);Size=new Size(1280,820);
        StartPosition=FormStartPosition.CenterParent;
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=4,Padding=new Padding(12)};
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var header=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false};
        header.Controls.Add(new Label{Text="Comparação de desenhos (mm)",Font=new Font("Segoe UI",16,FontStyle.Bold),AutoSize=true});
        header.Controls.Add(new Label{Text="Mesma escala e origem do desenho. Sem alinhamento automático.",AutoSize=true});
        header.Controls.Add(new Label{Text=$"Tatami: espaçamento {spacing:F2} mm • ponto máx. {length:F2} mm    |    Lantejoulas: Ø {diameter:F2} mm • folga {gap:F2} mm",AutoSize=true});
        var row=new FlowLayoutPanel{AutoSize=true};
        row.Controls.Add(new Label{Text="Exibir:",AutoSize=true,Margin=new Padding(3,7,3,3)});
        mode.AccessibleName="Tipo de preenchimento comparado";
        mode.Items.AddRange(new object[]{"Contornos","Tatami — linha","Lantejoulas"});
        mode.SelectedIndex=1;
        row.Controls.Add(mode);header.Controls.Add(row);
        root.Controls.Add(header,0,0);root.SetColumnSpan(header,2);
        var dxfMetrics=Metrics("DXF",dxfName,comparison.Dxf,dxf);
        var pltMetrics=Metrics("PLT",pltName,comparison.Plt,plt);
        root.Controls.Add(dxfMetrics,0,1);root.Controls.Add(pltMetrics,1,1);
        root.Controls.Add(dxf,0,2);root.Controls.Add(plt,1,2);
        var footer=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false};
        var a=comparison.Dxf;var b=comparison.Plt;
        delta.Text=$"Diferença PLT − DXF: largura {b.Bounds.Width-a.Bounds.Width:+0.000;-0.000;0.000} mm | altura {b.Bounds.Height-a.Bounds.Height:+0.000;-0.000;0.000} mm | fechados {b.Drawing.ClosedCount-a.Drawing.ClosedCount:+0;-0;0} | abertos {b.Drawing.OpenCount-a.Drawing.OpenCount:+0;-0;0}";
        footer.Controls.Add(delta);
        footer.Controls.Add(new Label{Text="Azul: fechado · Vermelho tracejado: aberto (excluído) · Verde: simulação. Comparação visual, não certificado de equivalência.",AutoSize=true});
        root.Controls.Add(footer,0,3);root.SetColumnSpan(footer,2);
        root.SizeChanged+=(_,_)=>{
            int full=Math.Max(100,root.ClientSize.Width-32);
            foreach(var label in header.Controls.OfType<Label>().Concat(footer.Controls.OfType<Label>()))
                label.MaximumSize=new Size(full,0);
            dxfMetrics.MaximumSize=new Size(Math.Max(100,full/2-12),0);
            pltMetrics.MaximumSize=dxfMetrics.MaximumSize;
        };
        Controls.Add(root);
        mode.SelectedIndexChanged+=(_,_)=>ApplyMode();
        dxf.SizeChanged+=(_,_)=>RefreshScale();
        plt.SizeChanged+=(_,_)=>RefreshScale();
        Shown+=(_,_)=>RefreshScale();
        ApplyMode();
    }

    private static Label Metrics(string title,string name,ComparisonSide side,PreviewCanvas canvas)
    {
        var metrics=new Label{AutoSize=true,Text=$"{title} — {Path.GetFileName(name)}\n" +
            $"{side.Bounds.Width:F3} × {side.Bounds.Height:F3} mm  |  origem mín. ({side.Bounds.MinX:F3}; {side.Bounds.MinY:F3})\n" +
            $"{side.Drawing.ClosedCount} fechados · {side.Drawing.OpenCount} abertos\n" +
            $"Tatami: {side.Tatami.Count:N0} trajetos / {side.Tatami.Sum(r=>r.Points.Count):N0} posições\n" +
            $"Lantejoulas: {side.Sequins.Centers.Count:N0} centros",MaximumSize=new Size(540,0)};
        canvas.Drawing=side.Drawing;
        canvas.AccessibleName=$"Visualização {title}";
        return metrics;
    }

    private void ApplyMode(){
        dxf.Runs=mode.SelectedIndex==1?comparison.Dxf.Tatami:null;
        plt.Runs=mode.SelectedIndex==1?comparison.Plt.Tatami:null;
        dxf.Sequins=mode.SelectedIndex==2?comparison.Dxf.Sequins:null;
        plt.Sequins=mode.SelectedIndex==2?comparison.Plt.Sequins:null;
        RefreshScale();
    }
    private void RefreshScale(){
        double scale=comparison.SharedBounds.FitScale(Math.Min(dxf.Width,plt.Width),Math.Min(dxf.Height,plt.Height));
        dxf.SharedBounds=comparison.SharedBounds;plt.SharedBounds=comparison.SharedBounds;
        dxf.SharedScale=scale;plt.SharedScale=scale;
        dxf.Invalidate();plt.Invalidate();
    }
}
