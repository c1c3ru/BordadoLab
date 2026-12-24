using BordadoLab.Core;

namespace BordadoLab.Desktop;

internal sealed class DecorationDialog : Form
{
    private sealed record Channel(ComboBox Code, ComboBox Side)
    {
        public DecorationSetting? Selected => Code.SelectedIndex < 0 || Side.SelectedIndex < 0
            ? null : new(Code.SelectedIndex + 1, (AnchorSide)Side.SelectedIndex);
    }

    private readonly Channel? sequins;
    private readonly Channel? beads;
    internal DecorationSetting? Sequins => sequins?.Selected;
    internal DecorationSetting? Beads => beads?.Selected;

    internal DecorationDialog(MaterialPlan plan)
    {
        Text = "DST de adornos • apenas para inspeção";
        Font = new Font("Segoe UI", 10);
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        var panel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(14), AutoSize = true, WrapContents = false };
        Controls.Add(panel);
        panel.Controls.Add(new Label { Text = "Informe os códigos do dispositivo e o lado do primeiro ponto. " +
            "Uma combinação de letras pode acionar várias saídas. O código não é o número da agulha.",
            MaximumSize = new Size(445,0), AutoSize = true });

        Channel Add(string name, SequinPlan pieces)
        {
            panel.Controls.Add(new Label { Text = $"{name} · {pieces.Centers.Count:N0} posições · Ø {pieces.Diameter:F2} mm",
                AutoSize = true, Margin = new Padding(3,14,3,3) });
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            var code = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 165, AccessibleName = name + " — código" };
            for(int n = 1; n <= 15; n++)
            {
                var letters = "ABCD".Where((_, i) => (n & (1 << i)) != 0);
                code.Items.Add($"{n}  ·  {string.Join("+", letters)}");
            }
            var side = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 165, AccessibleName = name + " — primeiro ponto" };
            side.Items.AddRange(new object[]{"Norte (+Y)", "Sul (−Y)", "Leste (+X)", "Oeste (−X)"});
            row.Controls.Add(code);
            row.Controls.Add(side);
            panel.Controls.Add(row);
            code.SelectedIndex = side.SelectedIndex = -1;
            return new(code,side);
        }
        if (plan.Sequins != null) sequins = Add("Lantejoulas",plan.Sequins);
        if (plan.Beads != null) beads = Add("Miçangas",plan.Beads);
        var warning = new Label { Text = "Perfil experimental. Fixação, códigos e dosadores sem validação física. " +
            "Não carregue este arquivo na máquina.", ForeColor = Color.DarkRed,
            Margin = new Padding(3,16,3,6), MaximumSize = new Size(445,0), AutoSize = true };
        panel.Controls.Add(warning);
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        var confirm = new Button { Text = "Gerar para inspeção…", AutoSize = true };
        var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, AutoSize = true };
        confirm.Click += (_,_) => {
            if ((sequins != null && Sequins == null) || (beads != null && Beads == null))
                MessageBox.Show(this,"Escolha o código e o lado de cada material.");
            else if (Sequins?.Code == Beads?.Code)
                MessageBox.Show(this,"Escolha códigos diferentes para os dois materiais.");
            else if (Sequins is { } s && Beads is { } b && (s.Code & b.Code) != 0 &&
                MessageBox.Show(this,"Os códigos compartilham letras. Confirme o mapeamento do dosador. Continuar só para inspeção?",
                    "Códigos com saídas em comum",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            else DialogResult = DialogResult.OK;
        };
        buttons.Controls.Add(confirm);
        buttons.Controls.Add(cancel);
        panel.Controls.Add(buttons);
        CancelButton = cancel;
    }
}
