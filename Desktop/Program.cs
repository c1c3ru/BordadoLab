using BordadoLab.Core;
using System.Globalization;

namespace BordadoLab.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(new DxfImporter(), new PltImporter()));
    }
}

internal sealed class MainForm : AppWindow
{
    private readonly IDrawingImporter dxfImporter;
    private readonly IDrawingImporter pltImporter;
    private readonly PreviewCanvas preview=new(){Dock=DockStyle.Fill,TabStop=false,AccessibleName="Prévia do desenho"};
    private readonly Button open=new(){Text="Abrir DXF / PLT…",AutoSize=true};
    private readonly Button sample=new(){Text="Abrir exemplo",AutoSize=true};
    private readonly Button inspectDst=new(){Text="Visualizar DST (somente leitura)…",AutoSize=true};
    private readonly Button compare=new(){Text="Comparar DXF e PLT…",AutoSize=true};
    private readonly Button cancelWork=new(){Text="Cancelar operação",AutoSize=true,Enabled=false};
    private readonly Button generate=new(){Text="Gerar simulação",AutoSize=true,Enabled=false};
    private readonly Button reviewCoverage=new(){Text="Revisar cobertura…",AutoSize=true,Enabled=false};
    private readonly Button export=new(){Text="Salvar CSV de simulação…",AutoSize=true,Enabled=false};
    private readonly Button exportDst=new(){Text="Salvar DST experimental (linha)…",AutoSize=true,Enabled=false};
    private readonly Button exportDecorations=new(){Text="Salvar DST de adornos (teste)…",AutoSize=true,Enabled=false};
    private readonly CheckBox reserve=new(){Text="Reservar 0,2 mm por lado para DST",AutoSize=true};
    private readonly CheckBox thread=new(){Text="Linha (Tatami)",AutoSize=true};
    private readonly CheckBox sequin=new(){Text="Lantejoulas",AutoSize=true};
    private readonly CheckBox bead=new(){Text="Miçangas",AutoSize=true};
    private readonly NumericUpDown beadDiameter=Numeric(2m,0.10m,30m);
    private readonly NumericUpDown spacing=Numeric(0.40m,0.05m,20m);
    private readonly NumericUpDown stitch=Numeric(3m,0.10m,20m);
    private readonly NumericUpDown diameter=Numeric(3m,0.10m,30m);
    private readonly NumericUpDown gap=Numeric(0.40m,0m,20m);
    private readonly CheckBox outlines=new(){Text="Mostrar contornos",Checked=true,AutoSize=true};
    private readonly Label fileName=new(){Text="Nenhum desenho carregado",AutoSize=true,Font=new Font("Segoe UI",11,FontStyle.Bold)};
    private readonly Label metrics=new(){Text="—",AutoSize=true};
    private readonly Label status=new(){Text="Abra um DXF ou PLT em milímetros para começar.",AutoSize=true,MaximumSize=new Size(350,0)};
    private readonly Label warning=new(){Text="CSV é simulação. Para DST de adornos, marque a reserva antes de simular. DST apenas para inspeção. Não carregar na máquina. Sem DHE.",AutoSize=true,MaximumSize=new Size(350,0),ForeColor=Color.DarkRed};
    private Drawing? drawing;
    private MaterialPlan? plan;
    private CoverageReport? coverage;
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
        var heading=new Label{Text="BordadoLab",Font=new Font("Segoe UI",22,FontStyle.Bold),AutoSize=true};
        sidebar.Controls.Add(heading);sidebar.Controls.Add(fileName);
        sidebar.Controls.Add(Row(open,sample));sidebar.Controls.Add(compare);sidebar.Controls.Add(inspectDst);sidebar.Controls.Add(metrics);
        sidebar.Controls.Add(new Label{Text="Materiais para toda a arte",AutoSize=true,Margin=new Padding(3,14,3,3)});
        sidebar.Controls.Add(thread);
        sidebar.Controls.Add(Row(sequin,bead));
        sidebar.Controls.Add(Field("Distância entre linhas (mm)",spacing));
        sidebar.Controls.Add(Field("Comprimento máx. do ponto (mm)",stitch));
        sidebar.Controls.Add(Field("Diâmetro da lantejoula (mm)",diameter));
        sidebar.Controls.Add(Field("Diâmetro da miçanga (mm)",beadDiameter));
        sidebar.Controls.Add(Field("Folga entre peças (mm)",gap));
        sidebar.Controls.Add(reserve);
        sidebar.Controls.Add(outlines);sidebar.Controls.Add(generate);sidebar.Controls.Add(cancelWork);sidebar.Controls.Add(reviewCoverage);sidebar.Controls.Add(export);sidebar.Controls.Add(exportDst);
        sidebar.Controls.Add(exportDecorations);
        sidebar.Controls.Add(status);sidebar.Controls.Add(warning);
        root.Controls.Add(sidebar,0,0);
        var right=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=2,ColumnCount=1,Padding=new Padding(8,0,0,0)};
        right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        right.RowStyles.Add(new RowStyle(SizeType.Percent,100));right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.Controls.Add(preview,0,0);
        var legend=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,Padding=new Padding(8)};
        legend.Controls.Add(new Label{Text="● Fechado",ForeColor=Color.FromArgb(45,91,151),AutoSize=true});
        legend.Controls.Add(new Label{Text="● Aberto (excluído)",ForeColor=Color.Firebrick,AutoSize=true});
        legend.Controls.Add(new Label{Text="Linha e lantejoulas",ForeColor=Color.Teal,AutoSize=true});
        legend.Controls.Add(new Label{Text="◆ Miçangas",ForeColor=Color.Indigo,AutoSize=true});
        right.Controls.Add(legend,0,1);
        root.Controls.Add(right,1,0);Controls.Add(root);
        foreach(var material in new[]{thread,sequin,bead})
            material.CheckedChanged+=(_,_)=>{RefreshFields();ClearPlan();};
        foreach(var input in new[]{spacing,stitch,diameter,beadDiameter,gap})input.ValueChanged+=(_,_)=>ClearPlan();
        reserve.CheckedChanged+=(_,_)=>ClearPlan();
        outlines.CheckedChanged+=(_,_)=>{preview.ShowContours=outlines.Checked;preview.Invalidate();};
        open.Click+=async (_,_)=>{
            using var dialog=new OpenFileDialog{Filter="Desenhos DXF e PLT (*.dxf;*.plt)|*.dxf;*.plt|DXF (*.dxf)|*.dxf|PLT (*.plt)|*.plt",CheckFileExists=true};
            if(dialog.ShowDialog(this)==DialogResult.OK)await LoadDrawing(dialog.FileName);
        };
        sample.Click+=async (_,_)=>await LoadDrawing(Path.Combine(AppContext.BaseDirectory,"samples","example.plt"));
        compare.Click+=async (_,_)=>await CompareDrawings();
        inspectDst.Click+=async (_,_)=>await InspectDst();
        cancelWork.Click+=(_,_)=>CancelWork();
        generate.Click+=async (_,_)=>await Generate();
        reviewCoverage.Click+=(_,_)=>ReviewCoverage(false);
        export.Click+=(_,_)=>Export();
        exportDst.Click+=async (_,_)=>await ExportDst();
        exportDecorations.Click+=async (_,_)=>await ExportDecorations();
        WrapText(sidebar,sidebar);
        RefreshFields();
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
    private void RefreshFields(){
        bool ready=!busy&&drawing is {ClosedCount:>0};
        thread.Enabled=sequin.Enabled=bead.Enabled=ready;
        spacing.Enabled=stitch.Enabled=ready&&thread.Checked;
        diameter.Enabled=ready&&sequin.Checked;
        beadDiameter.Enabled=ready&&bead.Checked;
        reserve.Enabled=gap.Enabled=ready&&(sequin.Checked||bead.Checked);
        generate.Enabled=ready&&(thread.Checked||sequin.Checked||bead.Checked);
    }
    private void SetBusy(bool value){
        busy=value;cancelWork.Enabled=value&&work is {IsCancellationRequested:false};open.Enabled=!value;sample.Enabled=!value;compare.Enabled=!value;inspectDst.Enabled=!value;
        reviewCoverage.Enabled=!value&&coverage!=null;
        export.Enabled=!value&&plan!=null;
        exportDecorations.Enabled=!value&&plan?.CanExportDecorations==true;
        exportDst.Enabled=!value&&plan?.CanExportDst==true;
        RefreshFields();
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
        if(!busy)return;
        // Não descartar controles enquanto um worker ainda pode publicar.
        CancelWork();e.Cancel=true;
        status.Text="Aguarde o término da operação para fechar.";
    }
    private void ClearPlan(){
        plan=null;coverage=null;reviewCoverage.Enabled=false;preview.Runs=null;preview.Sequins=null;preview.Beads=null;
        preview.Invalidate();export.Enabled=false;exportDst.Enabled=false;exportDecorations.Enabled=false;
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
    private async Task InspectDst(){
        if(busy)return;
        using var dialog=new OpenFileDialog{Title="Inspecionar DST",Filter="DST (*.dst)|*.dst",CheckFileExists=true};
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        string path=dialog.FileName,oldStatus=status.Text;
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
        catch(Exception ex){status.Text="DST recusado: "+ex.Message;}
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
        catch(Exception ex){status.Text="Comparação recusada: "+ex.Message;}
        finally{EndWork();}
    }
    private Drawing ReadDrawing(string path,CancellationToken token){
        token.ThrowIfCancellationRequested();
        if(new FileInfo(path).Length>32*1024*1024)throw new FormatException("Desenho maior que 32 MB.");
        var importer=Path.GetExtension(path).ToLowerInvariant() switch {
            ".dxf"=>dxfImporter, ".plt"=>pltImporter,
            _=>throw new FormatException("Extensão não suportada.")
        };
        using var reader=File.OpenText(path);return importer.Read(reader,token);
    }
    private async Task LoadDrawing(string path){
        if(busy)return;
        thread.Checked=sequin.Checked=bead.Checked=reserve.Checked=false;
        ClearPlan();drawing=null;preview.Drawing=null;fileName.Text="Carregando…";metrics.Text="—";preview.Invalidate();
        CancellationToken token=BeginWork();status.Text="Importando desenho…";
        try{
            var (d,bounds)=await Task.Run(()=>{var art=ReadDrawing(path,token);return (art,DrawingBounds.From(art));});
            token.ThrowIfCancellationRequested();
            drawing=d;preview.Drawing=d;preview.Invalidate();
            fileName.Text=Path.GetFileName(path);
            double w=bounds.Width,h=bounds.Height;
            metrics.Text=$"{d.ClosedCount} fechados · {d.OpenCount} abertos\n{w:F1} × {h:F1} mm";
            status.Text=d.ClosedCount==0?"Sem áreas fechadas. Feche os contornos no editor e importe novamente.":
                "Marque um ou mais materiais."+(d.OpenCount>0?" Contornos abertos serão excluídos.":"");
        }catch(OperationCanceledException){fileName.Text="Nenhum desenho carregado";status.Text="Importação cancelada.";}
        catch(Exception ex){fileName.Text="Nenhum desenho carregado";status.Text="Importação recusada: "+ex.Message;}
        finally{EndWork();}
    }
    private async Task Generate(){
        var d=drawing;if(d==null||busy)return;
        ClearPlan();CancellationToken token=BeginWork();status.Text="Calculando…";
        try{
            var options=new MaterialOptions(thread.Checked,sequin.Checked,bead.Checked,
                (double)spacing.Value,(double)stitch.Value,(double)diameter.Value,(double)beadDiameter.Value,(double)gap.Value,reserve.Checked);
            var (result,diagnostic)=await Task.Run(()=>{
                var generated=MaterialPlan.Create(d,options,token);
                return (generated,CoverageAnalyzer.Analyze(d,generated,cancellationToken:token));
            });
            token.ThrowIfCancellationRequested();
            plan=result;coverage=diagnostic;
            preview.Runs=result.Runs;preview.Sequins=result.Sequins;preview.Beads=result.Beads;
            var items=new List<string>();
            if(result.Runs is { } runs)items.Add($"{runs.Count:N0} trajetos · {runs.Sum(r=>r.Points.Count):N0} posições");
            if(result.Sequins is { } s)items.Add($"{s.Centers.Count:N0} lantejoulas · Ø {s.Diameter:F2} mm");
            if(result.Beads is { } b)items.Add($"{b.Centers.Count:N0} miçangas · Ø {b.Diameter:F2} mm");
            if(options.Sequins&&options.Beads)items.Add("Adornos alternados na malha do maior diâmetro.");
            status.Text=string.Join(Environment.NewLine,items);
            if(d.OpenCount>0)status.Text+="\n"+d.OpenCount+" contornos abertos excluídos.";
            status.Text+=diagnostic.HasWarnings?"\nAtenção: revise a cobertura por região.":"\nRevise a cobertura antes de salvar.";
            preview.Invalidate();
        }catch(OperationCanceledException){ClearPlan();status.Text="Simulação cancelada. Gere uma nova quando quiser.";}
        catch(Exception ex){ClearPlan();status.Text="Não foi possível gerar: "+ex.Message;}
        finally{EndWork();}
    }
    private bool ReviewCoverage(bool forSaving){
        if(busy||drawing==null||plan==null||coverage==null)return false;
        using var dialog=new CoverageDialog(drawing,coverage,forSaving);
        bool accepted=dialog.ShowDialog(this)==DialogResult.OK;
        if(forSaving&&!accepted)status.Text="Salvamento cancelado; revise a cobertura.";
        return accepted;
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
        catch(Exception ex){status.Text="Falha no DST de adornos: "+ex.Message;}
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
        catch(Exception ex){status.Text="Falha ao gerar DST: "+ex.Message;}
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
            status.Text="DST experimental salvo e conferido com o plano. Visualize em leitor independente; não use na máquina.";
        }catch(OperationCanceledException){throw;}
        catch(Exception ex){status.Text="Falha ao salvar DST: "+ex.Message;}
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
            status.Text="CSV salvo. Use somente para análise, não na máquina.";
        }catch(OperationCanceledException){status.Text="CSV cancelado; nenhum destino novo criado.";}
        catch(Exception ex){status.Text="Falha ao salvar: "+ex.Message;}
        finally{EndWork();}
    }
}
