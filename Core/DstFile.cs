namespace BordadoLab.Core;

/// <summary>Gravação do DST experimental. O destino só recebe um arquivo já conferido com o plano.</summary>
public static class DstFile
{
    /// <param name="write">Grava o conteúdo no arquivo temporário, que depois é relido do disco.</param>
    public static void SaveNew(string path, Action<Stream> write, MaterialPlan plan,
        DecorationSetting? sequins = null, DecorationSetting? beads = null,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string destination = Path.GetFullPath(path);
        if (!HoopCheck.HasExperimentalName(destination) || File.Exists(destination))
            throw new IOException("Escolha um novo nome terminado em -experimental.dst; arquivos existentes são preservados.");
        string temporary = Path.Combine(Path.GetDirectoryName(destination)!,
            ".bordadolab-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool created = false;
        try
        {
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                cancellationToken.ThrowIfCancellationRequested();
                write(output);
                cancellationToken.ThrowIfCancellationRequested();
                output.Flush(true);
            }
            cancellationToken.ThrowIfCancellationRequested();
            using (var input = new FileStream(temporary, FileMode.Open, FileAccess.Read, FileShare.Read))
                DstVerifier.Check(input, plan, sequins, beads,cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination, overwrite: false);
            created = false;
        }
        finally
        {
            // Uma falha na limpeza não deve esconder o motivo da recusa.
            if (created) try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
