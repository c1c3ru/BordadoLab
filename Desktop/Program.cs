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

internal sealed class MainForm : Form
{
    private readonly IDrawingImporter dxfImporter;
    private readonly IDrawingImporter pltImporter;
    private readonly PreviewCanvas preview=new(){Dock=DockStyle.Fill};
    private readonly Button open=new(){Text="Abrir DXF / PLT…",AutoSize=true};
    private readonly Button sample=new(){Text="Abrir exemplo",AutoSize=true};
    private readonly Button inspectDst=new(){Text="Visualizar DST (somente leitura)…",AutoSize=true};
    private readonly Button compare=new(){Text="Comparar DXF e PLT…",AutoSize=true};
    private readonly Button generate=new(){Text="Gerar simulação",AutoSize=true,Enabled=false};
    private readonly Button export=new(){Text="Salvar CSV de simulação…",AutoSize=true,Enabled=false};
    private readonly Button exportDst=new(){Text="Salvar DST experimental (linha)…",AutoSize=true,Enabled=false};
    private readonly ComboBox mode=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=180};
    private readonly NumericUpDown spacing=Numeric(0.40m,0.05m,20m);
    private readonly NumericUpDown stitch=Numeric(3m,0.10m,20m);
    private readonly NumericUpDown diameter=Numeric(3m,0.10m,30m);
    private readonly NumericUpDown gap=Numeric(0.40m,0m,20m);
    private readonly CheckBox outlines=new(){Text="Mostrar contornos",Checked=true,AutoSize=true};
    private readonly Label fileName=new(){Text="Nenhum desenho carregado",AutoSize=true,Font=new Font("Segoe UI",11,FontStyle.Bold)};
    private readonly Label metrics=new(){Text="—",AutoSize=true};
    private readonly Label status=new(){Text="Abra um DXF ou PLT em milímetros para começar.",AutoSize=true,MaximumSize=new Size(350,0)};
    private readonly Label warning=new(){Text="CSV é simulação. DST experimental apenas para linha: não carregar na máquina antes da validação. DHE e lantejoulas não suportados no DST.",AutoSize=true,MaximumSize=new Size(350,0),ForeColor=Color.DarkRed};
    private Drawing? drawing;
    private IReadOnlyList<TatamiRun>? runs;
    private SequinPlan? sequins;
    private bool busy;

    public MainForm(IDrawingImporter dxfImporter, IDrawingImporter pltImporter)
    {
        this.dxfImporter=dxfImporter;
        this.pltImporter=pltImporter;
        Text="BordadoLab — Digitalização experimental";
        Font=new Font("Segoe UI",10);
        MinimumSize=new Size(850,660);Size=new Size(1200,800);
        StartPosition=FormStartPosition.CenterScreen;
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(12)};
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,365));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        var sidebar=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(4,4,10,4)};
        var heading=new Label{Text="BordadoLab",Font=new Font("Segoe UI",22,FontStyle.Bold),AutoSize=true};
        sidebar.Controls.Add(heading);sidebar.Controls.Add(fileName);
        sidebar.Controls.Add(Row(open,sample));sidebar.Controls.Add(compare);sidebar.Controls.Add(inspectDst);sidebar.Controls.Add(metrics);
        sidebar.Controls.Add(new Label{Text="Modo de preenchimento",AutoSize=true,Margin=new Padding(3,14,3,3)});
        mode.Items.AddRange(new object[]{"Tatami — linha","Lantejoulas — malha hexagonal"}); mode.SelectedIndex=0;
        sidebar.Controls.Add(mode);
        sidebar.Controls.Add(Field("Distância entre linhas (mm)",spacing));
        sidebar.Controls.Add(Field("Comprimento máx. do ponto (mm)",stitch));
        sidebar.Controls.Add(Field("Diâmetro da lantejoula (mm)",diameter));
        sidebar.Controls.Add(Field("Folga entre peças (mm)",gap));
        sidebar.Controls.Add(outlines);sidebar.Controls.Add(generate);sidebar.Controls.Add(export);sidebar.Controls.Add(exportDst);
        sidebar.Controls.Add(status);sidebar.Controls.Add(warning);
        root.Controls.Add(sidebar,0,0);
        var right=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=2,ColumnCount=1,Padding=new Padding(8,0,0,0)};
        right.RowStyles.Add(new RowStyle(SizeType.Percent,100));right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.Controls.Add(preview,0,0);
        var legend=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,Padding=new Padding(8)};
        legend.Controls.Add(new Label{Text="● Fechado",ForeColor=Color.FromArgb(45,91,151),AutoSize=true});
        legend.Controls.Add(new Label{Text="● Aberto (excluído)",ForeColor=Color.Firebrick,AutoSize=true});
        legend.Controls.Add(new Label{Text="● Simulação",ForeColor=Color.Teal,AutoSize=true});
        right.Controls.Add(legend,0,1);
        root.Controls.Add(right,1,0);Controls.Add(root);
        mode.SelectedIndexChanged+=(_,_)=>{RefreshFields();ClearPlan();};
        foreach(var input in new[]{spacing,stitch,diameter,gap}) input.ValueChanged+=(_,_)=>ClearPlan();
        outlines.CheckedChanged+=(_,_)=>{preview.ShowContours=outlines.Checked;preview.Invalidate();};
        open.Click+=async (_,_)=>{
            using var dialog=new OpenFileDialog{Filter="Desenhos DXF e PLT (*.dxf;*.plt)|*.dxf;*.plt|DXF (*.dxf)|*.dxf|PLT (*.plt)|*.plt",CheckFileExists=true};
            if(dialog.ShowDialog(this)==DialogResult.OK)await LoadDrawing(dialog.FileName);
        };
        sample.Click+=async (_,_)=>await LoadDrawing(Path.Combine(AppContext.BaseDirectory,"samples","example.plt"));
        compare.Click+=async (_,_)=>await CompareDrawings();
        inspectDst.Click+=async (_,_)=>await InspectDst();
        generate.Click+=async (_,_)=>await Generate();
        export.Click+=(_,_)=>Export();
        exportDst.Click+=(_,_)=>ExportDst();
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
        panel.Controls.Add(new Label{Text=label,AutoSize=true});panel.Controls.Add(n);return panel;
    }
    private void RefreshFields(){
        bool tatami=mode.SelectedIndex==0;
        spacing.Enabled=!busy&&tatami;stitch.Enabled=!busy&&tatami;diameter.Enabled=!busy&&!tatami;gap.Enabled=!busy&&!tatami;
    }
    private void SetBusy(bool value){
        busy=value; open.Enabled=!value;sample.Enabled=!value;compare.Enabled=!value;inspectDst.Enabled=!value;mode.Enabled=!value;
        generate.Enabled=!value&&drawing!=null;export.Enabled=!value&&(runs!=null||sequins!=null);
        exportDst.Enabled=!value&&runs is {Count:>0};
        RefreshFields();
    }
    private void ClearPlan(){
        runs=null;sequins=null;preview.Runs=null;preview.Sequins=null;preview.Invalidate();export.Enabled=false;exportDst.Enabled=false;
        if(drawing!=null)status.Text="Parâmetros prontos. Gere uma nova simulação.";
    }
    private async Task InspectDst(){
        if(busy)return;
        using var dialog=new OpenFileDialog{Title="Inspecionar DST",Filter="DST (*.dst)|*.dst",CheckFileExists=true};
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        string path=dialog.FileName,oldStatus=status.Text;
        SetBusy(true);status.Text="Lendo registros DST…";
        try{
            var result=await Task.Run(()=>{
                if(!Path.GetExtension(path).Equals(".dst",StringComparison.OrdinalIgnoreCase))
                    throw new FormatException("Escolha um arquivo DST.");
                using var stream=File.OpenRead(path);
                if(stream.Length>512L+3L*DstReader.MaxRecords+1L)throw new FormatException("Arquivo DST maior que o limite de leitura.");
                return DstReader.Read(stream);
            });
            using var window=new DstInspectionForm(result,path);
            status.Text=oldStatus;window.ShowDialog(this);
        }catch(Exception ex){status.Text="DST recusado: "+ex.Message;}
        finally{SetBusy(false);}
    }
    private async Task CompareDrawings(){
        if(busy)return;
        using var dx=new OpenFileDialog{Title="Escolha o desenho DXF",Filter="DXF (*.dxf)|*.dxf",CheckFileExists=true};
        if(dx.ShowDialog(this)!=DialogResult.OK)return;
        using var pl=new OpenFileDialog{Title="Escolha o desenho PLT",Filter="PLT (*.plt)|*.plt",CheckFileExists=true};
        if(pl.ShowDialog(this)!=DialogResult.OK)return;
        string oldStatus=status.Text,dxfPath=dx.FileName,pltPath=pl.FileName;
        double s=(double)spacing.Value,l=(double)stitch.Value,d=(double)diameter.Value,g=(double)gap.Value;
        SetBusy(true);status.Text="Calculando comparação…";
        try{
            var result=await Task.Run(()=>{
                if(!Path.GetExtension(dxfPath).Equals(".dxf",StringComparison.OrdinalIgnoreCase)||
                   !Path.GetExtension(pltPath).Equals(".plt",StringComparison.OrdinalIgnoreCase))
                    throw new FormatException("Escolha um DXF e um PLT.");
                return DrawingComparison.Create(ReadDrawing(dxfPath),ReadDrawing(pltPath),s,l,d,g);
            });
            using var window=new ComparisonForm(result,dxfPath,pltPath,s,l,d,g);
            status.Text=oldStatus;window.ShowDialog(this);
        }catch(Exception ex){status.Text="Comparação recusada: "+ex.Message;}
        finally{SetBusy(false);}
    }
    private Drawing ReadDrawing(string path){
        if(new FileInfo(path).Length>32*1024*1024)throw new FormatException("Desenho maior que 32 MB.");
        var importer=Path.GetExtension(path).ToLowerInvariant() switch {
            ".dxf"=>dxfImporter, ".plt"=>pltImporter,
            _=>throw new FormatException("Extensão não suportada.")
        };
        using var reader=File.OpenText(path);return importer.Read(reader);
    }
    private async Task LoadDrawing(string path){
        ClearPlan();drawing=null;preview.Drawing=null;fileName.Text="Carregando…";metrics.Text="—";preview.Invalidate();
        SetBusy(true);
        try{
            var d=await Task.Run(()=>ReadDrawing(path));
            drawing=d;preview.Drawing=d;preview.Invalidate();
            fileName.Text=Path.GetFileName(path);
            var pts=d.Contours.SelectMany(c=>c.Points).ToArray();
            double w=pts.Max(p=>p.X)-pts.Min(p=>p.X),h=pts.Max(p=>p.Y)-pts.Min(p=>p.Y);
            metrics.Text=$"{d.ClosedCount} fechados · {d.OpenCount} abertos\n{w:F1} × {h:F1} mm";
            status.Text=d.OpenCount>0?"Contornos abertos serão excluídos do preenchimento.":"Desenho carregado. Gere a simulação.";
        }catch(Exception ex){fileName.Text="Nenhum desenho carregado";status.Text="Importação recusada: "+ex.Message;}
        finally{SetBusy(false);}
    }
    private async Task Generate(){
        var d=drawing;if(d==null)return;
        ClearPlan();SetBusy(true);status.Text="Calculando…";
        try{
            if(mode.SelectedIndex==0){
                double s=(double)spacing.Value,l=(double)stitch.Value;
                runs=await Task.Run(()=>FillPlanner.Tatami(d,s,l));preview.Runs=runs;
                status.Text=$"{runs.Count:N0} trajetos independentes · {runs.Sum(r=>r.Points.Count):N0} posições. Sem ligação através de vazios.";
            }else{
                double dia=(double)diameter.Value,g=(double)gap.Value;
                sequins=await Task.Run(()=>FillPlanner.Sequins(d,dia,g));preview.Sequins=sequins;
                status.Text=$"{sequins.Centers.Count:N0} lantejoulas · Ø {dia:F2} mm.";
            }
            if(d.OpenCount>0)status.Text+="\n"+d.OpenCount+" contornos abertos excluídos.";
            preview.Invalidate();
        }catch(Exception ex){ClearPlan();status.Text="Não foi possível gerar: "+ex.Message;}
        finally{SetBusy(false);}
    }
    private void ExportDst(){
        if(busy||runs is not {Count:>0}||sequins!=null)return;
        if(MessageBox.Show(this,"DST experimental apenas para análise. Não use na máquina antes da validação controlada. Continuar?",
            "Exportar DST experimental",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning)!=DialogResult.OK)return;
        string? temporary=null;
        try{
            var data=DstExport.Encode(runs);
            using var dialog=new SaveFileDialog{Filter="DST convencional experimental (*.dst)|*.dst",
                DefaultExt="dst",AddExtension=true,FileName="bordado-experimental.dst",OverwritePrompt=false};
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            string path=Path.GetFullPath(dialog.FileName);
            if(!Path.GetExtension(path).Equals(".dst",StringComparison.OrdinalIgnoreCase)||File.Exists(path))
                throw new IOException("Escolha um novo arquivo com extensão .dst; arquivos existentes são preservados.");
            string candidate=Path.Combine(Path.GetDirectoryName(path)!,".bordadolab-"+Guid.NewGuid().ToString("N")+".tmp");
            using(var output=new FileStream(candidate,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                temporary=candidate;output.Write(data);output.Flush(true);
            }
            File.Move(temporary,path,overwrite:false);temporary=null;
            status.Text="DST experimental salvo. Visualize em leitor independente; não use na máquina.";
        }catch(Exception ex){status.Text="Falha ao salvar DST: "+ex.Message;}
        finally{
            if(temporary!=null)try{File.Delete(temporary);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
    private void Export(){
        if(runs==null&&sequins==null)return;
        using var dialog=new SaveFileDialog{Filter="CSV de simulação (*.csv)|*.csv",FileName="simulacao.csv",OverwritePrompt=true};
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        try{
            using var writer=new StreamWriter(dialog.FileName);
            SimulationCsv.Write(writer,runs,sequins);
            status.Text="CSV salvo. Use somente para análise, não na máquina.";
        }catch(Exception ex){status.Text="Falha ao salvar: "+ex.Message;}
    }
}
