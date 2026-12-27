using BordadoLab.Core;

namespace BordadoLab.UiTests;

internal static partial class Program
{
    private static CheckBox Mapping(Control dialog,string name)=>
        Descendants(dialog).OfType<CheckBox>().Single(c=>c.AccessibleName==name);

    /// <summary>Tela de adornos: nada marcado, todas as combinações, um só lado, conflitos e identificação recolhida.</summary>
    private static async Task ExerciseMapping(Form form)
    {
        var art=new Drawing(new[]{new Contour("synthetic",new Pt[]{new(0,0),new(60,0),new(60,40),new(0,40)},true)});
        var plan=MaterialPlan.Create(art,new(false,true,true,.4,3,3,2,.4,true));
        const string sequins="Lantejoulas — ",beads="Miçangas — ";
        DecorationSetting? Setting(Form dialog,string material)=>(DecorationSetting?)dialog.GetType().GetProperty(material)!.GetValue(dialog);
        bool Says(Form dialog,string text)=>Descendants(dialog).OfType<Label>().Any(l=>l.Visible&&l.Text.Contains(text,StringComparison.OrdinalIgnoreCase));

        using(var dialog=Window("DecorationDialog",plan)){
            dialog.Show(form);await Task.Delay(40);
            var confirm=Find<Button>(dialog,"Gerar para inspeção…");
            Check(Descendants(dialog).OfType<CheckBox>().All(c=>!c.Checked)&&Setting(dialog,"Sequins")==null&&Setting(dialog,"Beads")==null&&!confirm.Enabled,
                "Nothing may be chosen when the dialog opens.");
            Check(Says(dialog,"Falta marcar: saída e primeiro ponto das lantejoulas; saída e primeiro ponto das miçangas."),"The missing choices must be named.");

            // As quatro saídas somam o código de 1 a 15.
            Mapping(dialog,sequins+"primeiro ponto ao Sul").Checked=true;
            for(int code=0;code<=15;code++){
                for(int bit=0;bit<4;bit++)Mapping(dialog,sequins+"saída "+"ABCD"[bit]).Checked=(code&(1<<bit))!=0;
                Check(Setting(dialog,"Sequins")==(code==0?null:new DecorationSetting(code,AnchorSide.South)),$"Outputs for code {code}: {Setting(dialog,"Sequins")}");
                Check(Says(dialog,code==0?"nenhuma":$"código {code}"),$"Code {code} must be shown.");
            }

            // Um só lado por material; desmarcar volta a exigir a escolha.
            foreach(var (name,side) in new[]{("ao Norte",AnchorSide.North),("a Leste",AnchorSide.East),("a Oeste",AnchorSide.West),("ao Sul",AnchorSide.South)}){
                Mapping(dialog,sequins+"primeiro ponto "+name).Checked=true;
                Check(Setting(dialog,"Sequins")?.Side==side&&Descendants(dialog).OfType<CheckBox>()
                    .Count(c=>c.Checked&&c.AccessibleName!.StartsWith(sequins+"primeiro ponto",StringComparison.Ordinal))==1,"One side only: "+name);
            }
            Mapping(dialog,sequins+"primeiro ponto ao Sul").Checked=false;
            Check(Setting(dialog,"Sequins")==null&&!confirm.Enabled,"Clearing the side must ask for it again.");
            Mapping(dialog,sequins+"primeiro ponto ao Sul").Checked=true;

            // Lantejoulas ficam em A; iguais bloqueiam e saída em comum avisa.
            foreach(char letter in "BCD")Mapping(dialog,sequins+"saída "+letter).Checked=false;
            Mapping(dialog,beads+"primeiro ponto a Leste").Checked=true;
            Mapping(dialog,beads+"saída A").Checked=true;
            Check(!confirm.Enabled&&Says(dialog,"códigos diferentes"),"Equal codes must be refused.");
            Mapping(dialog,beads+"saída B").Checked=true;
            Check(confirm.Enabled&&Says(dialog,"saída em comum (A)"),"A shared output must be announced.");
            Mapping(dialog,beads+"saída A").Checked=false;
            Check(confirm.Enabled&&Says(dialog,"Pronto para gerar")&&!Says(dialog,"em comum"),"Separate outputs are ready to inspect.");

            // A identificação abre recolhida, não muda a escolha e não perde o texto.
            var toggle=Descendants(dialog).OfType<Button>().Single(b=>b.AccessibleName=="Identificação da máquina (opcional)");
            var fields=Descendants(dialog).OfType<TextBox>().ToArray();
            Check(fields.Length==3&&fields.All(f=>!f.Visible&&f.Text==""),"The identification must start closed and empty.");
            toggle.PerformClick();
            Check(fields.All(f=>f.Visible),"The identification must open.");
            fields[0].Text="Sintético";toggle.PerformClick();toggle.PerformClick();
            Check(fields[0].Visible&&fields[0].Text=="Sintético"&&confirm.Enabled,"Closing must keep the text.");
            dialog.Close();
        }
        using(var again=Window("DecorationDialog",plan)){
            again.Show(form);
            Check(Descendants(again).OfType<CheckBox>().All(c=>!c.Checked)&&Descendants(again).OfType<TextBox>().All(t=>t.Text==""),"No choice may be remembered.");
            again.Close();
        }
        Console.WriteLine("PASS decoration mapping: outputs, single side, conflicts, identification and no memory");
    }
}
