using BordadoLab.Core;

namespace BordadoLab.Desktop;

internal sealed class DecorationDialog : AppWindow
{
    private sealed record Channel(ComboBox Code, ComboBox Side)
    {
        public DecorationSetting? Selected => Code.SelectedIndex < 0 || Side.SelectedIndex < 0
            ? null : new(Code.SelectedIndex + 1, (AnchorSide)Side.SelectedIndex);
    }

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
        panel.Controls.Add(new Label { Text = (plan.IsChained ? "Informe os códigos do dispositivo. Cada peça é presa em direção à próxima, sem lado a escolher. "
                : "Informe os códigos do dispositivo e o lado do primeiro ponto. ") +
            "Uma combinação de letras pode acionar várias saídas. O código não é o número da agulha.",
            MaximumSize = new Size(445,0), AutoSize = true });

        TextBox Identification(string name)
        {
            var field=new TextBox { Width=420, MaxLength=120, AccessibleName=name, PlaceholderText="Não informado" };
            panel.Controls.Add(new Label { Text=name+" (opcional para inspeção)", AutoSize=true });
            panel.Controls.Add(field);
            return field;
        }
        var equipment=Identification("Equipamento");
        var firmware=Identification("Firmware");
        var dispenser=Identification("Modelo/configuração do dosador");

        Channel Add(string name, SequinPlan pieces)
        {
            panel.Controls.Add(new Label { Text = $"{name} · {pieces.Centers.Count:N0} posições · Ø {pieces.Diameter:F2} mm",
                AutoSize = true, Margin = new Padding(3,14,3,3) });
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            var code = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 165, AccessibleName = name + " — código" };
            for(int n = 1; n <= 15; n++)
            {
                code.Items.Add($"{n}  ·  {DecorationProfile.Letters(n)}");
            }
            var side = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 165, AccessibleName = name + " — primeiro ponto" };
            side.Items.AddRange(new object[]{"Norte (+Y)", "Sul (−Y)", "Leste (+X)", "Oeste (−X)"});
            row.Controls.Add(code);
            if (!plan.IsChained) row.Controls.Add(side);
            panel.Controls.Add(row);
            code.SelectedIndex = side.SelectedIndex = -1;
            // Em cadeia a direção vem da peça seguinte; o lado não chega ao arquivo.
            if (plan.IsChained) side.SelectedIndex = 0;
            return new(code,side);
        }
        if (plan.Sequins != null) sequins = Add("Lantejoulas",plan.Sequins);
        if (plan.Beads != null) beads = Add("Miçangas",plan.Beads);
        var warning = new Label { Text = "Perfil experimental. Fixação, códigos e dosadores sem validação física. " +
            "Não carregue este arquivo na máquina.", ForeColor = Color.DarkRed,
            Margin = new Padding(3,16,3,6), MaximumSize = new Size(445,0), AutoSize = true };
        panel.Controls.Add(warning);
        var summary=new Label { AutoSize=true, MaximumSize=new Size(445,0), UseMnemonic=false };
        panel.Controls.Add(summary);
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        var confirm = new Button { Text = "Gerar para inspeção…", AutoSize = true, Enabled=false };
        var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, AutoSize = true };
        DecorationProfile CurrentProfile()=>DecorationProfile.FromPlan(plan,equipment.Text,firmware.Text,
            dispenser.Text,Sequins,Beads);
        void RefreshSummary()
        {
            confirm.Enabled=false;
            if((sequins!=null&&Sequins==null)||(beads!=null&&Beads==null)){
                summary.Text=(plan.IsChained?"Escolha o código de cada material.":"Escolha o código e o lado de cada material.")+" Nenhum perfil validado.";
                return;
            }
            try {
                var profile=CurrentProfile();
                string Material(string name,DecorationMaterialProfile? material)=>
                    material==null?"":$"{name}: Ø {material.Diameter:F2} mm · código {material.Setting.Code} ({DecorationProfile.Letters(material.Setting.Code)}){(plan.IsChained?"":" · lado "+material.Setting.Side switch {AnchorSide.North=>"Norte",AnchorSide.South=>"Sul",AnchorSide.East=>"Leste",_=>"Oeste"})}.\n";
                summary.Text=Material("Lantejoulas",profile.Sequins)+Material("Miçangas",profile.Beads);
                if(profile.SharedLetters.Length>0)
                    summary.Text+=$"Atenção: saídas em comum ({profile.SharedLetters}).\n";
                // Não há cadastro de evidências BL-006 neste aplicativo.
                if(profile.Compare(null)==DecorationEvidenceState.NotRecorded)
                    summary.Text+="Mapeamento apenas declarado; nenhuma evidência de validação registrada. Os campos de identificação não homologam o equipamento.";
                confirm.Enabled=true;
            } catch(ArgumentException ex) { summary.Text=ex.Message; }
        }
        foreach(var channel in new[]{sequins,beads}){
            if(channel==null)continue;
            channel.Code.SelectedIndexChanged+=(_,_)=>RefreshSummary();
            channel.Side.SelectedIndexChanged+=(_,_)=>RefreshSummary();
        }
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
}
