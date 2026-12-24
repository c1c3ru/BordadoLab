using BordadoLab.Core;

internal static class ImportStructureTests
{
    private const string Header="0\nSECTION\n2\nHEADER\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n";
    private const string Entities="0\nSECTION\n2\nENTITIES\n0\nLINE\n10\n0\n20\n0\n11\n10\n21\n20\n0\nENDSEC\n";
    private const string Objects="0\nSECTION\n2\nOBJECTS\n0\nDICTIONARY\n0\nENDSEC\n";
    private const string Eof="0\nEOF\n";
    internal static (string Name, Action Run)[] Cases => new (string,Action)[] {
        ("DXF: aceita metadados posteriores completos", CompleteMetadata),
        ("DXF: comentários não alteram a geometria", Comments),
        ("DXF: recusa HEADER com estrutura inválida", MalformedHeader),
        ("DXF: recusa seção desconhecida e nome ausente", UnknownSection),
        ("DXF: recusa unidades fora do HEADER", MisplacedUnits),
        ("DXF: recusa HEADER duplicado", DuplicateHeader),
        ("DXF: recusa unidade repetida e conflitante", DuplicateUnits),
        ("DXF: recusa ENTITIES repetida", DuplicateEntities),
        ("DXF: recusa EOF ausente e dados após EOF", InvalidEof),
        ("DXF: recusa seção posterior truncada ou aninhada", MalformedSections),
        ("DXF: não ignora entidade incompatível após entidade válida", UnsupportedEntity),
        ("PLT: recusa PD após SP0", PenDeselected),
        ("PLT: SP1 retoma após reposicionamento relativo sem unir trajetos", PenReselect)
    };
    private static Drawing Dxf(string source)=>new DxfImporter().Read(new StringReader(source));
    private static Drawing Plt(string source)=>new PltImporter().Read(new StringReader(source));
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static void Reject(Action action)
    {
        try { action(); } catch(FormatException) { return; }
        throw new Exception("arquivo inválido aceito");
    }
    private static void CompleteMetadata()
    {
        var drawing=Dxf(Header+Entities+Objects+Eof);
        var line=drawing.Contours.Single();
        Check(line.Points.SequenceEqual(new Pt[]{new(0,0),new(10,20)}),"geometria alterada");
    }
    private static void Comments()
    {
        const string comment="999\ncomentário\n";
        string source=comment+Header.Replace("70\n4\n",comment+"70\n4\n")+Entities+Objects+Eof;
        Check(Dxf(source).Contours.Single().Points.SequenceEqual(Dxf(Header+Entities+Eof).Contours.Single().Points),"comentário alterou a arte");
        Reject(()=>Dxf(source+comment));
    }
    private static void MalformedHeader()
    {
        Reject(()=>Dxf(Header.Replace("0\nENDSEC\n","0\nLINE\n0\nENDSEC\n")+Entities+Eof));
        Reject(()=>Dxf(Header.Replace("9\n$INSUNITS\n","70\n1\n9\n$INSUNITS\n")+Entities+Eof));
    }
    private static void UnknownSection()
    {
        Reject(()=>Dxf(Header+Entities+Objects.Replace("OBJECTS","UNKNOWN")+Eof));
        Reject(()=>Dxf(Header+Entities+"0\nSECTION\n0\nENDSEC\n"+Eof));
    }
    private static void MisplacedUnits()=>Reject(()=>Dxf(
        "0\nSECTION\n2\nOBJECTS\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n"+Entities+Eof));
    private static void DuplicateHeader()=>Reject(()=>Dxf(Header+Header+Entities+Eof));
    private static void DuplicateUnits()
    {
        foreach(var unit in new[]{"4","1"}){
            string duplicate=Header.Replace("0\nENDSEC\n","9\n$INSUNITS\n70\n"+unit+"\n0\nENDSEC\n");
            Reject(()=>Dxf(duplicate+Entities+Eof));
        }
        Reject(()=>Dxf(Header+Entities+Objects.Replace("0\nDICTIONARY\n","9\n$INSUNITS\n70\n1\n")+Eof));
    }
    private static void DuplicateEntities()=>Reject(()=>Dxf(Header+Entities+Entities+Eof));
    private static void InvalidEof()
    {
        Reject(()=>Dxf(Header+Entities));
        Reject(()=>Dxf(Header+Entities+Eof+Eof));
        Reject(()=>Dxf(Header+Entities+Eof+"0\nLINE\n"));
    }
    private static void MalformedSections()
    {
        Reject(()=>Dxf(Header+Entities+Objects.Replace("0\nENDSEC\n","")+Eof));
        Reject(()=>Dxf(Header+Entities+"0\nSECTION\n2\nOBJECTS\n"+Objects+"0\nENDSEC\n"+Eof));
        Reject(()=>Dxf(Header+Entities+"0\nENDSEC\n"+Eof));
    }
    private static void UnsupportedEntity()=>Reject(()=>Dxf(Header+Entities.Replace("0\nENDSEC\n","0\nINSERT\n2\nBLOCO\n0\nENDSEC\n")+Eof));
    private static void PenDeselected()
    {
        Reject(()=>Plt("IN;SP1;PU0,0;PD40,0;SP0;PD80,0;"));
        Reject(()=>Plt("IN;SP1;PU0,0;PD40,0;SP0;PD;PA80,0;"));
    }
    private static void PenReselect()
    {
        var contours=Plt("IN;SP1;PU0,0;PD40,0;SP0;PR80,0;SP1;PD40,0;PU;").Contours;
        Check(contours.Count==2,"trajetos unidos ou descartados");
        Check(contours[0].Points.SequenceEqual(new Pt[]{new(0,0),new(1,0)})&&
              contours[1].Points.SequenceEqual(new Pt[]{new(3,0),new(4,0)}),"posição relativa incorreta");
    }
}
