using BordadoLab.Core;

namespace BordadoLab.Desktop;

internal sealed class DecorationDialog : AppWindow
{
    /// <summary>Saídas A, B, C e D (somam o código) e o lado do primeiro ponto. Sem lados, a fixação é em cadeia.</summary>
    private sealed record Channel(CheckBox[] Outputs, CheckBox[] Sides)
    {
        public int Code => Outputs.Select((box, i) => box.Checked ? 1 << i : 0).Sum();
        public int Side => Array.FindIndex(Sides, box => box.Checked);
        // Em cadeia a direção vem da peça seguinte; o lado não chega ao arquivo.
        public DecorationSetting? Selected => Code == 0 || Sides.Length > 0 && Side < 0
            ? null : new(Code, (AnchorSide)Math.Max(0, Side));
        public string? Missing => (Code == 0, Sides.Length > 0 && Side < 0) switch
        {
            (true, true) => "saída e primeiro ponto", (true, false) => "saída", (false, true) => "primeiro ponto", _ => null
        };
    }

    private const int CardWidth = 500, ToggleHeight = 34;
    private readonly Channel? sequins;
    private readonly Channel? beads;
    public DecorationSetting? Sequins => sequins?.Selected;
    public DecorationSetting? Beads => beads?.Selected;

    internal DecorationDialog(MaterialPlan plan)
    {
        Text = "DST de adornos • apenas para inspeção";
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        var panel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(14), AutoSize = true, WrapContents = false };
        Controls.Add(panel);
        panel.Controls.Add(new Label { Text = "Marque as saídas do dosador que aplicam cada material. Elas não são o número da agulha." +
            (plan.IsChained ? " Cada peça é presa em direção à próxima, sem lado a escolher." : ""),
            MaximumSize = new Size(CardWidth,0), AutoSize = true });

        Channel Add(string name, string mark, Color color, SequinPlan pieces)
        {
            var card = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
                MinimumSize = new Size(CardWidth,0), Padding = new Padding(8,6,8,6), Margin = new Padding(3,10,3,0),
                BackColor = SystemColors.Window, ForeColor = SystemColors.WindowText, BorderStyle = BorderStyle.FixedSingle };
            // O símbolo e a cor são os da legenda da prévia.
            var title = Row(card);
            var symbol = new Label { Text = mark, AutoSize = true, Font = new Font("Segoe UI",12,FontStyle.Bold), Margin = new Padding(0) };
            if (!SystemInformation.HighContrast) symbol.ForeColor = color;
            title.Controls.Add(symbol);
            title.Controls.Add(new Label { Text = name, AutoSize = true, Font = new Font("Segoe UI",11,FontStyle.Bold), Margin = new Padding(3,1,3,0) });
            title.Controls.Add(new Label { Text = $"{pieces.Centers.Count:N0} peças · Ø {pieces.Diameter:F2} mm", AutoSize = true, Margin = new Padding(3,3,3,0) });

            var outputs = Row(card, "Saídas");
            var letters = "ABCD".Select(letter => Toggle(letter.ToString(), $"{name} — saída {letter}", 46)).ToArray();
            outputs.Controls.AddRange(letters);
            var code = new Label { Text = "nenhuma", AutoSize = true, MinimumSize = new Size(0,ToggleHeight), TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(3) };
            outputs.Controls.Add(code);
            var sides = Array.Empty<CheckBox>();
            if (!plan.IsChained) {
                // Mesma ordem de AnchorSide.
                sides = new[]{("↑ Norte","ao Norte"),("↓ Sul","ao Sul"),("→ Leste","a Leste"),("← Oeste","a Oeste")}
                    .Select(side => Toggle(side.Item1, $"{name} — primeiro ponto {side.Item2}", 82)).ToArray();
                Row(card, "Primeiro ponto").Controls.AddRange(sides);
            }
            panel.Controls.Add(card);
            var channel = new Channel(letters, sides);
            foreach (var letter in letters) letter.CheckedChanged += (_,_) =>
                code.Text = channel.Code == 0 ? "nenhuma" : $"código {channel.Code}";
            foreach (var side in sides) side.CheckedChanged += (_,_) => {
                if (!side.Checked) return;
                foreach (var other in sides) if (other != side) other.Checked = false;
            };
            return channel;
        }
        if (plan.Sequins != null) sequins = Add("Lantejoulas","●",Color.Teal,plan.Sequins);
        if (plan.Beads != null) beads = Add("Miçangas","◆",Color.Indigo,plan.Beads);

        const string identificationName = "Identificação da máquina (opcional)";
        var identify = new Button { Text = "▸ " + identificationName, AccessibleName = identificationName, AutoSize = true,
            FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0,10,3,0) };
        identify.FlatAppearance.BorderSize = 0;
        if (!SystemInformation.HighContrast) identify.ForeColor = Accent;
        var details = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            Margin = new Padding(14,0,3,0), Visible = false };
        details.Controls.Add(new Label { Text = "Só para sua conferência: não muda o arquivo nem fica salvo.", AutoSize = true });
        TextBox Identification(string name)
        {
            var field=new TextBox { Width=420, MaxLength=120, AccessibleName=name, PlaceholderText="Não informado" };
            details.Controls.Add(new Label { Text=name, AutoSize=true, Margin=new Padding(3,6,3,0) });
            details.Controls.Add(field);
            return field;
        }
        var equipment=Identification("Equipamento");
        var firmware=Identification("Firmware");
        var dispenser=Identification("Modelo/configuração do dosador");
        identify.Click += (_,_) => {
            details.Visible = !details.Visible;
            identify.Text = (details.Visible ? "▾ " : "▸ ") + identificationName;
        };
        panel.Controls.Add(identify);
        panel.Controls.Add(details);

        var summary=new Label { AutoSize=true, MaximumSize=new Size(CardWidth,0), UseMnemonic=false,
            Font=new Font("Segoe UI",10,FontStyle.Bold), Margin=new Padding(3,10,3,0) };
        panel.Controls.Add(summary);
        var warning = new Label { Text = "Experimental: fixação, códigos e dosadores sem validação física. " +
            "Não carregue este arquivo na máquina.",
            Margin = new Padding(3,6,3,8), MaximumSize = new Size(CardWidth,0), AutoSize = true };
        if (!SystemInformation.HighContrast) warning.ForeColor = Color.DarkRed;
        panel.Controls.Add(warning);
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        var confirm = new Button { Text = "Gerar para inspeção…", AutoSize = true, Enabled=false };
        confirm.EnabledChanged += (_,_) => Highlight(confirm);
        var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, AutoSize = true };
        DecorationProfile CurrentProfile()=>DecorationProfile.FromPlan(plan,equipment.Text,firmware.Text,
            dispenser.Text,Sequins,Beads);
        void Show(string text, Color color)
        {
            summary.Text = text;
            if (!SystemInformation.HighContrast) summary.ForeColor = color;
        }
        void RefreshSummary()
        {
            var missing = new[]{(sequins,"das lantejoulas"),(beads,"das miçangas")}
                .Where(m => m.Item1?.Missing != null).Select(m => $"{m.Item1!.Missing} {m.Item2}").ToArray();
            if (missing.Length > 0) {
                confirm.Enabled = false;
                Show("▶ Falta marcar: " + string.Join("; ", missing) + ".", Accent);
                return;
            }
            try {
                var profile=CurrentProfile();
                // Não há cadastro de evidências BL-006 neste aplicativo.
                string evidence=profile.Compare(null)==DecorationEvidenceState.NotRecorded?" Nenhuma evidência de teste na máquina.":"";
                if(profile.SharedLetters.Length>0)
                    Show($"⚠ Os dois materiais têm saída em comum ({profile.SharedLetters}). Confira antes de gerar.{evidence}",Color.FromArgb(140,80,0));
                else Show("✓ Pronto para gerar."+evidence,Color.DarkGreen);
                confirm.Enabled=true;
            } catch(ArgumentException ex) { confirm.Enabled=false;Show("✕ "+ex.Message,Color.Firebrick); }
        }
        foreach(var box in new[]{sequins,beads}.OfType<Channel>().SelectMany(c=>c.Outputs.Concat(c.Sides)))
            box.CheckedChanged+=(_,_)=>RefreshSummary();
        foreach(var field in new[]{equipment,firmware,dispenser})field.TextChanged+=(_,_)=>RefreshSummary();
        confirm.Click += (_,_) => {
            try{
                var profile=CurrentProfile();
                if(profile.SharedLetters.Length>0&&MessageBox.Show(this,$"As saídas {profile.SharedLetters} são compartilhadas. Continuar somente para inspeção?",
                    "Códigos com saídas em comum",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                DialogResult=DialogResult.OK;
            }catch(ArgumentException ex){MessageBox.Show(this,ex.Message);}
        };
        RefreshSummary();
        buttons.Controls.Add(confirm);
        buttons.Controls.Add(cancel);
        panel.Controls.Add(buttons);
        CancelButton = cancel;
    }

    private static FlowLayoutPanel Row(Control card, string? caption = null)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0,2,0,2) };
        if (caption != null) row.Controls.Add(new Label { Text = caption, AutoSize = true,
            MinimumSize = new Size(112,ToggleHeight), TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(3) });
        card.Controls.Add(row);
        return row;
    }

    /// <summary>Botão que fica ligado. Tab chega a cada um e a barra de espaço liga ou desliga.</summary>
    private static CheckBox Toggle(string text, string name, int width)
    {
        var box = new CheckBox { Appearance = Appearance.Button, Text = text, AccessibleName = name,
            Size = new Size(width,ToggleHeight), TextAlign = ContentAlignment.MiddleCenter };
        if (SystemInformation.HighContrast) return box;
        box.FlatStyle = FlatStyle.Flat;
        box.FlatAppearance.CheckedBackColor = Accent;
        void Paint()
        {
            box.BackColor = box.Checked ? Accent : SystemColors.Window;
            box.ForeColor = box.Checked ? Color.White : SystemColors.WindowText;
            box.FlatAppearance.BorderColor = box.Checked ? Accent : Color.Gray;
            box.FlatAppearance.MouseOverBackColor = box.Checked ? Color.FromArgb(33,72,122) : Color.FromArgb(226,234,245);
        }
        box.CheckedChanged += (_,_) => Paint();
        Paint();
        return box;
    }
}
