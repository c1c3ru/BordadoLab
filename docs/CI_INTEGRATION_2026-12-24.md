# Incidente de integração — 24/12/2026

## Evidência
- PR #15: o commit 39e47cb ("Merge branch 'main' into feat/bl-004-dst-export") não continha trailer de justificação. Os jobs test-integrity 159759454504 (PR) e 159759430734 (push) falharam corretamente. Não se deve relaxar o guard nem reexecutar o mesmo SHA esperando resultado diferente.
- A main 311c9ad (merge do #17) mantinha os arquivos DstExportTests.cs e ComparisonTests.cs, mas não os registrava no runner. O head 481ba1d (#18) também mantinha DstReaderTests.cs sem registro e DstInspectionForm.cs sem entrada na UI. O build por si só não detecta esses casos. A seção BL-004 da SPEC também caiu durante integração.
- A correção restaura as três inscrições, o botão de inspeção DST com seu handler e estado ocupado, e a seção BL-004. Preserva as funções e asserções anteriores; não altera os mecanismos de integridade.
- Novos testes de contrato verificam as inscrições dos provedores de casos antes do filtro sintético e a ligação estática da entrada de inspeção. Não equivalem a teste interativo Windows nem certificação DAHAO.

## Processo antes do merge
1. Atualize a branch com a base e revise cada conflito comparando as duas versões. Preserve todas as suítes, controles da interface e documentação pertinente.
2. Ao modificar testes existentes, inclua justificativa específica em trailer Git no **último** commit, inclusive após atualizar com main. Valide localmente `git log -1 --format=%B | git interpret-trailers --parse` e `python3 .agent/hooks/guard.py integrity origin/main HEAD`. O guard não é autorização para merge.
3. Execute `python3 .agent/hooks/guard.py verify`; confira também a quantidade de casos e o conteúdo do relatório, não apenas o código de saída.
4. Aguarde todos os jobs do head atualizado, revisão independente e aprovação do mantenedor. Se algum job falhar, não faça merge. Não reescreva commits já integrados.

O CI histórico do #15 permanece corretamente vermelho. A correção é prospectiva, não falsifica aqueles resultados.

## Resultado local da correção
SDK .NET 8.0.414, Linux, compilação alvo Windows: 0 avisos e 0 erros.
RED: 2 casos de contrato falharam (6 ocorrências), incluindo 3 provedores ausentes e 5 pontos de ligação da UI. GREEN: 24/24 testes Python de governança; 40/40 testes sintéticos C#; 43/43 incluindo as regressões privadas. Nenhum dado privado foi versionado.
