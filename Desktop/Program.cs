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
    private readonly Button open=new(){Text="Abrir desenho…",AutoSize=true};
    private readonly Button sample=new(){Text="Abrir exemplo",AutoSize=true};
    private readonly Button inspectDst=new(){Text="Visualizar DST (somente leitura)…",AutoSize=true};
    private readonly Button compare=new(){Text="Comparar DXF e PLT…",AutoSize=true};
    private readonly Button cancelWork=new(){Text="Cancelar operação",AutoSize=true,Enabled=false};
    private readonly Button convert=new(){Text="Converter para bordadeira…",AutoSize=true,Enabled=false};
    private readonly Button help=new(){Text="Como usar",AutoSize=true};
    private readonly WelcomePanel welcome=new(){Dock=DockStyle.Fill};
    private readonly Label[] steps=Enumerable.Range(0,StepNames.Length).Select(_=>Section("")).ToArray();
    private readonly Label tone=new(){AutoSize=true,Visible=false,Font=new Font("Segoe UI",10,FontStyle.Bold)};
    private readonly ProgressBar progress=new(){Dock=DockStyle.Fill,Style=ProgressBarStyle.Marquee,Visible=false,AccessibleName="Operação em andamento"};
    private readonly Button generate=new(){Text="Gerar simulação",AutoSize=true,Enabled=false};
    private readonly Button reviewCoverage=new(){Text="Revisar cobertura…",AutoSize=true,Enabled=false};
    private readonly Button export=new(){Text="Salvar CSV de simulação…",AutoSize=true,Enabled=false};
    private readonly Button exportDst=new(){Text="Salvar DST experimental (linha)…",AutoSize=true,Enabled=false};
    private readonly Button exportDecorations=new(){Text="Salvar DST de adornos (teste)…",AutoSize=true,Enabled=false};
    private readonly CheckBox reserve=new(){Text="Reservar 0,2 mm por lado para DST",AutoSize=true};
    private readonly CheckBox thread=new(){Text="Linha (Tatami)",AutoSize=true};
    private readonly CheckBox sequin=new(){Text="Lantejoulas",AutoSize=true};
    private readonly CheckBox bead=new(){Text="Miçangas",AutoSize=true};
    private readonly CheckBox beadOutline=new(){Text="Miçangas no contorno",AutoSize=true};
    private readonly NumericUpDown sequinStep=Numeric(2.40m,0.10m,30m);
    private readonly NumericUpDown beadDiameter=Numeric(2m,0.10m,30m);
    private readonly NumericUpDown spacing=Numeric(0.40m,0.05m,20m);
    private readonly NumericUpDown stitch=Numeric(3m,0.10m,20m);
    private readonly NumericUpDown diameter=Numeric(3m,0.10m,30m);
    private readonly NumericUpDown gap=Numeric(0.40m,0m,20m);
    private readonly CheckBox outlines=new(){Text="Mostrar contornos",Checked=true,AutoSize=true,Margin=new Padding(3,0,12,0)};
    private readonly Label fileName=new(){Text="Nenhum desenho carregado",AutoSize=true,Font=new Font("Segoe UI",13,FontStyle.Bold)};
    private readonly Label metrics=new(){Text="—",AutoSize=true};
    private readonly TableLayoutPanel threadFields=Measures(),sequinFields=Measures(),beadFields=Measures(),gapFields=Measures();
    private readonly FlowLayoutPanel decorationFields=new(){AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Margin=new Padding(20,6,0,3)};
    private readonly Label stepLabel;
    private readonly Label saveHint=new(){AutoSize=true};
    private readonly Label status=new(){Text="Abra um desenho CDR, DXF ou PLT para começar.",AutoSize=true,MaximumSize=new Size(350,0)};
    private readonly Label warning=new(){Text="Experimental: use os arquivos só para análise, não na máquina.",AutoSize=true,MaximumSize=new Size(350,0),ForeColor=Color.DarkRed};
    private static readonly string[] StepNames={"1. Desenho","2. Materiais (medidas em mm)","3. Converter","4. Salvar"};
    private bool showHelp,saved;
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
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(12)};
        root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,365));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        var sidebar=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(4,4,10,4)};
        sidebar.Controls.Add(updateNow);sidebar.Controls.Add(fileName);sidebar.Controls.Add(metrics);
        sidebar.Controls.Add(steps[0]);
        sidebar.Controls.Add(Row(open,sample));
        sidebar.Controls.Add(steps[1]);
        // Linhas fixas: em um painel de fluxo, mostrar um campo oculto pode mudar a ordem.
        var materials=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,Margin=new Padding(0)};
        var rows=new Control[]{thread,threadFields,sequin,sequinFields,bead,beadFields,decorationFields};
        materials.RowCount=rows.Length;
        for(int i=0;i<rows.Length;i++){
            materials.RowStyles.Add(new RowStyle(SizeType.AutoSize));materials.Controls.Add(rows[i],0,i);
        }
        sidebar.Controls.Add(materials);
        AddMeasure(threadFields,"Distância entre linhas",spacing,"Distância entre linhas (mm)");
        AddMeasure(threadFields,"Comprimento máximo",stitch,"Comprimento máx. do ponto (mm)");
        AddMeasure(sequinFields,"Diâmetro",diameter,"Diâmetro da lantejoula (mm)");
        stepLabel=AddMeasure(sequinFields,"Passo (sobrepostas)",sequinStep,"Passo entre lantejoulas (mm)");
        AddMeasure(beadFields,"Diâmetro",beadDiameter,"Diâmetro da miçanga (mm)");
        beadFields.RowCount++;beadFields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        beadFields.Controls.Add(beadOutline,0,beadFields.RowCount-1);beadFields.SetColumnSpan(beadOutline,2);
        AddMeasure(gapFields,"Folga entre peças",gap,"Folga entre peças (mm)");
        gapFields.Margin=new Padding(0);
        decorationFields.Controls.Add(gapFields);decorationFields.Controls.Add(reserve);
        sidebar.Controls.Add(steps[2]);
        sidebar.Controls.Add(Row(convert));
        sidebar.Controls.Add(Row(generate,cancelWork));sidebar.Controls.Add(reviewCoverage);
        sidebar.Controls.Add(steps[3]);
        sidebar.Controls.Add(saveHint);
        sidebar.Controls.Add(export);sidebar.Controls.Add(exportDst);
        sidebar.Controls.Add(exportDecorations);
        sidebar.Controls.Add(Section("Outras ferramentas"));
        sidebar.Controls.Add(compare);sidebar.Controls.Add(inspectDst);sidebar.Controls.Add(help);sidebar.Controls.Add(findUpdate);
        // Fora da rolagem: resultado, erros e aviso de uso ficam sempre à vista.
        var footer=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,
            BackColor=SystemColors.Window,Margin=new Padding(0,6,0,0),Padding=new Padding(6)};
        // O espaço da barra é fixo para a janela não se mexer a cada operação.
        var progressSpace=new Panel{Size=new Size(320,8)};progressSpace.Controls.Add(progress);
        footer.Controls.Add(progressSpace);footer.Controls.Add(tone);
        footer.Controls.Add(status);footer.Controls.Add(warning);
        var left=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=new Padding(0)};
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        left.RowStyles.Add(new RowStyle(SizeType.Percent,100));left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.Controls.Add(sidebar,0,0);left.Controls.Add(footer,0,1);
        root.Controls.Add(left,0,0);
        var right=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3,ColumnCount=1,Padding=new Padding(8,0,0,0)};
        right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.Percent,100));right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        zoom=new ZoomBar(preview){Dock=DockStyle.Fill};
        var art=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0)};art.Controls.Add(preview);art.Controls.Add(welcome);
        right.Controls.Add(zoom,0,0);right.Controls.Add(art,0,1);
        var legend=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,Padding=new Padding(8)};
        legend.Controls.Add(outlines);
        legend.Controls.Add(new Label{Text="● Fechado",ForeColor=Color.FromArgb(45,91,151),AutoSize=true});
        legend.Controls.Add(new Label{Text="● Aberto (excluído)",ForeColor=Color.Firebrick,AutoSize=true});
        legend.Controls.Add(new Label{Text="● Linha e lantejoulas",ForeColor=Color.Teal,AutoSize=true});
        legend.Controls.Add(new Label{Text="◆ Miçangas",ForeColor=Color.Indigo,AutoSize=true});
        right.Controls.Add(legend,0,2);
        root.Controls.Add(right,1,0);Controls.Add(root);
        convert.EnabledChanged+=(_,_)=>Highlight(convert);Highlight(convert);
        AllowDrop=true;
        DragEnter+=(_,e)=>e.Effect=!busy&&DroppedFile(e)!=null?DragDropEffects.Copy:DragDropEffects.None;
        // Adiar libera o Explorer antes de abrir janelas ou processar o arquivo.
        DragDrop+=(_,e)=>{if(DroppedFile(e) is { } path)BeginInvoke(async ()=>await OpenFile(path));};
        foreach(var material in new[]{thread,sequin,bead})
            material.CheckedChanged+=(_,_)=>{RefreshFields();ClearPlan();};
        foreach(var input in new[]{spacing,stitch,diameter,sequinStep,beadDiameter,gap})input.ValueChanged+=(_,_)=>ClearPlan();
        reserve.CheckedChanged+=(_,_)=>ClearPlan();
        beadOutline.CheckedChanged+=(_,_)=>{RefreshFields();ClearPlan();};
        outlines.CheckedChanged+=(_,_)=>{preview.ShowContours=outlines.Checked;preview.Invalidate();};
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
        generate.Click+=async (_,_)=>await Generate();
        reviewCoverage.Click+=(_,_)=>ReviewCoverage(false);
        export.Click+=(_,_)=>Export();
        exportDst.Click+=async (_,_)=>await ExportDst();
        exportDecorations.Click+=async (_,_)=>await ExportDecorations();
        WrapText(sidebar,sidebar);WrapText(footer,footer);WrapText(welcome,welcome);
        RefreshFields();RefreshSaveHint();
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
    private static Label Section(string text)=>new(){Text=text,AutoSize=true,Font=new Font("Segoe UI",10,FontStyle.Bold),Margin=new Padding(3,14,3,3)};
    private static TableLayoutPanel Measures(){
        var table=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=2,Margin=new Padding(20,0,0,3)};
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,170));table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        return table;
    }
    private static Label AddMeasure(TableLayoutPanel table,string text,NumericUpDown input,string accessibleName){
        input.AccessibleName=accessibleName;
        int row=table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label=new Label{Text=text,AutoSize=true,Anchor=AnchorStyles.Left};
        table.Controls.Add(label,0,row);table.Controls.Add(input,1,row);return label;
    }
    /// <summary>Destaca a ação principal; em alto contraste, mantém as cores do Windows.</summary>
    private static void Highlight(Button button){
        if(SystemInformation.HighContrast)return;
        button.FlatStyle=button.Enabled?FlatStyle.Flat:FlatStyle.Standard;
        button.BackColor=button.Enabled?Color.FromArgb(45,91,151):Color.Empty;
        button.ForeColor=button.Enabled?Color.White:Color.Empty;
        button.UseVisualStyleBackColor=!button.Enabled;
    }
    private enum Tone { None, Done, Warning, Error }
    private void SetTone(Tone value){
        tone.Text=value switch{Tone.Done=>"✓ Pronto",Tone.Warning=>"⚠ Atenção",Tone.Error=>"✕ Não foi possível concluir",_=>""};
        if(!SystemInformation.HighContrast)
            tone.ForeColor=value switch{Tone.Done=>Color.DarkGreen,Tone.Warning=>Color.FromArgb(140,80,0),_=>Color.Firebrick};
        tone.Visible=value!=Tone.None;
    }
    private void Say(Tone value,string text){status.Text=text;SetTone(value);}
    /// <summary>Marca as etapas prontas e a atual e mostra as instruções enquanto não há desenho.</summary>
    private void RefreshGuide(){
        bool art=drawing is {ClosedCount:>0},materials=art&&(thread.Checked||sequin.Checked||bead.Checked);
        var done=new[]{art,materials,plan!=null,plan!=null&&saved};
        int current=Array.IndexOf(done,false);
        for(int i=0;i<steps.Length;i++){
            steps[i].Text=(done[i]?"✓ ":i==current?"▶ ":"")+StepNames[i];
            steps[i].AccessibleName=StepNames[i]+(done[i]?": concluída":i==current?": etapa atual":": pendente");
            if(!SystemInformation.HighContrast)
                steps[i].ForeColor=done[i]?Color.DarkGreen:i==current?Color.FromArgb(45,91,151):SystemColors.ControlText;
        }
        bool guide=!busy&&(drawing==null||showHelp);
        welcome.Visible=guide;preview.Visible=!guide;
        help.Text=showHelp&&drawing!=null?"Voltar ao desenho":"Como usar";
        help.Enabled=!busy&&drawing!=null;
    }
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
    private void RefreshFields(){
        threadFields.Visible=thread.Checked;
        sequinFields.Visible=sequin.Checked;
        beadFields.Visible=bead.Checked;
        decorationFields.Visible=sequin.Checked||bead.Checked;
        // O passo só vale com as miçangas no contorno; na malha comum, a folga define a distância.
        bool overlapped=sequin.Checked&&bead.Checked&&beadOutline.Checked;
        sequinStep.Visible=stepLabel.Visible=overlapped;
        bool ready=!busy&&drawing is {ClosedCount:>0};
        thread.Enabled=sequin.Enabled=bead.Enabled=ready;
        spacing.Enabled=stitch.Enabled=ready&&thread.Checked;
        diameter.Enabled=ready&&sequin.Checked;
        beadDiameter.Enabled=beadOutline.Enabled=ready&&bead.Checked;
        sequinStep.Enabled=ready&&overlapped;
        reserve.Enabled=gap.Enabled=ready&&(sequin.Checked||bead.Checked);
        zoom.Enabled=drawing!=null;
        convert.Enabled=generate.Enabled=ready&&(thread.Checked||sequin.Checked||bead.Checked);
        RefreshGuide();
    }
    private void SetBusy(bool value){
        busy=value;progress.Visible=value;cancelWork.Enabled=value&&work is {IsCancellationRequested:false};open.Enabled=!value;sample.Enabled=!value;compare.Enabled=!value;inspectDst.Enabled=!value;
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
        plan=null;coverage=null;saved=false;reviewCoverage.Enabled=false;preview.Runs=null;preview.Sequins=null;preview.Beads=null;
        preview.Invalidate();export.Enabled=false;exportDst.Enabled=false;exportDecorations.Enabled=false;RefreshSaveHint();RefreshGuide();
        if(drawing!=null)status.Text=generate.Enabled?"Gere uma nova simulação.":"Marque um ou mais materiais.";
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
        thread.Checked=sequin.Checked=bead.Checked=beadOutline.Checked=reserve.Checked=false;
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
        }catch(OperationCanceledException){fileName.Text="Nenhum desenho carregado";status.Text="Importação cancelada.";}
        catch(Exception ex){fileName.Text="Nenhum desenho carregado";Say(Tone.Error,"Importação recusada: "+ex.Message);}
        finally{EndWork();}
    }
    private async Task Generate(){
        var d=drawing;if(d==null||busy)return;
        ClearPlan();CancellationToken token=BeginWork();status.Text="Calculando…";
        try{
            var options=new MaterialOptions(thread.Checked,sequin.Checked,bead.Checked,
                (double)spacing.Value,(double)stitch.Value,(double)diameter.Value,(double)beadDiameter.Value,(double)gap.Value,reserve.Checked,chosen,
                bead.Checked&&beadOutline.Checked,(double)sequinStep.Value);
            var (result,diagnostic)=await Task.Run(()=>{
                var generated=MaterialPlan.Create(d,options,token);
                return (generated,CoverageAnalyzer.Analyze(d,generated,cancellationToken:token));
            });
            token.ThrowIfCancellationRequested();
            plan=result;coverage=diagnostic;
            preview.Runs=result.Runs;preview.Sequins=result.Sequins;preview.Beads=result.Beads;
            var items=new List<string>();
            if(chosen!=null)items.Add(chosen.Count==1?"Só 1 contorno escolhido.":$"Só {chosen.Count} contornos escolhidos.");
            if(result.Runs is { } runs)items.Add($"{runs.Count:N0} trajetos · {runs.Sum(r=>r.Points.Count):N0} posições");
            if(result.Sequins is { } s)items.Add($"{s.Centers.Count:N0} lantejoulas · Ø {s.Diameter:F2} mm");
            if(result.Beads is { } b)items.Add($"{b.Centers.Count:N0} miçangas · Ø {b.Diameter:F2} mm");
            if(options.BeadOutline)items.Add("Miçangas no contorno."+(options.Sequins?$" Lantejoulas em fileiras a cada {options.SequinStep:F2} mm.":""));
            else if(options.Sequins&&options.Beads)items.Add("Adornos alternados na malha do maior diâmetro.");
            status.Text=string.Join(Environment.NewLine,items);
            if(d.OpenCount>0)status.Text+="\n"+d.OpenCount+" contornos abertos excluídos.";
            status.Text+=diagnostic.HasWarnings?"\nAtenção: revise a cobertura por região.":"\nRevise a cobertura antes de salvar.";
            SetTone(diagnostic.HasWarnings||d.OpenCount>0?Tone.Warning:Tone.Done);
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
        if(plan!=null)(exportDecorations.Parent as ScrollableControl)?.ScrollControlIntoView(exportDecorations);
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
