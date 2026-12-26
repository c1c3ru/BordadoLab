# Histórico de versões

As versões seguem o [SemVer](https://semver.org/lang/pt-BR/): correção aumenta o PATCH, recurso novo aumenta o MINOR e quebra de compatibilidade aumenta o MAJOR. A seção da versão atual vira o texto da release.

## 0.2.0

Primeira versão distribuída como executável único para Windows x64. **Experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Importa contornos DXF e PLT e compara os dois formatos na mesma escala.
- Simula linha (Tatami), lantejoulas e miçangas, com diagnóstico de cobertura por região.
- Salva CSV de simulação e DST experimental de linha ou de adornos, relido e conferido após a gravação.
- Visualiza DST em modo somente leitura e confere a área útil do bastidor.
- Permite cancelar importações, cálculos e gravações demoradas.
- Mostra a versão no título da janela.
