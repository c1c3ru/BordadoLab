// Saídas de QA exclusivamente novas; não são arquivos de produção.
internal static class FixturePair
{
    internal static void Write(string path)
    {
        var line=DstExportTests.Fixture();
        var decorations=DecorationTests.Fixture();
        string extraPath=path+".adornos.dst";
        bool lineCreated=false,extraCreated=false,completed=false;
        try {
            using(var first=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                lineCreated=true;
                using(var second=new FileStream(extraPath,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                    extraCreated=true;
                    first.Write(line);
                    second.Write(decorations);
                }
            }
            completed=true;
        } finally {
            if(!completed) {
                // Não apague o destino cujo CreateNew falhou.
                // Mesmo se uma limpeza falhar, tente remover o outro arquivo criado.
                try { if(extraCreated)File.Delete(extraPath); }
                finally { if(lineCreated)File.Delete(path); }
            }
        }
    }
}
