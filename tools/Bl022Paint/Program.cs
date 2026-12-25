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
                using var process=Process.GetCurrentProcess();
                Console.WriteLine($"pico de memória {process.PeakWorkingSet64/1048576} MiB");
                result=0;
            }catch(Exception ex){Console.Error.WriteLine("FAIL "+ex);}
            finally{form.Close();}
        };
        Application.Run(form);
        return result;
    }

    private static Control Create(string type,params object[] arguments)=>
        (Control)Activator.CreateInstance(Assembly.Load("BordadoLab").GetType("BordadoLab.Desktop."+type,throwOnError:true)!,arguments)!;
    private static void Set(Control control,string property,object? value)=>
        control.GetType().GetProperty(property)!.SetValue(control,value);

    private static async Task Measure(Form form,string name,double side)
    {
        var art=new Drawing(new[]{new Contour("synthetic",new Pt[]{new(0,0),new(side,0),new(side,side),new(0,side)},true)});
        // Os mesmos parâmetros de tools/Bl022Bench.
        var plan=MaterialPlan.Create(art,new(true,true,true,.5,.5,1,1,.1));
        var preview=Create("PreviewCanvas");
        Set(preview,"Drawing",art);Set(preview,"Runs",plan.Runs);Set(preview,"Sequins",plan.Sequins);Set(preview,"Beads",plan.Beads);
        await Time(form,preview,$"plano {name}",$"{plan.Runs!.Sum(r=>r.Points.Count)} posições, {plan.Sequins!.Centers.Count+plan.Beads!.Centers.Count} adornos");

        var line=MaterialPlan.Create(art,new(true,false,false,.5,.7,1,1,.1));
        using var bytes=new MemoryStream(DstExport.Encode(line.Runs!));
        var document=DstReader.Read(bytes);
        await Time(form,Create("DstPreviewCanvas",document),$"DST {name}",$"{document.Events.Count} registros");
    }

    private static async Task Time(Form form,Control canvas,string name,string content)
    {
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
        form.ClientSize=start;canvas.Refresh();
        Console.WriteLine($"{name} ({content}): primeira {first:F0} ms; repetir {repaint[Repeats/2]:F0} ms; redimensionar pior passo {resize.Max():F0} ms, {ResizeSteps} passos {resize.Sum():F0} ms; imagem {Fingerprint(canvas)}");
        form.Controls.Remove(canvas);canvas.Dispose();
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
