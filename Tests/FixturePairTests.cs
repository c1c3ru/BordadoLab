internal static class FixturePairTests
{
    internal static (string Name, Action Run)[] Cases => new (string,Action)[] {
        ("Fixtures: diretório limpo gera os dois arquivos", Clean),
        ("Fixtures: primeiro existente preservado", FirstExists),
        ("Fixtures: segundo existente preservado", SecondExists),
        ("Fixtures: ambos existentes preservados", BothExist),
        ("Fixtures: reexecução preserva os dois bytes originais", Rerun),
        ("Fixtures: falha no segundo destino não deixa primeiro parcial", SecondDirectory)
    };

    private static readonly byte[] Original={0x10,0x20,0x30};
    private static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    private static void Temporary(Action<string,string> test)
    {
        string directory=Directory.CreateTempSubdirectory("bordadolab-fixtures-").FullName;
        try {
            string first=Path.Combine(directory,"fixture.dst");
            test(first,first+".adornos.dst");
        } finally { Directory.Delete(directory,true); }
    }
    private static void Reject(Action action)
    {
        try { action(); }
        catch(IOException) { return; }
        catch(UnauthorizedAccessException) { return; }
        throw new Exception("destino existente ou inválido foi aceito");
    }
    private static void OriginalAt(string path)=>
        Check(File.ReadAllBytes(path).SequenceEqual(Original),"conteúdo original alterado");
    private static void Clean()=>Temporary((first,second)=>{
        FixturePair.Write(first);
        Check(File.Exists(first)&&File.Exists(second),"par incompleto");
        Check(File.ReadAllBytes(first).SequenceEqual(DstExportTests.Fixture())&&File.ReadAllBytes(second).SequenceEqual(DecorationTests.Fixture()),"fixture incorreta");
    });
    private static void FirstExists()=>Temporary((first,second)=>{
        File.WriteAllBytes(first,Original);
        Reject(()=>FixturePair.Write(first));
        OriginalAt(first);
        Check(!File.Exists(second),"criou segundo arquivo apesar do conflito");
    });
    private static void SecondExists()=>Temporary((first,second)=>{
        File.WriteAllBytes(second,Original);
        Reject(()=>FixturePair.Write(first));
        OriginalAt(second);
        Check(!File.Exists(first),"deixou primeiro arquivo após falha");
    });
    private static void BothExist()=>Temporary((first,second)=>{
        File.WriteAllBytes(first,Original);File.WriteAllBytes(second,Original);
        Reject(()=>FixturePair.Write(first));
        OriginalAt(first);OriginalAt(second);
    });
    private static void Rerun()=>Temporary((first,second)=>{
        FixturePair.Write(first);
        // Simular arquivos de evidência já revisados, diferentes do novo conteúdo.
        File.AppendAllText(first,"evidência");
        byte[] a=File.ReadAllBytes(first),b=File.ReadAllBytes(second);
        Reject(()=>FixturePair.Write(first));
        Check(a.SequenceEqual(File.ReadAllBytes(first))&&b.SequenceEqual(File.ReadAllBytes(second)),"reexecução alterou evidência");
    });
    private static void SecondDirectory()=>Temporary((first,second)=>{
        Directory.CreateDirectory(second);
        string keep=Path.Combine(second,"preservar.txt");File.WriteAllBytes(keep,Original);
        Reject(()=>FixturePair.Write(first));
        OriginalAt(keep);
        Check(!File.Exists(first),"primeiro destino parcial após falha no segundo");
    });
}
