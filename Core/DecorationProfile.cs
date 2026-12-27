namespace BordadoLab.Core;

/// <summary>Correspondência de escopo não é homologação nem autorização de máquina.</summary>
public enum DecorationEvidenceState { NotRecorded, Incomplete, DifferentScope, MatchingScope }
public sealed record DecorationMaterialProfile(double Diameter,DecorationSetting Setting);
public sealed record DecorationEvidence(DecorationProfile TestedProfile,string Reference);

/// <summary>Escopo declarado para cada trabalho, sem valores físicos presumidos.</summary>
public sealed record DecorationProfile(string Equipment,string Firmware,string Dispenser,
    bool IncludesThread,string FixationGeometry,DecorationMaterialProfile? Sequins,DecorationMaterialProfile? Beads)
{
    public static DecorationProfile FromPlan(MaterialPlan plan,string equipment,string firmware,string dispenser,
        DecorationSetting? sequins,DecorationSetting? beads)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if(!plan.CanExportDecorations)
            throw new ArgumentException("Simule os adornos com reserva para fixação DST.");
        static DecorationMaterialProfile? Material(SequinPlan? pieces,DecorationSetting? setting)
        {
            if((pieces==null)!=(setting==null))throw new ArgumentException("Informe exatamente os materiais do plano.");
            if(pieces==null)return null;
            if(setting!.Code is <1 or >15||!Enum.IsDefined(setting.Side))
                throw new ArgumentException("Código ou lado de fixação inválido.");
            return new(pieces.Diameter,setting);
        }
        var s=Material(plan.Sequins,sequins);var b=Material(plan.Beads,beads);
        if(s!=null&&b!=null&&s.Setting.Code==b.Setting.Code)
            throw new ArgumentException("Escolha códigos diferentes para os dois materiais.");
        return new(equipment.Trim(),firmware.Trim(),dispenser.Trim(),plan.Runs!=null,
            plan.IsChained?"chained-hole-v1":"circular-symmetric-reserve-v1",s,b);
    }

    public static string Letters(int code)
    {
        if(code is <0 or >15)throw new ArgumentOutOfRangeException(nameof(code));
        return string.Join("+","ABCD".Where((_,i)=>(code&(1<<i))!=0));
    }

    public string SharedLetters=>Letters((Sequins?.Setting.Code??0)&(Beads?.Setting.Code??0));

    public bool HasIdentification=>!string.IsNullOrWhiteSpace(Equipment)&&
        !string.IsNullOrWhiteSpace(Firmware)&&!string.IsNullOrWhiteSpace(Dispenser);

    // Nenhum registro de evidência é criado pelo diálogo. Uma comparação
    // positiva apenas vincula o mesmo escopo a uma evidência externa.
    public DecorationEvidenceState Compare(DecorationEvidence? evidence)
    {
        if(evidence==null||string.IsNullOrWhiteSpace(evidence.Reference))
            return DecorationEvidenceState.NotRecorded;
        if(!HasIdentification||!evidence.TestedProfile.HasIdentification)
            return DecorationEvidenceState.Incomplete;
        return this==evidence.TestedProfile?DecorationEvidenceState.MatchingScope:DecorationEvidenceState.DifferentScope;
    }
}
