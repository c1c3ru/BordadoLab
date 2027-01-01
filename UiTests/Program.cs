using System.Reflection;
using BordadoLab.Core;

namespace BordadoLab.UiTests;

/// <summary>Runs real WinForms controls and handlers on their owning STA thread.
/// No native file picker automation, machine, private art or operator workstation.</summary>
internal static partial class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if(!OperatingSystem.IsWindows()){
            Console.Error.WriteLine("The operator harness requires Windows.");
            return 2;
        }
        // Bound native dialog deadlocks without killing unrelated processes.
        _=Task.Run(async ()=>{await Task.Delay(TimeSpan.FromSeconds(90));
            Console.Error.WriteLine("FAIL: operator harness exceeded 90 seconds.");
            Environment.Exit(1);
        });
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        ApplicationConfiguration.Initialize();
        Console.WriteLine($"Windows {Environment.OSVersion.VersionString}; commit {Environment.GetEnvironmentVariable("GITHUB_SHA")??"local"}");
        var assembly=Assembly.Load("BordadoLab");
        var type=assembly.GetType("BordadoLab.Desktop.MainForm",throwOnError:true)!;
        var importer=new ControlledPltImporter();
        using var form=(Form)Activator.CreateInstance(type,new DxfImporter(),importer)!;
        var root=Directory.CreateTempSubdirectory("bordadolab-ui-qa-");
        int result=1;
        form.Shown+=async (_,_)=>{
            try{
                Console.WriteLine($"DPI={form.DeviceDpi}; working area={Screen.FromControl(form).WorkingArea.Size}");
                if(args.Contains("--layout")){
                    string? Option(string name)=>args.SkipWhile(a=>a!=name).Skip(1).FirstOrDefault();
                    if(Option("--captures") is {} folder)captures=Directory.CreateDirectory(folder).FullName;
                    // Sem isto, uma escala que não foi aplicada passaria como testada.
                    if(Option("--scale") is {} scale)Check($"{form.DeviceDpi*100/96}"==scale,$"Escala {form.DeviceDpi*100/96}%, esperada {scale}%.");
                    await ExerciseLayout(form);
                    result=0;return;
                }
                await Exercise(form,root.FullName);
                await ExerciseCancellation(form, importer, root.FullName);
                await ExerciseMainWindow(form, root.FullName);
                await ExerciseGuide(form, root.FullName);
                await ExerciseChoice(form, root.FullName);
                await ExerciseOutline(form, root.FullName);
                await ExerciseMapping(form);
                CheckRealisticBeads();
                await ExerciseRealistic(form, root.FullName);
                await ExerciseZoom(form);
                // Por último: a atualização fecha a janela.
                await ExerciseUpdate(form, root.FullName);
                Console.WriteLine("Operator QA complete; keyboard, DPI matrix, screenshot and native file dialogs require interactive Windows QA.");
                result=0;
            }catch(Exception ex){Console.Error.WriteLine("FAIL operator QA: "+ex);}
            finally{form.Close();}
        };
        try{Application.Run(form);}
        finally{root.Delete(true);}
        return result;
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach(Control child in root.Controls){
            yield return child;
            foreach(var nested in Descendants(child))yield return nested;
        }
    }
    private static T Find<T>(Control root,string text) where T:Control =>
        Descendants(root).OfType<T>().Single(c=>c.Text==text);
    /// <summary>Menu de opções da janela principal, pelo nome acessível.</summary>
    private static ComboBox Menu(Form form,string name)=>Descendants(form).OfType<ComboBox>().Single(c=>c.AccessibleName==name);
    private static void Outline(Form form,bool value)=>Menu(form,"Posição das miçangas").SelectedItem=value?"No contorno":"Preenchendo o desenho";
    /// <summary>Comando dos menus da janela principal, aberto ou não.</summary>
    private static ToolStripItem Item(Form form,string text)=>Descendants(form).Select(c=>c.ContextMenuStrip).OfType<ContextMenuStrip>()
        .SelectMany(m=>m.Items.Cast<ToolStripItem>()).Single(i=>i.Text==text);

    private static void Check(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException(message);
    }

    private static async Task Wait(Func<bool> completed,string action)
    {
        var watch=System.Diagnostics.Stopwatch.StartNew();
        while(!completed()){
            if(watch.Elapsed>TimeSpan.FromSeconds(15))throw new TimeoutException(action);
            await Task.Delay(20); // return to the WinForms message loop
        }
    }

    // The file picker remains a native, manually tested boundary. Invoke the exact
    // existing continuation of OpenFileDialog.OK for another synthetic file.
    private static Task LoadSelectedFile(Form form,string path)=>
        (Task)form.GetType().GetMethod("LoadDrawing",BindingFlags.Instance|BindingFlags.NonPublic)!
            .Invoke(form,new object[]{path})!;

    private static void NamedAndTabbable(Control control)
    {
        Check(!string.IsNullOrWhiteSpace(control.AccessibilityObject.Name),$"Missing accessible name: {control.Text}");
        Check(control.TabStop&&control.CanSelect,$"Not selectable by tab: {control.Text}");
    }

    // Click the production coverage dialog's own Cancel button while its modal
    // message loop is active. Never open a native destination picker or write DST.
    private static void CancelCoverage(Form owner,Action export)
    {
        bool sawDialog=false;Exception? error=null;
        using var timer=new System.Windows.Forms.Timer{Interval=30};
        timer.Tick+=(_,_)=>{
            var modal=Application.OpenForms.Cast<Form>().SingleOrDefault(f=>f!=owner&&f.Modal&&f.Text.StartsWith("Cobertura da arte",StringComparison.Ordinal));
            if(modal==null)return;
            timer.Stop();
            try{
                sawDialog=true;
                Find<Button>(modal,"Cancelar e revisar").PerformClick();
            }catch(Exception ex){error=ex;modal.DialogResult=DialogResult.Cancel;modal.Close();}
        };
        timer.Start();
        export();
        timer.Stop();
        if(error!=null)throw error;
        Check(sawDialog,"Export did not present the coverage confirmation.");
    }

    // Open the real material dialog through the production export click. The
    // first dialog must permit continuation only after the existing coverage review.
    private static void CancelDecoration(Form owner,Action export)
    {
        bool sawCoverage=false,sawDecoration=false;Exception? error=null;
        using var timer=new System.Windows.Forms.Timer{Interval=30};
        timer.Tick+=(_,_)=>{
            var modal=Application.OpenForms.Cast<Form>().SingleOrDefault(f=>f!=owner&&f.Modal);
            if(modal==null)return;
            try{
                if(modal.Text.StartsWith("Cobertura da arte",StringComparison.Ordinal)&&!sawCoverage){
                    sawCoverage=true;
                    var proceed=Find<Button>(modal,"Continuar para salvar (inspeção)");
                    if(!proceed.Enabled){
                        Descendants(modal).OfType<CheckBox>().Single().Checked=true;
                    }
                    proceed.PerformClick();
                    return;
                }
                if(modal.Text.StartsWith("DST de adornos",StringComparison.Ordinal)&&!sawDecoration){
                    timer.Stop();sawDecoration=true;
                    var channels=Descendants(modal).OfType<CheckBox>().ToArray();
                    Check(channels.Length==16&&channels.All(c=>!c.Checked),"Unexpected default dosador settings.");
                    foreach(var control in channels)NamedAndTabbable(control);
                    var confirm=Find<Button>(modal,"Gerar para inspeção…");
                    Check(!confirm.Enabled,"Missing mapping must block confirmation.");
                    // Only test the form validation, not any physical meaning of the codes.
                    foreach(var material in new[]{"Lantejoulas","Miçangas"}){
                        Mapping(modal,material+" — saída A").Checked=true;
                        Mapping(modal,material+" — primeiro ponto ao Norte").Checked=true;
                    }
                    Check(!confirm.Enabled,"Equal codes must block confirmation.");
                    Mapping(modal,"Miçangas — saída A").Checked=false;Mapping(modal,"Miçangas — saída B").Checked=true;
                    Check(confirm.Enabled,"Two different code/side declarations should permit inspection.");
                    Check(Descendants(modal).OfType<Label>().Any(l=>l.Text.Contains("nenhuma evidência",StringComparison.OrdinalIgnoreCase)),
                        "Missing textual evidence warning.");
                    Find<Button>(modal,"Cancelar").PerformClick();
                }
            }catch(Exception ex){timer.Stop();error=ex;modal.DialogResult=DialogResult.Cancel;modal.Close();}
        };
        timer.Start();
        export();
        timer.Stop();
        if(error!=null)throw error;
        Check(sawCoverage&&sawDecoration,"Decoration review route was not exercised.");
    }

    private static async Task Exercise(Form form,string path)
    {
        var sample=Item(form,"Abrir exemplo");
        var generate=Find<Button>(form,"Gerar simulação");
        var csv=Item(form,"Salvar CSV de simulação…");
        var line=Item(form,"Salvar DST experimental (linha)…");
        var decorations=Item(form,"Salvar DST de adornos (teste)…");
        var compare=Item(form,"Comparar DXF e PLT…");
        var inspect=Item(form,"Visualizar DST (somente leitura)…");
        var thread=Find<CheckBox>(form,"Linha (Tatami)");
        var sequin=Find<CheckBox>(form,"Lantejoulas");
        var bead=Find<CheckBox>(form,"Miçangas");
        var reserve=Find<CheckBox>(form,"Reservar 0,2 mm por lado para DST");
        var spacing=Descendants(form).OfType<NumericUpDown>().Single(n=>n.AccessibleName=="Distância entre linhas (mm)");
        void NoExports()=>Check(!csv.Enabled&&!line.Enabled&&!decorations.Enabled,"A stale plan permits export.");
        NoExports();
        Check(compare.Enabled&&inspect.Enabled&&!generate.Enabled,"Initial tool separation.");
        sample.PerformClick();
        await Wait(()=>sample.Enabled&&thread.Enabled,"sample import");
        Check(!generate.Enabled,"Import must not choose materials.");
        NoExports();
        foreach(var control in new Control[]{thread,sequin,bead,Find<Button>(form,"Ferramentas"),Find<Button>(form,"Mais opções")})NamedAndTabbable(control);
        Console.WriteLine("PASS initial state and sample button");

        for(int mask=1;mask<8;mask++){
            thread.Checked=(mask&1)!=0;
            sequin.Checked=(mask&2)!=0;
            bead.Checked=(mask&4)!=0;
            reserve.Checked=sequin.Checked||bead.Checked;
            NoExports();
            Check(generate.Enabled,"Selection should permit new simulation.");
            generate.PerformClick();
            await Wait(()=>sample.Enabled&&generate.Enabled,$"generate mask {mask}");
            Check(csv.Enabled&&line.Enabled==(mask==1)&&decorations.Enabled==(mask!=1),$"Unexpected exports mask {mask}");
            Console.WriteLine($"PASS material combination {mask}");
        }

        CancelCoverage(form,csv.PerformClick);
        Check(csv.Enabled&&decorations.Enabled,"Canceling review should preserve available plan.");
        CancelDecoration(form,decorations.PerformClick);
        Check(csv.Enabled&&decorations.Enabled,"Canceling decoration dialog should preserve plan.");
        Console.WriteLine("PASS cancellation of coverage and material mapping dialogs");

        reserve.Checked=false;NoExports();
        generate.PerformClick();await Wait(()=>sample.Enabled&&generate.Enabled,"without reserve");
        Check(csv.Enabled&&!decorations.Enabled&&!line.Enabled,"Reservation gate not enforced.");
        spacing.Value+=spacing.Increment;NoExports();
        Console.WriteLine("PASS reserve and parameter invalidation");

        string second=Path.Combine(path,"second-synthetic.plt");
        File.WriteAllText(second,"IN;SP1;PU0,0;PD800,0,800,800,0,800,0,0;PU;SP0;");
        await LoadSelectedFile(form,second);
        NoExports();Check(thread.Enabled&&!generate.Enabled,"New artwork must clear selection.");
        thread.Checked=true;generate.PerformClick();
        await Wait(()=>sample.Enabled&&generate.Enabled,"generate second drawing");
        Check(csv.Enabled&&line.Enabled&&!decorations.Enabled,"Second drawing not ready.");
        string invalid=Path.Combine(path,"invalid-synthetic.plt");
        File.WriteAllText(invalid,"IN;UNSUPPORTED;");
        await LoadSelectedFile(form,invalid);
        NoExports();Check(!generate.Enabled&&!thread.Enabled&&compare.Enabled&&inspect.Enabled,"Invalid import did not clear artwork.");
        sample.PerformClick();await Wait(()=>sample.Enabled&&thread.Enabled,"reopen sample");
        NoExports();Check(!generate.Enabled,"Reopening retained stale simulation.");
        Console.WriteLine("PASS second artwork, invalid after valid, and reopen");
    }
}
