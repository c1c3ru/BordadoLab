using System.Globalization;
using System.Text;

namespace BordadoLab.Core;

/// <summary>
/// Compara um DST relido com o plano e a seleção. As regras são reescritas a partir de
/// SPEC BL-018, sem usar o escritor, para que um erro dele não se confirme sozinho.
/// Vale somente para o perfil gravado pelo aplicativo e não aprova uso em máquina.
/// </summary>
public static class DstVerifier
{
    private const int HeaderSize = 512, RecordSize = 3, LongestMove = 121;
    private readonly record struct Position(int X, int Y);
    private readonly record struct Expected(DstEventKind Kind, Position At);

    /// <exception cref="FormatException">Primeira divergência encontrada, com registro a partir de 1.</exception>
    public static void Check(Stream dst, MaterialPlan plan, DecorationSetting? sequins, DecorationSetting? beads,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(dst);
        ArgumentNullException.ThrowIfNull(plan);
        if ((plan.Sequins == null) != (sequins == null) || (plan.Beads == null) != (beads == null))
            throw new ArgumentException("A seleção não corresponde aos materiais do plano.");

        dst.Position = 0;
        var events = DstReader.Read(dst,cancellationToken).Events;
        var expected = ExpectedEvents(plan, sequins, beads,cancellationToken);
        // O leitor garante um único fim, no último registro. Por isso, a primeira
        // diferença aparece antes de esgotar qualquer uma das duas sequências.
        for (int i = 0; i < expected.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var found = new Expected(events[i].Kind, new(events[i].X, events[i].Y));
            if (found != expected[i])
                throw new FormatException($"DST gravado difere do plano no registro {i + 1}: " +
                    $"esperado {Describe(expected[i])}; lido {Describe(found)}.");
        }

        CheckHeader(dst, ExpectedHeader(expected, decorated: sequins != null || beads != null));
        if (dst.Length != HeaderSize + (long)RecordSize * expected.Count)
            throw new FormatException("DST gravado difere do plano: há dados após o registro de fim.");
        cancellationToken.ThrowIfCancellationRequested();
    }

    private static List<Expected> ExpectedEvents(MaterialPlan plan, DecorationSetting? sequins, DecorationSetting? beads,CancellationToken token)
    {
        var events = new List<Expected>();
        var needle = new Position(0, 0);

        void Add(DstEventKind kind, Position at) { token.ThrowIfCancellationRequested();events.Add(new(kind, at)); needle = at; }
        void JumpTo(Position target)
        {
            // Menor número de saltos possível, com posições na reta truncadas em direção à saída.
            var from = needle;
            int dx = target.X - from.X, dy = target.Y - from.Y;
            int longest = Math.Max(Math.Abs(dx), Math.Abs(dy));
            int count = longest / LongestMove + (longest % LongestMove == 0 ? 0 : 1);
            for (long i = 1; i <= count; i++)
                Add(DstEventKind.Jump, new(from.X + (int)(dx * i / count), from.Y + (int)(dy * i / count)));
        }
        void Piece(SequinPlan pieces, DecorationSetting setting, int index)
        {
            var center = Grid(pieces.Centers[index]);
            // Fixação no primeiro décimo além do raio (diâmetro em mm × 5 = raio em décimos).
            int reach = 0;
            while (reach <= pieces.Diameter * 5) { token.ThrowIfCancellationRequested();reach++; }
            var (x, y) = setting.Side switch
            {
                AnchorSide.North => (0, reach),
                AnchorSide.South => (0, -reach),
                AnchorSide.East => (reach, 0),
                AnchorSide.West => (-reach, 0),
                _ => throw new ArgumentException("Lado de fixação inválido.")
            };
            JumpTo(new(center.X + x, center.Y + y));
            Add(DstEventKind.Stitch, needle);
            Add(DstEventKind.ModeToggle, needle);
            // O código é a quantidade de saltos especiais: o primeiro vai ao centro, os demais são zero.
            for (int i = 0; i < setting.Code; i++) Add(DstEventKind.ModeJump, center);
            Add(DstEventKind.Stitch, new(center.X - x, center.Y - y));
            Add(DstEventKind.ModeToggle, needle);
        }

        foreach (var run in plan.Runs ?? Array.Empty<TatamiRun>())
        {
            JumpTo(Grid(run.Points[0]));
            Add(DstEventKind.Stitch, needle);
            foreach (var point in run.Points.Skip(1).Select(Grid)){
                token.ThrowIfCancellationRequested();
                if (point != needle) Add(DstEventKind.Stitch, point);
            }
        }
        void Row(IReadOnlyList<Pt> row, double diameter, int code)
        {
            // Um décimo a mais que a fixação isolada absorve o arredondamento em direções inclinadas.
            int reach = 1;
            while (reach - 1 <= diameter * 5) { token.ThrowIfCancellationRequested(); reach++; }
            for (int i = 0; i < row.Count; i++)
            {
                double x = 1, y = 0;
                if (row.Count > 1)
                {
                    var (a, b) = i == row.Count - 1 ? (row[i - 1], row[i]) : (row[i], row[i + 1]);
                    x = b.X - a.X; y = b.Y - a.Y;
                }
                double size = Math.Sqrt(x * x + y * y);
                var ahead = new Position(Whole(reach * x / size), Whole(reach * y / size));
                var hole = Grid(row[i]);
                if (i == 0)
                {
                    JumpTo(new(hole.X - ahead.X, hole.Y - ahead.Y));
                    Add(DstEventKind.Stitch, needle);
                    Add(DstEventKind.ModeToggle, needle);
                }
                for (int n = 0; n < code; n++) Add(DstEventKind.ModeJump, hole);
                Add(DstEventKind.Stitch, new(hole.X + ahead.X, hole.Y + ahead.Y));
                Add(DstEventKind.Stitch, hole);
            }
            Add(DstEventKind.ModeToggle, needle);
        }
        void Rows(SequinPlan? pieces, DecorationSetting? setting)
        {
            if (pieces == null) return;
            var limits = pieces.Starts!.Append(pieces.Centers.Count).ToArray();
            for (int i = 1; i < limits.Length; i++)
                Row(pieces.Centers.Skip(limits[i - 1]).Take(limits[i] - limits[i - 1]).ToArray(), pieces.Diameter, setting!.Code);
        }
        if (plan.IsChained) { Rows(plan.Sequins, sequins); Rows(plan.Beads, beads); }
        else for (int i = 0; i < (plan.Sequins?.Centers.Count ?? 0) || i < (plan.Beads?.Centers.Count ?? 0); i++)
        {
            if (i < plan.Sequins?.Centers.Count) Piece(plan.Sequins, sequins!, i);
            if (i < plan.Beads?.Centers.Count) Piece(plan.Beads, beads!, i);
        }
        Add(DstEventKind.End, needle);
        return events;
    }

    // Décimo mais próximo; metade se afasta de zero. O produto fica em double, como
    // no contrato BL-004: a conversão para decimal arredonda antes e poderia mudar o décimo.
    private static Position Grid(Pt point)
    {
        return new(Whole(point.X * 10), Whole(point.Y * 10));
    }
    private static int Whole(double tenths)
    {
        double whole = Math.Truncate(tenths);
        return (int)(Math.Abs(tenths - whole) >= 0.5 ? whole + Math.Sign(tenths) : whole);
    }

    private static string ExpectedHeader(List<Expected> events, bool decorated)
    {
        static string Field(int value, int width) => value.ToString(CultureInfo.InvariantCulture).PadLeft(width);
        static string Signed(int value) => (value < 0 ? "-" : "+") + Field(Math.Abs(value), 5);
        var end = events[^1].At;
        // Os limites incluem a origem.
        return string.Join('\r',
            "LA:" + (decorated ? "TESTE-ADORNOS" : "BORDADOLAB").PadRight(16),
            "ST:" + Field(events.Count - 1, 7),
            "CO:" + Field(0, 3),
            "+X:" + Field(Math.Max(0, events.Max(e => e.At.X)), 5),
            "-X:" + Field(-Math.Min(0, events.Min(e => e.At.X)), 5),
            "+Y:" + Field(Math.Max(0, events.Max(e => e.At.Y)), 5),
            "-Y:" + Field(-Math.Min(0, events.Min(e => e.At.Y)), 5),
            "AX:" + Signed(end.X), "AY:" + Signed(end.Y),
            "MX:" + Signed(0), "MY:" + Signed(0),
            "PD:******", "\u001a").PadRight(HeaderSize);
    }

    private static void CheckHeader(Stream dst, string expected)
    {
        var bytes = new byte[HeaderSize];
        dst.Position = 0;
        dst.ReadExactly(bytes);
        string found = Encoding.Latin1.GetString(bytes);
        int at = Enumerable.Range(0, HeaderSize).FirstOrDefault(i => expected[i] != found[i], -1);
        if (at < 0) return;
        if (at >= expected.IndexOf('\u001a'))
            throw new FormatException($"DST gravado difere do plano no cabeçalho, byte {at + 1}: conteúdo após os campos.");
        int start = at == 0 ? 0 : expected.LastIndexOf('\r', at - 1) + 1, end = expected.IndexOf('\r', at);
        throw new FormatException($"DST gravado difere do plano no cabeçalho, campo {expected.Substring(start, 2)}: " +
            $"esperado \"{expected[(start + 3)..end].Trim()}\"; lido \"{found[(start + 3)..end].Trim()}\".");
    }

    private static string Describe(Expected e)
    {
        static string Millimetres(int tenths) =>
            (tenths / 10m).ToString("F1", CultureInfo.InvariantCulture).Replace('.', ',');
        string kind = e.Kind switch
        {
            DstEventKind.Stitch => "ponto",
            DstEventKind.Jump => "salto",
            DstEventKind.ModeJump => "salto especial",
            DstEventKind.ModeToggle => "alternância de modo",
            DstEventKind.ColorChange => "troca de cor",
            _ => "fim"
        };
        return $"{kind} em X={Millimetres(e.At.X)} Y={Millimetres(e.At.Y)} mm";
    }
}
