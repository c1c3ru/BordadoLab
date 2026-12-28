namespace BordadoLab.UiTests;

internal static partial class Program
{
    /// <summary>Escolha de contornos na revisão: lista, prévia, teclado, nova simulação e volta para todos.</summary>
    private static async Task ExerciseChoice(Form form,string path)
    {
        var generate=Find<Button>(form,"Gerar simulação");
        var convert=Find<Button>(form,"Converter para bordadeira…");
        var review=Find<Button>(form,"Revisar cobertura…");
        var csv=Item(form,"Salvar CSV de simulação…");
        var line=Item(form,"Salvar DST experimental (linha)…");
        var thread=Find<CheckBox>(form,"Linha (Tatami)");
        var spacing=Descendants(form).OfType<NumericUpDown>().Single(n=>n.AccessibleName=="Distância entre linhas (mm)");
        bool Says(string text)=>Descendants(form).OfType<Label>().Any(l=>l.Visible&&l.Text.Contains(text,StringComparison.Ordinal));
        static string Square(int x,int y,int side)=>$"PU{x*40},{y*40};PD{(x+side)*40},{y*40},{(x+side)*40},{(y+side)*40},{x*40},{(y+side)*40},{x*40},{y*40};";
        // Moldura com buraco, dois quadrados que encostam e um pequeno.
        string art=Path.Combine(path,"choice.plt"),other=Path.Combine(path,"choice-other.plt");
        File.WriteAllText(art,"IN;SP1;"+Square(0,0,30)+Square(10,10,10)+Square(40,0,10)+Square(50,0,10)+Square(70,0,4)+"PU;SP0;");
        File.WriteAllText(other,"IN;SP1;"+Square(0,0,10)+Square(20,0,10)+"PU;SP0;");

        Form? closed=null;
        async Task<Form> Review(){
            Form? next=null;
            await Wait(()=>(next=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f!=form&&f!=closed&&f.Visible&&f.Text.StartsWith("Cobertura da arte",StringComparison.Ordinal)))!=null,"open the coverage review");
            await Task.Delay(40);
            return closed=next!;
        }
        // O clique que abre a janela modal só retorna quando ela fecha.
        void Click(Action command)=>form.BeginInvoke(command);
        ListView List(Form dialog)=>Descendants(dialog).OfType<ListView>().Single();
        string Marks(Form dialog)=>string.Join(" ",Enumerable.Range(0,List(dialog).VirtualListSize).Select(i=>List(dialog).Items[i].Text.Split(' ')[^1]));
        void Expect(Form dialog,string marks,string count,bool apply,bool proceed){
            var button=Descendants(dialog).OfType<Button>().SingleOrDefault(b=>b.Text=="Continuar para salvar (inspeção)");
            var ack=Descendants(dialog).OfType<CheckBox>().SingleOrDefault();if(ack!=null)ack.Checked=true;
            Check(Marks(dialog)==marks,$"Marks: {Marks(dialog)}; expected {marks}");
            Check(Descendants(dialog).OfType<Label>().Any(l=>l.Text.StartsWith(count,StringComparison.Ordinal)),"Count: "+count);
            Check(Find<Button>(dialog,"Aplicar escolha").Enabled==apply,$"Apply must be {apply} for {marks}");
            Check(button==null||button.Enabled==proceed,$"Proceed must be {proceed} for {marks}");
        }
        void Diagnosis(Form dialog,int row,string expected){
            string text=List(dialog).Items[row].SubItems[2].Text;
            Check(text.StartsWith(expected,StringComparison.Ordinal),$"Row {row}: {text}; expected {expected}");
        }
        void ClickRow(Form dialog,int row){
            var bounds=List(dialog).GetItemRect(row);
            Send(List(dialog),"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,bounds.Left+12,bounds.Top+bounds.Height/2,0));
        }
        void ClickArt(Form dialog,double x,double y){
            // Arte de 74 × 30 mm centralizada, com a margem de 24 px da prévia.
            var preview=Descendants(dialog).Single(c=>c.AccessibleName=="Prévia de contornos por diagnóstico");
            double scale=Math.Min((preview.Width-48)/74d,(preview.Height-48)/30d);
            Send(preview,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,
                (int)((preview.Width-74*scale)/2+x*scale),(int)((preview.Height-30*scale)/2+(30-y)*scale),0));
        }

        await LoadSelectedFile(form,art);
        thread.Checked=true;spacing.Value=.4m;
        Click(convert.PerformClick);
        var dialog=await Review();
        Expect(dialog,"Sim — Sim Sim Sim","4 de 4",false,true);
        ClickRow(dialog,1);ClickArt(dialog,15,15);
        Expect(dialog,"Sim — Sim Sim Sim","4 de 4",false,true);
        ClickRow(dialog,0);
        Expect(dialog,"Não — Sim Sim Sim","3 de 4",true,false);
        Diagnosis(dialog,0,"Não marcado");
        ClickArt(dialog,2,2);
        Diagnosis(dialog,0,"Região preenchível");
        Expect(dialog,"Sim — Sim Sim Sim","4 de 4",false,true);
        Find<Button>(dialog,"Desmarcar todos").PerformClick();
        Expect(dialog,"Não — Não Não Não","0 de 4 contornos marcados · marque ao menos um",false,false);
        List(dialog).SelectedIndices.Add(2);List(dialog).SelectedIndices.Add(4);
        Send(List(dialog),"OnKeyDown",new KeyEventArgs(Keys.Space));
        Expect(dialog,"Não — Sim Não Sim","2 de 4",true,false);

        // Aplicar simula de novo e volta à revisão no mesmo caminho de salvar.
        Find<Button>(dialog,"Aplicar escolha").PerformClick();
        dialog=await Review();
        Expect(dialog,"Não — Sim Não Sim","2 de 4",false,true);
        Diagnosis(dialog,0,"Não marcado");Diagnosis(dialog,1,"Buraco");
        ClickRow(dialog,0);Diagnosis(dialog,0,"Marcado — aplique");
        Find<Button>(dialog,"Cancelar e revisar").PerformClick();
        await Wait(()=>line.Enabled,"cancel after applying the choice");
        int Positions()=>((BordadoLab.Core.MaterialPlan)form.GetType().GetField("plan",Inside)!.GetValue(form)!).Runs!.Count;
        int few=Positions();

        // Mudar uma medida mantém a escolha; o CSV usa o mesmo caminho.
        spacing.Value=.5m;generate.PerformClick();
        await Wait(()=>csv.Enabled,"simulate again with the choice");
        Check(Says("Só 2 contornos escolhidos.")&&Positions()<few,"Choice lost after changing a measure.");
        Click(csv.PerformClick);
        dialog=await Review();
        Expect(dialog,"Não — Sim Não Sim","2 de 4",false,true);
        Find<Button>(dialog,"Desmarcar todos").PerformClick();ClickRow(dialog,4);
        Find<Button>(dialog,"Aplicar escolha").PerformClick();
        dialog=await Review();
        Expect(dialog,"Não — Não Não Sim","1 de 4",false,true);
        Find<Button>(dialog,"Cancelar e revisar").PerformClick();
        await Wait(()=>csv.Enabled,"cancel the CSV route");

        // Sem linha que caiba na escolha, volta para todos e continua utilizável.
        spacing.Value=20;generate.PerformClick();
        await Wait(()=>generate.Enabled&&Says("contornos escolhidos"),"refuse a choice with nothing to stitch");
        Check(Says("A escolha voltou para todos os contornos.")&&!csv.Enabled,"The reset must be explained.");
        spacing.Value=.4m;generate.PerformClick();
        await Wait(()=>csv.Enabled,"simulate every contour again");
        Check(!Says("escolhido")&&Positions()>few,"All contours must be back.");

        // Marcar todos desfaz a escolha; outra arte começa inteira.
        Click(review.PerformClick);
        dialog=await Review();ClickRow(dialog,3);
        Find<Button>(dialog,"Aplicar escolha").PerformClick();
        dialog=await Review();
        Expect(dialog,"Sim — Sim Não Sim","3 de 4",false,true);
        Find<Button>(dialog,"Marcar todos").PerformClick();
        Find<Button>(dialog,"Aplicar escolha").PerformClick();
        dialog=await Review();
        Expect(dialog,"Sim — Sim Sim Sim","4 de 4",false,true);
        ClickRow(dialog,0);Find<Button>(dialog,"Aplicar escolha").PerformClick();
        dialog=await Review();Find<Button>(dialog,"Fechar").PerformClick();
        await Wait(()=>csv.Enabled,"close the review");
        await LoadSelectedFile(form,other);
        thread.Checked=true;generate.PerformClick();
        await Wait(()=>csv.Enabled,"simulate another drawing");
        Check(!Says("escolhido"),"The choice must not reach another drawing.");
        Console.WriteLine("PASS contour choice by list, preview and keyboard, new simulation and reset");
    }
}
