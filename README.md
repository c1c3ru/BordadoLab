# BordadoLab

[![Testes e compilação no Windows](https://github.com/c1c3ru/BordadoLab/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/c1c3ru/BordadoLab/actions/workflows/ci.yml)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-blue)](LICENSE)

O **BordadoLab** é um aplicativo experimental para Windows que transforma contornos DXF e PLT em uma prévia de bordado. Você pode comparar o preenchimento Tatami com uma distribuição de lantejoulas, ajustar medidas em milímetros e inspecionar as posições em CSV.

> [!IMPORTANT]
> A versão 0.2 em desenvolvimento exporta CSV para análise e DST convencional experimental apenas para Tatami (linha). Não carregue arquivos gerados na máquina antes de validação controlada. Não exporta comandos de lantejoula nem DHE. Compatibilidade com a Sun Special DAHAO A15 permanece não validada.

[Especificação](SPEC.md) · [Roadmap](ROADMAP.md) · [Issues](https://github.com/c1c3ru/BordadoLab/issues) · [Guia de contribuição e QA](GOVERNED-AGENT.md)

## Executar a partir do código

Use Windows 10 ou 11 x64, Git, PowerShell e o SDK .NET 8 com suporte a aplicativos desktop. Na primeira execução, o SDK pode precisar baixar componentes de compilação. Os comandos abaixo funcionam com os arquivos públicos do repositório.

```powershell
git clone https://github.com/c1c3ru/BordadoLab.git
cd BordadoLab
dotnet --version
dotnet run --project Tests -c Release -- --synthetic-only
dotnet build Desktop -c Release
dotnet run --project Desktop -c Release
```

O núcleo e os testes também podem ser executados no Linux. A interface usa Windows Forms e exige Windows para a execução interativa.

## Conferir a primeira simulação

1. Clique em **Abrir exemplo**. O [PLT sintético](samples/example.plt) forma uma moldura de 60 × 40 mm com abertura central de 30 × 20 mm. Confira se o painel indica dois contornos fechados e nenhum aberto.
2. Selecione **Tatami** e clique em **Gerar simulação**. Com distância de 0,4 mm entre linhas e comprimento máximo de 3 mm, a abertura central deve continuar vazia.
3. Mude para **Lantejoulas**. Use 3 mm de diâmetro e 0,4 mm de folga para reproduzir a configuração inicial. Gere a simulação novamente e confira as bordas.
4. Clique em **Salvar CSV de simulação…**. Cada trajeto Tatami tem um identificador próprio. Não conecte o fim de um trajeto ao início do próximo ao analisar o CSV.
5. No modo Tatami com simulação válida, **Salvar DST experimental (linha)…** permite gravar um novo arquivo para inspeção em leitor independente. Não substitui um arquivo existente. Desabilitado no modo lantejoulas. Não usar na máquina sem validação controlada.

Para usar um desenho próprio, clique em **Abrir DXF / PLT…** e confira as dimensões antes de preencher. Contornos fechados aparecem em azul. O tracejado vermelho com extremidades marcadas indica caminhos abertos, excluídos do cálculo. Corrija as junções no editor vetorial e exporte novamente se a área deveria estar fechada.

## Formatos e limites

| Formato | O que o aplicativo interpreta | O que conferir |
| --- | --- | --- |
| DXF | ASCII 2D em mm, com `$INSUNITS=4`. Suporta `LINE`, `CIRCLE`, `SPLINE` por pontos de controle e `LWPOLYLINE` reta. | Converta blocos, hachuras e arcos em geometria compatível. Polilinhas com largura ou segmentos curvos não são aceitas. |
| PLT | Subconjunto HP-GL ASCII a 40 unidades/mm, com coordenadas absolutas ou relativas. | Use a caneta 1 e mantenha a escala original. Arcos e transformações de escala são recusados. |
| CSV | Saída com tipo, trajeto, índice, X, Y e diâmetro quando aplicável. | Importar com vírgula como separador e ponto decimal. Coordenadas em mm. |
| DST convencional | Exportação experimental de Tatami, com saltos entre trajetos. | 0,1 mm; sem lantejoulas, corte de linha, compensação, DHE ou garantia física. |

O preenchimento usa a regra par-ímpar. Um anel dentro de outro produz uma abertura. Objetos sobrepostos podem deixar vazios inesperados. Curvas são aproximadas por segmentos. O Tatami é horizontal e não planeja arremates, cortes, compensação de tração ou sequência industrial. A simulação de lantejoulas calcula centros em malha hexagonal e respeita a borda da região aproximada.

## Desenvolvimento e QA

| Área | Responsabilidade |
| --- | --- |
| [Core](Core) | Contratos, importadores, geometria, preenchimentos e CSV, independentes do WinForms. |
| [Desktop](Desktop) | Abertura de arquivos, parâmetros, prévia e mensagens de estado. |
| [Tests](Tests) | Programa executável de testes com código de saída diferente de zero em caso de falha. |
| [samples](samples) | Exemplo público e orientação para regressões locais com arquivos privados. |

A suíte usa `dotnet run --project Tests`. Um resultado de `dotnet test` isolado não comprova a execução desses casos. A opção `--synthetic-only` exclui as duas regressões privadas. Para a suíte completa, coloque as amostras autorizadas indicadas em [samples/README.md](samples/README.md) na pasta local e execute o comando abaixo.

```powershell
dotnet run --project Tests -c Release
```

Os scripts `test.ps1` e `build-windows.ps1` também exigem as duas amostras. Registre no PR qual suíte foi executada, quais casos ficaram pendentes e o resultado da compilação.

## CI e entrega para Windows

O [workflow de CI](.github/workflows/ci.yml) executa os testes sintéticos e compila o Desktop em `windows-latest` nos eventos de push e pull request. A execução do workflow pode ser consultada em [Actions](https://github.com/c1c3ru/BordadoLab/actions). O [workflow de governança](.github/workflows/governed-agent.yml) verifica a integridade dos testes em PRs e pushes fora de `main`. Consulte os [comandos locais](GOVERNED-AGENT.md#comandos-locais) para conferir as alterações antes de enviar. Não há publicação automática de releases nesse fluxo.

Para produzir uma pasta autocontida para Windows x64 após os testes, execute na raiz do projeto, usando uma pasta de saída nova ou vazia.

```powershell
dotnet publish Desktop -c Release -r win-x64 --self-contained true -o publish
```

Mantenha `BordadoLab.exe`, suas dependências e `samples/example.plt` juntos. Antes de distribuir, valide o pacote em Windows conforme o [roteiro de QA](GOVERNED-AGENT.md#qa-da-interface-windows), verifique os arquivos incluídos e obtenha aprovação do mantenedor.

## Segurança e contribuições

- Trate desenhos e CSVs como dados privados. Use um exemplo sintético ao abrir uma issue. O `.gitignore` cobre as amostras dentro de `samples/`, sem impedir inclusões forçadas ou cópias em outras pastas.
- Evite compartilhar credenciais, caminhos pessoais e capturas com desenhos de clientes. Relate problemas sensíveis em canal privado ao mantenedor.
- Antes de alterar código, leia [AGENTS.md](AGENTS.md) e o [padrão de governança](GOVERNED-AGENT.md). Trabalhe em branch isolada, vincule a issue, acrescente testes e solicite revisão independente.

## Licença

O código é distribuído sob a [licença MIT](LICENSE). A autorização para usar ou compartilhar desenhos de terceiros deve ser verificada separadamente.
