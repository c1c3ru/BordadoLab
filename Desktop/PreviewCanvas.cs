using System.ComponentModel;
using System.Drawing.Drawing2D;
using BordadoLab.Core;

namespace BordadoLab.Desktop;

internal sealed class PreviewCanvas : CachedPreview
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Drawing? Drawing {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<TatamiRun>? Runs {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SequinPlan? Sequins {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SequinPlan? Beads {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowContours {get;set;}=true;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DrawingBounds? SharedBounds {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double? SharedScale {get;set;}
    /// <summary>Contornos a bordar; nulo quando todos entram.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlySet<int>? Chosen {get;set;}
    /// <summary>Mostra as peças do resultado com volume e fundo escuro. Sem resultado, vale a visão técnica.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Realistic {get;set;}
    protected override object? ContentKey=>Drawing==null?null:(Drawing,Runs,Sequins,Beads,ShowContours,SharedBounds,Chosen,Realistic);
    protected override object? ScaleKey=>SharedScale;
    protected override void PaintEmpty(Graphics g)=>
        TextRenderer.DrawText(g,"Arraste um CDR, DXF ou PLT para cá",Font,ClientRectangle,Color.DimGray,
            TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    protected override void Render(Graphics g){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        if(Drawing is not { } d)return;
        var points=d.Contours.SelectMany(c=>c.Points).ToArray();
        if(points.Length==0)return;
        var bounds=SharedBounds??new DrawingBounds(points.Min(p=>p.X),points.Min(p=>p.Y),points.Max(p=>p.X),points.Max(p=>p.Y));
        double minX=bounds.MinX,maxX=bounds.MaxX;
        double minY=bounds.MinY,maxY=bounds.MaxY;
        double width=Math.Max(0.001,maxX-minX),height=Math.Max(0.001,maxY-minY);
        var (scale,ox,oy)=Place(width,height,SharedScale);
        if(scale<=0)return;
        PointF Map(Pt p)=>new((float)(ox+(p.X-minX)*scale),(float)(oy+(maxY-p.Y)*scale));
        bool real=Realistic&&(Runs!=null||Sequins!=null||Beads!=null);
        if(real){using var cloth=new SolidBrush(RealisticPieces.Cloth);g.FillRectangle(cloth,0,0,Width,Height);}
        using var stitchPen=real?new Pen(RealisticPieces.Thread,RealisticPieces.ThreadWidth(scale)):new Pen(Color.FromArgb(0,124,115),1);
        using var sequinPen=new Pen(Color.FromArgb(0,96,90),1);
        using var sequinBrush=new SolidBrush(Color.FromArgb(105,35,181,157));
        using var closedPen=new Pen(real?Color.FromArgb(120,164,224):Color.FromArgb(45,91,151),1.5f);
        using var skippedPen=new Pen(real?Color.DimGray:Color.Silver,1);
        using var openPen=new Pen(real?Color.FromArgb(255,112,112):Color.Firebrick,1.7f){DashStyle=DashStyle.Dash};
        // Com escolha ativa, pintar a arte toda sugeriria que tudo será preenchido.
        if(Runs==null&&Sequins==null&&Beads==null&&Chosen==null){
            // Regra par-ímpar, a mesma do cálculo: aberturas e sobreposições ficam em branco.
            using var fillable=new GraphicsPath(FillMode.Alternate);
            foreach(var contour in d.Contours)
                if(contour.Closed&&contour.Points.Count>=3)fillable.AddPolygon(contour.Points.Select(Map).ToArray());
            using var fill=new SolidBrush(Color.FromArgb(226,234,245));
            g.FillPath(fill,fillable);
        }
        var beaded=real?Beads?.Contours?.ToHashSet():null;
        // Na visão realista, as peças ficam sobre a linha do desenho, como no tecido.
        if(real)DrawContours(closed:true);
        if(Runs!=null){
            foreach(var run in Runs){
                var pts=run.Points.Select(Map).ToArray();
                if(pts.Length==0||View.Zoom>1&&Outside(pts.Min(p=>p.X),pts.Min(p=>p.Y),pts.Max(p=>p.X),pts.Max(p=>p.Y)))continue;
                if(pts.Length>=2)g.DrawLines(stitchPen,pts);
                if(!real&&scale>=3)foreach(var p in pts)g.FillEllipse(sequinBrush,p.X-1,p.Y-1,2,2);
            }
        }
        if(real){
            bool Hidden(PointF p,float r)=>Outside(p.X-r,p.Y-r,p.X+r,p.Y+r);
            if(Sequins!=null)RealisticPieces.Draw(g,Sequins,false,scale,Map,Hidden);
            if(Beads!=null)RealisticPieces.Draw(g,Beads,true,scale,Map,Hidden);
        }
        if(!real&&Sequins!=null){
            float dia=(float)(Sequins.Diameter*scale);
            foreach(var center in Sequins.Centers){
                var p=Map(center);var rect=new RectangleF(p.X-dia/2,p.Y-dia/2,dia,dia);
                if(Outside(rect.Left,rect.Top,rect.Right,rect.Bottom))continue;
                g.FillEllipse(sequinBrush,rect);g.DrawEllipse(sequinPen,rect);
            }
        }
        if(!real&&Beads!=null){
            float r=(float)(Beads.Diameter*scale/2);
            using var beadBrush=new SolidBrush(Color.FromArgb(195,84,49,142));
            foreach(var center in Beads.Centers){
                var p=Map(center);
                if(Outside(p.X-r,p.Y-r,p.X+r,p.Y+r))continue;
                g.FillEllipse(beadBrush,p.X-r,p.Y-r,2*r,2*r);
                g.DrawEllipse(Pens.Indigo,p.X-r,p.Y-r,2*r,2*r);
                if(r>=2)g.DrawLine(Pens.White,p.X-r/2,p.Y,p.X+r/2,p.Y);
            }
        }
        // O caminho aberto fica fora do bordado e continua sinalizado por cima de tudo.
        DrawContours(closed:real?false:null);
        void DrawContours(bool? closed){
            for(int i=0;i<d.Contours.Count;i++){
                var contour=d.Contours[i];
                if(closed is { } only&&contour.Closed!=only||!ShowContours&&contour.Closed)continue;
                // No tecido não há linha do desenho: onde há miçangas, elas já mostram o contorno.
                if(real&&contour.Closed&&beaded?.Contains(i)==true)continue;
                var pts=contour.Points.Select(Map).ToArray();
                if(pts.Length<2)continue;
                if(contour.Closed&&pts.Length>=3)g.DrawPolygon(Chosen?.Contains(i)==false?skippedPen:closedPen,pts);
                else{
                    g.DrawLines(openPen,pts);
                    using var end=new SolidBrush(openPen.Color);
                    foreach(var p in new[]{pts[0],pts[^1]})g.FillEllipse(end,p.X-3,p.Y-3,6,6);
                }
            }
        }
        using var rulerPen=new Pen(real?Color.Silver:Color.Gray);
        using var rulerText=new SolidBrush(real?Color.Gainsboro:Color.DimGray);
        double ruler=10;
        if(ruler*scale>Width/3)ruler=1;
        if(ruler*scale>Width/3)ruler=0.1;
        float len=(float)(ruler*scale);
        g.DrawLine(rulerPen,16,Height-18,16+len,Height-18);
        g.DrawLine(rulerPen,16,Height-22,16,Height-14);
        g.DrawLine(rulerPen,16+len,Height-22,16+len,Height-14);
        g.DrawString($"{ruler:g} mm",Font,rulerText,16,Height-22-Font.Height);
    }
}
