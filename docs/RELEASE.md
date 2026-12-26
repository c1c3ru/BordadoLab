# Versões e releases

## Preparar uma versão

1. Escolha o número pelo SemVer: correção `0.2.1`, recurso novo `0.3.0`, quebra de compatibilidade `1.0.0`.
2. Em um PR, altere `<Version>` em `Directory.Build.props` e crie a seção `## <versão>` no topo do `CHANGELOG.md`. O texto dessa seção vira a descrição da release.
3. Aguarde o CI. O job `release-exe` gera o executável e testa a abertura no Windows, sem publicar.

## Publicar

Depois do merge, o mantenedor abre **Actions → Publicar release do executável Windows → Run workflow** na branch `main`. O workflow repete os testes, cria a tag `v<versão>` e publica como pré-lançamento:

| Arquivo | Conteúdo |
| --- | --- |
| `BordadoLab-<versão>-win-x64.exe` | Aplicativo autocontido em um único arquivo |
| `LICENCAS.txt` | Licenças do BordadoLab, do .NET e de terceiros |
| `SHA256SUMS.txt` | Somas dos dois arquivos acima |

A release é experimental e não substitui a homologação da #25 nem o [candidato de QA](BL019_CANDIDATO_QA.md).

## Atualização de quem já usa

A partir da 0.4.0, o programa consulta estas releases ao abrir e oferece a de maior número. Integrar na `main` não basta: o aviso só aparece depois de aumentar a versão e publicar. Não mude o nome do executável, porque o programa procura exatamente `BordadoLab-<versão>-win-x64.exe`.

## Se algo falhar

- **Antes da publicação:** nada é publicado. Corrija e execute o workflow de novo.
- **Tag já existe:** aumente a versão. Não mova nem recrie tags publicadas.
- **Defeito em versão publicada:** avise na descrição da release e publique uma correção com PATCH maior. Quem usa pode voltar ao executável anterior.

## Gerar no computador

Requer Git, Python 3.10+ e o SDK .NET 10. A pasta de saída não pode existir.

```powershell
python tools/release_package.py C:\BordadoLab\release-local
```
