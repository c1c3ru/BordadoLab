using System.Drawing.Drawing2D;
using BordadoLab.Core;

namespace BordadoLab.Desktop;

/// <summary>Peças da visão realista. Cor, brilho e furo são uma ilustração: não vêm da arte nem do material.</summary>
internal static class RealisticPieces
{
    internal static readonly Color Cloth=Color.FromArgb(17,19,24),Thread=Color.FromArgb(58,172,166);
    // Com muitas peças na tela elas são pequenas: cópias de uma imagem por direção bastam e são bem mais rápidas.
    private const int DirectLimit=600,Directions=96;
    private static readonly PointF Loose=new(.707f,.707f),Flat=new(1,0);
    // A luz vem sempre do alto, à esquerda, para qualquer direção da peça.
    private const float LightX=-.42f,LightY=-.62f,LightZ=.66f;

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
        float thick=ThreadWidth(scale);
        using var pen=new Pen(Thread,thick){StartCap=LineCap.Round,EndCap=LineCap.Round};
        using var under=new Pen(Color.FromArgb(24,92,90),thick*1.35f){StartCap=LineCap.Round,EndCap=LineCap.Round};
        using var shine=new Pen(Color.FromArgb(150,206,244,238),Math.Max(1,thick*.25f));
        // Fio redondo: borda escura, corpo e um risco de brilho. Fino demais, só o corpo aparece.
        void Strand(PointF from,PointF to){
            if(thick>=3)g.DrawLine(under,from,to);
            g.DrawLine(pen,from,to);
            if(thick>=3)g.DrawLine(shine,from.X+LightX*thick*.3f,from.Y+LightY*thick*.3f,to.X+LightX*thick*.3f,to.Y+LightY*thick*.3f);
        }
        // Nas pontas da cadeia, a linha vai até o ponto que prende a peça, como no arquivo da máquina.
        PointF Fixed(int i,int side){
            int first=i,end=i+1;while(Follows(first))first--;while(Follows(end))end++;
            return map(plan.Centers[i]+plan.Ahead(i,first,end,SequinPlan.Reach(plan.Diameter))*side);
        }
        if(bead&&starts!=null)foreach(int i in visible){
            // Toda a linha primeiro: ela passa por dentro das miçangas.
            if(Follows(i+1))Strand(at[i],at[i+1]);else Strand(at[i],Fixed(i,1));
            if(!Follows(i))Strand(at[i],Fixed(i,-1));
        }
        try{
            foreach(int i in visible){
                var ahead=Follows(i+1)?at[i+1]:at[i];
                // A lantejoula inclina para a seguinte; a miçanga acompanha a linha dos dois lados.
                var behind=Follows(i)&&(bead||ahead==at[i])?at[i-1]:at[i];
                var way=Unit(behind,ahead,bead?Flat:Loose);
                if(copies==null)Piece(g,bead,at[i],way,radius);
                else Copy(g,copies,bead,at[i],way,radius);
                if(!bead&&Follows(i+1))Strand(at[i],ahead);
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
        if(radius>=4)using(var disc=new GraphicsPath()){disc.AddEllipse(at.X-radius,at.Y-radius,2*radius,2*radius);Shadow(g,disc,radius*.05f);}
        using var ring=new GraphicsPath(FillMode.Alternate);
        ring.AddEllipse(at.X-radius,at.Y-radius,2*radius,2*radius);
        ring.AddEllipse(at.X-hole,at.Y-hole,2*hole,2*hole);
        using var metal=Shade(new(at.X-way.X*radius,at.Y-way.Y*radius),new(at.X+way.X*radius,at.Y+way.Y*radius),
            [Color.FromArgb(252,252,254),Color.FromArgb(226,227,231),Color.FromArgb(176,178,186),Color.FromArgb(138,140,150)],[0,.35f,.75f,1]);
        g.FillPath(metal,ring);
        if(radius<4)return;
        // Borda fina: um fio de luz do lado iluminado e o corte escuro em volta.
        float rim=radius*.93f,angle=MathF.Atan2(LightY,LightX)*180/MathF.PI;
        if(radius>=8)using(var bright=new Pen(Color.FromArgb(210,255,255,255),radius*.05f))g.DrawArc(bright,at.X-rim,at.Y-rim,2*rim,2*rim,angle-70,140);
        using var edge=new Pen(Color.FromArgb(170,66,70,80),Math.Max(1,radius*.05f));
        g.DrawPath(edge,ring);
    }

    /// <summary>Barril visto de cima: cilindro iluminado, pontas chanfradas e a boca do furo por onde a linha passa.</summary>
    private static void Bead(Graphics g,PointF at,PointF way,float radius)
    {
        // O barril é simétrico: girar meia volta dá a mesma peça.
        if(way.X<0||way.X==0&&way.Y<0)way=new(-way.X,-way.Y);
        float length=radius*.98f,width=radius*.92f;
        // Luz nas direções da peça: de lado a lado e de ponta a ponta.
        float across=LightY*way.X-LightX*way.Y,along=LightX*way.X+LightY*way.Y;
        using var barrel=Barrel(length,width);
        using(var turned=new Matrix(way.X,way.Y,-way.Y,way.X,at.X,at.Y))barrel.Transform(turned);
        if(radius>=3)Shadow(g,barrel,radius*.1f);
        PointF On(float x,float y)=>new(at.X+way.X*x-way.Y*y,at.Y+way.Y*x+way.X*y);
        const int steps=12;
        var tones=new Color[steps+1];var places=new float[steps+1];
        for(int i=0;i<=steps;i++){places[i]=(float)i/steps;tones[i]=Gold(2*places[i]-1,across);}
        using(var gold=Shade(On(0,-width),On(0,width),tones,places))g.FillPath(gold,barrel);
        if(radius<3)return;
        // O chanfro virado para a luz clareia; o outro escurece.
        Color Tip(float light)=>light>0?Color.FromArgb((int)(170*light),255,240,150):Color.FromArgb((int)(60-190*light),70,36,0);
        var clear=Color.FromArgb(0,120,70,0);
        using(var ends=Shade(On(-length,0),On(length,0),[Tip(-along),clear,clear,Tip(along)],[0,.24f,.76f,1]))g.FillPath(ends,barrel);
        if(radius>=6)foreach(int side in new[]{-1,1}){
            using var mouth=new GraphicsPath();mouth.AddEllipse(-radius*.1f,-radius*.27f,radius*.2f,radius*.54f);
            var end=On(side*length*.97f,0);
            using(var turned=new Matrix(way.X,way.Y,-way.Y,way.X,end.X,end.Y))mouth.Transform(turned);
            using var dark=new SolidBrush(Color.FromArgb(190,58,32,0));g.FillPath(dark,mouth);
        }
        if(radius>=4){using var edge=new Pen(Color.FromArgb(200,92,56,0),Math.Max(1,radius*.045f));g.DrawPath(edge,barrel);}
    }

    /// <summary>Cor do cilindro dourado na posição <paramref name="at"/>, de −1 a 1 de lado a lado.</summary>
    private static Color Gold(float at,float across)
    {
        // Uma peça ao longo da luz recebe quase a mesma claridade que as outras: a luz do ambiente compensa.
        float whole=MathF.Sqrt(across*across+LightZ*LightZ),gain=1/(.2f+.8f*whole);across*=gain;float above=LightZ*gain;
        float up=MathF.Sqrt(Math.Max(0,1-at*at)),light=Math.Max(0,at*across+up*above);
        // O brilho aparece onde a superfície reflete a luz para quem olha de cima.
        float shine=MathF.Pow(Math.Max(0,2*light*up-above),7),tone=Math.Clamp(.24f+1.0f*light,0,1);
        int Mix(int dark,int full,int bright){float c=dark+(full-dark)*tone;return (int)Math.Clamp(c+(bright-c)*Math.Min(1,shine),0,255);}
        return Color.FromArgb(Mix(84,255,255),Mix(42,206,250),Mix(0,8,200));
    }

    private static GraphicsPath Barrel(float length,float width)
    {
        float cut=length*.3f,face=width*.66f;var path=new GraphicsPath();
        // Meio cheio e pontas mais estreitas, com os cantos suaves.
        PointF[] half=[new(-length,face),new(-length,-face),new(-length*.97f,-face*1.18f),new(-length+cut*.6f,-width*.97f),new(-length+cut,-width*.985f),
            new(-length*.3f,-width),new(length*.3f,-width),new(length-cut,-width*.985f),new(length-cut*.6f,-width*.97f),new(length*.97f,-face*1.18f),new(length,-face)];
        path.AddLine(half[0],half[1]);path.AddBezier(half[1],half[2],half[3],half[4]);
        path.AddBezier(half[4],half[5],half[6],half[7]);path.AddBezier(half[7],half[8],half[9],half[10]);
        PointF Under(int i)=>new(half[i].X,-half[i].Y);
        path.AddLine(half[10],Under(10));path.AddBezier(Under(10),Under(9),Under(8),Under(7));
        path.AddBezier(Under(7),Under(6),Under(5),Under(4));path.AddBezier(Under(4),Under(3),Under(2),Under(1));
        path.CloseFigure();return path;
    }

    /// <summary>Sombra no tecido e nas peças de baixo, para o lado oposto ao da luz.</summary>
    private static void Shadow(Graphics g,GraphicsPath piece,float height)
    {
        using var dark=new SolidBrush(Color.FromArgb(46,0,0,0));
        for(int i=1;i<=3;i++){
            using var moved=new Matrix();moved.Translate(-LightX*height*i,-LightY*height*i);
            using var cast=(GraphicsPath)piece.Clone();cast.Transform(moved);g.FillPath(dark,cast);
        }
    }

    private static void Copy(Graphics g,Dictionary<int,Bitmap> copies,bool bead,PointF at,PointF way,float radius)
    {
        // A folga guarda a sombra.
        int side=(int)MathF.Ceiling(2.6f*radius)+4,turn=(int)MathF.Round(MathF.Atan2(way.Y,way.X)/MathF.Tau*Directions);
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

    private static LinearGradientBrush Shade(PointF from,PointF to,Color[] colors,float[] positions)
    {
        // Um degradê quase reto, com diferença mínima em um dos eixos, faz o GDI+ falhar por falta de memória.
        if(Math.Abs(to.X-from.X)<.01f)to.X=from.X;
        if(Math.Abs(to.Y-from.Y)<.01f)to.Y=from.Y;
        return new(from,to,colors[0],colors[^1]){WrapMode=WrapMode.TileFlipXY,InterpolationColors=new ColorBlend{Colors=colors,Positions=positions}};
    }
}
