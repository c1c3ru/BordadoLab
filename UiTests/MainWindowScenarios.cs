using System.Reflection;

namespace BordadoLab.UiTests;

internal static partial class Program
{
    /// <summary>Painel em etapas: só campos em uso, na ordem certa, com resultado e salvamento à vista.</summary>
    private static async Task ExerciseMainWindow(Form form,string path)
    {
        var sample=Item(form,"Abrir exemplo");
        var generate=Find<Button>(form,"Gerar simulação");
        var decorations=Item(form,"Salvar DST de adornos (teste)…");
        var convert=Find<Button>(form,"Converter para bordadeira…");
        var thread=Find<CheckBox>(form,"Linha (Tatami)");
        var sequin=Find<CheckBox>(form,"Lantejoulas");
        var bead=Find<CheckBox>(form,"Miçangas");
        var reserve=Find<CheckBox>(form,"Reservar 0,2 mm por lado para DST");
        NumericUpDown Input(string name)=>Descendants(form).OfType<NumericUpDown>().Single(n=>n.AccessibleName==name);
        var spacing=Input("Distância entre linhas (mm)");
        var sequinDiameter=Input("Diâmetro da lantejoula (mm)");
        var beadDiameter=Input("Diâmetro da miçanga (mm)");
        var gap=Input("Folga entre peças (mm)");
        bool Says(string text)=>Descendants(form).OfType<Label>().Any(l=>l.Visible&&l.Text.Contains(text,StringComparison.Ordinal));
        bool InView(Control control){
            var area=control.RectangleToScreen(control.ClientRectangle);
            for(var parent=control.Parent;parent!=null;parent=parent.Parent)
                if(!parent.RectangleToScreen(parent.ClientRectangle).Contains(area))return false;
            return control.Visible;
        }
        int Top(Control control)=>control.PointToScreen(Point.Empty).Y;

        sample.PerformClick();
        await Wait(()=>sample.Enabled&&thread.Enabled,"sample for main window");
        Check(!spacing.Visible&&!sequinDiameter.Visible&&!beadDiameter.Visible&&!gap.Visible&&!reserve.Visible,"Unused fields are visible.");
        Check(Item(form,"Gere a simulação para liberar os arquivos.") is {Enabled:false},"Missing reason for blocked files.");
        thread.Checked=true;
        Check(spacing.Visible&&!sequinDiameter.Visible&&!gap.Visible,"Line fields only.");
        // Ordem diferente da visual: o campo precisa continuar junto do seu material.
        bead.Checked=true;sequin.Checked=true;
        await Task.Delay(60);
        var order=new Control[]{thread,spacing,sequin,sequinDiameter,bead,beadDiameter,gap,reserve}.Select(Top).ToArray();
        Check(order.SequenceEqual(order.Order())&&order.Distinct().Count()==order.Length,"Fields out of order: "+string.Join(", ",order));

        var size=form.Size;form.Size=form.MinimumSize;
        generate.PerformClick();await Wait(()=>sample.Enabled&&generate.Enabled,"simulate without reserve");
        Check(Descendants(form).Select(c=>c.ContextMenuStrip).OfType<ContextMenuStrip>().SelectMany(m=>m.Items.Cast<ToolStripItem>())
            .Any(i=>i.Text!.Contains("marque a reserva",StringComparison.Ordinal)),"Missing path to the decoration DST.");
        reserve.Checked=true;
        generate.PerformClick();await Wait(()=>decorations.Enabled,"simulate at minimum size");
        await Task.Delay(60);
        // Etapas, conversão, revisão e salvamentos ficam fora da rolagem: sempre à vista, na janela mínima.
        foreach(var command in new[]{"Converter para bordadeira…","Revisar cobertura…","Mais opções","Ferramentas"})
            Check(InView(Find<Button>(form,command)),command+" hidden at minimum size.");
        Check(!generate.Visible,"With a result, the review takes the place of the simulation.");
        var stages=Descendants(form).OfType<Label>().Where(l=>l.AccessibleName?.Contains(". ")==true).ToArray();
        Check(stages.Length==4&&stages.All(InView),"Steps hidden at minimum size.");
        var scroller=Descendants(form).OfType<ScrollableControl>().Single(c=>c.AutoScroll&&c.Contains(thread));
        scroller.AutoScrollPosition=new(0,10_000);await Task.Delay(60);
        Check(InView(convert)&&stages.All(InView),"Scrolling the materials must not hide steps or conversion.");
        Check(InView(Descendants(form).OfType<Label>().Single(l=>l.Text.Contains("trajetos",StringComparison.Ordinal))),"Result hidden after the simulation.");
        Check(InView(Descendants(form).OfType<Label>().Single(l=>l.Text.StartsWith("Experimental:",StringComparison.Ordinal))),"Safety notice hidden.");
        form.Size=size;await Task.Delay(60);
        int Tile(string text)=>Top(Descendants(form).OfType<Label>().Single(l=>l.Visible&&l.Text.StartsWith(text,StringComparison.Ordinal)));
        Check(Tile("trajetos ·")==Tile("lantejoulas ·")&&Tile("lantejoulas ·")==Tile("miçangas ·"),"Result cards must share one row, leaving the height to the preview.");

        // Continuação exata do evento de soltar; o arrasto nativo segue manual.
        Task Drop(string file)=>(Task)form.GetType().GetMethod("OpenFile",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(form,new object[]{file})!;
        await Drop(Path.Combine(path,"synthetic.dhe"));
        Check(Says("DHE ainda não é suportado")&&decorations.Enabled,"Refusing DHE must explain and keep the current art.");
        string art=Path.Combine(path,"dropped.plt");
        File.WriteAllText(art,"IN;SP1;PU0,0;PD800,0,800,800,0,800,0,0;PU;SP0;");
        await Drop(art);
        Check(Says("dropped.plt")&&!decorations.Enabled,"Dropped drawing not loaded.");
        // Arte do CorelDRAW: abre direto; a recusa explica o que fazer e não deixa a arte anterior.
        string corel=Path.Combine(path,"dropped.cdr"),text=Path.Combine(path,"text.cdr");
        File.WriteAllBytes(corel,new BordadoLab.Tests.SyntheticCdr().Square(0,0,20).Build());
        await Drop(corel);
        Check(Says("dropped.cdr")&&Says($"{20.0:F1} × {20.0:F1} mm")&&thread.Enabled,"Dropped CDR not loaded.");
        thread.Checked=true;generate.PerformClick();
        await Wait(()=>Item(form,"Salvar DST experimental (linha)…").Enabled,"simulate a CDR drawing");
        File.WriteAllBytes(text,new BordadoLab.Tests.SyntheticCdr().Square(0,0,20).Other(4).Build());
        await Drop(text);
        Check(Says("Ctrl+Q")&&Says("Nenhum desenho carregado")&&!generate.Enabled,"Refused CDR must explain and clear the art.");
        await Drop(art);
        Console.WriteLine("PASS main window steps, visible results and dropped files");
    }
}
