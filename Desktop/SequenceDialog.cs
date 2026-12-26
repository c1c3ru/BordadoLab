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

    private static string[] Row(OperationStatus status,SequenceReport report)
    {
        var (name,quantity,note)=status.Operation switch{
            SequenceOperation.Stitch=>("Costura",$"{status.Count:N0} pontos",
                report.FirstStitch is { } first&&report.LastStitch is { } last?$"Entrada {Point(first)}; saída {Point(last)}":"—"),
            SequenceOperation.Jump=>("Salto entre trechos",$"{status.Count:N0} grupos","Veja cada ligação na lista abaixo"),
            SequenceOperation.Decoration=>("Aplicação de adornos",$"{status.Count:N0} grupos",
                status.NeedsOperator?"Conferir dosador, código e lado na máquina":"—"),
            SequenceOperation.Trim=>("Corte de fio",$"{status.Count:N0} locais",status.NeedsOperator?"Avaliar cada ligação após costura":"—"),
            SequenceOperation.TieOff=>("Arremate",$"{status.Count:N0} trechos",status.NeedsOperator?"Avaliar o início e o fim de cada trecho":"—"),
            _=>("Troca de linha ou agulha",$"{status.Count:N0} registros",status.NeedsOperator?
                report.Order==SequenceOrder.ConsistentWithMixedProfile?$"Conferir antes do registro {report.FirstSpecialRecord:N0}, entre Tatami e adornos":"Conferir a sequência antes de qualquer uso":"—")
        };
        return new[]{name,status.InFile?"Sim":"Não",quantity,status.IsApproved?"Sim":"Não",note};
    }
    private static string Point(Pt p)=>$"X {p.X:F1} · Y {p.Y:F1}";

    internal SequenceDialog(SequenceReport report)
    {
        Text="Revisar ligações e sequência • DST experimental";
        StartPosition=FormStartPosition.CenterParent;
        ClientSize=new Size(900,640);MinimumSize=new Size(620,600);
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=1,RowCount=4};
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);
        root.Controls.Add(new Label{Text=Summary(report),AutoSize=true,MaximumSize=new Size(820,0)},0,0);
        var operations=new ListView{Anchor=AnchorStyles.Left|AnchorStyles.Right,Height=175,View=View.Details,FullRowSelect=true,
            AccessibleName="Operações do arquivo"};
        operations.Columns.Add("Operação",175);operations.Columns.Add("No arquivo",85);operations.Columns.Add("Quantidade",120);
        operations.Columns.Add("Homologada",95);operations.Columns.Add("O que o operador confere",375);
        foreach(var status in report.Operations)operations.Items.Add(new ListViewItem(Row(status,report)));
        root.Controls.Add(operations,0,1);
        var list=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,VirtualMode=true,
            VirtualListSize=report.Links.Count,AccessibleName="Grupos de salto convencional"};
        list.Columns.Add("Registros",110);list.Columns.Add("Tipo",170);list.Columns.Add("Saída (mm)",140);
        list.Columns.Add("Entrada (mm)",140);list.Columns.Add("Distância (mm)",130);
        list.RetrieveVirtualItem+=(_,e)=>{
            var link=report.Links[e.ItemIndex];
            e.Item=new ListViewItem(new[]{
                $"{link.FirstRecord}–{link.FirstRecord+link.RecordCount-1}",
                link.AfterStitch?(link.LengthMm>0?"Avaliar ligação de fio":"Sem deslocamento"):"Aproximação inicial",
                Point(link.From),Point(link.To),link.LengthMm.ToString("F2")
            });
        };
        root.Controls.Add(list,0,2);
        var close=new Button{Text="Voltar à conferência",DialogResult=DialogResult.OK,AutoSize=true};
        root.Controls.Add(close,0,3);AcceptButton=close;CancelButton=close;WrapText(root,root);
    }
}
