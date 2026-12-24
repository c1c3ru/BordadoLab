using BordadoLab.Core;

internal static class HoopReviewContractTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Bastidor: referência é obrigatória quando a área foi informada", KnownReference),
        ("Bastidor: área desconhecida permite registrar referência sem inventar medidas", UnknownReference),
        ("Bastidor: primeiro registro distingue salto intermediário de costura", FirstRecord),
        ("Bastidor: nome do arquivo identifica inspeção experimental", ExperimentalName)
    };

    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static void KnownReference(){
        foreach(var missing in new[]{"","  "})
        {
            try{HoopSetup.Parse(missing,"10","10","1","1");}
            catch(FormatException){continue;}
            throw new Exception("Área informada sem referência.");
        }
        var setup=HoopSetup.Parse(" Bastidor de QA ","10","10","1","1");
        Check(setup.Area is {MinX:-1m,MaxX:9m}&&setup.Reference=="Bastidor de QA","referência/área");
    }
    private static void UnknownReference(){
        var unknown=HoopSetup.Parse("","","","","");
        Check(unknown.Area==null&&unknown.Reference=="","não presume valores");
        var named=HoopSetup.Parse("Equipamento conhecido","","","","");
        Check(named.Area==null&&named.Reference=="Equipamento conhecido","referência sem área");
    }
    private static void FirstRecord(){
        var data=DstExport.Encode(new[]{new TatamiRun(new Pt[]{new(30,0),new(31,0)})});
        var path=HoopCheck.Read(data);
        Check(path.FirstRecord is { Kind:DstEventKind.Jump, X:100, Y:0 },"primeiro salto");
        Check(path.FirstStitch is { Kind:DstEventKind.Stitch, X:300, Y:0 },"primeiro ponto");
    }
    private static void ExperimentalName(){
        Check(HoopCheck.HasExperimentalName("arte-experimental.dst"),"nome explícito");
        Check(HoopCheck.HasExperimentalName("arte-EXPERIMENTAL.DST"),"maiúsculas");
        Check(!HoopCheck.HasExperimentalName("arte.dst")&&!HoopCheck.HasExperimentalName("arte-experimental.dst.bak"),"identificação ausente");
    }
}
