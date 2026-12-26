using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace BordadoLab.Desktop;

/// <summary>Zoom sobre o ajuste à tela (1 = desenho inteiro) e deslocamento em pixels a partir do centro.</summary>
internal readonly record struct PreviewView(float Zoom,PointF Pan);

/// <summary>Prévia que guarda a última imagem. Repintar sem mudança é uma cópia; enquanto a janela muda de
/// tamanho, ou durante o zoom, um desenho pesado aparece ajustado e só é refeito quando a vista estabiliza.</summary>
internal abstract class CachedPreview : Control
{
    private const int DirectRenderMs=30,SettleMs=150;
    private const float MaxZoom=32;
    internal const float ZoomStep=1.25f;
    private static readonly PreviewView Whole=new(1,PointF.Empty);
    private PreviewView view=Whole,imageView=Whole;
    private Point? drag;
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

    internal event EventHandler? ViewChanged;
    internal PreviewView View=>view;
    internal void ResetView()=>SetView(Whole);
    internal void SetView(PreviewView wanted)
    {
        float zoom=Math.Clamp(wanted.Zoom,1,MaxZoom);
        // Desfaz o arredondamento de passos sucessivos: perto do ajuste, volta exatamente a ele.
        if(zoom<1.01f)zoom=1;
        // O limite do deslocamento mantém o desenho ao alcance; no ajuste à tela, não há o que mover.
        float x=Width*(zoom-1)/2,y=Height*(zoom-1)/2;
        var next=new PreviewView(zoom,new PointF(Math.Clamp(wanted.Pan.X,-x,x),Math.Clamp(wanted.Pan.Y,-y,y)));
        if(next==view)return;
        view=next;Cursor=zoom>1?Cursors.SizeAll:Cursors.Default;
        Invalidate();ViewChanged?.Invoke(this,EventArgs.Empty);
    }
    /// <summary>Muda o zoom mantendo parado o ponto indicado; sem ponto, o centro.</summary>
    internal void ZoomBy(float factor,Point? at=null)
    {
        if(ContentKey==null)return;
        float zoom=Math.Clamp(view.Zoom*factor,1,MaxZoom),ratio=zoom/view.Zoom;
        float x=(at?.X??Width/2f)-Width/2f,y=(at?.Y??Height/2f)-Height/2f;
        SetView(new(zoom,new PointF(x-(x-view.Pan.X)*ratio,y-(y-view.Pan.Y)*ratio)));
    }
    private void Pan(float dx,float dy)=>SetView(view with{Pan=new PointF(view.Pan.X+dx,view.Pan.Y+dy)});

    /// <summary>Escala e canto superior esquerdo de um desenho com as medidas dadas, na vista atual.</summary>
    protected (double Scale,double X,double Y) Place(double width,double height,double? shared=null)
    {
        double scale=(shared??Math.Min((Width-64)/width,(Height-64)/height))*view.Zoom;
        return (scale,(Width-width*scale)/2+view.Pan.X,(Height-height*scale)/2+view.Pan.Y);
    }
    /// <summary>Verdadeiro quando o trecho entre os extremos está todo de um mesmo lado de fora da área.</summary>
    protected bool Outside(float left,float top,float right,float bottom)=>right<-2||bottom<-2||left>Width+2||top>Height+2;

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ZoomBy(MathF.Pow(ZoomStep,e.Delta/120f),e.Location);
        if(e is HandledMouseEventArgs handled)handled.Handled=true;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);Focus();
        if(e.Button==MouseButtons.Left)drag=e.Location;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if(drag is not { } last)return;
        if((e.Button&MouseButtons.Left)==0){drag=null;return;}
        drag=e.Location;Pan(e.X-last.X,e.Y-last.Y);
    }
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);drag=null;}
    protected override void OnMouseDoubleClick(MouseEventArgs e){base.OnMouseDoubleClick(e);ResetView();}
    protected override bool IsInputKey(Keys key)=>
        view.Zoom>1&&key is Keys.Left or Keys.Right or Keys.Up or Keys.Down||base.IsInputKey(key);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        e.Handled=true;
        switch(e.KeyCode){
            case Keys.Oemplus or Keys.Add:ZoomBy(ZoomStep);break;
            case Keys.OemMinus or Keys.Subtract:ZoomBy(1/ZoomStep);break;
            case Keys.D0 or Keys.NumPad0 or Keys.Home:ResetView();break;
            case Keys.Left:Pan(Width/10f,0);break;
            case Keys.Right:Pan(-Width/10f,0);break;
            case Keys.Up:Pan(0,Height/10f);break;
            case Keys.Down:Pan(0,-Height/10f);break;
            default:e.Handled=false;break;
        }
    }
    protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);if(Width>0&&Height>0)SetView(view);}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    private void PaintFocus(Graphics g)
    {
        if(!Focused)return;
        // A cópia da imagem usa SourceCopy; com ele, partes transparentes da moldura apagariam o desenho.
        g.CompositingMode=CompositingMode.SourceOver;g.PixelOffsetMode=PixelOffsetMode.Default;
        using var pen=new Pen(SystemColors.Highlight);
        g.DrawRectangle(pen,0,0,Width-1,Height-1);
    }

    protected sealed override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var content=ContentKey;
        if(content==null||Width<80||Height<80){
            Forget();
            if(content==null)PaintEmpty(e.Graphics);
            PaintFocus(e.Graphics);
            return;
        }
        // A imagem é opaca: copiar sem mistura nem interpolação é várias vezes mais rápido no GDI+.
        e.Graphics.CompositingMode=CompositingMode.SourceCopy;
        e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;
        var layout=(Size,ScaleKey,DeviceDpi,view);
        bool current=image!=null&&content.Equals(imageContent);
        if(current&&!layout.Equals(imageLayout)&&!settled&&renderMs>DirectRenderMs){
            // Só o tamanho ou a vista mudou: nunca mostrar assim a imagem de outro desenho.
            if(!layout.Equals(pendingLayout)){pendingLayout=layout;settle.Stop();settle.Start();}
            float scale=Math.Min((float)Width/image!.Width,(float)Height/image.Height)*view.Zoom/imageView.Zoom;
            float w=image.Width*scale,h=image.Height*scale;
            e.Graphics.DrawImage(image,(Width-w)/2+view.Pan.X-imageView.Pan.X*scale,(Height-h)/2+view.Pan.Y-imageView.Pan.Y*scale,w,h);
            PaintFocus(e.Graphics);
            return;
        }
        if(!current||!layout.Equals(imageLayout))Draw(content,layout);
        settle.Stop();settled=false;pendingLayout=null;
        e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;
        e.Graphics.DrawImage(image!,new Rectangle(Point.Empty,Size),0,0,Width,Height,GraphicsUnit.Pixel);
        PaintFocus(e.Graphics);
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
        image=fresh;imageContent=content;imageLayout=layout;imageView=view;renderMs=watch.ElapsedMilliseconds;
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
