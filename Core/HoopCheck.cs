using System.Globalization;

namespace BordadoLab.Core;

/// <summary>Área útil retangular em mm, no sistema do DST. Não desloca o desenho.</summary>
public sealed class HoopArea
{
    public decimal MinX { get; }
    public decimal MinY { get; }
    public decimal MaxX { get; }
    public decimal MaxY { get; }

    private HoopArea(decimal width, decimal height, decimal x, decimal y)
    {
        MinX = -x;
        MinY = -y;
        MaxX = width - x;
        MaxY = height - y;
    }

    public static HoopArea? Parse(string width, string height, string originX, string originY)
    {
        string[] values = { width, height, originX, originY };
        if (values.All(string.IsNullOrWhiteSpace)) return null;
        if (values.Any(string.IsNullOrWhiteSpace))
            throw new FormatException("Informe as quatro medidas ou deixe todas em branco.");

        static decimal Millimetres(string text)
        {
            string number = text.Trim().Replace(',', '.');
            int dot = number.IndexOf('.');
            const NumberStyles style = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
            if (number.Length > 16 || (dot >= 0 && number.Length - dot - 1 is not (1 or 2)) ||
                !decimal.TryParse(number, style, CultureInfo.InvariantCulture, out decimal value))
                throw new FormatException("Use milímetros com até duas casas decimais, sem separador de milhar.");
            return value;
        }

        decimal w = Millimetres(width), h = Millimetres(height);
        if (w <= 0 || h <= 0) throw new FormatException("A largura e a altura devem ser positivas.");
        return new HoopArea(w, h, Millimetres(originX), Millimetres(originY));
    }

    internal bool Contains(decimal x, decimal y) =>
        MinX <= x && x <= MaxX && MinY <= y && y <= MaxY;
}

/// <summary>Referência declarada do equipamento/bastidor; não equivale a um perfil aprovado.</summary>
public sealed class HoopSetup
{
    public HoopArea? Area { get; }
    public string Reference { get; }

    private HoopSetup(HoopArea? area,string reference)
    {
        Area=area;Reference=reference;
    }

    public static HoopSetup Parse(string reference,string width,string height,string x,string y)
    {
        var area=HoopArea.Parse(width,height,x,y);
        if(area!=null&&string.IsNullOrWhiteSpace(reference))
            throw new FormatException("Informe a referência do equipamento e bastidor.");
        return new HoopSetup(area,reference.Trim());
    }
}
public enum HoopState { Unknown, Inside, Outside }
public sealed record HoopViolation(int Number, DstEventKind? Kind, decimal X, decimal Y);
public sealed record HoopResult(HoopState State, HoopViolation? FirstOutside = null);

/// <summary>Avalia o percurso efetivo, sem atribuir aprovação física ao resultado.</summary>
public sealed class HoopCheck
{
    public DstDocument Document { get; }
    public DstEvent FirstStitch { get; }
    public DstEvent FirstRecord => Document.Events[0];

    public static bool HasExperimentalName(string path)=>
        Path.GetFileName(path).EndsWith("-experimental.dst",StringComparison.OrdinalIgnoreCase);

    private HoopCheck(DstDocument document)
    {
        Document = document;
        FirstStitch = document.Events.FirstOrDefault(e => e.Kind == DstEventKind.Stitch)
            ?? throw new FormatException("O DST gerado não contém pontos de costura.");
    }

    public static HoopCheck Read(byte[] bytes,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var stream = new MemoryStream(bytes, writable: false);
        var result=new HoopCheck(DstReader.Read(stream,cancellationToken));
        cancellationToken.ThrowIfCancellationRequested();
        return result;
    }

    public HoopResult Evaluate(HoopArea? area)
    {
        if (area == null) return new(HoopState.Unknown);
        if (!area.Contains(0, 0))
            return new(HoopState.Outside, new(0, null, 0, 0));

        // Os extremos são calculados pelo leitor a partir dos registros, incluindo a origem.
        // Um segmento com ambos os extremos no retângulo fica inteiramente dentro dele.
        if (area.Contains(Document.MinX / 10m, Document.MinY / 10m) &&
            area.Contains(Document.MaxX / 10m, Document.MaxY / 10m))
            return new(HoopState.Inside);

        for (int i = 0; i < Document.Events.Count; i++)
        {
            var e = Document.Events[i];
            decimal x = e.X / 10m, y = e.Y / 10m;
            if (!area.Contains(x, y))
                return new(HoopState.Outside, new(i + 1, e.Kind, x, y));
        }
        throw new InvalidOperationException("Extremos e posições do percurso não coincidem.");
    }
}
