using System.Drawing.Imaging;
using System.Reflection;
using BordadoLab.Core;

namespace BordadoLab.UiTests;

internal static partial class Program
{
    private const BindingFlags Inside=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;

    /// <summary>Zoom e deslocamento da prévia por botão, roda, arrasto e teclado, sem alterar o plano.</summary>
    private static async Task ExerciseZoom(Form form)
    {
        var sample=Find<Button>(form,"Abrir exemplo");
        sample.PerformClick();await Wait(()=>sample.Enabled,"sample for zoom");
        Find<CheckBox>(form,"Lantejoulas").Checked=true;
        Find<Button>(form,"Gerar simulação").PerformClick();
        var csv=Find<Button>(form,"Salvar CSV de simulação…");
        await Wait(()=>csv.Enabled,"simulation for zoom");
        var preview=Descendants(form).Single(c=>c.AccessibleName=="Prévia do desenho");
        Button Command(string name)=>Descendants(form).OfType<Button>().Single(b=>b.AccessibleName==name);
        var percent=Descendants(form).OfType<Label>().Single(l=>l.AccessibleName=="Zoom atual");
        var whole=await Pixels(preview);

        Check(View(preview)==(1,0,0)&&percent.Text=="100%","Preview must open fitted.");
        Send(preview,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,50,50,0));
        Send(preview,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,90,80,0));
        Send(preview,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,90,80,0));
        Check(View(preview)==(1,0,0),"A fitted drawing must not move.");

        Command("Aumentar zoom").PerformClick();
        Check(percent.Text=="125%","Zoom button did not update the label: "+percent.Text);
        var zoomed=await Pixels(preview);
        Check(!whole.SequenceEqual(zoomed),"Zoom did not change the image.");

        // O que chega à tela, com o foco na prévia: a moldura não pode apagar o desenho.
        form.Activate();preview.Focus();Check(preview.Focused,"Preview must accept focus.");
        using(var screen=new Bitmap(preview.Width,preview.Height)){
            using(var g=Graphics.FromImage(screen))
            using(var paint=new PaintEventArgs(g,preview.ClientRectangle))Send(preview,"OnPaint",paint);
            using var saved=new Bitmap(new MemoryStream(zoomed));
            int different=0,total=0;
            for(int py=4;py<screen.Height-4;py+=7)for(int px=4;px<screen.Width-4;px+=7){
                total++;if(screen.GetPixel(px,py).ToArgb()!=saved.GetPixel(px,py).ToArgb())different++;
            }
            Check(different==0,$"Focused preview differs from the drawing in {different} of {total} samples.");
        }

        // O ponto do desenho sob o cursor fica parado ao usar a roda.
        int x=preview.Width/3,y=preview.Height/3;
        (float,float) Under(){var v=View(preview);return ((x-preview.Width/2f-v.X)/v.Zoom,(y-preview.Height/2f-v.Y)/v.Zoom);}
        var before=Under();
        Send(preview,"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,x,y,240));
        var after=Under();
        Check(View(preview).Zoom>1.9f&&Math.Abs(before.Item1-after.Item1)<.5f&&Math.Abs(before.Item2-after.Item2)<.5f,$"Wheel moved the point under the cursor: {before} -> {after}");

        var start=View(preview);
        Send(preview,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,50,50,0));
        Send(preview,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,40,45,0));
        Send(preview,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,40,45,0));
        Send(preview,"OnMouseMove",new MouseEventArgs(MouseButtons.None,0,200,200,0));
        Check(View(preview)==(start.Zoom,start.X-10,start.Y-5),"Drag did not follow the mouse.");
        Send(preview,"OnKeyDown",new KeyEventArgs(Keys.Left));
        Check(View(preview).X>start.X-10,"Arrow key did not move the preview.");
        for(int i=0;i<40;i++)Send(preview,"OnKeyDown",new KeyEventArgs(Keys.Right));
        Check(Math.Abs(View(preview).X)<=preview.Width*(View(preview).Zoom-1)/2+1,"Drawing moved out of reach.");
        for(int i=0;i<40;i++)Command("Aumentar zoom").PerformClick();
        Check(View(preview).Zoom==32,"Zoom limit.");
        await Pixels(preview);
        for(int i=0;i<40;i++)Command("Diminuir zoom").PerformClick();
        var restored=await Pixels(preview);
        Check(View(preview)==(1,0,0)&&whole.SequenceEqual(restored),"Zooming out must restore the fitted image.");
        Check(csv.Enabled,"Zoom must not discard the simulation.");

        Send(preview,"OnKeyDown",new KeyEventArgs(Keys.Add));
        Command("Ajustar o desenho à tela").PerformClick();
        Check(View(preview)==(1,0,0),"Fit button.");
        Command("Aumentar zoom").PerformClick();
        sample.PerformClick();await Wait(()=>sample.Enabled&&!csv.Enabled,"reopen after zoom");
        Check(View(preview)==(1,0,0),"A new drawing must open fitted.");

        var art=new Drawing(new[]{new Contour("synthetic",new Pt[]{new(0,0),new(60,0),new(60,40),new(0,40)},true)});
        using var comparison=(Form)Activator.CreateInstance(form.GetType().Assembly.GetType("BordadoLab.Desktop.ComparisonForm",true)!,
            DrawingComparison.Create(art,art,.5,3,3,.4),"sintetico.dxf","sintetico.plt",.5,3d,3d,.4)!;
        comparison.Show(form);
        Control Side(string name)=>Descendants(comparison).Single(c=>c.AccessibleName=="Visualização "+name);
        Send(Side("PLT"),"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,30,30,360));
        Check(View(Side("PLT")).Zoom>1.9f&&View(Side("DXF"))==View(Side("PLT")),"Comparison sides must show the same area.");
        comparison.Close();
        Console.WriteLine("PASS preview zoom, pan, keyboard, reset and linked comparison");
    }

    private static void Send(Control control,string handler,EventArgs args)=>
        control.GetType().GetMethod(handler,Inside,new[]{args.GetType()})!.Invoke(control,new object[]{args});

    private static (float Zoom,float X,float Y) View(Control preview)
    {
        object view=preview.GetType().GetProperty("View",Inside)!.GetValue(preview)!;
        var pan=(PointF)view.GetType().GetProperty("Pan")!.GetValue(view)!;
        return ((float)view.GetType().GetProperty("Zoom")!.GetValue(view)!,pan.X,pan.Y);
    }

    /// <summary>Imagem guardada pela prévia, depois do tempo de estabilização.</summary>
    private static async Task<byte[]> Pixels(Control preview)
    {
        preview.Refresh();await Task.Delay(400);preview.Refresh();
        var image=(Bitmap)preview.GetType().BaseType!.GetField("image",Inside)!.GetValue(preview)!;
        using var stream=new MemoryStream();
        image.Save(stream,ImageFormat.Bmp);
        return stream.ToArray();
    }
}
