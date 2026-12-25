# BL-019 · Candidato de QA para Windows x64

O candidato é um ZIP experimental, gerado de um commit identificado. Não é uma release e não aprova uso na DAHAO A15.

## Situação dos pacotes

| Pacote | Commit | Situação |
| --- | --- | --- |
| QA de 24/12/2026, SHA-256 `7c48e23e…c31d` | `c2e7ad2` | **Substituído.** Só cobre DST de linha, em .NET 8. Seus resultados não valem para adornos nem para as versões seguintes. |
| Candidato da BL-019 | a registrar na #6 | Gerar pelo roteiro abaixo. Para a aprovação final, gerar de novo quando os demais bloqueios da #25 estiverem na `main` e repetir toda a bateria. |

## Gerar

Em uma cópia do repositório com Git, Python 3.10+ e o SDK .NET 10:

```powershell
git fetch origin main
python tools/qa_package.py C:\QA\candidato-novo --commit origin/main
```

A pasta indicada não pode existir. Alterações locais fora do commit não entram. O comando compila, confere o conteúdo, executa a suíte sintética com a `Core.dll` do pacote e grava o ZIP e o arquivo `.sha256`. Repetir o comando com o mesmo commit, SDK e sistema deve dar a mesma soma SHA-256.

O script `build-windows.ps1` continua servindo à compilação local, mas reaproveita a pasta `publish` e exige as amostras privadas. Não o use para candidatos.

## Obter um candidato pelo GitHub (sob demanda)

Depois de integrar o workflow na main, abra **Actions → Candidato experimental
de QA Windows → Run workflow**, mantendo a branch main. Um disparo em outra
branch não gera nem anexa candidato. Não há disparos automáticos por push/PR.

Aguarde a conclusão com sucesso, confirme o SHA completo do commit na execução
e baixe o artefato `BordadoLab-QA-experimental-<SHA>-<tentativa>`, que expira
em 14 dias. O download contém o ZIP interno e o arquivo `.sha256`. Não confunda
a soma da embalagem externa do GitHub com a do ZIP interno. O workflow
confere as regressões sintéticas, leitura DST independente, UI Windows, medição
sintética de prévia, pacote extraído, execução de startup, SHA-256 e manifesto antes de disponibilizar
o arquivo. Somente os dois arquivos verificados entram no artefato.

Confira o SHA-256 do ZIP interno (substitua pelo caminho real):

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath "C:\QA\arquivo.zip"
```

Compare com o valor
mostrado na execução **Build and verify QA candidate** e encaminhe esse valor
por canal separado ao operador. Registre o commit, ID da execução, nome e soma
do ZIP na #6 antes da bateria abaixo. Não marque a homologação física como
concluída. O artefato é experimental: não é release, instalador oficial nem
autorização de uso em máquina. Preserve a versão anterior em pasta separada.

## Conteúdo

| Item | Conferência |
| --- | --- |
| `app/` | Seis arquivos próprios e o runtime .NET, idêntico ao pacote oficial usado na compilação |
| `app/samples/example.plt` | Igual ao do commit |
| `licenses/` | BordadoLab, .NET e avisos de terceiros |
| `LEIA-ME.txt` | Instruções para o operador |
| `MANIFESTO.json` | Commit, SDK, runtimes, resultado dos testes e SHA-256 de cada arquivo |
| `verify_package.ps1` | Procura arquivos alterados, ausentes ou a mais após a extração |
| `verify_windows.ps1` | Abre e fecha o aplicativo com o runtime do pacote |

Desenhos de clientes, relatórios, PDB e arquivos de máquina fazem a geração falhar.

## Bateria no Windows

Use Windows x64 limpo, sem SDK e desconectado da rede. Envie o SHA-256 do ZIP por um canal diferente do usado para o arquivo. Copie a tabela para a #6 e preencha sem anexar material privado.

| Verificação | Resultado |
| --- | --- |
| Commit e SHA-256 do ZIP | |
| Edição e compilação do Windows, escala de exibição | |
| Sem SDK (`dotnet` não encontrado) e sem rede | |
| `verify_package.ps1` | |
| `verify_windows.ps1` | |
| Exemplo: dois anéis, 60 × 40 mm, centro vazio | |
| Linha: gerar, salvar DST experimental e inspecionar | |
| Adornos: lantejoulas e miçangas com reserva, salvar e inspecionar | |
| Retorno ao pacote anterior | |
| Falhas observadas | |

O CI repete a geração, a extração e os dois verificadores em um Windows Server com SDK instalado. Isso não substitui a linha de Windows limpo e offline.

## Voltar ao pacote anterior

O aplicativo não instala nada. Feche-o, guarde o registro da falha e abra o pacote anterior na pasta dele. Mantenha cada candidato em pasta própria e nunca extraia um sobre o outro. Se o anterior for o `c2e7ad2`, os adornos ficam fora do teste.
