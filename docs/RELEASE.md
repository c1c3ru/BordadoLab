# Versões e releases

## Preparar uma versão

1. Escolha o número pelo SemVer: correção `0.2.1`, recurso novo `0.3.0`, quebra de compatibilidade `1.0.0`.
2. Em um PR, altere `<Version>` em `Directory.Build.props` e crie a seção `## <versão>` no topo do `CHANGELOG.md`. O texto dessa seção vira a descrição da release.
3. Aguarde o CI. O job `release-exe` gera o executável e testa a abertura no Windows, sem publicar.

## Publicar

**O merge na `main` de um PR com versão nova publica sozinho.** Por isso, o merge vale como autorização de publicação, e o PR deve avisar qual versão vai sair.

1. O merge executa o CI da `main`. Se ele falhar, nada é publicado.
2. Com o CI aprovado, o workflow **Publicar release do executável Windows** confere se a versão já tem tag. Se tiver, termina sem publicar. Assim, mudanças só de documentação não geram versão.
3. Se a versão for nova, o workflow repete os testes, cria a tag `v<versão>` no commit aprovado e publica como pré-lançamento:

| Arquivo | Conteúdo |
| --- | --- |
| `BordadoLab-<versão>-win-x64.exe` | Aplicativo autocontido em um único arquivo |
| `LICENCAS.txt` | Licenças do BordadoLab, do .NET e de terceiros |
| `SHA256SUMS.txt` | Somas dos dois arquivos acima |

A release é experimental e não substitui a homologação da #25 nem o [candidato de QA](BL019_CANDIDATO_QA.md).

## Atualização de quem já usa

A partir da 0.4.0, o programa consulta estas releases ao abrir e oferece a de maior número. O merge sem aumentar a versão não chega a quem usa: o aviso só aparece quando uma versão nova é publicada. Não mude o nome do executável, porque o programa procura exatamente `BordadoLab-<versão>-win-x64.exe`.

## Se algo falhar

- **Falha passageira antes da publicação:** nada é publicado. Em **Actions**, use **Re-run failed jobs** na execução que falhou ou abra **Publicar release do executável Windows → Run workflow** na branch `main`.
- **Falha no código:** corrija em outro PR, com a mesma versão. O merge publica a correção.
- **Nada foi publicado depois do merge:** veja se `<Version>` mudou no PR. A execução informa quando a versão já existia.
- **Tag já existe no disparo manual:** aumente a versão. Não mova nem recrie tags publicadas.
- **Defeito em versão publicada:** avise na descrição da release e publique uma correção com PATCH maior. Quem usa pode voltar ao executável anterior.

## Gerar no computador

Requer Git, Python 3.10+ e o SDK .NET 10. A pasta de saída não pode existir.

```powershell
python tools/release_package.py C:\BordadoLab\release-local
```
