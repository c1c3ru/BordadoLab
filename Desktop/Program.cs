using System.Runtime.CompilerServices;
using BordadoLab.Core;
using System.Globalization;

namespace BordadoLab.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var form=new MainForm(new DxfImporter(), new PltImporter());
        form.Shown+=async (_,_)=>await form.LookForUpdate();
        Application.Run(form);
    }
}

internal sealed partial class MainForm : AppWindow
{
    private readonly IDrawingImporter dxfImporter;
    private readonly IDrawingImporter pltImporter;
    private readonly PreviewCanvas preview=new(){Dock=DockStyle.Fill,AccessibleName="Prévia do desenho"};
    private readonly ZoomBar zoom;
    private readonly ActionButton open=new(){Text="Abrir…",AccessibleName="Abrir desenho"};
    private readonly ActionButton tools=new(){Text="Ferramentas",ContextMenuStrip=new()};
    private readonly ActionButton more=new(){Text="Mais opções",ContextMenuStrip=new(),Dock=DockStyle.Fill};
    private readonly ToolStripMenuItem sample=new("Abrir exemplo");
    private readonly ToolStripMenuItem inspectDst=new("Visualizar DST (somente leitura)…");
    private readonly ToolStripMenuItem compare=new("Comparar DXF e PLT…");
    private readonly ToolStripMenuItem help=new("Como usar");
    private readonly ActionButton cancelWork=new(){Text="Cancelar operação",Enabled=false,Visible=false,Anchor=AnchorStyles.Right};
    private readonly ActionButton convert=new(primary:true){Text="Converter para bordadeira…",Enabled=false,Dock=DockStyle.Fill,MinimumSize=new Size(0,46)};
    private readonly WelcomePanel welcome=new(){Dock=DockStyle.Fill};
    private readonly StepLabel[] steps=StepNames.Select((name,i)=>new StepLabel(i+1,name,i==StepNames.Length-1)).ToArray();
    private readonly Label tone=new(){AutoSize=true,Visible=false,Font=new Font("Segoe UI",10,FontStyle.Bold)};
    private readonly ProgressBar progress=new(){Dock=DockStyle.Fill,Style=ProgressBarStyle.Marquee,Visible=false,AccessibleName="Operação em andamento"};
    // Dividem o mesmo lugar: sem resultado, simular; com resultado, revisar.
    private readonly ActionButton generate=new(){Text="Gerar simulação",Enabled=false,Dock=DockStyle.Fill};
    private readonly ActionButton reviewCoverage=new(){Text="Revisar cobertura…",Enabled=false,Visible=false,Dock=DockStyle.Fill};
    private readonly ToolStripMenuItem export=new("Salvar CSV de simulação…"){Enabled=false};
    private readonly ToolStripMenuItem exportDst=new("Salvar DST experimental (linha)…"){Enabled=false};
    private readonly ToolStripMenuItem exportDecorations=new("Salvar DST de adornos (teste)…"){Enabled=false};
    private readonly Switch reserve=new(){Text="Reservar 0,2 mm por lado para DST"};
    private readonly Switch thread=new(Mark.Line){Text="Linha (Tatami)"};
    private readonly Switch sequin=new(Mark.Sequin){Text="Lantejoulas"};
    private readonly Switch bead=new(Mark.Bead){Text="Miçangas"};
    private readonly Choice beadPlace=new("Posição das miçangas","Preenchendo o desenho","No contorno");
    // Na ordem de SequinPattern.
    private readonly Choice pattern=new("Padrão das lantejoulas","Automático (recomendado)","Fileiras horizontais","Fileiras verticais","Fileiras diagonais","Acompanhar o contorno");
    private readonly NumericUpDown sequinStep=Numeric(2.25m,0.10m,30m);
    private readonly NumericUpDown beadDiameter=Numeric(2m,0.10m,30m);
    private readonly NumericUpDown spacing=Numeric(0.40m,0.05m,20m);
    private readonly NumericUpDown stitch=Numeric(3m,0.10m,20m);
    private readonly NumericUpDown diameter=Numeric(3m,0.10m,30m);
    private readonly NumericUpDown gap=Numeric(0.40m,0m,20m);
    private readonly NumericUpDown sequinEdge=Numeric(2m,2m,4m);
    private readonly Slider stepSlider,edgeSlider,gapSlider;
    private readonly Label gapLabel;
    private readonly CheckBox outlines=new(){Text="Contornos",AccessibleName="Mostrar contornos",Checked=true,AutoSize=true,Margin=new Padding(6,7,3,0)};
    private readonly CheckBox realistic=new(){Text="Realista",AccessibleName="Visão realista",Enabled=false,AutoSize=true,Margin=new Padding(6,7,3,0)};
    // Altura fixa: um nome longo termina em reticências, com o texto inteiro ao passar o mouse.
    private readonly Label fileName=new(){Text="Nenhum desenho carregado",AutoEllipsis=true,Height=26,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",11,FontStyle.Bold)};
    private readonly Label metrics=new(){Text=NoArt,AutoSize=true,ForeColor=Theme.Muted};
    private readonly TableLayoutPanel threadFields=Measures(),sequinFields=Measures(),beadFields=Measures();
    private readonly Card decorationFields=new(),feedback=new(){MinimumSize=new Size(0,66)};
    private readonly Control stepField,edgeField,patternField;
    private readonly (Card Card,Label Count,Label Text) threadTile=Tile(),sequinTile=Tile(),beadTile=Tile();
    private readonly FlowLayoutPanel tiles=new(){AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Margin=new Padding(0)};
    private readonly TableLayoutPanel results=new(){Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=2,RowCount=2,Margin=new Padding(0,8,0,0)};
    private readonly FlowLayoutPanel legend=new(){Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Margin=new Padding(0,6,0,0)};
    private readonly MarkLabel closedKey=new(Mark.Closed,"Fechado"),openKey=new(Mark.Open,"Aberto (excluído)"),
        threadKey=new(Mark.Line,"Linha"),sequinKey=new(Mark.Sequin,"Lantejoulas"),beadKey=new(Mark.Bead,"Miçangas");
    private readonly ToolStripMenuItem saveHint=new(){Enabled=false};
    private readonly Label status=new(){Text="Abra um desenho CDR, DXF ou PLT para começar.",AutoSize=true};
    private readonly Label warning=new(){Text="Experimental: use os arquivos só para análise, não na máquina.",AutoSize=true,ForeColor=Theme.Caution,Font=new Font("Segoe UI",10,FontStyle.Bold)};
    private const string NoArt="Abra um arquivo para começar";
    private static readonly string[] StepNames={"Desenho","Materiais","Conferir","Salvar"};
    private bool showHelp,reviewed,saved;
    private Drawing? drawing;
    private MaterialPlan? plan;
    private CoverageReport? coverage;
    // Contornos a bordar nesta arte; nulo quando todos entram.
    private IReadOnlySet<int>? chosen;
    private bool busy;
    private CancellationTokenSource? work;

    public MainForm(IDrawingImporter dxfImporter, IDrawingImporter pltImporter)
    {
        this.dxfImporter=dxfImporter;
        this.pltImporter=pltImporter;
        Text=$"BordadoLab {Application.ProductVersion.Split('+')[0]} — Digitalização experimental";
        MinimumSize=new Size(850,660);Size=new Size(1200,800);
        StartPosition=FormStartPosition.CenterScreen;
        BackColor=Theme.Back;ForeColor=Theme.Text;
        stepSlider=new(sequinStep,LeastStep,WidestStep);edgeSlider=new(sequinEdge,sequinEdge.Minimum,sequinEdge.Maximum);gapSlider=new(gap,0,MostGap);
        (patternField,_)=Titled("Padrão",pattern);
        (stepField,_)=Slide("Distância entre lantejoulas",stepSlider,sequinStep,"Passo entre lantejoulas (mm)");
        (edgeField,_)=Slide("Distância do furo até a linha",edgeSlider,sequinEdge,"Distância da lantejoula até a linha (mm)");
        (var gapField,gapLabel)=Slide(Gaps,gapSlider,gap,Gaps+" (mm)");
        zoom=new ZoomBar(preview){Dock=DockStyle.Fill};
        foreach(var option in new[]{outlines,realistic}){zoom.Controls.Add(option);zoom.Controls.SetChildIndex(option,zoom.Controls.Count-2);}
        zoom.SizeChanged+=(_,_)=>zoom.FitHint();
        var root=Stack(SizeType.AutoSize,SizeType.Absolute,SizeType.Percent);
        root.RowStyles[1].Height=1;
        root.Controls.Add(Header(),0,0);
        root.Controls.Add(new Panel{Dock=DockStyle.Fill,BackColor=Theme.Border,Margin=new Padding(0)},0,1);
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(14,12,14,12),Margin=new Padding(0)};
        body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,352));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        body.Controls.Add(Sidebar(gapField,out var materials),0,0);body.Controls.Add(Workspace(),1,0);
        root.Controls.Add(body,0,2);Controls.Add(root);
        AllowDrop=true;
        DragEnter+=(_,e)=>e.Effect=!busy&&DroppedFile(e)!=null?DragDropEffects.Copy:DragDropEffects.None;
        // Adiar libera o Explorer antes de abrir janelas ou processar o arquivo.
        DragDrop+=(_,e)=>{if(DroppedFile(e) is { } path)BeginInvoke(async ()=>await OpenFile(path));};
        foreach(var material in new[]{thread,sequin,bead})
            material.CheckedChanged+=(_,_)=>{RefreshFields();ClearPlan();};
        foreach(var input in new[]{spacing,stitch,diameter,sequinStep,sequinEdge,beadDiameter,gap})input.ValueChanged+=(_,_)=>ClearPlan();
        // Um passo escolhido para outra lantejoula deixaria vazios ou seria recusado.
        diameter.ValueChanged+=(_,_)=>{stepSlider.Reach(LeastStep,WidestStep);sequinStep.Value=SuggestedStep;LimitEdge();};
        beadDiameter.ValueChanged+=(_,_)=>LimitEdge();
        reserve.CheckedChanged+=(_,_)=>{LimitGap();ClearPlan();};
        beadPlace.SelectedIndexChanged+=(_,_)=>{LimitGap();RefreshFields();ClearPlan();};
        pattern.SelectedIndexChanged+=(_,_)=>ClearPlan();
        outlines.CheckedChanged+=(_,_)=>{preview.ShowContours=outlines.Checked;preview.Invalidate();};
        realistic.CheckedChanged+=(_,_)=>{preview.Realistic=realistic.Checked;preview.Invalidate();RefreshLook();};
        status.TextChanged+=(_,_)=>SetTone(Tone.None);
        async Task ChooseDrawing(){
            using var dialog=new OpenFileDialog{Filter="Desenhos CDR, DXF e PLT (*.cdr;*.dxf;*.plt)|*.cdr;*.dxf;*.plt|CorelDRAW (*.cdr)|*.cdr|DXF (*.dxf)|*.dxf|PLT (*.plt)|*.plt",CheckFileExists=true};
            if(dialog.ShowDialog(this)==DialogResult.OK)await LoadDrawing(dialog.FileName);
        }
        Task OpenSample()=>LoadDrawing(Path.Combine(AppContext.BaseDirectory,"samples","example.plt"));
        open.Click+=async (_,_)=>await ChooseDrawing();
        sample.Click+=async (_,_)=>await OpenSample();
        // O painel some ao abrir a arte: levar o foco à próxima etapa.
        welcome.OpenArt.Click+=async (_,_)=>{await ChooseDrawing();if(thread.Enabled)thread.Select();};
        welcome.OpenSample.Click+=async (_,_)=>{await OpenSample();if(thread.Enabled)thread.Select();};
        welcome.Back.Click+=(_,_)=>{showHelp=false;RefreshGuide();preview.Select();};
        help.Click+=(_,_)=>{showHelp=!showHelp;RefreshGuide();};
        convert.Click+=async (_,_)=>await ConvertDrawing();
        compare.Click+=async (_,_)=>await CompareDrawings();
        inspectDst.Click+=async (_,_)=>{
            using var dialog=new OpenFileDialog{Title="Inspecionar DST",Filter="DST (*.dst)|*.dst",CheckFileExists=true};
            if(dialog.ShowDialog(this)==DialogResult.OK)await InspectDst(dialog.FileName);
        };
        findUpdate.Click+=async (_,_)=>await FindUpdate();
        updateNow.Click+=async (_,_)=>await InstallUpdate();
        cancelWork.Click+=(_,_)=>CancelWork();
        generate.Click+=async (_,_)=>{
            // Ao terminar, a revisão ocupa o lugar deste botão e recebe o foco dele.
            bool focused=generate.Focused;await Generate();
            if(focused&&plan!=null)reviewCoverage.Select();
        };
        reviewCoverage.Click+=(_,_)=>ReviewCoverage(false);
        export.Click+=(_,_)=>Export();
        exportDst.Click+=async (_,_)=>await ExportDst();
        exportDecorations.Click+=async (_,_)=>await ExportDecorations();
        WrapText(materials,materials);WrapText(feedback,feedback);WrapText(welcome,welcome);WrapText(legend,legend);
        // Fora do cálculo de layout em curso, que ignoraria a mudança de lugar.
        results.SizeChanged+=(_,_)=>{if(IsHandleCreated)BeginInvoke(ArrangeResults);};
        LimitEdge();RefreshFields();RefreshSaveHint();
        ActiveControl=welcome.OpenArt;
    }

    private static NumericUpDown Numeric(decimal value,decimal min,decimal max)=>new(){
        DecimalPlaces=2,Minimum=min,Maximum=max,Value=value,Increment=0.10m,Width=100
    };
    private static FlowLayoutPanel Row(params Control[] children){
        var p=new FlowLayoutPanel{AutoSize=true,WrapContents=false,Margin=new Padding(0,3,0,3)};
        p.Controls.AddRange(children); return p;
    }
    private static Control Field(string label,NumericUpDown n){
        var panel=new FlowLayoutPanel{FlowDirection=FlowDirection.TopDown,AutoSize=true,WrapContents=false,Margin=new Padding(0,2,0,2)};
        n.AccessibleName=label;
        panel.Controls.Add(new Label{Text=label,AutoSize=true});panel.Controls.Add(n);return panel;
    }
    private static TableLayoutPanel Stack(params SizeType[] rows){
        var stack=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=rows.Length,Margin=new Padding(0)};
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        foreach(var type in rows)stack.RowStyles.Add(new RowStyle(type,100));
        return stack;
    }
    private static TableLayoutPanel Measures(){
        var table=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=2,Margin=new Padding(0,4,0,0)};
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        return table;
    }
    private static Control Measure(string text,NumericUpDown input,string accessibleName){
        input.AccessibleName=accessibleName;input.Anchor=AnchorStyles.Left|AnchorStyles.Right;
        var field=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=2,Margin=new Padding(0)};
        field.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));field.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var label=new Label{Text=text,AutoSize=true,ForeColor=Theme.Muted,Margin=new Padding(0,0,0,2)};
        field.Controls.Add(label,0,0);field.SetColumnSpan(label,2);
        field.Controls.Add(input,0,1);
        field.Controls.Add(new Label{Text="mm",AutoSize=true,ForeColor=Theme.Muted,Anchor=AnchorStyles.Left,Margin=new Padding(0,0,8,0)},1,1);
        return field;
    }
    /// <summary>Título em cima e, embaixo, o campo na largura do cartão.</summary>
    private static (TableLayoutPanel Field,Label Title) Titled(string text,params Control[] inputs){
        var field=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=inputs.Length,Margin=new Padding(0,4,0,0)};
        var label=new Label{Text=text,AutoSize=true,ForeColor=Theme.Muted,Margin=new Padding(0,0,0,2)};
        for(int i=0;i<inputs.Length;i++){field.ColumnStyles.Add(i==0?new ColumnStyle(SizeType.Percent,100):new ColumnStyle(SizeType.AutoSize));field.Controls.Add(inputs[i],i,1);}
        field.Controls.Add(label,0,0);field.SetColumnSpan(label,inputs.Length);
        return (field,label);
    }
    private static (TableLayoutPanel Field,Label Title) Slide(string text,Slider slider,NumericUpDown input,string accessibleName){
        input.AccessibleName=accessibleName;input.Width=72;input.Anchor=AnchorStyles.Left;slider.AccessibleName=accessibleName+", barra";
        return Titled(text,slider,input,new Label{Text="mm",AutoSize=true,ForeColor=Theme.Muted,Anchor=AnchorStyles.Left,Margin=new Padding(0)});
    }
    private static Card MaterialCard(params Control[] rows){
        var card=new Card();card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for(int i=0;i<rows.Length;i++){card.RowStyles.Add(new RowStyle(SizeType.AutoSize));card.Controls.Add(rows[i],0,i);}
        return card;
    }
    private static (Card,Label,Label) Tile(){
        var count=new Label{AutoSize=true,Font=new Font("Segoe UI",14,FontStyle.Bold),Margin=new Padding(0)};
        var text=new Label{AutoSize=true,ForeColor=Theme.Muted,Margin=new Padding(0)};
        var card=new Card{Dock=DockStyle.None,Visible=false,Margin=new Padding(0,0,8,8),Padding=new Padding(12,6,12,8)};
        card.Controls.Add(count);card.Controls.Add(text);return (card,count,text);
    }
    private Control Header(){
        var bar=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=3,RowCount=1,
            BackColor=Theme.Surface,Padding=new Padding(16,8,12,8),Margin=new Padding(0)};
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var path=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=steps.Length,RowCount=1,Anchor=AnchorStyles.None,Margin=new Padding(0),AccessibleName="Etapas"};
        for(int i=0;i<steps.Length;i++){path.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));path.Controls.Add(steps[i],i,0);}
        tools.ContextMenuStrip!.Items.AddRange([sample,help,new ToolStripSeparator(),compare]);
        tools.ContextMenuStrip.Items.Add(inspectDst);
        tools.ContextMenuStrip.Items.AddRange([new ToolStripSeparator(),findUpdate]);
        tools.Anchor=AnchorStyles.Right;
        bar.Controls.Add(new Label{Text="BordadoLab",AutoSize=true,Anchor=AnchorStyles.Left,Font=new Font("Segoe UI",13,FontStyle.Bold)},0,0);
        bar.Controls.Add(path,1,0);bar.Controls.Add(tools,2,0);
        return bar;
    }
    private Control Sidebar(Control gaps,out Panel scroller){
        var art=new Card{ColumnCount=2};
        art.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));art.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        art.Controls.Add(fileName,0,0);art.Controls.Add(open,1,0);art.Controls.Add(metrics,0,1);art.SetColumnSpan(metrics,2);
        threadFields.Controls.Add(Measure("Distância entre linhas",spacing,"Distância entre linhas (mm)"),0,0);
        threadFields.Controls.Add(Measure("Ponto máximo",stitch,"Comprimento máx. do ponto (mm)"),1,0);
        sequinFields.Controls.Add(Measure("Diâmetro",diameter,"Diâmetro da lantejoula (mm)"),0,0);
        foreach(var (field,row) in new[]{(patternField,1),(stepField,2),(edgeField,3)}){sequinFields.Controls.Add(field,0,row);sequinFields.SetColumnSpan(field,2);}
        beadFields.Controls.Add(Measure("Diâmetro",beadDiameter,"Diâmetro da miçanga (mm)"),0,0);
        var place=Titled("Posição",beadPlace).Field;beadFields.Controls.Add(place,0,1);beadFields.SetColumnSpan(place,2);
        decorationFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        decorationFields.Controls.Add(gaps,0,0);decorationFields.Controls.Add(reserve,0,1);
        // Linhas fixas: em um painel de fluxo, mostrar um campo oculto pode mudar a ordem.
        var cards=Stack(SizeType.AutoSize,SizeType.AutoSize,SizeType.AutoSize,SizeType.AutoSize);
        cards.Dock=DockStyle.Top;cards.AutoSize=true;cards.AutoSizeMode=AutoSizeMode.GrowAndShrink;
        cards.Controls.Add(MaterialCard(thread,threadFields),0,0);cards.Controls.Add(MaterialCard(sequin,sequinFields),0,1);
        cards.Controls.Add(MaterialCard(bead,beadFields),0,2);cards.Controls.Add(decorationFields,0,3);
        scroller=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Margin=new Padding(0)};scroller.Controls.Add(cards);
        more.ContextMenuStrip!.Items.AddRange([saveHint,new ToolStripSeparator(),export,exportDst]);
        more.ContextMenuStrip.Items.Add(exportDecorations);
        // Fora da rolagem: converter, simular ou revisar e salvar ficam sempre à vista.
        var actions=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Height=42,Margin=new Padding(0)};
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,55));actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));
        actions.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var turn=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0,3,4,3)};turn.Controls.Add(generate);turn.Controls.Add(reviewCoverage);
        convert.Margin=new Padding(0,8,0,2);more.Margin=new Padding(4,3,0,3);
        actions.Controls.Add(turn,0,0);actions.Controls.Add(more,1,0);
        var side=Stack(SizeType.AutoSize,SizeType.AutoSize,SizeType.AutoSize,SizeType.Percent,SizeType.AutoSize,SizeType.AutoSize);
        side.Controls.Add(updateNow,0,0);side.Controls.Add(art,0,1);
        side.Controls.Add(new Label{Text="Materiais",AutoSize=true,ForeColor=Theme.Muted,Font=new Font("Segoe UI",10,FontStyle.Bold),Margin=new Padding(0,4,0,6)},0,2);
        side.Controls.Add(scroller,0,3);side.Controls.Add(convert,0,4);side.Controls.Add(actions,0,5);
        return side;
    }
    private Control Workspace(){
        var canvas=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0)};canvas.Controls.Add(preview);canvas.Controls.Add(welcome);
        legend.Controls.AddRange([closedKey,openKey,threadKey,sequinKey,beadKey]);
        var art=new Card{AutoSize=false,RowCount=3,Padding=new Padding(10),Margin=new Padding(0)};
        art.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        art.RowStyles.Add(new RowStyle(SizeType.AutoSize));art.RowStyles.Add(new RowStyle(SizeType.Percent,100));art.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        art.Controls.Add(zoom,0,0);art.Controls.Add(canvas,0,1);art.Controls.Add(legend,0,2);
        // O espaço da barra é fixo para a janela não se mexer a cada operação.
        var bar=new Panel{Dock=DockStyle.Fill,Height=6,Margin=new Padding(3,4,3,0)};bar.Controls.Add(progress);
        feedback.ColumnCount=2;feedback.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));feedback.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        feedback.Controls.Add(tone,0,0);feedback.Controls.Add(status,0,1);feedback.Controls.Add(bar,0,2);
        feedback.Controls.Add(cancelWork,1,0);feedback.SetRowSpan(cancelWork,3);
        tiles.Controls.AddRange([threadTile.Card,sequinTile.Card,beadTile.Card]);
        results.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));results.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        results.RowStyles.Add(new RowStyle(SizeType.AutoSize));results.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        results.Controls.Add(tiles,0,0);results.Controls.Add(feedback,1,0);
        var notice=new Card{ColumnCount=2,Margin=new Padding(0),Padding=new Padding(12,6,12,6)};notice.Recolor(Theme.CautionBack,Theme.Caution);
        notice.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));notice.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        notice.Controls.Add(new Label{Text="⚠",AutoSize=true,ForeColor=Theme.Caution,Font=new Font("Segoe UI",10,FontStyle.Bold),AccessibleName="Atenção"},0,0);
        notice.Controls.Add(warning,1,0);
        var space=Stack(SizeType.Percent,SizeType.AutoSize,SizeType.AutoSize);space.Padding=new Padding(14,0,0,0);
        space.Controls.Add(art,0,0);space.Controls.Add(results,0,1);space.Controls.Add(notice,0,2);
        return space;
    }
    /// <summary>Mensagem ao lado dos números quando há largura; abaixo deles, na janela estreita.</summary>
    private void ArrangeResults(){
        var shown=tiles.Controls.Cast<Control>().Where(c=>c.Visible).ToArray();
        int Numbers()=>shown.Sum(c=>c.PreferredSize.Width+c.Margin.Horizontal);
        void Detail(bool whole){foreach(var tile in new[]{threadTile,sequinTile,beadTile})if(tile.Text.Tag is string text)tile.Text.Text=whole?text:text.Split(" · ")[0];}
        results.SuspendLayout();
        // Sem largura para uma só linha, ficam o número e o nome; as medidas continuam nos materiais.
        Detail(true);if(Numbers()>results.Width)Detail(false);
        bool beside=shown.Length==0||results.Width-Numbers()>=LogicalToDeviceUnits(300);
        int width=Math.Max(1,results.Width);
        // Sem a largura mínima, uma mensagem curta faz os números serem medidos em várias linhas e a altura sobra no aviso.
        tiles.MinimumSize=Size.Empty;tiles.MaximumSize=beside?Size.Empty:new Size(width,0);
        tiles.WrapContents=!beside;if(!beside)tiles.MinimumSize=new Size(Math.Min(width,Numbers()),0);
        var place=beside?new TableLayoutPanelCellPosition(1,0):new TableLayoutPanelCellPosition(0,1);
        if(results.GetCellPosition(feedback)!=place){
            results.SetCellPosition(feedback,place);
            results.SetColumnSpan(feedback,beside?1:2);results.SetColumnSpan(tiles,beside?1:2);
        }
        results.ResumeLayout();
    }
    private void ShowResults(){
        void Fill((Card Card,Label Count,Label Text) tile,int? count,string text){
            tile.Card.Visible=count!=null;tile.Count.Text=$"{count:N0}";tile.Text.Tag=text;
        }
        Fill(threadTile,plan?.Runs?.Count,$"trajetos · {plan?.Runs?.Sum(r=>r.Points.Count):N0} posições");
        Fill(sequinTile,plan?.Sequins?.Centers.Count,$"lantejoulas · Ø {plan?.Sequins?.Diameter:F2} mm");
        Fill(beadTile,plan?.Beads?.Centers.Count,$"miçangas · Ø {plan?.Beads?.Diameter:F2} mm");
        closedKey.Visible=drawing is {ClosedCount:>0};openKey.Visible=drawing is {OpenCount:>0};
        threadKey.Visible=plan?.Runs!=null;sequinKey.Visible=plan?.Sequins!=null;beadKey.Visible=plan?.Beads!=null;
        tiles.Visible=plan!=null;ArrangeResults();
    }
    private enum Tone { None, Done, Warning, Error }
    private void SetTone(Tone value){
        tone.Text=value switch{Tone.Done=>"✓ Pronto",Tone.Warning=>"⚠ Atenção",Tone.Error=>"✕ Não foi possível concluir",_=>""};
        var (ink,back)=value switch{Tone.Done=>(Theme.Good,Theme.GoodBack),Tone.Warning=>(Theme.Caution,Theme.CautionBack),
            Tone.Error=>(Theme.Bad,Theme.BadBack),_=>(Theme.Border,Theme.Surface)};
        tone.ForeColor=ink;feedback.Recolor(back,ink);
        tone.Visible=value!=Tone.None;
    }
    private void Say(Tone value,string text){status.Text=text;SetTone(value);}
    /// <summary>Marca as etapas prontas e a atual e mostra as instruções enquanto não há desenho.</summary>
    private void RefreshGuide(){
        bool art=drawing is {ClosedCount:>0},materials=art&&(thread.Checked||sequin.Checked||bead.Checked);
        // Simular não é conferir: a etapa só termina depois da revisão de cobertura.
        var done=new[]{art,materials,plan!=null&&reviewed,plan!=null&&saved};
        int current=Array.IndexOf(done,false);
        for(int i=0;i<steps.Length;i++)steps[i].Mark(done[i]?StepState.Done:i==current?StepState.Current:StepState.Pending);
        realistic.Enabled=plan!=null;RefreshLook();
        generate.Visible=plan==null;reviewCoverage.Visible=plan!=null;
        open.Text=drawing==null?"Abrir…":"Trocar…";open.AccessibleName=drawing==null?"Abrir desenho":"Trocar desenho";
        bool guide=!busy&&(drawing==null||showHelp);
        welcome.Visible=guide;preview.Visible=zoom.Visible=legend.Visible=!guide;welcome.Back.Visible=drawing!=null;
        help.Text=showHelp&&drawing!=null?"Voltar ao desenho":"Como usar";
        help.Enabled=!busy&&drawing!=null;
        ShowResults();
    }
    private void RefreshLook(){foreach(var key in new[]{sequinKey,beadKey})key.Realistic(realistic.Checked&&plan!=null);}
    private static string? DroppedFile(DragEventArgs e)=>
        e.Data?.GetData(DataFormats.FileDrop) is string[]{Length:1} files&&
        Path.GetExtension(files[0]).ToLowerInvariant() is ".cdr" or ".dxf" or ".plt" or ".dst" or ".dhe"?files[0]:null;
    private async Task OpenFile(string path){
        if(busy)return;
        switch(Path.GetExtension(path).ToLowerInvariant()){
            case ".dst":await InspectDst(path);break;
            case ".dhe":Say(Tone.Warning,"O formato DHE ainda não é suportado. Abra a arte em CDR, DXF ou PLT, ou o bordado em DST.");break;
            default:await LoadDrawing(path);break;
        }
    }
    private void RefreshSaveHint()=>saveHint.Text=
        plan==null?"Gere a simulação para liberar os arquivos.":
        plan.CanExportDst?"Disponíveis: CSV e DST de linha.":
        plan.CanExportDecorations?"Disponíveis: CSV e DST de adornos.":
        "Disponível: CSV. Para o DST de adornos, marque a reserva de 0,2 mm e simule de novo.";
    private decimal SuggestedStep=>Math.Clamp((decimal)OutlinePlanner.SuggestedStep((double)diameter.Value),sequinStep.Minimum,sequinStep.Maximum);
    private decimal LeastStep=>(decimal)OutlinePlanner.LeastStep((double)diameter.Value);
    // Acima do diâmetro, as peças ficam separadas: um pouco além dele basta para a barra.
    private decimal WidestStep=>Math.Max(LeastStep,diameter.Value)+1;
    private const decimal MostGap=3;
    private const string Gaps="Folga entre peças",BeadGaps="Distância entre miçangas";
    private bool Outlined=>beadPlace.SelectedIndex==1;
    /// <summary>A menor distância até a linha depende das duas peças. O que o operador afastou além dela é mantido.</summary>
    private void LimitEdge(){
        decimal least=Math.Ceiling((decimal)OutlinePlanner.LeastEdge((double)diameter.Value,(double)beadDiameter.Value)*100)/100,extra=sequinEdge.Value-sequinEdge.Minimum;
        sequinEdge.Maximum=Math.Max(sequinEdge.Maximum,least+2);sequinEdge.Minimum=least;sequinEdge.Maximum=least+2;
        sequinEdge.Value=least+extra;edgeSlider.Reach(least,least+2);
    }
    /// <summary>No contorno, a reserva do DST já afasta as miçangas em 0,4 mm: um valor menor não teria efeito.</summary>
    private void LimitGap(){
        gap.Minimum=Outlined&&reserve.Checked?.4m:0;gapSlider.Reach(gap.Minimum,MostGap);
        gapLabel.Text=Outlined?BeadGaps:Gaps;gap.AccessibleName=gapLabel.Text+" (mm)";gapSlider.AccessibleName=gap.AccessibleName+", barra";
    }
    private void RefreshFields(){
        threadFields.Visible=thread.Checked;
        sequinFields.Visible=sequin.Checked;
        beadFields.Visible=bead.Checked;
        decorationFields.Visible=sequin.Checked||bead.Checked;
        // Padrão, passo e distância até a linha só valem com as miçangas no contorno; na malha comum, a folga define a distância.
        bool overlapped=sequin.Checked&&bead.Checked&&Outlined;
        patternField.Visible=stepField.Visible=edgeField.Visible=overlapped;
        bool ready=!busy&&drawing is {ClosedCount:>0};
        thread.Enabled=sequin.Enabled=bead.Enabled=ready;
        spacing.Enabled=stitch.Enabled=ready&&thread.Checked;
        diameter.Enabled=ready&&sequin.Checked;
        beadDiameter.Enabled=beadPlace.Enabled=ready&&bead.Checked;
        pattern.Enabled=sequinStep.Enabled=stepSlider.Enabled=sequinEdge.Enabled=edgeSlider.Enabled=ready&&overlapped;
        reserve.Enabled=gap.Enabled=gapSlider.Enabled=ready&&(sequin.Checked||bead.Checked);
        zoom.Enabled=drawing!=null;
        convert.Enabled=generate.Enabled=ready&&(thread.Checked||sequin.Checked||bead.Checked);
        RefreshGuide();
    }
    private void SetBusy(bool value){
        busy=value;progress.Visible=cancelWork.Visible=value;cancelWork.Enabled=value&&work is {IsCancellationRequested:false};open.Enabled=!value;sample.Enabled=!value;compare.Enabled=!value;inspectDst.Enabled=!value;
        findUpdate.Enabled=updateNow.Enabled=!value;if(!value)progress.Style=ProgressBarStyle.Marquee;
        reviewCoverage.Enabled=!value&&coverage!=null;
        export.Enabled=!value&&plan!=null;
        exportDecorations.Enabled=!value&&plan?.CanExportDecorations==true;
        exportDst.Enabled=!value&&plan?.CanExportDst==true;
        RefreshFields();RefreshSaveHint();
    }
    private CancellationToken BeginWork(){
        if(busy)throw new InvalidOperationException("Já existe uma operação em andamento.");
        work=new CancellationTokenSource();SetBusy(true);return work.Token;
    }
    private void CancelWork(){
        if(work is not {IsCancellationRequested:false})return;
        work.Cancel();cancelWork.Enabled=false;status.Text="Cancelando operação…";
    }
    private void EndWork(){
        work?.Dispose();work=null;SetBusy(false);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        base.OnFormClosing(e);
        if(!busy){closing.Cancel();return;}
        // Não descartar controles enquanto um worker ainda pode publicar.
        CancelWork();e.Cancel=true;
        status.Text="Aguarde o término da operação para fechar.";
    }
    private void ClearPlan(){
        plan=null;coverage=null;reviewed=saved=false;reviewCoverage.Enabled=false;preview.Runs=null;preview.Sequins=null;preview.Beads=null;
        preview.Invalidate();export.Enabled=false;exportDst.Enabled=false;exportDecorations.Enabled=false;RefreshSaveHint();RefreshGuide();
        if(drawing!=null)status.Text=generate.Enabled?"Materiais escolhidos. Converta para a bordadeira ou gere a simulação para ver a prévia.":"Marque um ou mais materiais.";
    }
    private bool ConfirmComparisonSettings(out double s,out double l,out double d,out double g){
        using var settings=new AppWindow{Text="Medidas da comparação",StartPosition=FormStartPosition.CenterParent,
            AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,FormBorderStyle=FormBorderStyle.FixedDialog,
            MinimizeBox=false,MaximizeBox=false,Font=Font};
        var fields=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.TopDown,
            WrapContents=false,Padding=new Padding(12)};
        var line=Numeric(spacing.Value,spacing.Minimum,spacing.Maximum);
        var point=Numeric(stitch.Value,stitch.Minimum,stitch.Maximum);
        var disc=Numeric(diameter.Value,diameter.Minimum,diameter.Maximum);
        var clearance=Numeric(gap.Value,gap.Minimum,gap.Maximum);
        fields.Controls.Add(Field("Distância entre linhas (mm)",line));
        fields.Controls.Add(Field("Comprimento máx. do ponto (mm)",point));
        fields.Controls.Add(Field("Diâmetro da lantejoula (mm)",disc));
        fields.Controls.Add(Field("Folga entre peças (mm)",clearance));
        var ok=new Button{Text="Comparar",AutoSize=true,DialogResult=DialogResult.OK};
        var cancel=new Button{Text="Cancelar",AutoSize=true,DialogResult=DialogResult.Cancel};
        fields.Controls.Add(Row(ok,cancel));settings.Controls.Add(fields);
        settings.AcceptButton=ok;settings.CancelButton=cancel;
        bool accepted=settings.ShowDialog(this)==DialogResult.OK;
        s=(double)line.Value;l=(double)point.Value;d=(double)disc.Value;g=(double)clearance.Value;
        return accepted;
    }
    private async Task InspectDst(string path){
        if(busy)return;
        string oldStatus=status.Text;
        CancellationToken token=BeginWork();status.Text="Lendo registros DST…";
        try{
            var result=await Task.Run(()=>{
                if(!Path.GetExtension(path).Equals(".dst",StringComparison.OrdinalIgnoreCase))
                    throw new FormatException("Escolha um arquivo DST.");
                using var stream=File.OpenRead(path);
                if(stream.Length>512L+3L*DstReader.MaxRecords+1L)throw new FormatException("Arquivo DST maior que o limite de leitura.");
                return DstReader.Read(stream,token);
            });
            token.ThrowIfCancellationRequested();
            using var window=new DstInspectionForm(result,path);
            status.Text=oldStatus;window.ShowDialog(this);
        }catch(OperationCanceledException){status.Text="Inspeção DST cancelada.";}
        catch(Exception ex){Say(Tone.Error,"DST recusado: "+ex.Message);}
        finally{EndWork();}
    }
    private async Task CompareDrawings(){
        if(busy)return;
        using var dx=new OpenFileDialog{Title="Escolha o desenho DXF",Filter="DXF (*.dxf)|*.dxf",CheckFileExists=true};
        if(dx.ShowDialog(this)!=DialogResult.OK)return;
        using var pl=new OpenFileDialog{Title="Escolha o desenho PLT",Filter="PLT (*.plt)|*.plt",CheckFileExists=true};
        if(pl.ShowDialog(this)!=DialogResult.OK)return;
        string oldStatus=status.Text,dxfPath=dx.FileName,pltPath=pl.FileName;
        if(!ConfirmComparisonSettings(out double s,out double l,out double d,out double g))return;
        CancellationToken token=BeginWork();status.Text="Calculando comparação…";
        try{
            var result=await Task.Run(()=>{
                if(!Path.GetExtension(dxfPath).Equals(".dxf",StringComparison.OrdinalIgnoreCase)||
                   !Path.GetExtension(pltPath).Equals(".plt",StringComparison.OrdinalIgnoreCase))
                    throw new FormatException("Escolha um DXF e um PLT.");
                return DrawingComparison.Create(ReadDrawing(dxfPath,token),ReadDrawing(pltPath,token),s,l,d,g,token);
            });
            token.ThrowIfCancellationRequested();
            using var window=new ComparisonForm(result,dxfPath,pltPath,s,l,d,g);
            status.Text=oldStatus;window.ShowDialog(this);
        }catch(OperationCanceledException){status.Text="Comparação cancelada.";}
        catch(Exception ex){Say(Tone.Error,"Comparação recusada: "+ex.Message);}
        finally{EndWork();}
    }
    private Drawing ReadDrawing(string path,CancellationToken token){
        token.ThrowIfCancellationRequested();
        if(new FileInfo(path).Length>32*1024*1024)throw new FormatException("Desenho maior que 32 MB.");
        string extension=Path.GetExtension(path).ToLowerInvariant();
        if(extension==".cdr"){using var file=File.OpenRead(path);return CdrImporter.Read(file,token);}
        var importer=extension switch {
            ".dxf"=>dxfImporter, ".plt"=>pltImporter,
            _=>throw new FormatException("Extensão não suportada.")
        };
        using var reader=File.OpenText(path);return importer.Read(reader,token);
    }
    private async Task LoadDrawing(string path){
        if(busy)return;
        showHelp=false;
        thread.Checked=sequin.Checked=bead.Checked=reserve.Checked=false;beadPlace.SelectedIndex=pattern.SelectedIndex=0;
        ClearPlan();drawing=null;chosen=preview.Chosen=null;preview.Drawing=null;preview.ResetView();fileName.Text="Carregando…";metrics.Text="—";preview.Invalidate();
        CancellationToken token=BeginWork();status.Text="Importando desenho…";
        try{
            var (d,bounds)=await Task.Run(()=>{var art=ReadDrawing(path,token);return (art,DrawingBounds.From(art));});
            token.ThrowIfCancellationRequested();
            drawing=d;preview.Drawing=d;preview.Invalidate();
            fileName.Text=Path.GetFileName(path);
            double w=bounds.Width,h=bounds.Height;
            metrics.Text=$"{w:F1} × {h:F1} mm · {d.ClosedCount} fechados · {d.OpenCount} abertos";
            Say(d.OpenCount>0?Tone.Warning:Tone.Done,d.ClosedCount==0?"Sem áreas fechadas. Feche os contornos no editor e importe novamente.":
                "Desenho aberto. Marque um ou mais materiais."+(d.OpenCount>0?" Contornos abertos serão excluídos.":""));
        }catch(OperationCanceledException){fileName.Text="Nenhum desenho carregado";metrics.Text=NoArt;status.Text="Importação cancelada.";}
        catch(Exception ex){fileName.Text="Nenhum desenho carregado";metrics.Text=NoArt;Say(Tone.Error,"Importação recusada: "+ex.Message);}
        finally{EndWork();}
    }
    private async Task Generate(){
        var d=drawing;if(d==null||busy)return;
        ClearPlan();CancellationToken token=BeginWork();status.Text="Calculando…";
        try{
            var options=new MaterialOptions(thread.Checked,sequin.Checked,bead.Checked,
                (double)spacing.Value,(double)stitch.Value,(double)diameter.Value,(double)beadDiameter.Value,(double)gap.Value,reserve.Checked,chosen,
                bead.Checked&&Outlined,(double)sequinStep.Value,(SequinPattern)pattern.SelectedIndex,
                // O mínimo da tela é arredondado; zero pede a menor distância exata.
                sequinEdge.Value==sequinEdge.Minimum?0:(double)sequinEdge.Value);
            var (result,diagnostic)=await Task.Run(()=>{
                var generated=MaterialPlan.Create(d,options,token);
                return (generated,CoverageAnalyzer.Analyze(d,generated,cancellationToken:token));
            });
            token.ThrowIfCancellationRequested();
            plan=result;coverage=diagnostic;
            preview.Runs=result.Runs;preview.Sequins=result.Sequins;preview.Beads=result.Beads;
            var items=new List<string>();
            if(chosen!=null)items.Add(chosen.Count==1?"Só 1 contorno escolhido.":$"Só {chosen.Count} contornos escolhidos.");
            // Só o passo é aviso: o recheio já cobre o que a lantejoula escolhida alcança. As porcentagens não são arredondadas para cima.
            bool loose=result.Coverage<OutlinePlanner.CoverageGoal&&(decimal)options.SequinStep>SuggestedStep;
            static string Percent(double value)=>$"{Math.Floor(value*10)/10:F1}%";
            string covered=result is not {Coverage: { } ground,TotalCoverage: { } total}?"":$" Fundo coberto: {Percent(ground)}"+
                (loose?$" (meta: {OutlinePlanner.CoverageGoal:F0}%)":"")+$"; com a borda: {Percent(total)}."+(loose?$" A distância entre lantejoulas deixa vazios; use {SuggestedStep:F2} mm.":"");
            if(options.BeadOutline)items.Add("Miçangas no contorno."+(options.Sequins&&options.Pattern!=SequinPattern.Automatic?$" Padrão: {pattern.Text.ToLower()}.":"")+covered);
            else if(options.Sequins&&options.Beads)items.Add("Adornos alternados na malha do maior diâmetro.");
            if(d.OpenCount>0)items.Add(d.OpenCount+" contornos abertos excluídos.");
            items.Add(diagnostic.HasWarnings?"Atenção: revise a cobertura por região.":"Revise a cobertura antes de salvar.");
            status.Text=string.Join(Environment.NewLine,items);
            SetTone(diagnostic.HasWarnings||d.OpenCount>0||loose?Tone.Warning:Tone.Done);
            preview.Invalidate();
        }catch(OperationCanceledException){ClearPlan();status.Text="Simulação cancelada. Gere uma nova quando quiser.";}
        catch(Exception ex){
            ClearPlan();
            // Sem plano não há revisão onde mudar a escolha; voltar a todos evita um beco sem saída.
            string reset=chosen==null?"":"\nA escolha voltou para todos os contornos.";
            chosen=preview.Chosen=null;preview.Invalidate();
            Say(Tone.Error,"Não foi possível gerar: "+ex.Message+reset);
        }
        finally{EndWork();}
    }
    /// <summary>Do desenho ao DST em um clique; as conferências antes de salvar continuam as mesmas.</summary>
    private async Task ConvertDrawing(){
        if(busy)return;
        // O DST de adornos exige a reserva; a caixa marcada mostra a escolha ao operador.
        if(sequin.Checked||bead.Checked)reserve.Checked=true;
        if(plan==null)await Generate();
        if(plan is not { } ready)return;
        if(ready.CanExportDst)await ExportDst();
        else if(ready.CanExportDecorations)await ExportDecorations();
    }
    private bool ReviewCoverage(bool forSaving,[CallerMemberName]string route=""){
        if(busy||drawing==null||plan==null||coverage==null)return false;
        using var dialog=new CoverageDialog(drawing,coverage,chosen,forSaving);
        var answer=dialog.ShowDialog(this);
        if(answer==DialogResult.Retry){_=ApplyChoice(dialog.Chosen,forSaving?route:"");return false;}
        bool accepted=answer==DialogResult.OK;
        if(forSaving&&!accepted)status.Text="Salvamento cancelado; revise a cobertura.";
        else{reviewed=true;RefreshGuide();}
        return accepted;
    }
    /// <summary>Simula só os contornos escolhidos e retoma o caminho de onde a revisão foi aberta.</summary>
    private async Task ApplyChoice(IReadOnlySet<int>? choice,string route){
        chosen=preview.Chosen=choice;
        await Generate();
        if(plan==null)return;
        switch(route){
            case nameof(ExportDst):await ExportDst();break;
            case nameof(ExportDecorations):await ExportDecorations();break;
            case nameof(Export):Export();break;
            default:ReviewCoverage(false);break;
        }
    }
    private async Task ExportDecorations(){
        if(busy||plan is not {CanExportDecorations:true} current||!ReviewCoverage(true))return;
        using var settings=new DecorationDialog(current);
        if(settings.ShowDialog(this)!=DialogResult.OK)return;
        var s=settings.Sequins;
        var b=settings.Beads;
        CancellationToken token=BeginWork();
        try{
            status.Text="Verificando DST de adornos…";
            var data=await Task.Run(()=>DstExport.EncodeDecorations(current,s,b,token));
            await ReviewAndSaveDst(data,current,s,b,"adornos-experimental.dst",token);
        }catch(OperationCanceledException){status.Text="DST de adornos cancelado.";}
        catch(Exception ex){Say(Tone.Error,"Falha no DST de adornos: "+ex.Message);}
        finally{EndWork();}
    }
    private async Task ExportDst(){
        if(busy||plan?.CanExportDst!=true||plan.Runs is not { } runs||!ReviewCoverage(true))return;
        if(MessageBox.Show(this,"DST experimental apenas para análise. Não use na máquina antes da validação controlada. Continuar?",
            "Exportar DST experimental",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning)!=DialogResult.OK)return;
        CancellationToken token=BeginWork();status.Text="Verificando DST de linha…";
        try{
            var current=plan;
            var data=await Task.Run(()=>DstExport.Encode(runs,token));
            await ReviewAndSaveDst(data,current,null,null,"bordado-experimental.dst",token);
        }
        catch(OperationCanceledException){status.Text="DST de linha cancelado.";}
        catch(Exception ex){Say(Tone.Error,"Falha ao gerar DST: "+ex.Message);}
        finally{EndWork();}
    }
    private async Task ReviewAndSaveDst(byte[] data,MaterialPlan source,DecorationSetting? sequins,DecorationSetting? beads,string suggestedName,CancellationToken token){
        var art=drawing??throw new InvalidOperationException("Nenhuma arte disponível.");
        status.Text="Lendo coordenadas do DST…";
        var (check,sequence)=await Task.Run(()=>{
            var decoded=HoopCheck.Read(data,token);
            return (decoded,DstSequenceReview.Analyze(decoded.Document,source,token));
        });
        token.ThrowIfCancellationRequested();
        using var review=new HoopDialog(DrawingBounds.From(art),check,sequence);
        if(review.ShowDialog(this)!=DialogResult.OK){status.Text="Exportação cancelada.";return;}
        token.ThrowIfCancellationRequested();
        try{
            using var dialog=new SaveFileDialog{Title="Salvar para inspeção (nome termina em -experimental.dst)",
                Filter="DST experimental (*.dst)|*.dst",DefaultExt="dst",AddExtension=true,FileName=suggestedName,OverwritePrompt=false};
            if(dialog.ShowDialog(this)!=DialogResult.OK){status.Text="Exportação cancelada.";return;}
            token.ThrowIfCancellationRequested();
            // Relê o arquivo temporário e compara com o plano antes de criar o destino.
            string path=dialog.FileName;
            status.Text="Gravando e conferindo DST…";
            await Task.Run(()=>DstFile.SaveNew(path,output=>output.Write(data),source,sequins,beads,token));
            saved=true;Say(Tone.Done,"DST experimental salvo e conferido com o plano. Visualize em leitor independente; não use na máquina.");
        }catch(OperationCanceledException){throw;}
        catch(Exception ex){Say(Tone.Error,"Falha ao salvar DST: "+ex.Message);}
    }
    private void Export(){
        if(busy||plan==null||!ReviewCoverage(true))return;
        using var dialog=new SaveFileDialog{Filter="CSV de simulação (*.csv)|*.csv",FileName="simulacao.csv",DefaultExt="csv",AddExtension=true,OverwritePrompt=false};
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        _=SaveCsv(plan,dialog.FileName);
    }
    private async Task SaveCsv(MaterialPlan current,string path){
        CancellationToken token=BeginWork();status.Text="Salvando CSV…";
        try{
            await Task.Run(()=>current.SaveNewCsv(path,token));
            saved=true;Say(Tone.Done,"CSV salvo. Use somente para análise, não na máquina.");
        }catch(OperationCanceledException){status.Text="CSV cancelado; nenhum destino novo criado.";}
        catch(Exception ex){Say(Tone.Error,"Falha ao salvar: "+ex.Message);}
        finally{EndWork();}
    }
}
