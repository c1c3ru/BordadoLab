# BordadoLab

Siga [GOVERNED-AGENT.md](GOVERNED-AGENT.md) e [SPEC.md](SPEC.md) antes de modificar o projeto.

- Registre objetivo e aceite na issue. Trabalhe em branch isolada, com teste de regressão antes da correção.
- Preserve testes existentes. Justifique mudanças necessárias no histórico e solicite revisão independente.
- Ao final, execute `dotnet run --project Tests -c Release -- --synthetic-only` e `dotnet build Desktop -c Release`. Execute ainda `dotnet run --project Tests -c Release` com as duas amostras privadas locais. Registre o que não foi verificado.
- Use desenhos sintéticos em PRs, CI e capturas. Nunca publique amostras privadas.
- Documente riscos, efeitos na UI e evidências de QA. Não declare compatibilidade com máquinas sem validação física.
- Aguarde aprovação do mantenedor para merge ou release.
