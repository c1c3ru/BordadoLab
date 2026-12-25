using BordadoLab.Core;

namespace BordadoLab.Desktop;

internal sealed class HoopDialog : AppWindow
{
    private readonly HoopCheck check;
    private readonly TextBox reference = new() { AccessibleName = "Referência do equipamento e bastidor",
        Width = 420, MaxLength = 120, PlaceholderText = "Não informado" };
    private readonly TextBox width = Measure("Largura útil");
    private readonly TextBox height = Measure("Altura útil");
    private readonly TextBox x = Measure("Origem X");
    private readonly TextBox y = Measure("Origem Y");
    private readonly Label status = Note("");
    private readonly CheckBox acknowledge = new() { AutoSize = true };
    private readonly Button save = new() { Text = "Salvar para inspeção…", AutoSize = true,
        DialogResult = DialogResult.OK, Enabled = false };
    private readonly HoopPreview preview;

    internal HoopDialog(DrawingBounds art, HoopCheck check, SequenceReport sequence)
    {
        this.check = check;
        preview = new HoopPreview(check.Document);
        Text = "Conferência do bastidor · DST experimental";
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MinimumSize = new Size(540, 410);
        ClientSize = new Size(790, 572);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var body = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        scroll.Controls.Add(body);
        root.Controls.Add(scroll, 0, 0);
        Controls.Add(root);

        var doc = check.Document;
        static string PointText(DstEvent e) => $"X {e.X/10m:F1} · Y {e.Y/10m:F1}";
        body.Controls.Add(Note($"Arte importada · {art.Width:F2} × {art.Height:F2} mm (inclui contornos abertos)"));
        body.Controls.Add(Note($"Percurso DST · {(doc.MaxX-doc.MinX)/10m:F1} × {(doc.MaxY-doc.MinY)/10m:F1} mm   " +
            $"X [{doc.MinX/10m:F1} a {doc.MaxX/10m:F1}]   Y [{doc.MinY/10m:F1} a {doc.MaxY/10m:F1}]"));
        body.Controls.Add(Note($"Origem DST (0, 0) mm   |   Primeiro registro ({check.FirstRecord.Kind switch { DstEventKind.Jump => "salto", DstEventKind.Stitch => "costura", _ => "evento" }}) {PointText(check.FirstRecord)} mm"));
        body.Controls.Add(Note($"Primeiro ponto de costura {PointText(check.FirstStitch)}   |   " +
            $"Final {PointText(doc.Events[^1])} mm"));
        body.Controls.Add(Note(SequenceDialog.Summary(sequence)));
        var sequenceDetails=new Button{Text="Ver ligações de fio e sequência…",AutoSize=true};
        sequenceDetails.Click+=(_,_)=>{using var window=new SequenceDialog(sequence);window.ShowDialog(this);};
        body.Controls.Add(sequenceDetails);
        body.Controls.Add(Note("Informe a área retangular útil em mm. Meça a posição da origem DST a partir do canto " +
            "inferior esquerdo da área, com X para a direita e Y para cima. As medidas não alteram a arte."));
        body.Controls.Add(Note(reference.AccessibleName! + " (obrigatória com área informada)"));
        body.Controls.Add(reference);
        reference.TextChanged += (_, _) => UpdateCheck();
        var fields = new FlowLayoutPanel { AutoSize = true, WrapContents = true };
        foreach (var field in new[] { width, height, x, y })
        {
            var column = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown,
                WrapContents = false };
            column.Controls.Add(Note(field.AccessibleName!));
            column.Controls.Add(field);
            fields.Controls.Add(column);
            field.TextChanged += (_, _) => UpdateCheck();
        }
        body.Controls.Add(fields);
        body.Controls.Add(preview);
        body.Controls.Add(Note("Azul · limites do percurso     Verde · área útil     Cruz · origem     Vermelho · primeira saída"));
        body.Controls.Add(status);
        body.Controls.Add(acknowledge);
        var cancel = new Button { Text = "Cancelar", AutoSize = true, DialogResult = DialogResult.Cancel };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        actions.Controls.Add(cancel);
        actions.Controls.Add(save);
        root.Controls.Add(actions, 0, 1);
        CancelButton = cancel;
        WrapText(scroll, body);
        scroll.SizeChanged += (_, _) => preview.Width =
            Math.Max(200, scroll.Width - SystemInformation.VerticalScrollBarWidth - preview.Margin.Horizontal);
        acknowledge.CheckedChanged += (_, _) => save.Enabled = acknowledge.Checked;
        UpdateCheck();
    }

    private static TextBox Measure(string name) => new() { AccessibleName = name + " (mm)",
        Width = 148, PlaceholderText = "Não informado" };

    private static Label Note(string text) => new() { AutoSize = true, MaximumSize = new Size(710, 0),
        Margin = new Padding(3, 4, 3, 4), Text = text, UseMnemonic = false };

    private static string Describe(HoopViolation error)
    {
        string kind = error.Kind switch {
            null => "origem antes do percurso",
            DstEventKind.Jump => "salto",
            DstEventKind.Stitch => "ponto de costura",
            DstEventKind.ModeToggle => "alternância de modo",
            DstEventKind.ModeJump => "salto especial",
            DstEventKind.ColorChange => "mudança de cor",
            _ => "fim"
        };
        string index = error.Number == 0 ? $"posição 0 ({kind})" : $"registro {error.Number} ({kind})";
        return $"Fora da área útil. Primeira saída na posição X {error.X:F1}, Y {error.Y:F1} mm · {index}.";
    }

    private void UpdateCheck()
    {
        save.Enabled = false;
        acknowledge.Checked = false;
        acknowledge.Visible = false;
        status.ForeColor = Color.DarkRed;
        try
        {
            var setup = HoopSetup.Parse(reference.Text, width.Text, height.Text, x.Text, y.Text);
            var area = setup.Area;
            var result = check.Evaluate(area);
            preview.Display(area, result.FirstOutside);
            status.Text = result.State switch {
                HoopState.Unknown => "Área útil desconhecida. Preencha os quatro campos para conferir o percurso.",
                HoopState.Outside => Describe(result.FirstOutside!),
                _ => "O percurso cabe nos limites informados. A compatibilidade da máquina não foi validada."
            };
            if(setup.Reference.Length>0)status.Text += $" Referência informada: {setup.Reference}.";
            if (result.State == HoopState.Inside)
            {
                status.ForeColor = Color.DarkSlateGray;
                save.Enabled = true;
            }
            else
            {
                acknowledge.Text = result.State == HoopState.Unknown
                    ? "Estou ciente de que o bastidor não foi conferido. Salvar apenas para inspeção."
                    : "Estou ciente de que o percurso sai da área útil. Salvar apenas para inspeção.";
                acknowledge.Visible = true;
            }
        }
        catch (FormatException ex)
        {
            status.Text = ex.Message;
            preview.Display(null, null);
        }
        status.Text += " Não use o arquivo na máquina.";
    }
}

internal sealed class HoopPreview : Control
{
    private readonly DstDocument doc;
    private HoopArea? area;
    private HoopViolation? violation;

    internal HoopPreview(DstDocument document)
    {
        doc = document;
        Size = new Size(700, 168);
        DoubleBuffered = true;
        BackColor = Color.White;
        AccessibleName = "Limites do percurso DST e da área útil";
    }

    internal void Display(HoopArea? newArea, HoopViolation? error)
    {
        area = newArea;
        violation = error;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        decimal left = doc.MinX/10m, bottom = doc.MinY/10m, right = doc.MaxX/10m, top = doc.MaxY/10m;
        if (area != null)
        {
            left = Math.Min(left, area.MinX);
            right = Math.Max(right, area.MaxX);
            bottom = Math.Min(bottom, area.MinY);
            top = Math.Max(top, area.MaxY);
        }
        decimal scale = Math.Min((Width-32)/Math.Max(.1m, right-left), (Height-32)/Math.Max(.1m, top-bottom));
        float X(decimal value) => (float)(Width/2m + (value-(left+right)/2m)*scale);
        float Y(decimal value) => (float)(Height/2m - (value-(bottom+top)/2m)*scale);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if (area != null)
        {
            using var frame = new Pen(Color.SeaGreen, 3);
            g.DrawRectangle(frame, X(area.MinX), Y(area.MaxY), X(area.MaxX)-X(area.MinX), Y(area.MinY)-Y(area.MaxY));
        }
        using var bounds = new Pen(Color.RoyalBlue, 2) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        float x1=X(doc.MinX/10m), x2=X(doc.MaxX/10m), y1=Y(doc.MaxY/10m), y2=Y(doc.MinY/10m);
        if (x1 == x2 || y1 == y2) g.DrawLine(bounds, x1, y1, x2, y2);
        else g.DrawRectangle(bounds, x1, y1, x2-x1, y2-y1);
        g.DrawLine(Pens.Black, X(0)-5, Y(0), X(0)+5, Y(0));
        g.DrawLine(Pens.Black, X(0), Y(0)-5, X(0), Y(0)+5);
        if (violation != null)
        {
            using var marker = new Pen(Color.Firebrick, 3);
            g.DrawEllipse(marker, X(violation.X)-7, Y(violation.Y)-7, 14, 14);
        }
    }
}
