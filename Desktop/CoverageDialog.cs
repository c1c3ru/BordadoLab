using System.Drawing.Drawing2D;
using BordadoLab.Core;

namespace BordadoLab.Desktop;

internal sealed class CoverageDialog : AppWindow
{
    private readonly HashSet<int> choosable,applied,marked;

    /// <summary>Escolha a simular de novo; nulo quando todos os contornos entram.</summary>
    internal IReadOnlySet<int>? Chosen=>marked.SetEquals(choosable)?null:marked;

    public CoverageDialog(Drawing drawing,CoverageReport report,IReadOnlySet<int>? chosen,bool forSaving)
    {
        choosable=Enumerable.Range(0,report.Contours.Count)
            .Where(i=>report.Contours[i].Role is not (CoverageRole.OpenExcluded or CoverageRole.Hole)).ToHashSet();
        applied=choosable.Where(i=>chosen?.Contains(i)!=false).ToHashSet();
        marked=new(applied);
        Text="Cobertura da arte • revisão geométrica";
        StartPosition=FormStartPosition.CenterParent;
        ClientSize=new Size(980,680);MinimumSize=new Size(700,540);
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=1,RowCount=5};
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,45));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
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
            "\nMarque o que será bordado na coluna Bordar, com a barra de espaço ou clicando na prévia. A paridade não presume união ou intenção do operador."};
        root.Controls.Add(heading,0,0);
        var preview=new CoveragePreview(drawing,report,marked){Dock=DockStyle.Fill};
        root.Controls.Add(preview,0,1);
        var list=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,MultiSelect=true,HideSelection=false,
            VirtualMode=true,AccessibleName="Contornos e posições por material"};
        foreach(var column in new[]{("Bordar",85),("ID",50),("Diagnóstico",290),("Linha (pos.)",100),("Lantejoulas",105),("Miçangas",90),("Sem posições",195)})
            list.Columns.Add(column.Item1,column.Item2);
        static string Role(CoverageRole role)=>role switch{
            CoverageRole.OpenExcluded=>"Aberto — excluído",
            CoverageRole.Fillable=>"Região preenchível",
            CoverageRole.Hole=>"Buraco pela paridade — vazio",
            CoverageRole.NotChosen=>"Não marcado — não será bordado",
            CoverageRole.Ambiguous=>"Toque/cruzamento/coincidência ambígua",
            _=>"Não classificado com segurança"
        };
        static string Materials(FillMaterial flags)=>string.Join(", ",new[]{
            (FillMaterial.Thread,"linha"),(FillMaterial.Sequins,"lantejoulas"),(FillMaterial.Beads,"miçangas")
        }.Where(f=>flags.HasFlag(f.Item1)).Select(f=>f.Item2));
        string Number(ContourCoverage c,FillMaterial material,int count)=>
            // Um buraco pode ter miçangas na sua linha, mas nada por dentro.
            (c.Role==CoverageRole.Fillable||count>0)&&report.Selected.HasFlag(material)?count.ToString("N0"):"—";
        list.RetrieveVirtualItem+=(_,e)=>{
            var c=report.Contours[e.ItemIndex];
            bool on=marked.Contains(e.ItemIndex);
            // O diagnóstico é da última simulação; uma marcação ainda não aplicada não pode contradizê-lo.
            if(choosable.Contains(e.ItemIndex)&&on!=applied.Contains(e.ItemIndex)){
                e.Item=new ListViewItem(new[]{on?"☑ Sim":"☐ Não",c.Number.ToString(),
                    on?"Marcado — aplique para simular":Role(CoverageRole.NotChosen),"—","—","—",""});
                return;
            }
            e.Item=new ListViewItem(new[]{!choosable.Contains(e.ItemIndex)?"—":on?"☑ Sim":"☐ Não",c.Number.ToString(),Role(c.Role),Number(c,FillMaterial.Thread,c.ThreadPositions),
                Number(c,FillMaterial.Sequins,c.SequinPositions),Number(c,FillMaterial.Beads,c.BeadPositions),Materials(c.Missing)});
        };
        list.VirtualListSize=report.Contours.Count;
        int[] Selected()=>list.SelectedIndices.Cast<int>().ToArray();
        list.SelectedIndexChanged+=(_,_)=>preview.SelectContours(Selected());
        list.VirtualItemsSelectionRangeChanged+=(_,_)=>preview.SelectContours(Selected());

        var all=new Button{Text="Marcar todos",AutoSize=true};
        var none=new Button{Text="Desmarcar todos",AutoSize=true};
        var count=new Label{AutoSize=true,Anchor=AnchorStyles.Left};
        var choice=new FlowLayoutPanel{AutoSize=true,WrapContents=false};
        choice.Controls.AddRange(new Control[]{all,none,count});
        root.Controls.Add(choice,0,2);
        root.Controls.Add(list,0,3);

        var actions=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false};
        actions.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(930,0),Text="Azul: preenchível · laranja: material sem posição · cinza tracejado: buraco · vermelho tracejado: aberto · roxo: ambíguo · cinza pontilhado: não classificado · cinza claro: não marcado."});
        actions.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(930,0),Text="Sem posições: reveja geometria, medidas, espaçamento, folga ou reserva. Esta revisão é da simulação, não comprova adequação à máquina."});
        var row=new FlowLayoutPanel{AutoSize=true,WrapContents=false};
        var close=new Button{Text=forSaving?"Cancelar e revisar":"Fechar",AutoSize=true,DialogResult=DialogResult.Cancel};
        row.Controls.Add(close);CancelButton=close;
        var apply=new Button{Text="Aplicar escolha",AutoSize=true,DialogResult=DialogResult.Retry,Enabled=false};
        row.Controls.Add(apply);
        Button? proceed=null;CheckBox? ack=null;
        if(forSaving){
            proceed=new Button{Text="Continuar para salvar (inspeção)",AutoSize=true,DialogResult=DialogResult.OK};
            if(report.HasWarnings){
                ack=new CheckBox{Text="Estou ciente das exclusões, omissões ou incertezas indicadas.",AutoSize=true};
                ack.CheckedChanged+=(_,_)=>RefreshChoice();
                actions.Controls.Add(ack);
            }
            row.Controls.Add(proceed);
        }
        actions.Controls.Add(row);root.Controls.Add(actions,0,4);WrapText(root,root);

        // Salvar só o que foi simulado e revisado: uma escolha nova passa antes por "Aplicar escolha".
        void RefreshChoice(){
            bool changed=!marked.SetEquals(applied);
            count.Text=$"{marked.Count} de {choosable.Count} contornos marcados"+
                (marked.Count==0?" · marque ao menos um":changed?" · aplique para simular de novo":"");
            all.Enabled=marked.Count<choosable.Count;none.Enabled=marked.Count>0;
            apply.Enabled=changed&&marked.Count>0;
            if(proceed!=null)proceed.Enabled=!changed&&marked.Count>0&&ack?.Checked!=false;
        }
        void Mark(IEnumerable<int> items,bool? value=null){
            var able=items.Where(choosable.Contains).ToArray();
            if(able.Length==0)return;
            // Vários de uma vez: marca todos, ou desmarca se já estavam marcados.
            if(value??!able.All(marked.Contains))marked.UnionWith(able);else marked.ExceptWith(able);
            list.Invalidate();preview.Invalidate();RefreshChoice();
        }
        all.Click+=(_,_)=>Mark(choosable,true);
        none.Click+=(_,_)=>Mark(choosable,false);
        preview.ContourClicked+=i=>Mark(new[]{i});
        list.MouseDown+=(_,e)=>{
            if(e.Button!=MouseButtons.Left)return;
            var hit=list.HitTest(e.Location);
            if(hit.Item!=null&&hit.SubItem!=null&&hit.Item.SubItems.IndexOf(hit.SubItem)==0)Mark(new[]{hit.Item.Index});
        };
        list.KeyDown+=(_,e)=>{
            if(e.KeyCode!=Keys.Space||list.SelectedIndices.Count==0)return;
            e.Handled=e.SuppressKeyPress=true;Mark(Selected());
        };
        RefreshChoice();
    }
}

internal sealed class CoveragePreview : Control
{
    private readonly Drawing drawing;
    private readonly CoverageReport report;
    private readonly DrawingBounds bounds;
    private readonly IReadOnlySet<int> marked;
    private readonly ContourOwners owners;
    private IReadOnlyList<int> selected=Array.Empty<int>();

    internal event Action<int>? ContourClicked;

    internal CoveragePreview(Drawing drawing,CoverageReport report,IReadOnlySet<int> marked)
    {
        this.drawing=drawing;this.report=report;this.marked=marked;owners=new(drawing);bounds=DrawingBounds.From(drawing);
        DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.White;AccessibleName="Prévia de contornos por diagnóstico";
    }

    internal void SelectContours(IReadOnlyList<int> indexes){selected=indexes;Invalidate();}

    private (double Scale,double X,double Y) Place()
    {
        double w=Math.Max(.001,bounds.Width),h=Math.Max(.001,bounds.Height);
        double scale=Math.Min((Width-48)/w,(Height-48)/h);
        return (scale,(Width-w*scale)/2,(Height-h*scale)/2);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left||Width<70||Height<70)return;
        var (scale,ox,oy)=Place();
        if(owners.At(new(bounds.MinX+(e.X-ox)/scale,bounds.MaxY-(e.Y-oy)/scale)) is int index)ContourClicked?.Invoke(index);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);if(Width<70||Height<70)return;
        var (scale,ox,oy)=Place();
        PointF Map(Pt p)=>new((float)(ox+(p.X-bounds.MinX)*scale),(float)(oy+(bounds.MaxY-p.Y)*scale));
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using var good=new Pen(Color.RoyalBlue,2);
        using var missing=new Pen(Color.DarkOrange,3);
        using var hole=new Pen(Color.DimGray,2){DashStyle=DashStyle.Dash};
        using var open=new Pen(Color.Firebrick,2){DashStyle=DashStyle.Dash};
        using var ambiguous=new Pen(Color.Purple,3){DashStyle=DashStyle.DashDot};
        using var unresolved=new Pen(Color.Gray,2){DashStyle=DashStyle.Dot};
        using var skipped=new Pen(Color.Silver,1.5f);
        using var focus=new Pen(Color.Black,5);
        Pen Style(int i,ContourCoverage c)=>c.Role switch{
            CoverageRole.OpenExcluded=>open,CoverageRole.Hole=>hole,
            _ when !marked.Contains(i)=>skipped,
            // Marcado agora, mas ainda sem simulação: aplicar a escolha traz o diagnóstico.
            CoverageRole.NotChosen=>good,
            CoverageRole.Fillable when c.Missing!=FillMaterial.None=>missing,
            CoverageRole.Fillable=>good,
            CoverageRole.Ambiguous=>ambiguous,_=>unresolved
        };
        void Draw(int i,bool highlight){
            var contour=drawing.Contours[i];var pts=contour.Points.Select(Map).ToArray();
            if(pts.Length<2)return;
            void Render(Pen pen){if(contour.Closed&&pts.Length>=3)g.DrawPolygon(pen,pts);else g.DrawLines(pen,pts);}
            if(highlight)Render(focus);
            Render(Style(i,report.Contours[i]));
        }
        for(int i=0;i<drawing.Contours.Count;i++)Draw(i,false);
        foreach(int at in selected)if(at<drawing.Contours.Count)Draw(at,true);
    }
}
