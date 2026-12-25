using System.Globalization;

namespace BordadoLab.Core;
public static class SimulationCsv
{
    public static void Write(TextWriter writer,IReadOnlyList<TatamiRun>? runs,SequinPlan? sequins){
        if((runs==null)==(sequins==null))throw new ArgumentException("Selecione exatamente um plano.");
        WriteMaterials(writer,runs,sequins,null);
    }

    internal static void WriteMaterials(TextWriter writer,IReadOnlyList<TatamiRun>? runs,SequinPlan? sequins,SequinPlan? beads,CancellationToken cancellationToken=default){
        cancellationToken.ThrowIfCancellationRequested();
        writer.WriteLine("tipo_simulacao,trajeto,indice,x_mm,y_mm,diametro_mm");
        if(runs!=null){
            for(int r=0;r<runs.Count;r++)
                for(int i=0;i<runs[r].Points.Count;i++){
                    cancellationToken.ThrowIfCancellationRequested();
                    var p=runs[r].Points[i];
                    writer.WriteLine(FormattableString.Invariant($"tatami,{r+1},{i+1},{p.X:F5},{p.Y:F5},"));
                }
        }
        int index=runs?.Count??0;
        void WriteDiscs(string type,SequinPlan? discs){
            if(discs==null)return;
            foreach(var p in discs.Centers){
                cancellationToken.ThrowIfCancellationRequested();
                index++;
                writer.WriteLine(FormattableString.Invariant($"{type},{index},1,{p.X:F5},{p.Y:F5},{discs.Diameter:F5}"));
            }
        }
        WriteDiscs("lantejoula",sequins);
        WriteDiscs("micanga",beads);
        cancellationToken.ThrowIfCancellationRequested();
    }
}
