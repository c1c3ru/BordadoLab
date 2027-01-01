# BordadoLab

[![Testes e compilação no Windows](https://github.com/c1c3ru/BordadoLab/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/c1c3ru/BordadoLab/actions/workflows/ci.yml)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-blue)](LICENSE)

O **BordadoLab** é um aplicativo experimental para Windows que transforma contornos CDR (CorelDRAW), DXF e PLT em uma prévia de bordado. O operador pode combinar linha, lantejoulas e miçangas na arte importada, ajustar medidas em milímetros e conferir a simulação em CSV.

> [!IMPORTANT]
> A versão 0.2 em desenvolvimento exporta CSV e dois perfis experimentais de DST para inspeção. Não carregue esses arquivos na máquina. A fixação e o mapeamento dos dosadores da Sun Special DAHAO A15 ainda não foram validados. Não há exportação DHE.

[Especificação](SPEC.md) · [Roadmap](ROADMAP.md) · [Issues](https://github.com/c1c3ru/BordadoLab/issues) · [Guia de contribuição e QA](GOVERNED-AGENT.md)

## Baixar o executável

Quando houver uma versão publicada, baixe `BordadoLab-<versão>-win-x64.exe` em [Releases](https://github.com/c1c3ru/BordadoLab/releases) e abra com dois cliques. É um arquivo único, sem instalador, e não exige o .NET. Funciona em Windows x64. Na primeira abertura, ele extrai os componentes para `%TEMP%\.net` e pode demorar alguns segundos.

O executável não tem assinatura digital, por isso o Windows SmartScreen pode exibir um aviso. Compare o resultado do comando abaixo com o `SHA256SUMS.txt` da mesma release antes de abrir.

```powershell
Get-FileHash .\BordadoLab-*-win-x64.exe
```

A versão aparece no título da janela. Para voltar à anterior, abra o executável dela.

### Atualizar

A partir da 0.4.0, o programa consulta as releases deste repositório ao abrir, se houver internet, e mostra **Atualizar para a versão…** quando existe uma mais nova. **Ferramentas > Procurar atualização** repete a consulta. Depois da sua confirmação, ele baixa o arquivo, confere o SHA-256, troca o executável no mesmo lugar e reabre. A versão anterior fica na mesma pasta. A consulta não envia desenhos nem dados seus.

## Executar a partir do código

Para desenvolvimento, use Windows x64 compatível com .NET 10, Git, PowerShell e o SDK .NET 10 LTS com suporte a aplicativos desktop. O arquivo `global.json` seleciona o SDK estável 10.0 mais recente instalado a partir de 10.0.100. Na primeira execução, o SDK pode precisar baixar componentes de compilação. Os comandos abaixo funcionam com os arquivos públicos do repositório.

```powershell
git clone https://github.com/c1c3ru/BordadoLab.git
cd BordadoLab
dotnet --version
dotnet run --project Tests -c Release -- --synthetic-only
dotnet build Desktop -c Release
dotnet run --project Desktop -c Release
```

O núcleo e os testes também podem ser executados no Linux. A interface usa Windows Forms e exige Windows para a execução interativa.

## Preparar uma arte do operador

1. Clique em **Abrir meu desenho…** (CDR, DXF ou PLT) ou arraste o arquivo para a janela. Qualquer arte que respeite os formatos abaixo pode ser usada. **Testar com o exemplo** é opcional e carrega uma moldura sintética. Depois, **Trocar…** abre outro desenho.
2. Confira dimensões e contornos. Caminhos abertos aparecem tracejados e ficam fora do cálculo. Se necessário, feche os contornos no editor e importe novamente.
3. Em **Materiais**, ligue a chave de **Linha (Tatami)**, **Lantejoulas**, **Miçangas** ou uma combinação. As medidas de cada material aparecem quando ele é marcado. Escolha os diâmetros e a folga conforme as peças reais. Cada arquivo novo começa sem seleção.
4. Clique em **Converter para bordadeira…** para simular, revisar a cobertura e salvar o DST em sequência. Com adornos, a reserva de 0,2 mm é marcada automaticamente. Os passos abaixo mostram as mesmas etapas, uma a uma. Em **Ferramentas**, **Como usar** reabre as instruções da tela inicial.
5. Para analisar um DST com adornos, marque **Reservar 0,2 mm por lado para DST** antes de clicar em **Gerar simulação**. A reserva pode reduzir a quantidade de peças. As miçangas aparecem em violeta, as lantejoulas em verde e a linha em traços. Na combinação de adornos, as posições alternam na mesma malha, calculada com o maior diâmetro. Essa escolha pode deixar áreas estreitas sem peças. Para ver como o bordado pode ficar, marque **Realista** acima da prévia: as cores e o brilho são ilustrativos, e o arquivo não muda. Se algum material ficar sem posições no desenho inteiro, o cálculo avisa e bloqueia a exportação.
6. Em **Mais opções**, use **Salvar CSV de simulação…** para analisar as posições em um arquivo novo com extensão .csv. Os tipos são `tatami`, `lantejoula` e `micanga`. Os trajetos são independentes e a ordem do CSV não determina a sequência da bordadeira.
7. **Mais opções > Salvar DST experimental (linha)…** só fica disponível para linha isolada. A escolha dos materiais é feita no computador. O painel da máquina, a fixação e os dosadores ainda precisam de validação.
8. Para trabalhos com adornos, use **Mais opções > Salvar DST de adornos (teste)…**. Marque as saídas do dosador (A, B, C, D) de cada material; o programa mostra o código correspondente. Marque também o lado do primeiro ponto, que não é pedido com as miçangas **No contorno**. Se desconhecer o mapeamento, cancele e mantenha o CSV. Abra a saída em **Ferramentas > Visualizar DST (somente leitura)…** para inspeção. Consulte o [perfil experimental e os limites](docs/BL010_DST_ADORNOS.md).

### Escolher o que será bordado

Para o acabamento de aplicação, escolha **No contorno** em **Posição**, no cartão das miçangas. As miçangas seguem as linhas do desenho e as lantejoulas, se marcadas, preenchem o interior sobrepostas, nas posições que mais cobrem o desenho com o tamanho escolhido. A **Distância entre lantejoulas** é a maior entre os centros e muda junto com o diâmetro da lantejoula; você pode ajustá-la. Uma distância maior que a lantejoula deixa vazios. Depois da conversão, a tela informa a porcentagem do **fundo coberto** entre as miçangas. Hastes e pontas mais estreitas que a lantejoula podem ficar com frestas. O mínimo é o raio da lantejoula mais 0,4 mm, para a agulha não atingir a peça anterior.

Ainda no cartão das lantejoulas, **Padrão** define a arrumação: automática, em fileiras horizontais, verticais ou diagonais, ou acompanhando o contorno. O automático escolhe a que mais cobre; os outros são respeitados mesmo que cubram menos. A **Distância do furo até a linha** afasta as lantejoulas da borda. Arraste a barra ou digite o valor: a barra não passa do mínimo da agulha. Depois de mudar, clique em **Gerar simulação** de novo.

Na revisão da cobertura, todos os contornos começam marcados. Para bordar só alguns, clique na coluna **Bordar** da lista ou na peça da prévia, ou selecione linhas e tecle espaço. **Marcar todos** e **Desmarcar todos** ajudam em artes com muitas peças. Depois clique em **Aplicar escolha**: o programa simula de novo só com as peças marcadas e reabre a revisão. Buracos continuam vazios, e as peças não mudam de lugar.

Os materiais valem para todos os contornos marcados. **Ferramentas > Comparar DXF e PLT…** permite ajustar as medidas de Tatami e lantejoulas em uma janela separada, sem alterar a simulação atual.

### Conferir o bastidor antes de salvar o DST

O aplicativo lê o arquivo gerado e separa as dimensões da arte dos limites do percurso. Confira a origem, o primeiro registro (que pode ser salto), o primeiro ponto de costura e a posição final. Uma arte pequena pode exigir um deslocamento grande até o primeiro ponto.

Informe a referência do equipamento e bastidor e a largura e a altura úteis do retângulo em milímetros. A referência não é um perfil validado. Para **Origem X** e **Origem Y**, meça a posição do zero do DST a partir do canto inferior esquerdo da área útil, com X para a direita e Y para cima. Use vírgula ou ponto e até duas casas decimais. A conferência não move nem redimensiona a arte.

As bordas contam como parte da área. Se o percurso sair dela, a tela indica o primeiro registro fora dos limites, inclusive em saltos ou fixações. Veja o [exemplo sintético de uma fixação fora do bastidor](docs/BL014-bastidor.svg).

Com medidas incompletas ou inválidas, a gravação fica bloqueada. Se não souber as medidas, deixe os quatro campos vazios. Área desconhecida ou excedida exige confirmação explícita para salvar uma cópia de inspeção. A referência é opcional quando a área é desconhecida; o nome final deve terminar em `-experimental.dst`. **Mesmo dentro dos limites, o DST continua experimental e não deve ser carregado na máquina.**

Ao salvar, o aplicativo relê o arquivo do disco e compara cada registro e o cabeçalho com o plano. Se houver diferença, nenhum arquivo final é criado e a mensagem indica o primeiro registro ou campo divergente. Essa conferência é digital e não valida o comportamento da máquina.

## Formatos e limites

| Formato | O que o aplicativo interpreta | O que conferir |
| --- | --- | --- |
| CDR | Curvas do CorelDRAW salvas em ZIP, com uma página de desenho. Testado só com um arquivo da versão 24. Não precisa do CorelDRAW instalado. | Antes de salvar, desagrupe (Ctrl+U) e converta em curvas (Ctrl+Q) os textos, retângulos e elipses. Use escala 1:1. Se as medidas não conferirem com as gravadas no arquivo, ele é recusado: exporte em DXF. |
| DXF | ASCII 2D em mm, com `$INSUNITS=4`. Suporta `LINE`, `CIRCLE`, `SPLINE` por pontos de controle e `LWPOLYLINE` reta. | Converta blocos, hachuras e arcos em geometria compatível. Polilinhas com largura ou segmentos curvos não são aceitas. |
| PLT | Subconjunto HP-GL ASCII a 40 unidades/mm, com coordenadas absolutas ou relativas. | Use a caneta 1 e mantenha a escala original. Arcos e transformações de escala são recusados. |
| CSV | Saída com tipo, trajeto, índice, X, Y e diâmetro quando aplicável. | Importar com vírgula como separador e ponto decimal. Coordenadas em mm. |
| DST de adornos | Perfil experimental de 1 a 15 com mapeamento manual e base de linha opcional. | Apenas inspeção. A contagem de saltos especiais não representa o número de peças. |
| DST convencional | Exportação experimental de Tatami, com saltos entre trajetos. | 0,1 mm; sem lantejoulas, miçangas, corte de linha, compensação, DHE ou garantia física. |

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

O [workflow de CI](.github/workflows/ci.yml) executa os testes sintéticos e compila o Desktop em `windows-latest` nos eventos de push e pull request. A execução do workflow pode ser consultada em [Actions](https://github.com/c1c3ru/BordadoLab/actions). O [workflow de governança](.github/workflows/governed-agent.yml) verifica a integridade dos testes em PRs e pushes fora de `main`. Consulte os [comandos locais](GOVERNED-AGENT.md#comandos-locais) para conferir as alterações antes de enviar. Não há publicação automática de releases nesse fluxo. A publicação é manual, conforme [Versões e releases](docs/RELEASE.md).

Para produzir uma pasta autocontida para Windows x64 após os testes, execute na raiz do projeto, usando uma pasta de saída nova ou vazia.

```powershell
$qa = Join-Path $env:TEMP ("BordadoLab-QA-" + [guid]::NewGuid())
dotnet publish Desktop -c Release -r win-x64 --self-contained true -o $qa
if ($LASTEXITCODE -ne 0) { throw "Falha na publicação de QA" }
./tools/verify_windows.ps1 -PackagePath $qa
```

Consulte a [validação da migração, teste offline e reversão](docs/BL013_DOTNET10.md). O CI usa uma pasta temporária para verificar o pacote autocontido. Essa etapa não gera uma release.

Para entregar um candidato ao QA, não use a pasta acima. Gere o ZIP rastreável, com manifesto, licenças e verificadores, a partir de um commit. São necessários Git, Python 3.10+ e o SDK .NET 10.

```powershell
python tools/qa_package.py C:\QA\candidato-novo
```

Siga o [roteiro do candidato de QA](docs/BL019_CANDIDATO_QA.md) para conferir, testar offline e voltar ao pacote anterior.

Mantenha `BordadoLab.exe`, suas dependências e `samples/example.plt` juntos. Antes de distribuir, valide o pacote em Windows conforme o [roteiro de QA](GOVERNED-AGENT.md#qa-da-interface-windows), verifique os arquivos incluídos e obtenha aprovação do mantenedor.

## Segurança e contribuições

- Trate desenhos e CSVs como dados privados. Use um exemplo sintético ao abrir uma issue. O `.gitignore` cobre as amostras dentro de `samples/`, sem impedir inclusões forçadas ou cópias em outras pastas.
- Evite compartilhar credenciais, caminhos pessoais e capturas com desenhos de clientes. Relate problemas sensíveis em canal privado ao mantenedor.
- Antes de alterar código, leia [AGENTS.md](AGENTS.md) e o [padrão de governança](GOVERNED-AGENT.md). Trabalhe em branch isolada, vincule a issue, acrescente testes e solicite revisão independente.

## Licença

O código é distribuído sob a [licença MIT](LICENSE). A autorização para usar ou compartilhar desenhos de terceiros deve ser verificada separadamente.
