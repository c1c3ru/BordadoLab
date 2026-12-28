# Desenvolvimento governado do BordadoLab

Adaptação do [padrão comum v1.0.0](https://github.com/c1c3ru/radareditais/blob/main/GOVERNED-AGENT.md) para C# e .NET 10, com referência à [prática de integridade do UserFreezer](https://github.com/c1c3ru/userfreezer/blob/main/GOVERNED-AGENT.md).

## O que está ativo

O [workflow público](.github/workflows/ci.yml) executa a suíte sintética e o build Windows com permissão de leitura do conteúdo. O runner é um console .NET. As duas amostras reais ficam fora do repositório.

O [workflow de governança](.github/workflows/governed-agent.yml) valida os controles em repositórios Git temporários e executa `test-integrity` em PRs e pushes fora de `main`. Usa o script da base quando já existe. Na primeira implantação, usa o da contribuição e requer atenção extra na revisão. Os jobs não publicam releases e não configuram proteção de branch. A publicação fica em um [workflow manual separado](docs/RELEASE.md), disparado pelo mantenedor.

Os hooks locais são comandos explícitos. O clone por si só não os conecta a editores ou agentes. Use Git, Python 3.10+ e o SDK .NET 10. No Windows, use `python` no lugar de `python3` quando necessário.

## Comandos locais

Na raiz do clone, antes de editar um caminho, chame o primeiro comando. Depois do commit, atualize a referência e confira o histórico antes do push. Execute a última linha ao fim do trabalho.

```bash
python3 .agent/hooks/guard.py pre-edit Tests/Program.cs
git fetch origin main
python3 .agent/hooks/guard.py integrity origin/main HEAD
python3 .agent/hooks/guard.py verify
```

A pré-edição acima demonstra o bloqueio esperado (código 2). Se a alteração de contrato foi aprovada, informe o motivo específico em `GOVERNED_AGENT_OVERRIDE_REASON` apenas para essa chamada. A justificativa fica no diretório Git indicado por `git rev-parse --git-path governed-agent`, em `overrides.jsonl`. O resultado do comando `verify` vai para `verification.jsonl`. Não inclua segredos no motivo. No Bash, os comandos de pré-edição e fim do trabalho também estão disponíveis como `.agent/hooks/block-test-edit.sh CAMINHO` e `.agent/hooks/end-of-turn-tests.sh`.

A pré-edição protege arquivos já versionados em `Tests/`, `.agent/tests/`, os scripts `test.ps1` e `build-windows.ps1` e o exemplo `samples/example.plt`. Novos testes são permitidos. O CI considera edição, remoção, mudança de tipo e renomeação de arquivo protegido desde a base comum. O último commit da contribuição deve trazer um dos dois trailers abaixo. A escolha e o conteúdo do motivo exigem revisão humana. Uma ferramenta que não invoca o hook pode alterar o arquivo localmente. A conferência no servidor e a revisão do próprio workflow continuam necessárias.

## Desenvolvimento e revisão

1. **Especificação antes da implementação.** Registre na issue o comportamento esperado, exemplos, riscos e critérios observáveis de aceite. Atualize [SPEC.md](SPEC.md) quando o contrato mudar.
2. **Branch isolada.** Abra uma branch a partir da base atual. Preserve o escopo da issue e evite misturar refatoração com alteração de comportamento.
3. **Teste de regressão.** Demonstre a falha pelo motivo esperado, implemente a menor alteração necessária, execute toda a suíte aplicável e refatore com os testes passando. Se a mesma hipótese falhar três vezes, registre as evidências e reavalie a causa.
4. **Arquitetura.** Mantenha geometria, conversão de unidades e validação em Core. Use o contrato de importação vetorial apenas para entradas que de fato representam contornos. Um leitor de comandos de máquina precisa preservar os eventos e sua ordem. Deixe seleção de arquivos, apresentação e interação no Desktop.
5. **Revisão independente.** Informe a issue, o risco, os resultados antes e depois, os testes omitidos e como reverter. Para UI, inclua evidência visual sintética. Peça revisão de outra pessoa ou agente e registre os achados. Aguarde o CI e a aprovação do mantenedor antes do merge. Não publique uma release sem autorização. O merge, feito pelo mantenedor, de um PR com versão nova vale como autorização e publica sozinho depois do CI ([RELEASE.md](docs/RELEASE.md)); informe no PR qual versão será publicada.

## Integridade de testes

Antes de editar, mover ou excluir um teste existente, registre a justificativa na issue ou no PR e obtenha aprovação para a mudança do contrato. Preserve as asserções anteriores sempre que possível. Nunca diminua a cobertura para encobrir uma regressão. Trate mudanças no runner, filtros, scripts e workflows com o mesmo cuidado.

Revise o conjunto completo de alterações da branch, inclusive remoções e renomeações.

```bash
git fetch origin main
git diff --name-status --find-renames origin/main...HEAD
git diff origin/main...HEAD -- Tests test.ps1 build-windows.ps1 .github/workflows
git diff --check origin/main...HEAD
```

Ao alterar testes existentes, registre no último commit uma justificativa específica de pelo menos dez caracteres em um trailer Git. Use `Test-Change` em mudanças mistas e `Test-Only` quando só os testes mudarem. Separe o bloco final de trailers do corpo por uma linha vazia. Confira o resultado com `git log -1 --format=%B | git interpret-trailers --parse`. O trailer registra a decisão para revisão e não concede aprovação.

## Verificação ao fim do trabalho

O comando `verify` executa os testes de governança, os passos abaixo e a suíte privada quando ambas as amostras estão presentes. O limite é de 900 segundos por processo. Em clone público, o estado `public-only` indica que a regressão privada continua pendente.

```powershell
dotnet run --project Tests -c Release -- --synthetic-only
dotnet build Desktop -c Release
```

Quando as duas amostras autorizadas estiverem disponíveis, execute também `dotnet run --project Tests -c Release`. Se faltarem, registre a regressão privada como pendente. Uma suíte vazia, erro de compilação, timeout ou ausência do SDK não comprovam aprovação. Não marque etapas com falha como concluídas.

## Segurança e dados de clientes

- Valide extensão, unidades, quantidades, números finitos e limites de processamento antes de gerar uma simulação. Recuse comandos não suportados com mensagem acionável. Preserve o original.
- Teste arquivos truncados, formatos incompatíveis, parâmetros inválidos, contornos abertos e excesso de complexidade com entradas sintéticas. Verifique se a interface limpa o resultado anterior após falha.
- Revise `git diff --cached --name-status`, logs, anexos e artefatos. Remova desenhos privados e dados pessoais do conjunto a publicar. Não inclua segredos em código, scripts ou saídas de CI.
- Mantenha permissões mínimas no CI e revise alterações de dependências. Não conecte testes automatizados à máquina de produção.

## QA da interface Windows

Execute com o [exemplo sintético](samples/example.plt) e registre versão do Windows, escala de exibição, commit, resultado e pendências. Estes são critérios de aceite manual, sem certificação automática pelo build.

| Cenário | Resultado esperado |
| --- | --- |
| Abrir exemplo | Dois anéis fechados, dimensão externa 60 × 40 mm e abertura central de 30 × 20 mm. |
| Alternar Tatami e lantejoulas | Só os campos relevantes ficam habilitados. A troca de modo ou medida invalida a simulação anterior e o salvamento até novo cálculo. |
| Conferir a geometria | O centro permanece vazio nos dois modos. A visualização mantém proporção e mostra medidas em mm. |
| Abrir caminho incompleto | Tracejado e extremidades distinguem o caminho aberto sem depender da cor. Ele não entra no preenchimento. |
| Abrir arquivo inválido após um válido | A mensagem explica a recusa. Nenhum resultado anterior pode ser exportado como se pertencesse ao arquivo novo. |
| Navegar com teclado e redimensionar | Verifique ordem de Tab, foco visível, nomes acessíveis, contraste, textos longos e acesso aos controles em 100%, 125% e 150% de escala. Anote cortes ou sobreposições. |
| Exportar e reabrir CSV | Conferir separador, decimais, identificação de trajetos e diâmetro no modo lantejoula. Não interpretar cada posição como ponto físico. |

## Entrega e reversão

Registre o commit e o SDK usados no pacote. Compile em pasta limpa, confirme o conteúdo e teste o executável em Windows. Se uma regressão for encontrada, suspenda a distribuição, preserve as evidências, volte ao último pacote validado se disponível e proponha a reversão por PR. Qualquer validação física na DAHAO A15 depende de operador e de evidência específica para o formato e equipamento.
