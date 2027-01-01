namespace BordadoLab.Core;

/// <summary>Materiais e medidas de uma simulação, em mm.</summary>
/// <param name="Pattern">Arrumação das lantejoulas; vale com as miçangas no contorno.</param>
/// <param name="SequinEdge">Distância do furo da lantejoula até a linha, com as miçangas no contorno; zero usa a menor permitida.</param>
public sealed record MaterialOptions(bool Thread, bool Sequins, bool Beads,
    double Spacing, double MaxLength, double SequinDiameter, double BeadDiameter, double Gap, bool ReserveFixing = false,
    IReadOnlyCollection<int>? Contours = null,
    bool BeadOutline = false, double SequinStep = 0,
    SequinPattern Pattern = SequinPattern.Automatic, double SequinEdge = 0);

/// <summary>Simulação geométrica para a arte ou os contornos escolhidos. Não determina acionamentos.</summary>
public sealed class MaterialPlan
{
    public IReadOnlyList<TatamiRun>? Runs { get; }
    public SequinPlan? Sequins { get; }
    public SequinPlan? Beads { get; }
    public bool CanExportDst => Runs is { Count: > 0 } && Sequins == null && Beads == null;

    public bool CanExportDecorations { get; }

    /// <summary>Peças presas em cadeia pelo furo, no lugar da fixação de lado a lado de cada peça.</summary>
    public bool IsChained => (Sequins ?? Beads)?.Starts != null;

    /// <summary>Contornos escolhidos, pela posição na arte; nulo quando todos entram.</summary>
    public IReadOnlySet<int>? Contours { get; private init; }

    /// <summary>Porcentagem do fundo coberta no modo de contorno com lantejoulas; nulo nos outros.</summary>
    public double? Coverage { get; private init; }

    /// <summary>Porcentagem de toda a área escolhida, com a faixa das miçangas até a linha; nulo onde <see cref="Coverage"/> é nulo.</summary>
    public double? TotalCoverage { get; private init; }

    private MaterialPlan(IReadOnlyList<TatamiRun>? runs, SequinPlan? sequins, SequinPlan? beads, bool reserve = false)
    {
        Runs = runs;
        Sequins = sequins;
        Beads = beads;
        CanExportDecorations = reserve && (sequins != null || beads != null);
    }

    public static MaterialPlan Create(Drawing drawing, MaterialOptions options,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(options);
        if (!options.Thread && !options.Sequins && !options.Beads)
            throw new ArgumentException("Marque pelo menos um material.");
        if (drawing.ClosedCount == 0)
            throw new InvalidOperationException("A arte precisa de ao menos um contorno fechado.");

        var chosen = options.Contours?.ToHashSet();
        if (chosen != null && (chosen.Count == 0 ||
            chosen.Any(i => i < 0 || i >= drawing.Contours.Count || !drawing.Contours[i].Closed)))
            throw new ArgumentException("Marque ao menos um contorno fechado da arte.");
        // O cálculo usa a arte inteira: desmarcar uma peça não muda as outras nem preenche um buraco.
        var owners = chosen == null ? null : new ContourOwners(drawing);
        bool Chosen(Pt p)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return owners == null || (owners.At(p) is int owner && chosen!.Contains(owner));
        }
        string place = chosen == null ? "na arte" : "nos contornos escolhidos";

        var runs = options.Thread ? FillPlanner.Tatami(drawing, options.Spacing, options.MaxLength,cancellationToken) : null;
        // Cada trajeto fica entre duas bordas vizinhas; o ponto médio identifica o contorno.
        if (runs != null && owners != null)
            runs = runs.Where(run => Chosen((run.Points[0] + run.Points[^1]) * .5)).ToArray();
        if (runs is { Count: 0 })
            throw new InvalidOperationException($"Nenhuma linha cabe {place}. Revise o espaçamento.");
        if (runs != null) runs = FillPlanner.Ordered(runs, options.Spacing, cancellationToken);
        if (!options.Sequins && !options.Beads) return new(runs, null, null) { Contours = chosen };

        static double Diameter(bool active, double value)
        {
            if (!active) return 0;
            if (!double.IsFinite(value) || value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Diâmetro inválido.");
            return value;
        }
        double sequin = Diameter(options.Sequins, options.SequinDiameter);
        double bead = Diameter(options.Beads, options.BeadDiameter);
        if (options.BeadOutline)
        {
            if (!options.Beads) throw new ArgumentException("O contorno precisa do material miçangas.");
            double reserve = options.ReserveFixing ? 0.4 : 0;
            if (!double.IsFinite(options.Gap) || options.Gap < 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Folga inválida.");
            double least = OutlinePlanner.LeastStep(sequin);
            if (options.Sequins && !(double.IsFinite(options.SequinStep) && options.SequinStep >= least - 1e-9))
                throw new ArgumentException($"O passo entre lantejoulas precisa ser de pelo menos {least:F2} mm; " +
                    "com menos, a agulha atingiria a peça já colocada.");
            double clearance = OutlinePlanner.LeastEdge(sequin, bead), edge = options.SequinEdge == 0 ? clearance : options.SequinEdge;
            if (options.Sequins && !(double.IsFinite(edge) && edge >= clearance - 1e-9))
                throw new ArgumentException($"A distância da lantejoula até a linha precisa ser de pelo menos {clearance:F2} mm; " +
                    "com menos, a agulha da miçanga atingiria a lantejoula.");
            if (!Enum.IsDefined(options.Pattern)) throw new ArgumentOutOfRangeException(nameof(options), "Padrão desconhecido.");
            double separation = bead + reserve;
            var outline = OutlinePlanner.Beads(drawing, chosen, bead, bead + Math.Max(reserve, options.Gap), separation,
                options.Sequins ? 2 * clearance : 0, cancellationToken);
            if (outline.Centers.Count == 0)
                throw new InvalidOperationException($"As miçangas não cabem {place}. Revise diâmetro e folga.");
            var rows = options.Sequins ? OutlinePlanner.Rows(drawing, chosen, outline, sequin, options.SequinStep,
                clearance, separation, Math.Max(edge, clearance), options.Pattern, cancellationToken) : null;
            if (rows is { Centers.Count: 0 })
                throw new InvalidOperationException($"As lantejoulas não cabem {place} dentro do contorno de miçangas. Revise medidas e folga.");
            // Com passo maior que a lantejoula, os vãos são escolha do operador.
            if (rows != null && options.SequinStep <= sequin)
                outline = OutlinePlanner.Fillers(drawing, chosen, outline, rows, separation, clearance, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            (double Ground, double Total)? covered = rows == null ? null : OutlinePlanner.Coverage(drawing, chosen, rows, outline, cancellationToken);
            return new(runs, rows, outline, options.ReserveFixing)
            {
                Contours = chosen,
                Coverage = covered?.Ground,
                TotalCoverage = covered?.Total
            };
        }
        // Uma única malha evita a sobreposição de peças de materiais diferentes.
        double envelope = Math.Max(sequin, bead) + (options.ReserveFixing ? 0.4 : 0);
        var centers = FillPlanner.Sequins(drawing, envelope, options.Gap,cancellationToken).Centers;
        if (owners != null) centers = centers.Where(Chosen).ToArray();
        bool both = options.Sequins && options.Beads;
        if (centers.Count < (both ? 2 : 1))
            throw new InvalidOperationException($"Os adornos não cabem {place}. Revise medidas e folga.");
        if (!both)
        {
            var pieces = new SequinPlan(Math.Max(sequin, bead), centers);
            return options.Sequins ? new(runs, pieces, null, options.ReserveFixing) { Contours = chosen }
                : new(runs, null, pieces, options.ReserveFixing) { Contours = chosen };
        }

        var sequinPoints=new List<Pt>();var beadPoints=new List<Pt>();
        for(int i=0;i<centers.Count;i++){
            cancellationToken.ThrowIfCancellationRequested();
            (i%2==0?sequinPoints:beadPoints).Add(centers[i]);
        }
        var sequins = new SequinPlan(sequin, sequinPoints.ToArray());
        var beads = new SequinPlan(bead, beadPoints.ToArray());
        cancellationToken.ThrowIfCancellationRequested();
        return new(runs, sequins, beads, options.ReserveFixing) { Contours = chosen };
    }

    public void WriteCsv(TextWriter writer,CancellationToken cancellationToken=default) => SimulationCsv.WriteMaterials(writer, Runs, Sequins, Beads,cancellationToken);

    public void SaveNewCsv(string path,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string destination = Path.GetFullPath(path);
        if (!Path.GetExtension(destination).Equals(".csv", StringComparison.OrdinalIgnoreCase) ||
            File.Exists(destination))
            throw new IOException("Escolha um arquivo novo com extensão .csv.");
        string temporary = Path.Combine(Path.GetDirectoryName(destination)!, Path.GetRandomFileName());
        bool created = false;
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                using var writer = new StreamWriter(stream);
                WriteCsv(writer,cancellationToken);
            }
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination, overwrite: false);
            created = false;
        }
        finally
        {
            if (created) File.Delete(temporary);
        }
    }
}
