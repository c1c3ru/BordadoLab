using BordadoLab.Core;

namespace BordadoLab.UiTests;

internal static partial class Program
{
    /// <summary>Visão realista: liga com resultado pronto, muda só a imagem e volta idêntica à visão técnica.</summary>
    private static async Task ExerciseRealistic(Form form,string path)
    {
        var real=Find<CheckBox>(form,"Realista");
        var outlines=Find<CheckBox>(form,"Contornos");
        var generate=Find<Button>(form,"Gerar simulação");
        var csv=Item(form,"Salvar CSV de simulação…");
        var preview=Descendants(form).Single(c=>c.AccessibleName=="Prévia do desenho");
        object Plan()=>form.GetType().GetField("plan",Inside)!.GetValue(form)!;
        // Quadrado com buraco e uma linha aberta, que fica fora do bordado.
        string art=Path.Combine(path,"realistic.plt");
        File.WriteAllText(art,"IN;SP1;PU0,0;PD2240,0,2240,2240,0,2240,0,0;PU560,560;PD1680,560,1680,1680,560,1680,560,560;PU2600,0;PD2600,2240;PU;SP0;");

        await LoadSelectedFile(form,art);
        Check(!real.Checked&&!real.Enabled,"The realistic view starts off and needs a result.");
        foreach(var name in new[]{"Linha (Tatami)","Lantejoulas","Miçangas","Miçangas no contorno"})Find<CheckBox>(form,name).Checked=true;
        generate.PerformClick();await Wait(()=>csv.Enabled,"simulation for the realistic view");
        Check(real.Enabled,"The realistic view must be available with a result.");NamedAndTabbable(real);

        // O aviso tem a altura do texto: a sobra pertence à prévia.
        int bar=Descendants(form).OfType<ProgressBar>().Single().Parent!.Height;
        Check(bar<=12*form.DeviceDpi/96,$"The message card must not keep spare height: {bar} px.");
        var plan=Plan();var technical=await Pixels(preview);
        real.Checked=true;
        var realistic=await Pixels(preview);
        Check(ReferenceEquals(plan,Plan())&&csv.Enabled,"The view must not change the plan.");
        int Count(byte[] pixels,Func<Color,bool> match,int step=2){
            using var image=new Bitmap(new MemoryStream(pixels));int found=0;
            for(int y=0;y<image.Height;y+=step)for(int x=0;x<image.Width;x+=step)if(match(image.GetPixel(x,y)))found++;
            return found;
        }
        bool Dark(Color c)=>c.GetBrightness()<.15f;
        bool Gold(Color c)=>c.R>170&&c.G is >110 and <230&&c.B<110&&c.R-c.B>100;
        bool Silver(Color c)=>c.R>150&&Math.Abs(c.R-c.G)<12&&Math.Abs(c.G-c.B)<16;
        bool Red(Color c)=>c.R>170&&c.G<150&&c.B<150&&c.R-c.G>60&&Math.Abs(c.G-c.B)<40;
        int samples=preview.Width*preview.Height/4;
        Check(Count(technical,Dark)<samples/50&&Count(realistic,Dark)>samples/4,"The realistic view needs a dark background.");
        // A suavização das letras da régua deixa alguns pontos alaranjados também na visão técnica.
        int gold=Count(realistic,Gold),before=Count(technical,Gold);
        Check(gold>200&&gold>20*before,$"Beads must look golden: {before} -> {gold}.");
        Check(Count(realistic,Silver)>200,"Sequins must look like metal.");
        outlines.Checked=false;
        // Linha fina: é preciso olhar todos os pontos.
        Check(Count(await Pixels(preview),Red,1)>20,"Open paths must stay marked in the realistic view.");
        outlines.Checked=true;

        var zoom=Descendants(form).OfType<Button>().Single(b=>b.AccessibleName=="Aumentar zoom");
        zoom.PerformClick();var closer=await Pixels(preview);
        Check(real.Checked&&!realistic.SequenceEqual(closer),"Zoom must work in the realistic view.");
        Descendants(form).OfType<Button>().Single(b=>b.AccessibleName=="Ajustar o desenho à tela").PerformClick();
        var fitted=await Pixels(preview);
        Check(realistic.SequenceEqual(fitted),"Fitting must restore the realistic image.");
        real.Checked=false;var back=await Pixels(preview);
        Check(technical.SequenceEqual(back),"Turning it off must restore the technical view exactly.");

        // Mudar uma medida descarta o resultado; a escolha volta com a nova simulação.
        real.Checked=true;
        var gap=Descendants(form).OfType<NumericUpDown>().Single(n=>n.AccessibleName=="Folga entre peças (mm)");
        gap.Value+=.1m;
        Check(!real.Enabled&&real.Checked&&Count(await Pixels(preview),Dark)<samples/50,"Without a result, only the technical view applies.");
        generate.PerformClick();await Wait(()=>csv.Enabled,"second realistic simulation");
        Check(real.Enabled&&Count(await Pixels(preview),Dark)>samples/4,"The choice must survive a new simulation.");
        real.Checked=false;gap.Value-=.1m;
        Console.WriteLine("PASS realistic view: result only, same plan, open paths, zoom and exact return");
    }
}
