using System.Drawing.Drawing2D;
using BordadoLab.Core;

namespace BordadoLab.Desktop;

internal sealed class CoverageDialog : AppWindow
{
    internal CoverageDialog(Drawing drawing,CoverageReport report,bool forSaving)
    {
        Text="Cobertura da arte • revisão geométrica";
        StartPosition=FormStartPosition.CenterParent;
        ClientSize=new Size(980,680);MinimumSize=new Size(700,480);
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=1,RowCount=4};
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,45));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,55));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        int open=report.Contours.Count(c=>c.Role==CoverageRole.OpenExcluded);
        int holes=report.Contours.Count(c=>c.Role==CoverageRole.Hole);
        int missing=report.Contours.Count(c=>c.Missing!=FillMaterial.None);
        int uncertain=report.Contours.Count(c=>c.Role is CoverageRole.Ambiguous or CoverageRole.Unresolved);
        var heading=new Label{AutoSize=true,MaximumSize=new Size(930,0),Text=
            $"{missing} região(ões) sem algum material · {open} caminhos abertos excluídos · {holes} buracos pela paridade · {uncertain} contornos sem classificação segura."+
            (report.BudgetExceeded?"\nLimite de análise atingido: não foi possível concluir o diagnóstico.":"")+
            (report.UnassignedPositions>0?$"\n{report.UnassignedPositions:N0} posições sem atribuição segura.":"")+
            "\nSelecione uma linha da lista para realçar o contorno. A paridade não presume união ou intenção do operador."};
        root.Controls.Add(heading,0,0);
        var preview=new CoveragePreview(drawing,report){Dock=DockStyle.Fill};
        root.Controls.Add(preview,0,1);
        var list=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,
            VirtualMode=true,AccessibleName="Contornos e posições por material"};
        foreach(var column in new[]{("ID",60),("Diagnóstico",290),("Linha (pos.)",100),("Lantejoulas",105),("Miçangas",90),("Sem posições",195)})
            list.Columns.Add(column.Item1,column.Item2);
        static string Role(CoverageRole role)=>role switch{
            CoverageRole.OpenExcluded=>"Aberto — excluído",
            CoverageRole.Fillable=>"Região preenchível",
            CoverageRole.Hole=>"Buraco pela paridade — vazio",
            CoverageRole.Ambiguous=>"Toque/cruzamento/coincidência ambígua",
            _=>"Não classificado com segurança"
        };
        static string Materials(FillMaterial flags)=>string.Join(", ",new[]{
            (FillMaterial.Thread,"linha"),(FillMaterial.Sequins,"lantejoulas"),(FillMaterial.Beads,"miçangas")
        }.Where(f=>flags.HasFlag(f.Item1)).Select(f=>f.Item2));
        string Number(ContourCoverage c,FillMaterial material,int count)=>
            c.Role==CoverageRole.Fillable&&report.Selected.HasFlag(material)?count.ToString("N0"):"—";
        list.RetrieveVirtualItem+=(_,e)=>{
            var c=report.Contours[e.ItemIndex];
            e.Item=new ListViewItem(new[]{c.Number.ToString(),Role(c.Role),Number(c,FillMaterial.Thread,c.ThreadPositions),
                Number(c,FillMaterial.Sequins,c.SequinPositions),Number(c,FillMaterial.Beads,c.BeadPositions),Materials(c.Missing)});
        };
        list.VirtualListSize=report.Contours.Count;
        list.SelectedIndexChanged+=(_,_)=>preview.SelectContour(list.SelectedIndices.Count==0?null:list.SelectedIndices[0]);
        root.Controls.Add(list,0,2);

        var actions=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false};
        actions.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(930,0),Text="Azul: preenchível · laranja: material sem posição · cinza tracejado: buraco · vermelho tracejado: aberto · roxo: ambíguo · cinza pontilhado: não classificado."});
        actions.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(930,0),Text="Sem posições: reveja geometria, medidas, espaçamento, folga ou reserva. Esta revisão é da simulação, não comprova adequação à máquina."});
        var row=new FlowLayoutPanel{AutoSize=true,WrapContents=false};
        var close=new Button{Text=forSaving?"Cancelar e revisar":"Fechar",AutoSize=true,DialogResult=DialogResult.Cancel};
        row.Controls.Add(close);CancelButton=close;
        if(forSaving){
            var proceed=new Button{Text="Continuar para salvar (inspeção)",AutoSize=true,DialogResult=DialogResult.OK,Enabled=!report.HasWarnings};
            if(report.HasWarnings){
                var ack=new CheckBox{Text="Estou ciente das exclusões, omissões ou incertezas indicadas.",AutoSize=true};
                ack.CheckedChanged+=(_,_)=>proceed.Enabled=ack.Checked;
                actions.Controls.Add(ack);
            }
            row.Controls.Add(proceed);
        }
        actions.Controls.Add(row);root.Controls.Add(actions,0,3);WrapText(root,root);
    }
}

internal sealed class CoveragePreview : Control
{
    private readonly Drawing drawing;
    private readonly CoverageReport report;
    private readonly DrawingBounds bounds;
    private int? selected;

    internal CoveragePreview(Drawing drawing,CoverageReport report)
    {
        this.drawing=drawing;this.report=report;bounds=DrawingBounds.From(drawing);
        DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.White;AccessibleName="Prévia de contornos por diagnóstico";
    }

    internal void SelectContour(int? index){selected=index;Invalidate();}

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);if(Width<70||Height<70)return;
        double w=Math.Max(.001,bounds.Width),h=Math.Max(.001,bounds.Height);
        double scale=Math.Min((Width-48)/w,(Height-48)/h);
        var ox=(Width-w*scale)/2;var oy=(Height-h*scale)/2;
        PointF Map(Pt p)=>new((float)(ox+(p.X-bounds.MinX)*scale),(float)(oy+(bounds.MaxY-p.Y)*scale));
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using var good=new Pen(Color.RoyalBlue,2);
        using var missing=new Pen(Color.DarkOrange,3);
        using var hole=new Pen(Color.DimGray,2){DashStyle=DashStyle.Dash};
        using var open=new Pen(Color.Firebrick,2){DashStyle=DashStyle.Dash};
        using var ambiguous=new Pen(Color.Purple,3){DashStyle=DashStyle.DashDot};
        using var unresolved=new Pen(Color.Gray,2){DashStyle=DashStyle.Dot};
        using var focus=new Pen(Color.Black,5);
        Pen Style(ContourCoverage c)=>c.Role switch{
            CoverageRole.Fillable when c.Missing!=FillMaterial.None=>missing,
            CoverageRole.Fillable=>good,CoverageRole.Hole=>hole,CoverageRole.OpenExcluded=>open,
            CoverageRole.Ambiguous=>ambiguous,_=>unresolved
        };
        void Draw(int i,bool highlight){
            var contour=drawing.Contours[i];var pts=contour.Points.Select(Map).ToArray();
            if(pts.Length<2)return;
            void Render(Pen pen){if(contour.Closed&&pts.Length>=3)g.DrawPolygon(pen,pts);else g.DrawLines(pen,pts);}
            if(highlight)Render(focus);
            Render(Style(report.Contours[i]));
        }
        for(int i=0;i<drawing.Contours.Count;i++)Draw(i,false);
        if(selected is int at&&at>=0&&at<drawing.Contours.Count)Draw(at,true);
    }
}
