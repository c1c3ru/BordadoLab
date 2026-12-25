using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BordadoLab.Core;

/// <summary>Subset HP-GL 2D without coordinate transforms or device commands.
/// Coordinates in plotter units (40 units/mm). Reads geometry only.</summary>
public sealed partial class PltImporter : IDrawingImporter
{
    private const int UnitsPerMm = 40;
    private const int MaxCoordinate = 4_000_000;
    private const int MaxCharacters = 8_000_000;
    private const int MaxVertices = 100_000;

    [GeneratedRegex(@"^[+-]?\d+(?:(?:\s*,\s*|\s+)[+-]?\d+)*$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex CoordinatePattern();
    [GeneratedRegex(@"[+-]?\d+", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex IntegerPattern();
    [GeneratedRegex(@"^\d+(?:\.\d+)?(?:\s*,\s*\d+)?$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex StylePattern();

    public Drawing Read(TextReader reader,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(reader);
        var contours = new List<Contour>();
        var path = new List<(int X,int Y)>();
        (int X,int Y) position = (0,0);
        bool initialized=false, down=false, absolute=true, penSelected=true;
        int total=0, count=0;

        void FinishPath()
        {
            cancellationToken.ThrowIfCancellationRequested();
            if(path.Count>=2)
            {
                bool closed=path.Count>=4 && path[0]==path[^1];
                // A degenerate return to the start has no fill region.
                if(closed)
                {
                    long area=0;
                    for(int i=1;i<path.Count;i++)
                        area+= (long)path[i-1].X*path[i].Y-(long)path[i].X*path[i-1].Y;
                    closed=area!=0;
                }
                var points=path.Take(closed?path.Count-1:path.Count)
                    .Select(p=>new Pt((double)p.X/UnitsPerMm,(double)p.Y/UnitsPerMm)).ToArray();
                contours.Add(new Contour("PLT",points,closed));
            }
            path.Clear();
        }

        void Add((int X,int Y) p)
        {
            if(path.Count>0 && path[^1]==p)return;
            if(++total>MaxVertices)throw new FormatException("PLT excede o limite de vértices.");
            path.Add(p);
        }

        void Move(string input)
        {
            if(input.Length==0)return;
            if(!CoordinatePattern().IsMatch(input))throw new FormatException("Coordenadas HP-GL inválidas.");
            var values=IntegerPattern().Matches(input);
            if(values.Count%2!=0)throw new FormatException("Coordenadas HP-GL devem formar pares X,Y.");
            for(int i=0;i<values.Count;i+=2)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if(!int.TryParse(values[i].Value,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int x)
                    || !int.TryParse(values[i+1].Value,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int y))
                    throw new FormatException("Coordenadas HP-GL fora do limite.");
                long nx=absolute?x:(long)position.X+x, ny=absolute?y:(long)position.Y+y;
                if(Math.Abs(nx)>MaxCoordinate||Math.Abs(ny)>MaxCoordinate)
                    throw new FormatException("PLT excede +/-100.000 mm.");
                var next=((int)nx,(int)ny);
                if(down){Add(position);Add(next);}
                position=next;
            }
        }

        void Command(string raw)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var command=raw.Trim();
            if(command.Length==0)return;
            if(command.Length<2)throw new FormatException("Comando HP-GL truncado.");
            string name=command[..2].ToUpperInvariant(), data=command[2..].Trim();
            if(!initialized && name!="IN")throw new FormatException("PLT deve iniciar com IN.");
            switch(name){
                case "IN":
                    if(initialized||data.Length!=0)throw new FormatException("Reinicialização HP-GL não suportada.");
                    initialized=true;break;
                case "PA":absolute=true;Move(data);break;
                case "PR":absolute=false;Move(data);break;
                case "PU":FinishPath();down=false;Move(data);break;
                case "PD":
                    if(!penSelected)throw new FormatException("PD após SP0: selecione a caneta 1 (SP1) antes de desenhar.");
                    down=true;Move(data);break;
                case "SP":
                    if(data=="0"){FinishPath();down=false;penSelected=false;}
                    else if(data=="1")penSelected=true;
                    else throw new FormatException("Somente a caneta 1 é suportada nesta versão.");
                    break;
                // Visual metadata of the reference export does not affect path geometry.
                case "VS":case "PW":
                    if(!StylePattern().IsMatch(data))throw new FormatException("Metadado HP-GL inválido.");
                    break;
                case "WU":
                    if(data!="0")throw new FormatException("Unidade de largura HP-GL não suportada.");
                    break;
                case "LT":
                    if(data.Length!=0)throw new FormatException("Tipo de linha HP-GL não suportado.");
                    break;
                default:throw new FormatException($"Comando HP-GL não suportado: {name}.");
            }
        }

        var buffer=new StringBuilder();
        int ch;
        while((ch=reader.Read())!=-1)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if(++count>MaxCharacters)throw new FormatException("PLT excede o limite de tamanho.");
            if(ch==';'){Command(buffer.ToString());buffer.Clear();}
            else
            {
                if(ch>127)throw new FormatException("PLT ASCII esperado.");
                buffer.Append((char)ch);
            }
        }
        if(buffer.ToString().Trim().Length!=0)throw new FormatException("Comando HP-GL sem terminador.");
        FinishPath();
        if(!initialized||contours.Count==0)throw new FormatException("PLT sem trajetórias.");
        cancellationToken.ThrowIfCancellationRequested();
        return new Drawing(contours);
    }
}
