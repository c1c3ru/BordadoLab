using System.Drawing.Drawing2D;

namespace BordadoLab.Desktop;

/// <summary>Símbolos dos materiais e contornos, com as mesmas cores da prévia.</summary>
internal enum Mark { None, Line, Sequin, Bead, Closed, Open }

/// <summary>Cores da janela principal. Em alto contraste, valem as cores do Windows.</summary>
internal static class Theme
{
    private static Color Pick(Color normal,Color system)=>SystemInformation.HighContrast?system:normal;
    internal static Color Back=>Pick(Color.FromArgb(243,245,249),SystemColors.Control);
    internal static Color Surface=>Pick(Color.White,SystemColors.Window);
    internal static Color Border=>Pick(Color.FromArgb(217,222,231),SystemColors.WindowText);
    internal static Color Outline=>Pick(Color.FromArgb(125,135,150),SystemColors.WindowText);
    internal static Color Text=>Pick(Color.FromArgb(26,34,48),SystemColors.WindowText);
    internal static Color Muted=>Pick(Color.FromArgb(84,95,111),SystemColors.WindowText);
    internal static Color Disabled=>Pick(Color.FromArgb(150,158,170),SystemColors.GrayText);
    internal static Color Accent=>Pick(Color.FromArgb(45,91,151),SystemColors.Highlight);
    internal static Color OnAccent=>Pick(Color.White,SystemColors.HighlightText);
    internal static Color Good=>Pick(Color.FromArgb(17,105,52),SystemColors.WindowText);
    internal static Color GoodBack=>Pick(Color.FromArgb(228,243,232),SystemColors.Window);
    internal static Color Caution=>Pick(Color.FromArgb(118,70,0),SystemColors.WindowText);
    internal static Color CautionBack=>Pick(Color.FromArgb(252,241,220),SystemColors.Window);
    internal static Color Bad=>Pick(Color.FromArgb(160,26,26),SystemColors.WindowText);
    internal static Color BadBack=>Pick(Color.FromArgb(252,233,233),SystemColors.Window);

    // Clear ignora a área do controle quando a janela inteira é desenhada em uma imagem.
    internal static void Fill(Graphics g,Control control,Color color)
    {
        using var brush=new SolidBrush(color);g.FillRectangle(brush,control.ClientRectangle);
    }
    /// <summary>Aplica os limites do controle a um tamanho calculado por ele.</summary>
    internal static Size Fit(Control control,Size size)
    {
        var (low,high)=(control.MinimumSize,control.MaximumSize);
        if(high.Width>0)size.Width=Math.Min(size.Width,high.Width);
        if(high.Height>0)size.Height=Math.Min(size.Height,high.Height);
        return new(Math.Max(size.Width,low.Width),Math.Max(size.Height,low.Height));
    }
    /// <summary>Retângulo de cantos arredondados, com a borda inteira dentro de <paramref name="area"/>.</summary>
    internal static GraphicsPath Rounded(RectangleF area,float radius)
    {
        area=new(area.X+.5f,area.Y+.5f,Math.Max(1,area.Width-1),Math.Max(1,area.Height-1));
        float d=Math.Min(2*radius,Math.Min(area.Width,area.Height));
        var path=new GraphicsPath();
        path.AddArc(area.X,area.Y,d,d,180,90);path.AddArc(area.Right-d,area.Y,d,d,270,90);
        path.AddArc(area.Right-d,area.Bottom-d,d,d,0,90);path.AddArc(area.X,area.Bottom-d,d,d,90,90);
        path.CloseFigure();return path;
    }
    internal static void Box(Graphics g,RectangleF area,float radius,Color fill,Color border,float width=1)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var path=Rounded(area,radius);using var brush=new SolidBrush(fill);using var pen=new Pen(border,width);
        g.FillPath(brush,path);g.DrawPath(pen,path);
    }
    internal static void Check(Graphics g,RectangleF area,Color color,float width)
    {
        using var pen=new Pen(color,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        g.DrawLines(pen,new PointF[]{new(area.X+area.Width*.24f,area.Y+area.Height*.52f),
            new(area.X+area.Width*.43f,area.Y+area.Height*.70f),new(area.X+area.Width*.77f,area.Y+area.Height*.32f)});
    }
    internal static void Draw(Graphics g,Mark mark,RectangleF area)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var inside=RectangleF.Inflate(area,-1,-1);float middle=area.Y+area.Height/2;
        switch(mark){
            case Mark.Line:using(var pen=new Pen(Color.FromArgb(0,124,115),area.Height/4))g.DrawLine(pen,area.X,middle,area.Right,middle);break;
            case Mark.Sequin:Shape(Color.FromArgb(140,216,202),Color.FromArgb(0,96,90),false);break;
            case Mark.Bead:Shape(Color.FromArgb(128,90,176),Color.Indigo,true);break;
            case Mark.Closed:using(var pen=new Pen(Color.FromArgb(45,91,151),2))g.DrawRectangle(pen,inside.X,inside.Y,inside.Width,inside.Height);break;
            case Mark.Open:using(var pen=new Pen(Color.Firebrick,2){DashStyle=DashStyle.Dash})g.DrawLine(pen,area.X,middle,area.Right,middle);break;
        }
        void Shape(Color fill,Color line,bool diamond)
        {
            using var brush=new SolidBrush(fill);using var pen=new Pen(line,1.6f);
            if(!diamond){g.FillEllipse(brush,inside);g.DrawEllipse(pen,inside);return;}
            float x=area.X+area.Width/2;
            var points=new PointF[]{new(x,area.Y),new(area.Right,middle),new(x,area.Bottom),new(area.X,middle)};
            g.FillPolygon(brush,points);g.DrawPolygon(pen,points);
        }
    }
}
