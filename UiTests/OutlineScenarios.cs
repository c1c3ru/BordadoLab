using System.Runtime.InteropServices;
using BordadoLab.Core;

namespace BordadoLab.UiTests;

internal static partial class Program
{
    /// <summary>Miçangas no contorno: campos, passo recusado, simulação, revisão, DST sem lado e volta à malha comum.</summary>
    private static async Task ExerciseOutline(Form form,string path)
    {
        var generate=Find<Button>(form,"Gerar simulação");
        var decorations=Item(form,"Salvar DST de adornos (teste)…");
        var csv=Item(form,"Salvar CSV de simulação…");
        var sequin=Find<CheckBox>(form,"Lantejoulas");
        var bead=Find<CheckBox>(form,"Miçangas");
        var place=Menu(form,"Posição das miçangas");
        var reserve=Find<CheckBox>(form,"Reservar 0,2 mm por lado para DST");
        var step=Descendants(form).OfType<NumericUpDown>().Single(n=>n.AccessibleName=="Passo entre lantejoulas (mm)");
        bool Says(string text)=>Descendants(form).OfType<Label>().Any(l=>l.Visible&&l.Text.Contains(text,StringComparison.Ordinal));
        MaterialPlan Plan()=>(MaterialPlan)form.GetType().GetField("plan",Inside)!.GetValue(form)!;
        static string Square(int x,int y,int side)=>$"PU{x*40},{y*40};PD{(x+side)*40},{y*40},{(x+side)*40},{(y+side)*40},{x*40},{(y+side)*40},{x*40},{y*40};";
        string art=Path.Combine(path,"outline.plt");
        File.WriteAllText(art,"IN;SP1;"+Square(0,0,56)+Square(14,14,28)+"PU;SP0;");

        await LoadSelectedFile(form,art);
        Check(!place.Visible&&!step.Visible&&place.SelectedIndex==0,"A new drawing must start with the common grid.");
        bead.Checked=true;
        Check(place.Visible&&place.Enabled&&!step.Visible,"The outline option belongs to beads.");
        NamedAndTabbable(place);
        Outline(form,true);Check(!step.Visible,"The step needs sequins.");
        sequin.Checked=true;reserve.Checked=true;
        Check(step.Visible&&step.Enabled&&Says("Distância entre lantejoulas"),"The step must be visible for overlapped sequins.");

        // O passo acompanha o diâmetro; mudar só o passo continua possível.
        var diameter=Descendants(form).OfType<NumericUpDown>().Single(n=>n.AccessibleName=="Diâmetro da lantejoula (mm)");
        Check(step.Value==2.25m,"The initial step must fit the initial sequin: "+step.Value);
        diameter.Value=1.4m;Check(step.Value==1.1m,"The step must follow the diameter: "+step.Value);
        step.Value=2.4m;generate.PerformClick();
        await Wait(()=>decorations.Enabled,"simulate a step larger than the sequin");
        Check(Says("deixa vazios")&&Says($"use {1.1m:F2} mm"),"A step that leaves gaps must be reported.");
        Check(Says("Fundo coberto: ")&&Says("(meta: 98%)"),"Coverage below the goal must be shown with the goal.");
        step.Value=1.1m;generate.PerformClick();
        await Wait(()=>decorations.Enabled,"simulate the suggested step");
        Check(!Says("deixa vazios")&&Says("Fundo coberto: "),"The suggested step leaves no gaps; coverage stays visible.");
        string Down(double? value)=>$"{Math.Floor(value!.Value*10)/10:F1}%";
        Check(Says($"Fundo coberto: {Down(Plan().Coverage)}; com a borda: {Down(Plan().TotalCoverage)}.")&&Plan().TotalCoverage<Plan().Coverage,"Both percentages must be shown, with the edge and without it.");
        diameter.Value=5m;generate.PerformClick();
        await Wait(()=>decorations.Enabled,"simulate a large sequin");
        Check(Says("Fundo coberto: ")&&!Says("(meta: ")&&diameter.Value==5m,"The chosen sequin is kept, without a coverage warning.");
        diameter.Value=3m;Check(step.Value==2.25m,"The step must follow the diameter back.");

        step.Value=1.8m;generate.PerformClick();
        await Wait(()=>generate.Enabled&&Says("passo entre lantejoulas"),"refuse a step that reaches the previous sequin");
        Check(!csv.Enabled&&!decorations.Enabled,"A refused step must not leave a plan.");
        step.Value=2.4m;generate.PerformClick();
        await Wait(()=>decorations.Enabled,"simulate the bead outline");
        Check(Says("Miçangas no contorno.")&&!Says("Adornos alternados"),"The result must describe the outline.");
        Check(Plan().IsChained&&Plan().Beads!.Centers.Count==136,"92 beads outside and 44 around the hole.");

        // A revisão conta as miçangas do buraco; o mapeamento não pede lado.
        form.BeginInvoke(decorations.PerformClick);
        var review=await Modal(form,"Cobertura da arte");
        var rows=Descendants(review).OfType<ListView>().Single();
        Check(rows.Items[0].SubItems[5].Text=="92"&&rows.Items[1].SubItems[5].Text=="44"&&rows.Items[1].SubItems[4].Text=="—",
            $"Bead counts by contour: {rows.Items[0].SubItems[5].Text} and {rows.Items[1].SubItems[5].Text}");
        Find<Button>(review,"Continuar para salvar (inspeção)").PerformClick();
        var mapping=await Modal(form,"DST de adornos");
        var codes=Descendants(mapping).OfType<CheckBox>().ToArray();
        var confirm=Find<Button>(mapping,"Gerar para inspeção…");
        Check(codes.Length==8&&!confirm.Enabled,"Only the codes are required for chained pieces.");
        Mapping(mapping,"Lantejoulas — saída A").Checked=true;Mapping(mapping,"Miçangas — saída B").Checked=true;
        Check(confirm.Enabled&&!Descendants(mapping).OfType<Label>().Any(l=>l.Visible&&l.Text.Contains("Primeiro ponto",StringComparison.Ordinal)),"No side in the summary.");
        Find<Button>(mapping,"Cancelar").PerformClick();
        await Wait(()=>decorations.Enabled&&!mapping.Visible,"cancel the mapping");

        await ExerciseChoices(form,generate,decorations);
        Outline(form,false);
        Check(!step.Visible&&!csv.Enabled,"Changing the style must discard the plan.");
        generate.PerformClick();await Wait(()=>decorations.Enabled,"simulate the common grid again");
        Check(!Plan().IsChained&&Says("Adornos alternados"),"The common grid must be back.");
        Console.WriteLine("PASS bead outline: fields, refused step, coverage by contour and mapping without side");
    }

    [DllImport("user32.dll",EntryPoint="SendMessageW")] private static extern IntPtr SendMessage(IntPtr window,int message,IntPtr key,IntPtr data);

    /// <summary>Menu do padrão e barras em mm: limites da agulha, ida e volta com o campo, roda do mouse e resultado descartado.</summary>
    private static async Task ExerciseChoices(Form form,Button generate,ToolStripItem decorations)
    {
        NumericUpDown Input(string name)=>Descendants(form).OfType<NumericUpDown>().Single(n=>n.AccessibleName==name);
        TrackBar Bar(string name)=>Descendants(form).OfType<TrackBar>().Single(n=>n.AccessibleName==name+", barra");
        bool Says(string text)=>Descendants(form).OfType<Label>().Any(l=>l.Visible&&l.Text.Contains(text,StringComparison.Ordinal));
        MaterialPlan Plan()=>(MaterialPlan)form.GetType().GetField("plan",Inside)!.GetValue(form)!;
        const string Step="Passo entre lantejoulas (mm)",Edge="Distância da lantejoula até a linha (mm)",Beads="Distância entre miçangas (mm)";
        var pattern=Menu(form,"Padrão das lantejoulas");var step=Input(Step);var edge=Input(Edge);var gap=Input(Beads);
        var diameter=Input("Diâmetro da lantejoula (mm)");var bead=Input("Diâmetro da miçanga (mm)");
        NamedAndTabbable(pattern);foreach(var name in new[]{Step,Edge,Beads})NamedAndTabbable(Bar(name));
        Check(pattern.SelectedIndex==0&&pattern.Items.Count==Enum.GetValues<SequinPattern>().Length,"The pattern menu must match the patterns and start with the automatic one.");

        // As barras começam no mínimo da agulha para as peças escolhidas.
        diameter.Value=3m;bead.Value=2m;
        Check(Bar(Step).Minimum==190&&Bar(Edge).Minimum==200&&edge.Minimum==2m&&edge.Value==2m&&Bar(Beads).Minimum==40&&gap.Minimum==.4m,
            $"Bar limits: {Bar(Step).Minimum}, {Bar(Edge).Minimum}, {Bar(Beads).Minimum}");
        edge.Value=2.5m;Check(Bar(Edge).Value==250,"The bar must follow the field.");
        diameter.Value=5m;Check(edge.Value==3.5m&&edge.Minimum==3m&&Bar(Step).Minimum==290&&Bar(Step).Value==375,$"The extra distance is kept above the new minimum: {edge.Value}");
        diameter.Value=3m;Check(edge.Value==2.5m&&step.Value==2.25m,"The distances must come back with the diameter.");
        form.Activate();Bar(Edge).Select();await Key(Home);
        Check(edge.Value==2m,$"Home must take the bar to the needle limit: {edge.Value}");
        await Key(Right);Check(edge.Value==2.05m,$"The arrow must move the bar by 0.05 mm: {edge.Value}");
        edge.Value=2m;

        // A roda sobre um campo sem foco rola o painel e não muda a medida.
        generate.Select();decimal before=step.Value;
        foreach(var control in new Control[]{Bar(Step),pattern})SendMessage(control.Handle,0x20A,unchecked((IntPtr)(-120<<16)),IntPtr.Zero);
        Check(step.Value==before&&pattern.SelectedIndex==0,"The wheel must not change a value without focus.");

        generate.PerformClick();await Wait(()=>decorations.Enabled,"simulate the automatic pattern");
        Check(!Says("Padrão: "),"The automatic pattern needs no message.");
        pattern.SelectedItem="Fileiras verticais";
        Check(!decorations.Enabled,"Changing the pattern must discard the plan.");
        generate.PerformClick();await Wait(()=>decorations.Enabled,"simulate vertical rows");
        Check(Says("Padrão: fileiras verticais.")&&Says("Fundo coberto: "),"The result must name the chosen pattern and keep the coverage.");
        var plan=Plan();var starts=plan.Sequins!.Starts!.ToHashSet();var centers=plan.Sequins.Centers;
        var steps=Enumerable.Range(1,centers.Count-1).Where(i=>!starts.Contains(i)).Select(i=>centers[i]-centers[i-1]).ToArray();
        Check(steps.Count(v=>Math.Abs(v.Y)>2*Math.Abs(v.X))>.6*steps.Length,"The rows must be vertical.");
        edge.Value=3m;Check(!decorations.Enabled,"Changing the distance must discard the plan.");
        generate.PerformClick();await Wait(()=>decorations.Enabled,"simulate a larger distance to the line");
        Check(Plan().Sequins!.Centers.All(p=>p.X>=3-1e-3&&p.Y>=3-1e-3),"The sequins must keep the chosen distance to the line.");
        edge.Value=2m;pattern.SelectedIndex=0;
        generate.PerformClick();await Wait(()=>decorations.Enabled,"back to the automatic pattern");
        Console.WriteLine("PASS choices: pattern menu, bars in mm, needle limits, wheel and discarded result");
    }
}
