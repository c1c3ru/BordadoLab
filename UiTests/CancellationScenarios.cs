using BordadoLab.Core;

namespace BordadoLab.UiTests;

internal static partial class Program
{
    // On demand, pause a real parsed drawing before returning it. This models
    // an indivisible operation that returns success even after cancellation.
    // A production checkpoint must prevent the late result becoming current.
    private sealed class ControlledPltImporter : IDrawingImporter
    {
        private readonly PltImporter inner=new();
        private Gate? next;
        public Gate Arm()
        {
            var gate=new Gate();
            if(Interlocked.CompareExchange(ref next,gate,null)!=null){
                gate.Dispose();
                throw new InvalidOperationException("Import gate already armed.");
            }
            return gate;
        }

        public Drawing Read(TextReader reader,CancellationToken cancellationToken=default)
        {
            var gate=Interlocked.Exchange(ref next,null);
            var drawing=inner.Read(reader,cancellationToken);
            if(gate==null)return drawing;
            using var registration=cancellationToken.Register(gate.MarkCancelled);
            gate.MarkEntered();
            if(!gate.Release.Wait(TimeSpan.FromSeconds(15)))
                throw new TimeoutException("Controlled import was not released.");
            return drawing;
        }

        public sealed class Gate : IDisposable
        {
            private int entered,cancelled;
            public bool Entered=>Volatile.Read(ref entered)!=0;
            public bool Cancelled=>Volatile.Read(ref cancelled)!=0;
            public ManualResetEventSlim Release { get; }=new(false);
            public void MarkEntered()=>Volatile.Write(ref entered,1);
            public void MarkCancelled()=>Volatile.Write(ref cancelled,1);
            public void Dispose()=>Release.Dispose();
        }
    }

    private static async Task ExerciseCancellation(Form form,ControlledPltImporter importer,string path)
    {
        var sample=Find<Button>(form,"Abrir exemplo");
        var cancel=Find<Button>(form,"Cancelar operação");
        var generate=Find<Button>(form,"Gerar simulação");
        var csv=Find<Button>(form,"Salvar CSV de simulação…");
        var line=Find<Button>(form,"Salvar DST experimental (linha)…");
        var decorations=Find<Button>(form,"Salvar DST de adornos (teste)…");
        var compare=Find<Button>(form,"Comparar DXF e PLT…");
        var inspect=Find<Button>(form,"Visualizar DST (somente leitura)…");
        var thread=Find<CheckBox>(form,"Linha (Tatami)");
        string synthetic=Path.Combine(path,"cancel-synthetic.plt");
        File.WriteAllText(synthetic,"IN;SP1;PU0,0;PD1200,0,1200,1200,0,1200,0,0;PU;SP0;");

        void NoExports()=>Check(!csv.Enabled&&!line.Enabled&&!decorations.Enabled,
            "A cancelled/replaced drawing exposed a stale export.");
        async Task PreparePlan()
        {
            Check(thread.Enabled,"Retry did not restore the material controls.");
            thread.Checked=true;
            generate.PerformClick();
            await Wait(()=>sample.Enabled&&generate.Enabled,"prepare plan before cancellation");
            Check(csv.Enabled&&line.Enabled,"Expected prior valid plan.");
        }
        for(int cycle=0;cycle<2;cycle++){
            await PreparePlan();
            using var gate=importer.Arm();
            Task operation=LoadSelectedFile(form,synthetic);
            try{
                await Wait(()=>gate.Entered,"controlled import entered");
                Check(cancel.Enabled&&!sample.Enabled&&!compare.Enabled&&!inspect.Enabled&&!generate.Enabled,
                    "Busy import permits another operation.");
                NoExports();
                if(cycle==0)cancel.PerformClick();
                else{
                    form.Close();
                    Check(!form.IsDisposed&&form.Visible,"Closing disposed a form with an active worker.");
                }
                await Wait(()=>gate.Cancelled,"worker received cancellation");
                Check(!cancel.Enabled&&!sample.Enabled&&!operation.IsCompleted,
                    "Cancellation prematurely released the busy gate.");
                NoExports();
            }finally{
                gate.Release.Set();
                await operation;
            }
            Check(!form.IsDisposed&&sample.Enabled&&compare.Enabled&&inspect.Enabled&&!cancel.Enabled,
                "Cancel did not restore idle state.");
            Check(!thread.Enabled&&!generate.Enabled,"Late successful import became current.");
            NoExports();
            Check(Descendants(form).OfType<Label>().Any(l=>l.Text=="Importação cancelada."),
                "Missing textual cancellation confirmation.");
            sample.PerformClick();
            await Wait(()=>sample.Enabled&&thread.Enabled,"retry after cancellation");
            Check(!generate.Enabled,"Retry kept stale material selection.");
            NoExports();
            Console.WriteLine(cycle==0?"PASS active import cancel and retry":
                "PASS close while importing, late-result rejection and retry");
        }
        await PreparePlan();
        Console.WriteLine("PASS successful recalculation after two cancellation cycles");
    }
}
