using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace BordadoLab.Desktop;

/// <summary>Prévia que guarda a última imagem. Repintar sem mudança é uma cópia; enquanto a janela muda de
/// tamanho, um desenho pesado aparece ajustado e só é refeito quando o tamanho estabiliza.</summary>
internal abstract class CachedPreview : Control
{
    private const int DirectRenderMs=30,SettleMs=150;
    private readonly System.Windows.Forms.Timer settle=new(){Interval=SettleMs};
    private Bitmap? image;
    private object? imageContent,imageLayout,pendingLayout;
    private long renderMs;
    private bool settled;

    protected CachedPreview()
    {
        DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.White;
        settle.Tick+=(_,_)=>{settle.Stop();settled=true;Invalidate();};
    }

    /// <summary>Tudo o que muda o desenho, exceto o tamanho. Nulo quando não há desenho.</summary>
    protected abstract object? ContentKey {get;}
    /// <summary>Escala imposta de fora, que acompanha o tamanho da janela.</summary>
    protected virtual object? ScaleKey=>null;
    protected abstract void Render(Graphics g);
    protected virtual void PaintEmpty(Graphics g){}

    protected sealed override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var content=ContentKey;
        if(content==null||Width<80||Height<80){
            Forget();
            if(content==null)PaintEmpty(e.Graphics);
            return;
        }
        // A imagem é opaca: copiar sem mistura nem interpolação é várias vezes mais rápido no GDI+.
        e.Graphics.CompositingMode=CompositingMode.SourceCopy;
        e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;
        var layout=(Size,ScaleKey,DeviceDpi);
        bool current=image!=null&&content.Equals(imageContent);
        if(current&&!layout.Equals(imageLayout)&&!settled&&renderMs>DirectRenderMs){
            // Só o tamanho mudou: nunca mostrar assim a imagem de outro desenho.
            if(!layout.Equals(pendingLayout)){pendingLayout=layout;settle.Stop();settle.Start();}
            float scale=Math.Min((float)Width/image!.Width,(float)Height/image.Height);
            float w=image.Width*scale,h=image.Height*scale;
            e.Graphics.DrawImage(image,(Width-w)/2,(Height-h)/2,w,h);
            return;
        }
        if(!current||!layout.Equals(imageLayout))Draw(content,layout);
        settle.Stop();settled=false;pendingLayout=null;
        e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;
        e.Graphics.DrawImage(image!,new Rectangle(Point.Empty,Size),0,0,Width,Height,GraphicsUnit.Pixel);
    }

    private void Draw(object content,object layout)
    {
        Forget();
        var watch=Stopwatch.StartNew();
        var fresh=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
        try{
            fresh.SetResolution(DeviceDpi,DeviceDpi);
            using var g=Graphics.FromImage(fresh);
            g.Clear(BackColor);
            Render(g);
        }catch{fresh.Dispose();throw;}
        image=fresh;imageContent=content;imageLayout=layout;renderMs=watch.ElapsedMilliseconds;
    }

    private void Forget()
    {
        settle.Stop();settled=false;pendingLayout=null;
        image?.Dispose();image=null;imageContent=imageLayout=null;
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing){Forget();settle.Dispose();}
        base.Dispose(disposing);
    }
}
