using System.Diagnostics;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using BordadoLab.Core;

namespace BordadoLab.PaintBench;

/// <summary>Mede as prévias reais do aplicativo com desenhos sintéticos. Não grava arquivo de máquina.</summary>
internal static class Program
{
    private const int Repeats=5,ResizeSteps=8;
    // Metas de docs/BL022_PREVIA.md, com folga para a variação do CI.
    private const double RepaintGoalMs=50,ResizeGoalMs=100,CancelGoalMs=500;

    private static readonly List<string> missed=new();

    [STAThread]
    private static int Main()
    {
        _=Task.Run(async ()=>{await Task.Delay(TimeSpan.FromSeconds(150));
            Console.Error.WriteLine("FAIL: medição excedeu 150 segundos.");Environment.Exit(1);});
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        ApplicationConfiguration.Initialize();
        int result=1;
        using var form=new Form{Text="Medição da prévia",StartPosition=FormStartPosition.Manual,Location=new(0,0),ClientSize=new(1000,650)};
        form.Shown+=async (_,_)=>{
            try{
                Console.WriteLine($"{RuntimeInformation.OSDescription}; {RuntimeInformation.FrameworkDescription}; {Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")}; {Environment.ProcessorCount} CPUs; DPI {form.DeviceDpi}; tela {Screen.FromControl(form).Bounds.Size}");
                foreach(var (name,side) in new[]{("pequeno",30d),("típico",120d),("perto do limite",350d)})
                    await Measure(form,name,side);
                await Cancel();
                using var process=Process.GetCurrentProcess();
                Console.WriteLine($"pico de memória {process.PeakWorkingSet64/1048576} MiB");
                Check(missed.Count==0,"meta de resposta não atingida: "+string.Join(", ",missed));
                result=0;
            }catch(Exception ex){Console.Error.WriteLine("FAIL "+ex);}
            finally{form.Close();}
        };
        Application.Run(form);
        return result;
    }

    private static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    private static Control Create(string type,params object[] arguments)=>
        (Control)Activator.CreateInstance(Assembly.Load("BordadoLab").GetType("BordadoLab.Desktop."+type,throwOnError:true)!,arguments)!;
    private static void Set(Control control,string property,object? value)=>
        control.GetType().GetProperty(property)!.SetValue(control,value);

    /// <summary>Janela principal real, arte perto do limite: abrir, calcular, cancelar e calcular de novo.</summary>
    private static async Task Cancel()
    {
        using var main=(Form)Create("MainForm",new DxfImporter(),new PltImporter());
        main.Show();
        IEnumerable<Control> All(Control root)=>root.Controls.Cast<Control>().SelectMany(c=>All(c).Prepend(c));
        T Find<T>(Func<T,bool> match) where T:Control=>All(main).OfType<T>().Single(match);
        var generate=Find<Button>(b=>b.Text=="Gerar simulação");
        var cancel=Find<Button>(b=>b.Text=="Cancelar operação");
        var csv=All(main).Select(c=>c.ContextMenuStrip).OfType<ContextMenuStrip>().SelectMany(m=>m.Items.Cast<ToolStripItem>()).Single(i=>i.Text=="Salvar CSV de simulação…");
        // Com resultado pronto, a revisão ocupa o lugar da simulação; mudar uma medida pede outra.
        void Start(){
            if(!generate.Visible){var gap=Find<NumericUpDown>(n=>n.AccessibleName=="Folga entre peças (mm)");gap.Value=gap.Value==.1m?.11m:.1m;}
            generate.PerformClick();
        }
        async Task Idle(){
            var limit=Stopwatch.StartNew();
            while(cancel.Enabled||!generate.Enabled){Check(limit.Elapsed<TimeSpan.FromSeconds(20),"operação não terminou");await Task.Delay(1);}
        }
        string file=Path.Combine(Directory.CreateTempSubdirectory("bordadolab-paint-").FullName,"synthetic.plt");
        File.WriteAllText(file,"IN;SP1;PU0,0;PD14000,0,14000,14000,0,14000,0,0;PU;SP0;");
        try{
            await (Task)main.GetType().GetMethod("LoadDrawing",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(main,new object[]{file})!;
            foreach(var name in new[]{"Linha (Tatami)","Lantejoulas","Miçangas"})Find<CheckBox>(c=>c.Text==name).Checked=true;
            foreach(var (name,value) in new[]{("Distância entre linhas (mm)",.5m),("Comprimento máx. do ponto (mm)",.5m),
                ("Diâmetro da lantejoula (mm)",1m),("Diâmetro da miçanga (mm)",1m),("Folga entre peças (mm)",.1m)})
                Find<NumericUpDown>(n=>n.AccessibleName==name).Value=value;
            var latency=new List<double>();int late=0;
            for(int cycle=0;cycle<6;cycle++){
                Start();
                await Task.Delay(1+5*cycle);
                if(!cancel.Enabled){late++;await Idle();continue;}
                var watch=Stopwatch.StartNew();cancel.PerformClick();
                await Idle();latency.Add(watch.Elapsed.TotalMilliseconds);
                Check(!csv.Enabled,"cálculo cancelado liberou exportação");
            }
            Start();await Idle();
            Check(csv.Enabled,"cálculo após cancelamentos não ficou disponível");
            Check(latency.Count>0,"nenhum cancelamento foi medido");
            Console.WriteLine($"cancelar cálculo perto do limite: pior {latency.Max():F0} ms em {latency.Count} cancelamentos; {late} terminaram antes do pedido");
            if(latency.Max()>CancelGoalMs)missed.Add("cancelar");
        }finally{Directory.Delete(Path.GetDirectoryName(file)!,true);}
    }

    private static async Task Measure(Form form,string name,double side)
    {
        var art=new Drawing(new[]{new Contour("synthetic",new Pt[]{new(0,0),new(side,0),new(side,side),new(0,side)},true)});
        // Os mesmos parâmetros de tools/Bl022Bench.
        var plan=MaterialPlan.Create(art,new(true,true,true,.5,.5,1,1,.1));
        Control Plan(){
            var canvas=Create("PreviewCanvas");
            Set(canvas,"Drawing",art);Set(canvas,"Runs",plan.Runs);Set(canvas,"Sequins",plan.Sequins);Set(canvas,"Beads",plan.Beads);
            return canvas;
        }
        await Time(form,Plan,canvas=>Set(canvas,"Beads",null),$"plano {name}",$"{plan.Runs!.Sum(r=>r.Points.Count)} posições, {plan.Sequins!.Centers.Count+plan.Beads!.Centers.Count} adornos");
        await Time(form,()=>{var canvas=Plan();Set(canvas,"Realistic",true);return canvas;},canvas=>Set(canvas,"Beads",null),$"realista {name}","mesmo plano");

        var line=MaterialPlan.Create(art,new(true,false,false,.5,.7,1,1,.1));
        using var bytes=new MemoryStream(DstExport.Encode(line.Runs!));
        var document=DstReader.Read(bytes);
        await Time(form,()=>Create("DstPreviewCanvas",document),canvas=>Set(canvas,"ShowJumps",true),$"DST {name}",$"{document.Events.Count} registros");
    }

    private static async Task Time(Form form,Func<Control> create,Action<Control> change,string name,string content)
    {
        using var canvas=create();
        canvas.Dock=DockStyle.Fill;
        var start=form.ClientSize;
        form.Controls.Add(canvas);
        double Paint(){var watch=Stopwatch.StartNew();canvas.Refresh();return watch.Elapsed.TotalMilliseconds;}
        double first=Paint();
        var repaint=Enumerable.Range(0,Repeats).Select(_=>Paint()).Order().ToArray();
        // Cada passo bloqueia a janela até o desenho terminar, como ao arrastar a borda.
        var resize=new List<double>();
        for(int step=1;step<=ResizeSteps;step++){
            var watch=Stopwatch.StartNew();
            form.ClientSize=new(start.Width-20*step,start.Height-10*step);
            canvas.Update();
            resize.Add(watch.Elapsed.TotalMilliseconds);
            await Task.Yield();
        }
        // Mudar o conteúdo durante o redimensionamento não pode mostrar a imagem anterior.
        string Fresh(bool changed){
            using var reference=create();
            reference.Size=canvas.Size;if(changed)change(reference);
            reference.CreateControl();return Fingerprint(reference);
        }
        await Task.Delay(400);
        Check(Fingerprint(canvas)==Fresh(false),name+": imagem final difere depois de redimensionar");
        form.ClientSize=start;canvas.Update();change(canvas);canvas.Invalidate();canvas.Update();
        Check(Fingerprint(canvas)==Fresh(true),name+": conteúdo antigo exibido após mudança");
        string image=Fresh(false);
        Console.WriteLine($"{name} ({content}): primeira {first:F0} ms; repetir {repaint[Repeats/2]:F0} ms; redimensionar pior passo {resize.Max():F0} ms, {ResizeSteps} passos {resize.Sum():F0} ms ({string.Join(" ",resize.Select(ms=>$"{ms:F0}"))}); imagem {image}");
        if(repaint[Repeats/2]>RepaintGoalMs||resize.Max()>ResizeGoalMs)missed.Add(name);
        form.Controls.Remove(canvas);
    }

    private static string Fingerprint(Control canvas)
    {
        using var image=new Bitmap(canvas.Width,canvas.Height,PixelFormat.Format32bppArgb);
        canvas.DrawToBitmap(image,new(Point.Empty,image.Size));
        var data=image.LockBits(new(Point.Empty,image.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try{
            var pixels=new byte[data.Stride*data.Height];
            Marshal.Copy(data.Scan0,pixels,0,pixels.Length);
            return Convert.ToHexString(SHA256.HashData(pixels))[..16];
        }finally{image.UnlockBits(data);}
    }
}
