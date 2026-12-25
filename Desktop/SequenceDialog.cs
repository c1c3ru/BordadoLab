using BordadoLab.Core;

namespace BordadoLab.Desktop;

internal sealed class SequenceDialog : AppWindow
{
    internal static string Summary(SequenceReport report)
    {
        string order=report.Order switch{
            SequenceOrder.ConsistentWithLineProfile=>"Contagens compatíveis com o perfil de linha.",
            SequenceOrder.ConsistentWithDecorationProfile=>"Contagens compatíveis com o perfil de adornos.",
            SequenceOrder.ConsistentWithMixedProfile=>"Contagem inicial de Tatami compatível antes dos adornos.",
            _=>"Sequência incompatível com as contagens do plano; reveja antes de qualquer uso."
        };
        return $"{report.StitchRecords:N0} registros de costura · {report.StitchLengthMm:F1} mm de deslocamento de costura.\n"+
            $"{report.ConventionalJumpRecords:N0} saltos convencionais em {report.Links.Count:N0} grupos · {report.TotalJumpLengthMm:F1} mm. "+
            $"{report.PotentialLinks:N0} ligações após pontos exigem avaliação do fio.\n"+
            $"{report.ModeJumpRecords:N0} registros de salto especial (não aplicações físicas) · {report.ModeToggles:N0} alternâncias · {report.ColorChanges:N0} registros de mudança de cor. "+
            (report.FirstSpecialRecord>0?$"Primeiro registro especial: {report.FirstSpecialRecord:N0}. ":"")+order+"\n"+
            "O arquivo não comprova corte, arremate, troca de agulha, alimentação ou mudança de linha. Em arte mista, o operador precisa conferir a intervenção necessária. Apenas inspeção; nenhum perfil homologado.";
    }

    internal SequenceDialog(SequenceReport report)
    {
        Text="Revisar ligações e sequência • DST experimental";
        StartPosition=FormStartPosition.CenterParent;
        ClientSize=new Size(900,530);MinimumSize=new Size(620,420);
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=1,RowCount=3};
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);
        root.Controls.Add(new Label{Text=Summary(report),AutoSize=true,MaximumSize=new Size(820,0)},0,0);
        var list=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,VirtualMode=true,
            VirtualListSize=report.Links.Count,AccessibleName="Grupos de salto convencional"};
        list.Columns.Add("Registros",110);list.Columns.Add("Tipo",170);list.Columns.Add("Saída (mm)",140);
        list.Columns.Add("Entrada (mm)",140);list.Columns.Add("Distância (mm)",130);
        static string Point(Pt p)=>$"X {p.X:F1} · Y {p.Y:F1}";
        list.RetrieveVirtualItem+=(_,e)=>{
            var link=report.Links[e.ItemIndex];
            e.Item=new ListViewItem(new[]{
                $"{link.FirstRecord}–{link.FirstRecord+link.RecordCount-1}",
                link.AfterStitch?(link.LengthMm>0?"Avaliar ligação de fio":"Sem deslocamento"):"Aproximação inicial",
                Point(link.From),Point(link.To),link.LengthMm.ToString("F2")
            });
        };
        root.Controls.Add(list,0,1);
        var close=new Button{Text="Voltar à conferência",DialogResult=DialogResult.OK,AutoSize=true};
        root.Controls.Add(close,0,2);AcceptButton=close;CancelButton=close;WrapText(root,root);
    }
}
