using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using BordadoLab.Core;

namespace BordadoLab.UiTests;

/// <summary>Operação somente por teclado e auditoria de layout na escala atual do Windows.
/// As teclas são mensagens enviadas ao controle com foco desta janela; nada fora do processo é acionado.</summary>
internal static partial class Program
{
    private const int Tab=0x09,Enter=0x0D,Space=0x20,Home=0x24,Down=0x28,Escape=0x1B;
    [DllImport("user32.dll")] private static extern IntPtr GetFocus();
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr window,uint message,IntPtr key,IntPtr data);

    private static readonly List<string> problems=new();
    private static string? captures;
    private static string scaleName="";

    private static async Task Key(int key)
    {
        var target=GetFocus();
        Check(target!=IntPtr.Zero,"Nenhum controle com foco.");
        PostMessage(target,0x100,key,1);
        PostMessage(target,0x101,key,unchecked((int)0xC0000001));
        await Task.Delay(25);
    }

    private static Control Focused()=>Control.FromChildHandle(GetFocus())??throw new InvalidOperationException("Foco fora da interface.");
    private static string Describe(Control c)=>$"{c.GetType().Name} \"{(string.IsNullOrWhiteSpace(c.AccessibleName)?c.Text:c.AccessibleName)}\"";

    /// <summary>Percorre com Tab até o controle, conferindo que cada foco intermediário está visível.</summary>
    private static async Task TabTo(Form form,Control wanted)
    {
        var path=new List<string>();
        for(int i=0;i<60;i++){
            await Key(Tab);
            var current=Focused();
            path.Add(Describe(current));
            Hidden(form,current,"foco invisível",scrolled:true);
            if(current==wanted||wanted.Contains(current))return;
        }
        throw new InvalidOperationException($"Tab não alcança {Describe(wanted)}. Caminho: {string.Join(" > ",path.Distinct())}");
    }
    private static async Task PressByKeyboard(Form form,Control wanted){await TabTo(form,wanted);await Key(Space);}

    /// <summary>Abre o menu do botão e escolhe o comando só com o teclado.</summary>
    private static async Task ChooseByKeyboard(Form form,string button,string command)
    {
        var opener=Find<Button>(form,button);var item=Item(form,command);var menu=opener.ContextMenuStrip!;
        await PressByKeyboard(form,opener);
        await Wait(()=>menu.Visible,"abrir o menu "+button);
        for(int i=0;i<menu.Items.Count&&!item.Selected;i++)await Key(Down);
        Check(item.Selected,$"As setas não alcançam {command}.");
        if(captures!=null){
            using var image=new Bitmap(menu.Width,menu.Height,PixelFormat.Format32bppArgb);
            menu.DrawToBitmap(image,new(Point.Empty,image.Size));
            image.Save(Path.Combine(captures,$"{scaleName.TrimEnd('%')}-menu-{button.Replace(' ','-')}.png"),ImageFormat.Png);
        }
        await Key(Enter);
        await Wait(()=>!menu.Visible,"fechar o menu "+button);
    }

    private static async Task<Form> Modal(Form owner,string title)
    {
        Form? found=null;
        await Wait(()=>(found=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f!=owner&&f.Visible&&f.Text.StartsWith(title,StringComparison.Ordinal)))!=null,"abrir "+title);
        await Task.Delay(60);
        return found!;
    }

    // Um controle cortado pelo pai fica inacessível; em um painel com rolagem, só a altura pode exceder.
    private static void Hidden(Form form,Control control,string issue,bool scrolled=false)
    {
        var area=control.RectangleToScreen(control.ClientRectangle);
        for(var parent=control.Parent;parent!=null;parent=parent.Parent){
            var client=parent.RectangleToScreen(parent.ClientRectangle);
            bool scroll=parent is ScrollableControl{AutoScroll:true}&&!scrolled;
            if(scroll&&parent is ScrollableControl{HorizontalScroll.Visible:true}){
                problems.Add($"{scaleName} · {form.Text}: {issue}: {parent.GetType().Name} exige rolagem horizontal");return;
            }
            int right=area.Right-client.Right,left=client.Left-area.Left;
            int bottom=scroll?0:area.Bottom-client.Bottom,top=scroll?0:client.Top-area.Top;
            // Bordas de 1 a 2 px não escondem conteúdo.
            int worst=Math.Max(Math.Max(right,left),Math.Max(bottom,top));
            if(worst>2){problems.Add($"{scaleName} · {form.Text}: {issue}: {Describe(control)} cortado em {worst} px por {parent.GetType().Name}");return;}
            // Fora da vista vertical, mas alcançável: daqui em diante vale a área que rola.
            if(scroll)area=client;
        }
    }

    /// <summary>Defeitos que não aparecem como corte pelo painel: sobreposição, texto oculto e área espremida.</summary>
    private static void Usable(Form form,Control control,string name)
    {
        void Report(string text)=>problems.Add($"{scaleName} · {name}: {text}");
        int Unit(int value)=>value*form.DeviceDpi/96;
        foreach(Control other in control.Parent!.Controls)
            if(other!=control&&other.Visible&&control.Parent is not UpDownBase){
                var shared=Rectangle.Intersect(control.Bounds,other.Bounds);
                if(shared.Width>2&&shared.Height>2)Report($"{Describe(control)} sobreposto a {Describe(other)}");
            }
        if(control is CheckBox box){
            var line=box.GetPreferredSize(Size.Empty);
            var text=TextRenderer.MeasureText(box.Text,box.Font);
            int height=TextRenderer.MeasureText(box.Text,box.Font,new(Math.Max(1,box.Width-(line.Width-text.Width)),0),TextFormatFlags.WordBreak).Height;
            if(line.Width>box.Width+2&&height>box.Height+2)Report($"texto oculto em {Describe(box)}");
        }
        if(control is ComboBox combo)
            foreach(var item in combo.Items)
                if(TextRenderer.MeasureText(combo.GetItemText(item),combo.Font).Width>combo.Width-SystemInformation.VerticalScrollBarWidth)
                    Report($"opção \"{item}\" não cabe em {Describe(combo)}");
        if(control is ListView list){
            if(list.Height<Unit(70))Report($"lista com {list.Height} px de altura");
            foreach(ColumnHeader column in list.Columns)
                if(TextRenderer.MeasureText(column.Text,list.Font).Width>column.Width)Report($"título \"{column.Text}\" não cabe na coluna");
        }
    }

    private static async Task Audit(Form form,string name)
    {
        await Task.Delay(60);
        var screen=Screen.FromControl(form).WorkingArea;
        if(!screen.Contains(form.Bounds))
            problems.Add($"{scaleName} · {name}: janela {form.Bounds} fora da área útil {screen}");
        foreach(var control in Descendants(form).Where(c=>c.Visible&&c.Width>0&&c is ButtonBase or ComboBox or NumericUpDown or TextBox or Label or ListView)){
            if(!control.Visible||control.Parent is UpDownBase)continue;
            Hidden(form,control,"layout "+name);
            Usable(form,control,name);
            if(control is ButtonBase or Label&&control.GetPreferredSize(new(control.Width,0)) is var need&&(need.Height>control.Height+2||need.Width>control.Width+2))
                problems.Add($"{scaleName} · {name}: texto não cabe em {Describe(control)}: {control.Size} para {need}");
        }
        if(form.AutoSize){
            int bottom=Descendants(form).Where(c=>c.Visible&&c is ButtonBase or Label).Max(c=>c.RectangleToScreen(c.ClientRectangle).Bottom);
            int empty=form.RectangleToScreen(form.ClientRectangle).Bottom-bottom;
            if(empty>60*form.DeviceDpi/96)problems.Add($"{scaleName} · {name}: {empty} px vazios no fim da janela");
        }
        foreach(var canvas in Descendants(form).Where(c=>c.Visible&&c.GetType().Name.Contains("Preview")))
            // Na janela principal, a prévia é o centro do trabalho: não pode ceder a altura aos cartões.
            if(canvas.Height<(name.StartsWith("principal",StringComparison.Ordinal)?110:60)*form.DeviceDpi/96)problems.Add($"{scaleName} · {name}: prévia com {canvas.Height} px de altura");
        foreach(var card in Descendants(form).Where(c=>c.Visible&&c.AutoSize&&c.GetType().Name=="Card")){
            int empty=card.Height-card.Controls.Cast<Control>().Where(c=>c.Visible).Max(c=>c.Bottom);
            if(empty>60*form.DeviceDpi/96)problems.Add($"{scaleName} · {name}: cartão com {empty} px vazios");
        }
        if(captures==null)return;
        using var image=new Bitmap(form.Width,form.Height,PixelFormat.Format32bppArgb);
        form.DrawToBitmap(image,new(Point.Empty,image.Size));
        image.Save(Path.Combine(captures,$"{scaleName.TrimEnd('%')}-{name}.png"),ImageFormat.Png);
    }

    private static async Task AuditBoth(Form form,string name)
    {
        await Audit(form,name);
        if(form.MinimumSize.IsEmpty)return;
        var size=form.Size;form.Size=form.MinimumSize;
        await Audit(form,name+"-minima");
        form.Size=size;
    }

    private static Form Window(string type,params object[] arguments)=>
        (Form)Activator.CreateInstance(Assembly.Load("BordadoLab").GetType("BordadoLab.Desktop."+type,throwOnError:true)!,Inside,null,arguments,null)!;

    private static async Task ExerciseLayout(Form form)
    {
        scaleName=$"{form.DeviceDpi*100/96}%";
        Console.WriteLine($"Escala {scaleName}; tela {Screen.FromControl(form).Bounds.Size}; área útil {Screen.FromControl(form).WorkingArea.Size}; janela {form.Size}; mínima {form.MinimumSize}");
        form.Size=form.MinimumSize;form.Activate();
        await Audit(form,"principal-vazia");

        // Fluxo completo na janela mínima, sem mouse.
        var sample=Item(form,"Abrir exemplo");
        var generate=Find<Button>(form,"Gerar simulação");
        var decorations=Item(form,"Salvar DST de adornos (teste)…");
        await ChooseByKeyboard(form,"Ferramentas","Abrir exemplo");
        await Wait(()=>sample.Enabled&&Find<CheckBox>(form,"Linha (Tatami)").Enabled,"abrir o exemplo pelo teclado");
        int deactivated=0;
        form.Deactivate+=(_,_)=>deactivated++;
        foreach(var name in new[]{"Linha (Tatami)","Lantejoulas","Miçangas","Reservar 0,2 mm por lado para DST"}){
            var box=Find<CheckBox>(form,name);
            // Outra janela do Windows pode tomar a ativação entre apertar e soltar, e o botão desfaz o aperto.
            // Só esse caso é repetido; com a janela ativa, a primeira falha reprova.
            for(int attempt=0;;attempt++){
                int before=deactivated;
                await PressByKeyboard(form,box);
                if(box.Checked||deactivated==before||attempt==2)break;
                Console.WriteLine($"Ativação perdida ao marcar {name}; repetindo.");
                form.Activate();await Task.Delay(100);
            }
            Check(box.Checked,$"Espaço não marcou {name} (ativação perdida {deactivated}×).");
        }
        await PressByKeyboard(form,generate);
        await Wait(()=>decorations.Enabled,"simular pelo teclado");
        await Audit(form,"principal-minima");
        var reached=new HashSet<Control>();
        for(int i=0;i<40;i++){await Key(Tab);var c=Focused();reached.Add(c);if(c.Parent is NumericUpDown n)reached.Add(n);}
        foreach(var control in Descendants(form).Where(c=>c.Visible&&c.Enabled&&c.TabStop&&c is ButtonBase or NumericUpDown or ComboBox))
            if(control.Visible&&control.Enabled&&!reached.Contains(control))problems.Add($"{scaleName} · principal: Tab não alcança {Describe(control)}");

        await ChooseByKeyboard(form,"Mais opções","Salvar DST de adornos (teste)…");
        var coverage=await Modal(form,"Cobertura da arte");
        await AuditBoth(coverage,"cobertura");
        var proceed=Find<Button>(coverage,"Continuar para salvar (inspeção)");
        if(!proceed.Enabled)await PressByKeyboard(coverage,Descendants(coverage).OfType<CheckBox>().Single());
        await PressByKeyboard(coverage,proceed);

        var mapping=await Modal(form,"DST de adornos");
        await Audit(mapping,"adornos-vazio");
        foreach(var name in new[]{"Lantejoulas — saída A","Lantejoulas — primeiro ponto ao Norte","Miçangas — saída B","Miçangas — primeiro ponto a Leste"}){
            var option=Mapping(mapping,name);
            await PressByKeyboard(mapping,option);
            Check(option.Checked,"Espaço não marcou "+name);
        }
        await Audit(mapping,"adornos");
        var identification=Descendants(mapping).OfType<Button>().Single(b=>b.AccessibleName=="Identificação da máquina (opcional)");
        await PressByKeyboard(mapping,identification);
        Check(Descendants(mapping).OfType<TextBox>().Count(t=>t.Visible)==3,"Espaço não abriu a identificação.");
        await Audit(mapping,"adornos-identificacao");
        await PressByKeyboard(mapping,identification);
        await PressByKeyboard(mapping,Find<Button>(mapping,"Gerar para inspeção…"));

        var hoop=await Modal(form,"Conferência do bastidor");
        await AuditBoth(hoop,"bastidor");
        await PressByKeyboard(hoop,Find<Button>(hoop,"Ver ligações de fio e sequência…"));
        var sequence=await Modal(hoop,"Revisar ligações");
        await AuditBoth(sequence,"sequencia");
        var operations=Descendants(sequence).OfType<ListView>().Single(l=>l.AccessibleName=="Operações do arquivo");
        Check(operations.Items.Count==6&&operations.Items.Cast<ListViewItem>().All(i=>i.SubItems[3].Text=="Não"),"Toda operação aparece, nenhuma como homologada.");
        Check(operations.Items.Cast<ListViewItem>().Last().SubItems[4].Text.Contains("entre Tatami e adornos",StringComparison.Ordinal),"O plano misto deve pedir a conferência da troca.");
        await Key(Escape);
        await Wait(()=>!sequence.Visible,"Esc fecha a sequência");
        hoop.Activate();
        await TabTo(hoop,Find<Button>(hoop,"Cancelar"));
        await Key(Escape);
        await Wait(()=>!hoop.Visible&&sample.Enabled,"Esc fecha o bastidor");
        Check(Descendants(form).OfType<Label>().Any(l=>l.Text=="Exportação cancelada."),"Cancelamento sem aviso em texto.");

        await ChooseByKeyboard(form,"Ferramentas","Como usar");
        await Wait(()=>Find<Button>(form,"Testar com o exemplo").Visible,"abrir as instruções pelo teclado");
        await AuditBoth(form,"principal-instrucoes");
        await PressByKeyboard(form,Find<Button>(form,"Voltar ao desenho"));
        await Wait(()=>!Find<Button>(form,"Testar com o exemplo").Visible,"voltar ao desenho pelo teclado");
        await AuditBoth(form,"principal-desenho");
        // De estreita para larga: a mensagem muda de lugar e não pode guardar a altura anterior.
        var screen=Screen.FromControl(form).WorkingArea;var narrow=form.Bounds;
        form.Bounds=new(screen.Location,new(Math.Min(screen.Width,1200*form.DeviceDpi/96),Math.Min(screen.Height,800*form.DeviceDpi/96)));
        await Audit(form,"principal-larga");form.Bounds=narrow;

        // Janelas abertas depois de seletores nativos, com os mesmos dados sintéticos.
        var art=new Drawing(new[]{new Contour("synthetic",new Pt[]{new(0,0),new(60,0),new(60,40),new(0,40)},true)});
        using(var comparison=Window("ComparisonForm",DrawingComparison.Create(art,art,.5,3,3,.4),"sintetico.dxf","sintetico.plt",.5,3d,3d,.4)){
            comparison.Show(form);await AuditBoth(comparison,"comparacao");comparison.Close();
        }
        var plan=MaterialPlan.Create(art,new(true,false,false,.5,3,3,3,.4));
        using(var stream=new MemoryStream(DstExport.Encode(plan.Runs!)))
        using(var inspection=Window("DstInspectionForm",DstReader.Read(stream),"sintetico-experimental.dst")){
            inspection.Show(form);await AuditBoth(inspection,"inspecao");inspection.Close();
        }
        var pieces=new Drawing(Enumerable.Range(0,6).Select(i=>new Contour("synthetic",
            new Pt[]{new(i*14,0),new(i*14+10,0),new(i*14+5,12)},true)).ToArray());
        IReadOnlySet<int> chosen=new HashSet<int>{0,2,3};
        var partial=MaterialPlan.Create(pieces,new(true,false,false,.4,3,3,3,.4,false,chosen.ToArray()));
        using(var choice=Window("CoverageDialog",pieces,CoverageAnalyzer.Analyze(pieces,partial),chosen,true)){
            choice.Show(form);choice.Activate();
            var list=Descendants(choice).OfType<ListView>().Single();
            await TabTo(choice,list);await Key(Home);await Key(Down);await Key(Space);
            Check(list.Items[1].Text.EndsWith("Sim",StringComparison.Ordinal)&&Find<Button>(choice,"Aplicar escolha").Enabled,"Espaço não marcou o contorno: "+list.Items[1].Text);
            await AuditBoth(choice,"cobertura-escolha");choice.Close();
        }
        var outlined=MaterialPlan.Create(art,new(false,true,true,.4,3,3,2,.4,true,null,true,2.4));
        using(var chained=Window("DecorationDialog",outlined)){
            chained.Show(form);await Audit(chained,"adornos-contorno");chained.Close();
        }
        {
            var box=Find<CheckBox>(form,"Miçangas no contorno");form.Activate();box.Checked=true;
            await PressByKeyboard(form,generate);
            await Wait(()=>decorations.Enabled,"simular o contorno de miçangas");
            await AuditBoth(form,"principal-contorno");
            var real=Find<CheckBox>(form,"Realista");await PressByKeyboard(form,real);
            Check(real.Checked,"A visão realista não ligou pelo teclado.");
            // Uma segunda linha na barra tiraria altura da prévia.
            var outlines=Find<CheckBox>(form,"Contornos");var size=form.Size;form.Size=form.MinimumSize;await Task.Delay(60);
            Check(real.Top==outlines.Top,$"A barra da prévia quebrou em duas linhas na janela mínima: {string.Join(" ",real.Parent!.Controls.Cast<Control>().Select(c=>$"{c.Width}+{c.Margin.Horizontal}"))} em {real.Parent.ClientSize.Width}.");form.Size=size;
            await AuditBoth(form,"principal-realista");real.Checked=false;box.Checked=false;
        }
        using(var update=Window("UpdateDialog",new UpdateInfo(new(0,10,0),string.Join("\n\n",Enumerable.Repeat("- Uma novidade sintética descrita em uma linha longa o bastante para quebrar.",12)),new("https://exemplo.invalid/"),52_000_000,""),new Version(0,3,0))){
            update.Show(form);await AuditBoth(update,"atualizacao");update.Close();
        }
        foreach(var problem in problems.Distinct())Console.WriteLine("PROBLEMA "+problem);
        Check(problems.Count==0,$"{problems.Count} problemas de acesso em {scaleName}.");
        Console.WriteLine($"PASS keyboard-only flow, focus and layout at {scaleName}");
    }
}
