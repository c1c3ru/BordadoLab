# Histórico de versões

As versões seguem o [SemVer](https://semver.org/lang/pt-BR/): correção aumenta o PATCH, recurso novo aumenta o MINOR e quebra de compatibilidade aumenta o MAJOR. A seção da versão atual vira o texto da release.

## 0.19.0

Padrão e distâncias das peças à sua escolha. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- **Padrão das lantejoulas** em um menu: Automático, Fileiras horizontais, Fileiras verticais, Fileiras diagonais ou Acompanhar o contorno. O padrão escolhido é respeitado, mesmo que cubra menos que o automático. A porcentagem continua na tela.
- **Barras em mm** para a distância entre lantejoulas, a distância da lantejoula até a linha e a distância entre miçangas. Dá para arrastar ou digitar. A barra para no mínimo da agulha: afasta as peças, mas não as aproxima além disso.
- **Posição das miçangas** em um menu, no lugar da chave **Miçangas no contorno**: Preenchendo o desenho ou No contorno.
- O padrão e a distância até a linha aparecem com lantejoulas e miçangas no contorno. Partes que ficam sem lantejoulas ao afastá-las da linha recebem miçangas.
- Corrigido um erro que interrompia a simulação de alguns desenhos com miçangas no contorno. Por causa da correção, uma ou outra miçanga pode mudar de lugar no automático; fora isso, o resultado é o da 0.18.0.

## 0.18.0

Lantejoulas em cascas e faixas estreitas. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Em faixa estreita, as miçangas podem se afastar da linha até 40% do diâmetro (0,8 mm, com miçanga de 2 mm) para a lantejoula caber. Antes, o limite era um quarto. Com lantejoula de 5 mm, faixas a partir de 4,4 mm passam a receber lantejoulas; antes, só a partir de 5 mm.
- Onde outra linha passa logo atrás, o limite continua menor, para não tirar o lugar das miçangas dela.
- A miçanga que se afastou sem que nenhuma lantejoula coubesse volta para a linha quando há um vão ao lado dela no contorno.
- As distâncias da agulha entre furos são as mesmas. A lantejoula só chega mais perto da linha onde as miçangas se afastaram, na mesma medida.

## 0.17.0

Muito menos linha solta entre as formas. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- A **Linha** termina cada forma antes de passar à próxima. Antes, cada fileira atravessava a arte inteira e deixava centenas de fios entre uma forma e outra.
- Dentro de uma forma com braços, reentrâncias ou buracos, cada parte também é terminada antes da seguinte.
- Os trajetos são os mesmos, em outra ordem. Uma forma simples sozinha continua idêntica.
- O arquivo continua sem comandos de corte: as poucas viagens que sobram ainda precisam ser avaliadas.

## 0.16.0

Partes estreitas sem quebras. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Em partes estreitas demais para a lantejoula, como uma casca curva ou folhas com a base junta, as miçangas vizinhas deslizam e abrem lugar para mais uma. A faixa deixa de parar no meio.
- Trechos da linha que ficavam sem miçangas ao lado de outra linha recebem as que couberem.
- As distâncias da agulha são as mesmas: entre miçangas, entre miçanga e lantejoula e nos pontos de fixação.
- As posições das lantejoulas podem mudar perto das miçangas novas. Partes largas ficam quase iguais.

## 0.15.0

Cobertura com a borda incluída. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Com **Lantejoulas** e **Miçangas no contorno**, a tela mostra dois números: **Fundo coberto**, como antes, e **com a borda**, que considera o desenho inteiro até a linha.
- O número com a borda é menor porque inclui os vãos entre as miçangas do contorno, que o outro não conta.
- A meta de 98% e o aviso do passo continuam só sobre o fundo.
- Posições, quantidades, CSV, DST e prévia são os mesmos da 0.14.0.

## 0.14.0

Lantejoulas mais alinhadas. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Com **Miçangas no contorno**, as fileiras de lantejoulas ficam mais retas e os anéis mais redondos. Para fechar um vão, a fileira inteira se curva um pouco, em vez de uma peça sair do lugar.
- Os anéis não copiam mais o tremor de um contorno traçado sobre uma imagem.
- As peças a mais, que fecham vãos nas pontas, ficam na maioria por baixo das fileiras.
- Corrigido: na ponta de uma faixa que se estreita, uma lantejoula podia ficar mais perto de uma das linhas do que a distância segura, em um trecho em que a miçanga não tinha se afastado. Agora a regra vale para as duas linhas. Pontas muito finas ficam com um pouco menos de fundo coberto.
- Em alguns desenhos há mais fileiras separadas e, com isso, mais saltos entre elas.
- Com **Miçangas no contorno**, a mesma arte gera posições e um DST diferentes dos da 0.13.0. Sem essa opção, os arquivos são os mesmos.

## 0.13.0

Bordas mais realistas na prévia. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Na visão **Realista**, a miçanga tem volume, pontas chanfradas, boca do furo e sombra, e a luz vem do mesmo lado em todas.
- A linha aparece como um fio redondo entre as peças. Nas pontas de cada fileira de miçangas, ela vai até o ponto que prende a última, como no DST.
- Onde há miçangas no contorno, a linha do desenho não aparece mais por trás delas.
- As lantejoulas ganharam uma sombra leve e um fio de luz na borda, que separam melhor as peças sobrepostas.
- Corrigido: uma peça quase na horizontal ou na vertical podia interromper o desenho da visão **Realista**.
- Posições, quantidades, CSV, DST e visão técnica são os mesmos da 0.12.0.

## 0.12.0

Acabamento do recheio com miçangas no contorno. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Com **Miçangas no contorno**, as lantejoulas seguem anéis nas formas redondas e fileiras nas outras, com a sobreposição em uma só direção. Peças a mais entram só onde sobraria vão.
- O contorno de miçangas fica alinhado: para fechar um vão, elas deslizam pela linha e saem dela no máximo 10% do diâmetro. Em faixas estreitas, onde as duas linhas quase se tocam, elas continuam se afastando ou se aproximando como na 0.11.0.
- O contorno mantém o mesmo ritmo ao lado de outra linha: as miçangas dividem por igual o trecho entre as vizinhas. A forma maior recebe a fileira contínua e as menores encostam nela.
- Pontas arredondadas recebem uma miçanga bem na ponta, como já acontecia com os cantos vivos, e uma vizinha de cada lado.
- No vão vazio entre duas formas, as miçangas ficam na linha em vez de ir para o meio.
- Em troca do contorno alinhado, a cobertura fica um pouco menor em partes muito estreitas.
- Com **Miçangas no contorno**, a mesma arte gera posições e um DST diferentes dos da 0.11.0. Sem essa opção, os arquivos são os mesmos.

## 0.11.0

Fundo coberto com lantejoulas de qualquer tamanho. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Com **Miçangas no contorno**, o programa procura as posições que mais cobrem o desenho com a lantejoula escolhida, pequena ou grande, e só depois decide a ordem em que a agulha prende cada uma.
- Onde falta pouco para a lantejoula caber, as miçangas dos dois lados se afastam até um quarto do diâmetro delas. Onde não cabe, elas se aproximam para fechar o vão, sempre sobre a linha, e miçangas extras preenchem o que sobra.
- A tela mostra **Fundo coberto** sem aviso por causa do tamanho da lantejoula. O aviso continua só quando o passo escolhido deixa vazios. Partes mais estreitas que a lantejoula ou que duas miçangas ainda podem ficar com frestas.
- Corrigido: em algumas linhas inclinadas, como as de 30° e 60°, o programa recusava salvar o próprio DST por uma diferença de 0,1 mm no arredondamento.
- Com **Miçangas no contorno**, a mesma arte gera posições e um DST diferentes dos da 0.10.0. Sem essa opção, os arquivos são os mesmos.

## 0.10.0

Fundo sem falhas com miçangas no contorno. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- As lantejoulas acompanham a borda e o meio é preenchido por dentro. Os vazios que sobravam junto das curvas recebem mais uma peça, sempre que a agulha consegue prendê-la.
- Depois de converter, a tela mostra **Fundo coberto**, em porcentagem. A meta é 98%; abaixo disso, o programa avisa e diz se a causa é o passo ou uma parte estreita do desenho.
- Pontas finas recebem miçangas dos dois lados.
- Com **Miçangas no contorno**, a mesma arte gera posições e um DST diferentes dos da 0.9.0. Sem essa opção, os arquivos são os mesmos. Um passo maior que a lantejoula continua deixando as peças separadas.
- A mensagem do resultado ocupa só a altura do texto, e a prévia fica maior em telas pequenas.

## 0.9.0

Desenho mais coberto com miçangas no contorno. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- As lantejoulas vão de borda a borda. O programa escolhe, em cada peça do desenho, a direção das fileiras que mais cobre, inclusive em círculos que acompanham o contorno.
- As miçangas ficam mais próximas. Hastes e pontas estreitas recebem uma fileira no meio, que cobre os dois lados da linha.
- **Passo (sobrepostas)** muda junto com o diâmetro da lantejoula. Você ainda pode ajustá-lo, e o programa avisa se o passo deixar vazios.
- Com **Miçangas no contorno**, a mesma arte gera mais peças e um DST diferente do da 0.8.0. Sem essa opção, os arquivos são os mesmos.

## 0.8.0

Visão realista na prévia. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- **Realista**, acima da prévia e ao lado de **Contornos**, mostra o resultado com lantejoulas metálicas com furo, miçangas em barril viradas na direção da linha, linha de costura e fundo escuro. Pode ser ligada depois de converter ou simular.
- As cores e o brilho são uma ilustração. Para conferir medidas e sobreposições, use a visão comum, que continua sendo a inicial.
- Só a imagem na tela muda. Os cálculos e os arquivos gerados são os mesmos da 0.7.0.

## 0.7.0

Tela principal nova. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- As quatro etapas ficam sempre visíveis no alto: Desenho, Materiais, Conferir e Salvar. **Conferir** só é concluída depois da revisão da cobertura.
- Cada material tem um cartão com chave de ligar e desligar e as medidas em mm.
- **Converter para bordadeira…** fica fixo embaixo, sem depender da rolagem.
- A quantidade de lantejoulas, miçangas e trajetos aparece em destaque abaixo da prévia.
- A tela inicial tem uma área para arrastar o desenho.
- **Ferramentas** reúne exemplo, instruções, comparação, visualização de DST e atualização. **Mais opções** reúne os salvamentos avulsos. Nenhuma função foi removida.
- Os cálculos e os arquivos gerados são os mesmos da 0.6.0.

## 0.6.0

Miçangas no contorno. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- **Miçangas no contorno** coloca as miçangas sobre as linhas do desenho, com uma peça em cada canto. As lantejoulas preenchem o interior em fileiras sobrepostas, com o passo que você informar.
- Peças que encostam recebem uma única fileira na linha comum, e os buracos também são contornados.
- O programa recusa um passo em que a agulha atingiria uma lantejoula já colocada.
- No DST deste modo, cada peça é presa pelo furo e coberta pela seguinte.
- A tela do DST de adornos usa botões para as saídas do dosador (A, B, C e D) e para o lado do primeiro ponto, e diz o que falta marcar.

## 0.5.0

Escolha do que será bordado. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Na revisão da cobertura, marque um, alguns ou todos os contornos, na lista ou clicando na prévia. Só os marcados vão para o CSV e o DST.
- Desmarcar uma peça não muda as outras nem preenche buracos.

## 0.4.0

Do CorelDRAW ao DST em menos passos. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Abre desenhos CDR do CorelDRAW, além de DXF e PLT. Objetos que o leitor não reconhece são recusados com orientação, nunca ignorados.
- **Converter para bordadeira…** simula, mostra a cobertura e segue para salvar o DST.
- A tela inicial ensina os quatro passos. **Como usar** mostra as instruções de novo.
- As etapas marcam o que já foi feito, e as mensagens distinguem pronto, atenção e erro.
- A revisão da sequência mostra quais operações o arquivo contém e o que fica com o operador: corte, arremate e troca de linha não são gerados.
- Avisa quando há versão nova e a instala com a sua confirmação. Quem usa a 0.3.0 ou anterior precisa baixar esta versão manualmente.

## 0.3.0

Janela principal reorganizada. **Continua experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- O painel segue a ordem do trabalho: desenho, materiais, simulação e salvar.
- Só aparecem as medidas dos materiais marcados, ao lado de cada um.
- Resultado, erros e aviso de uso ficam sempre à vista. Ao fim da simulação, o painel mostra os botões de salvar.
- O aplicativo explica por que um arquivo ainda não pode ser salvo.
- A prévia pinta as áreas que serão preenchidas e deixa as aberturas em branco.
- A prévia tem zoom e deslocamento por botões, mouse e teclado, também na comparação e na leitura de DST.
- Dá para arrastar um DXF, PLT ou DST para a janela. Para DHE, uma mensagem indica os formatos aceitos.

## 0.2.0

Primeira versão distribuída como executável único para Windows x64. **Experimental: não carregue os arquivos DST gerados na máquina de bordar.**

- Importa contornos DXF e PLT e compara os dois formatos na mesma escala.
- Simula linha (Tatami), lantejoulas e miçangas, com diagnóstico de cobertura por região.
- Salva CSV de simulação e DST experimental de linha ou de adornos, relido e conferido após a gravação.
- Visualiza DST em modo somente leitura e confere a área útil do bastidor.
- Permite cancelar importações, cálculos e gravações demoradas.
- Mostra a versão no título da janela.
