using System.Drawing.Drawing2D;
using BordadoLab.Core;

namespace BordadoLab.Desktop;

/// <summary>Peças da visão realista. Cor, brilho e furo são uma ilustração: não vêm da arte nem do material.</summary>
internal static class RealisticPieces
{
    internal static readonly Color Cloth=Color.FromArgb(17,19,24),Thread=Color.FromArgb(58,172,166);
    // Com muitas peças na tela elas são pequenas: cópias de uma imagem por direção bastam e são bem mais rápidas.
    private const int DirectLimit=1500,Directions=48;
    private static readonly PointF Loose=new(.707f,.707f),Flat=new(1,0);

    internal static float ThreadWidth(double scale)=>Math.Max(1,(float)(.3*scale));

    /// <summary>Desenha as peças na ordem do plano. Em cadeia, a linha aparece e cada peça cobre a anterior.</summary>
    internal static void Draw(Graphics g,SequinPlan plan,bool bead,double scale,Func<Pt,PointF> map,Func<PointF,float,bool> outside)
    {
        float radius=(float)(plan.Diameter*scale/2);
        var at=plan.Centers.Select(map).ToArray();
        var starts=plan.Starts?.ToHashSet();
        bool Follows(int i)=>starts!=null&&i>0&&i<at.Length&&!starts.Contains(i);
        // A folga mantém a linha que chega de uma peça logo fora da tela.
        var visible=Enumerable.Range(0,at.Length).Where(i=>!outside(at[i],3*radius)).ToArray();
        var copies=visible.Length>DirectLimit?new Dictionary<int,Bitmap>():null;
        using var pen=new Pen(Thread,ThreadWidth(scale));
        try{
            foreach(int i in visible){
                var ahead=Follows(i+1)?at[i+1]:at[i];
                // A lantejoula inclina para a seguinte; a miçanga acompanha a linha dos dois lados.
                var behind=Follows(i)&&(bead||ahead==at[i])?at[i-1]:at[i];
                var way=Unit(behind,ahead,bead?Flat:Loose);
                if(bead&&Follows(i+1))g.DrawLine(pen,at[i],ahead);
                if(copies==null)Piece(g,bead,at[i],way,radius);
                else Copy(g,copies,bead,at[i],way,radius);
                if(!bead&&Follows(i+1))g.DrawLine(pen,at[i],ahead);
            }
        }finally{if(copies!=null)foreach(var copy in copies.Values)copy.Dispose();}
    }

    internal static void Piece(Graphics g,bool bead,PointF at,PointF way,float radius)
    {
        if(radius<1.5f){
            using var plain=new SolidBrush(bead?Color.FromArgb(236,184,20):Color.FromArgb(206,207,212));
            g.FillEllipse(plain,at.X-radius,at.Y-radius,2*radius,2*radius);
        }
        else if(bead)Bead(g,at,way,radius);
        else Sequin(g,at,way,radius);
    }

    private static void Sequin(Graphics g,PointF at,PointF way,float radius)
    {
        float hole=radius*.2f;
        using var ring=new GraphicsPath(FillMode.Alternate);
        ring.AddEllipse(at.X-radius,at.Y-radius,2*radius,2*radius);
        ring.AddEllipse(at.X-hole,at.Y-hole,2*hole,2*hole);
        using var metal=Shade(new(at.X-way.X*radius,at.Y-way.Y*radius),new(at.X+way.X*radius,at.Y+way.Y*radius),
            [Color.FromArgb(252,252,254),Color.FromArgb(226,227,231),Color.FromArgb(176,178,186),Color.FromArgb(138,140,150)],[0,.35f,.75f,1]);
        g.FillPath(metal,ring);
        if(radius<4)return;
        using var edge=new Pen(Color.FromArgb(170,66,70,80),Math.Max(1,radius*.05f));
        g.DrawPath(edge,ring);
    }

    private static void Bead(Graphics g,PointF at,PointF way,float radius)
    {
        // O barril é simétrico: girar meia volta mantém o brilho sempre do lado de cima.
        if(way.X<0||way.X==0&&way.Y<0)way=new(-way.X,-way.Y);
        float length=radius*.95f,width=radius*.85f;
        var before=g.Save();
        g.TranslateTransform(at.X,at.Y);g.RotateTransform(MathF.Atan2(way.Y,way.X)*180/MathF.PI);
        using(var barrel=Theme.Rounded(new(-length,-width,2*length,2*width),radius*.4f))
        using(var gold=Shade(new(0,-width),new(0,width),
            [Color.FromArgb(150,100,0),Color.FromArgb(255,212,40),Color.FromArgb(255,244,180),Color.FromArgb(246,186,0),Color.FromArgb(128,82,0)],[0,.22f,.34f,.6f,1])){
            g.FillPath(gold,barrel);
            if(radius>=4){using var edge=new Pen(Color.FromArgb(96,62,0),Math.Max(1,radius*.05f));g.DrawPath(edge,barrel);}
        }
        g.Restore(before);
    }

    private static void Copy(Graphics g,Dictionary<int,Bitmap> copies,bool bead,PointF at,PointF way,float radius)
    {
        int side=(int)MathF.Ceiling(2*radius)+4,turn=(int)MathF.Round(MathF.Atan2(way.Y,way.X)/MathF.Tau*Directions);
        if(!copies.TryGetValue(turn,out var copy)){
            copies[turn]=copy=new(side,side,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            copy.SetResolution(g.DpiX,g.DpiY);
            using var inside=Graphics.FromImage(copy);inside.SmoothingMode=SmoothingMode.AntiAlias;
            var (y,x)=MathF.SinCos(turn*MathF.Tau/Directions);
            Piece(inside,bead,new(side/2f,side/2f),new(x,y),radius);
        }
        g.DrawImageUnscaled(copy,(int)MathF.Round(at.X-side/2f),(int)MathF.Round(at.Y-side/2f));
    }

    private static PointF Unit(PointF from,PointF to,PointF otherwise)
    {
        float x=to.X-from.X,y=to.Y-from.Y,length=MathF.Sqrt(x*x+y*y);
        return length>1e-3f?new(x/length,y/length):otherwise;
    }

    private static LinearGradientBrush Shade(PointF from,PointF to,Color[] colors,float[] positions)=>
        new(from,to,colors[0],colors[^1]){WrapMode=WrapMode.TileFlipXY,InterpolationColors=new ColorBlend{Colors=colors,Positions=positions}};
}
