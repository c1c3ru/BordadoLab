namespace BordadoLab.Core;

public sealed record MaterialOptions(bool Thread, bool Sequins, bool Beads,
    double Spacing, double MaxLength, double SequinDiameter, double BeadDiameter, double Gap, bool ReserveFixing = false);

/// <summary>Simulação geométrica para toda a arte. Não determina acionamentos.</summary>
public sealed class MaterialPlan
{
    public IReadOnlyList<TatamiRun>? Runs { get; }
    public SequinPlan? Sequins { get; }
    public SequinPlan? Beads { get; }
    public bool CanExportDst => Runs is { Count: > 0 } && Sequins == null && Beads == null;

    public bool CanExportDecorations { get; }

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

        var runs = options.Thread ? FillPlanner.Tatami(drawing, options.Spacing, options.MaxLength,cancellationToken) : null;
        if (runs is { Count: 0 })
            throw new InvalidOperationException("Nenhuma linha cabe na arte. Revise o espaçamento.");
        if (!options.Sequins && !options.Beads) return new(runs, null, null);

        static double Diameter(bool active, double value)
        {
            if (!active) return 0;
            if (!double.IsFinite(value) || value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Diâmetro inválido.");
            return value;
        }
        double sequin = Diameter(options.Sequins, options.SequinDiameter);
        double bead = Diameter(options.Beads, options.BeadDiameter);
        // Uma única malha evita a sobreposição de peças de materiais diferentes.
        double envelope = Math.Max(sequin, bead) + (options.ReserveFixing ? 0.4 : 0);
        var grid = FillPlanner.Sequins(drawing, envelope, options.Gap,cancellationToken);
        bool both = options.Sequins && options.Beads;
        if (grid.Centers.Count < (both ? 2 : 1))
            throw new InvalidOperationException("A malha não comporta os adornos escolhidos. Revise medidas e folga.");
        if (!both)
        {
            var pieces = new SequinPlan(Math.Max(sequin, bead), grid.Centers);
            return options.Sequins ? new(runs, pieces, null, options.ReserveFixing)
                : new(runs, null, pieces, options.ReserveFixing);
        }

        var sequinPoints=new List<Pt>();var beadPoints=new List<Pt>();
        for(int i=0;i<grid.Centers.Count;i++){
            cancellationToken.ThrowIfCancellationRequested();
            (i%2==0?sequinPoints:beadPoints).Add(grid.Centers[i]);
        }
        var sequins = new SequinPlan(sequin, sequinPoints.ToArray());
        var beads = new SequinPlan(bead, beadPoints.ToArray());
        cancellationToken.ThrowIfCancellationRequested();
        return new(runs, sequins, beads, options.ReserveFixing);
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
