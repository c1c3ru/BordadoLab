using System.Drawing.Drawing2D;
using System.Reflection;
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
        foreach(var name in new[]{"Linha (Tatami)","Lantejoulas","Miçangas"})Find<CheckBox>(form,name).Checked=true;
        Outline(form,true);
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
        // As miçangas já mostram os dois contornos fechados: a linha do desenho não pode aparecer por trás.
        var bare=await Pixels(preview);
        outlines.Checked=true;var outlined=await Pixels(preview);
        Check(bare.SequenceEqual(outlined),"The drawing line must not show behind the beads.");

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
        var gap=Descendants(form).OfType<NumericUpDown>().Single(n=>n.AccessibleName=="Distância entre miçangas (mm)");
        gap.Value+=.1m;
        Check(!real.Enabled&&real.Checked&&Count(await Pixels(preview),Dark)<samples/50,"Without a result, only the technical view applies.");
        generate.PerformClick();await Wait(()=>csv.Enabled,"second realistic simulation");
        Check(real.Enabled&&Count(await Pixels(preview),Dark)>samples/4,"The choice must survive a new simulation.");
        real.Checked=false;gap.Value-=.1m;
        Console.WriteLine("PASS realistic view: result only, same plan, open paths, zoom and exact return");
    }

    /// <summary>Aparência da miçanga: luz sempre do mesmo lado, furo, fio até o ponto de fixação e igual com muitas peças.</summary>
    private static void CheckRealisticBeads()
    {
        var type=Assembly.Load("BordadoLab").GetType("BordadoLab.Desktop.RealisticPieces",throwOnError:true)!;
        void Call(string name,params object[] values)=>type.GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,values);
        Bitmap Paint(int width,int height,Action<Graphics> draw){
            var image=new Bitmap(width,height);using var g=Graphics.FromImage(image);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(17,19,24));draw(g);return image;
        }
        void Beads(Graphics g,SequinPlan plan,double scale)=>Call("Draw",g,plan,true,scale,
            (Func<Pt,PointF>)(p=>new((float)(p.X*scale),(float)(p.Y*scale))),(Func<PointF,float,bool>)((_,_)=>false));
        static bool Thread(Color c)=>c.G>c.R+40&&c.B>c.R+40;

        for(int degrees=0;degrees<360;degrees+=15){
            var (y,x)=MathF.SinCos(degrees*MathF.PI/180);
            using var one=Paint(100,100,g=>Call("Piece",g,true,new PointF(50,50),new PointF(x,y),40f));
            // Só o corpo, longe das pontas: de um lado ao outro do cilindro.
            float lit=0,dark=0;
            for(int v=0;v<100;v++)for(int u=0;u<100;u++){
                float dx=u-50,dy=v-50;if(dx*dx+dy*dy>28*28)continue;
                if(dx+dy<-12)lit+=one.GetPixel(u,v).GetBrightness();else if(dx+dy>12)dark+=one.GetPixel(u,v).GetBrightness();
            }
            // Ao longo da luz os dois lados ficam quase iguais; nunca mais claros embaixo.
            Check(lit>dark*.97f,$"Light must come from the upper left at {degrees} degrees: {lit:F0} x {dark:F0}.");
            foreach(int side in new[]{-1,1}){
                float end=one.GetPixel((int)(50+side*x*38),(int)(50+side*y*38)).GetBrightness(),middle=one.GetPixel(50,50).GetBrightness();
                Check(end<middle*.6f,$"The hole must be dark at both ends at {degrees} degrees: {end:F2} x {middle:F2}.");
            }
        }

        // Direção quase reta: o degradê do GDI+ já falhou com diferença mínima em um dos eixos.
        using(Paint(100,100,g=>{
            foreach(float off in new[]{1e-7f,1e-6f,1e-5f,1e-4f,1e-3f})foreach(bool bead in new[]{true,false})foreach(float radius in new[]{2f,7f,40f}){
                Call("Piece",g,bead,new PointF(50,50),new PointF(1,off),radius);
                Call("Piece",g,bead,new PointF(50,50),new PointF(-off,1),radius);
            }
        })){}

        // Três miçangas: o fio aparece nos vãos e vai até o ponto que prende as das pontas.
        var row=new SequinPlan(2,[new(3,3),new(6,3),new(9,3)]){Starts=[0]};
        using(var chain=Paint(480,240,g=>Beads(g,row,40)))
            foreach(double at in new[]{4.5,7.5,3-1.12,9+1.12})
                Check(Enumerable.Range(114,13).Any(v=>Thread(chain.GetPixel((int)(at*40),v))),$"Thread missing at {at} mm.");

        // O caminho rápido usa cópias: não pode cortar a peça, perder a sombra nem mudar a cor.
        var turned=Enumerable.Range(0,700).Select(i=>new Pt(2+i%35*2.6,2+i/35*2.6+i%35*.4)).ToArray();
        SequinPlan Part(int from,int count)=>new(2,turned.Skip(from).Take(count).ToArray()){Starts=Enumerable.Range(0,count/35).Select(i=>i*35).ToArray()};
        using var fast=Paint(960,700,g=>Beads(g,Part(0,700),10));
        using var direct=Paint(960,700,g=>{Beads(g,Part(0,350),10);Beads(g,Part(350,350),10);});
        double Mean(Bitmap image,Func<Color,int> channel){double sum=0;for(int v=0;v<700;v+=2)for(int u=0;u<960;u+=2)sum+=channel(image.GetPixel(u,v));return sum;}
        foreach(var channel in new Func<Color,int>[]{c=>c.R,c=>c.G,c=>c.B}){
            double ratio=Mean(fast,channel)/Mean(direct,channel);
            Check(ratio is >.98 and <1.02,$"Many beads must look like a few: {ratio:F3}.");
        }
        Console.WriteLine("PASS realistic beads: light, hole, thread to the fixing point and same look with many pieces");
    }
}
