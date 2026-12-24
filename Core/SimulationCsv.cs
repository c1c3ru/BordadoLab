using System.Globalization;

namespace BordadoLab.Core;
public static class SimulationCsv
{
    public static void Write(TextWriter writer,IReadOnlyList<TatamiRun>? runs,SequinPlan? sequins){
        if((runs==null)==(sequins==null))throw new ArgumentException("Selecione exatamente um plano.");
        writer.WriteLine("tipo_simulacao,trajeto,indice,x_mm,y_mm,diametro_mm");
        if(runs!=null){
            for(int r=0;r<runs.Count;r++)
                for(int i=0;i<runs[r].Points.Count;i++){
                    var p=runs[r].Points[i];
                    writer.WriteLine(FormattableString.Invariant($"tatami,{r+1},{i+1},{p.X:F5},{p.Y:F5},"));
                }
        }else if(sequins!=null){
            for(int i=0;i<sequins.Centers.Count;i++){
                var p=sequins.Centers[i];
                writer.WriteLine(FormattableString.Invariant($"lantejoula,{i+1},1,{p.X:F5},{p.Y:F5},{sequins.Diameter:F5}"));
            }
        }
    }
}
