# SDD — BordadoLab 0.1 experimental

Objetivo: importar DXF vetorial em milímetros, identificar anéis fechados e
simular preenchimento com linha (Tatami) e lantejoulas. Sem dependências NuGet
de terceiros. O núcleo .NET 10 independe da interface WinForms.

## Contratos e critérios
- I1: DXF ASCII, apenas ENTITIES, SPLINE planar (control points/knots/weights),
  LWPOLYLINE reta, LINE e CIRCLE. Importação parcial é bloqueada se houver
  entidades não suportadas; a mensagem identifica o motivo. Unidade diferente
  de mm não é assumida. Sem INSERT, HATCH, ARCs, bulge, DXF binário ou 3D.
- I2: splines avaliadas por de Boor racional, com amostragem por intervalo
  não nulo de nó; aproximação poligonal com tolerância de 0,01 mm (ver BL-020).
- G1: somente contornos explicitamente fechados e com área não nula entram no
  preenchimento. Sem fechar automaticamente caminhos abertos, mesmo quase
  coincidentes. Contorno marcado como fechado mas com lacuna >0,05 mm é rejeitado
  para SPLINE. As polilinhas fechadas incluem seu segmento final por definição.
- G2: regra par-ímpar sobre todos os anéis (buracos e ilhas); cruzamentos e
  sobreposições não têm semântica de união automática. Conferir visualmente.
- F1: Tatami: segmentos horizontais em linhas espaçadas, alternância de direção,
  pontos subdivididos por comprimento máximo; trajetos independentes, sem
  ligação através de vazios. Não é um plano industrial otimizado.
  Ordem (BL-042): fileiras vizinhas que se sobrepõem uma a uma formam uma coluna,
  terminada de uma vez; cada parte contínua da arte termina antes da seguinte, e a
  próxima é a mais perto. Os trajetos e o sentido de cada um não mudam.
  A escolha de contornos é aplicada antes da ordem.
- F2: lantejoulas: centros em malha hexagonal com distância mínima diâmetro+folga
  e círculo inteiro dentro da região aproximada; folga entre peças, não comando
  de dosador.
- S1: limites de tamanho, número de vértices, linhas, candidatos e pontos;
  parâmetros positivos e finitos; falhar explicitamente se ultrapassados.
- V1: visualizar contornos abertos/fechados e simular percurso ou círculos, com
  zoom ajustado ao desenho, métricas e controles.
- E1: somente CSV de simulação (mm) contendo pontos e identificadores de
  trajetos separados; não é arquivo para máquina, nem DST nem DHE.
- T1: suíte executável sem dependência de pacote de teste, regressão real FRUTAS,
  formas sintéticas com buracos, contorno aberto, parâmetros inválidos, spline.
- H1: funcionamento no Windows e na DAHAO A15 precisa de validação específica.

## Incremento 0.2 — BL-001
- PLT HP-GL ASCII, 40 unidades/mm sem transformação de escala/origem:
  comandos IN, PU, PD, PA, PR, SP1/SP0 e metadados VS/PW/WU0/LT vazios.
- Trajetos são separados ao levantar a caneta; fechamento somente quando
  os extremos coincidem exatamente e há área não nula.
- Outros comandos e coordenadas fora de +/-100.000 mm são rejeitados.
- Importar o arquivo real FRUTAS.plt sem alterar seus bytes e encontrar
  dez contornos fechados, zero abertos e dimensões esperadas.
- Seleção DXF/PLT na interface; exemplo sintético distribuível, desenhos
  reais ignorados pelo Git. CSV permanece exclusivamente simulação.

## Governança de testes (#12)
- Pré-edição local distingue arquivos novos de testes já presentes em HEAD.
  Uma exceção exige motivo explícito de pelo menos dez caracteres e registro local.
- O CI compara a base comum com o commit da contribuição, sem usar o merge
  sintético como origem da justificativa. Edição, remoção e mudança de nome
  de teste existente exigem trailer Git válido no último commit.
- A verificação local roda testes de governança, suíte sintética, build e,
  se ambas as amostras estiverem disponíveis, regressão privada. Falhas e
  ausência de resultados válidos impedem declarar sucesso.

## BL-003 — verificação geométrica de lantejoulas
- Manter regra par-ímpar de G2: sobreposição de dois anéis fica vazia;
  uma ilha dentro de um buraco volta a ser preenchível. Sem união implícita.
- O centro deve ficar a pelo menos um raio de todas as bordas (incluindo
  diagonais), com tolerância numérica relativa ao raio ao quadrado, não
  uma tolerância absoluta que possa anulá-lo em desenhos pequenos.
- Conservar espaçamento centro a centro de diâmetro + folga e ordem
  determinística por linha e coluna. Essa ordem é apenas uma sequência
  geométrica de simulação, não indica acionamento físico do dosador.
- Regressões sintéticas: diagonal em escala pequena (RED reproduziu
  1,793 nm de distância para raio de 2 nm), anéis sobrepostos, ilha
  em buraco, folga global e sequência, região mais estreita que o diâmetro.

## BL-004 — Exportação DST experimental (linha)
- Amplia E1 somente para planos Tatami explícitos. CSV continua simulação.
  Não emitir modos/dosador de lantejoulas, cores, cortes ou macros.
- Coordenadas CAD em mm, Y para cima, preservando origem; quantização absoluta
  em décimos de mm, empate afastando de zero. Deslocamento de até 121 unidades
  por eixo e coordenadas de até 99.999 unidades; até 500.000 registros incluindo
  fim. Rejeitar valores não finitos, trajetos vazios/degenerados e pontos longos.
- Cabeçalho ASCII de 512 bytes (ST conta os registros antes do fim, incluindo
  saltos; CO zero; limites incluem a origem), registros de três bytes e fim.
  Saltar até o início de cada trajeto, em passos limitados; emitir um ponto
  inicial e os pontos seguintes, eliminando duplicatas quantizadas no trajeto.
  Não criar costura ligando regiões. O fio pode permanecer ligando regiões;
  alguns leitores/controladores interpretam sequências de saltos como cortes.
  O comportamento físico não está comprovado.
- A UI habilita DST apenas após simulação Tatami não vazia, exige confirmação
  do caráter experimental, não sobrescreve arquivos existentes e grava em
  arquivo temporário antes da publicação local. Mudança de modo/parâmetros
  invalida o plano. Sem liberação industrial, GUI Windows e DAHAO pendentes.
- Verificador externo pyembroidery 1.5.1 (somente QA, não dependência do app):
  comparar pontos, saltos, fim, sinais, limites e cabeçalho de fixture sintética.
  Referência: https://github.com/EmbroidePy/pyembroidery/blob/main/pyembroidery/DstReader.py

Reproduzir QA independente (exemplo Bash):
```sh
qa_dir=$(mktemp -d)
dotnet run --project Tests -c Release -- --synthetic-only --dst-fixture "$qa_dir/bordado-fixture.dst"
python -m pip install pyembroidery==1.5.1
python tools/verify_dst.py "$qa_dir/bordado-fixture.dst"
```

## BL-009 — materiais escolhidos pelo operador

- Carregar qualquer arte do subconjunto DXF/PLT documentado, sem vincular
  comportamento à amostra, nome, posição ou quantidade de contornos.
  Cada importação começa sem materiais marcados e sem plano anterior.
- A seleção vale para todas as regiões preenchíveis da arte. Linha (Tatami),
  lantejoulas e miçangas são independentes. Parâmetros inativos não participam.
- Os adornos usam o envelope circular do diâmetro informado. Quando combinados,
  alternar os centros válidos da malha dimensionada pelo maior diâmetro.
  A malha conservadora pode deixar espaços livres. Não simular perfuração,
  alimentação, fixação ou ordem de costura. Recusar planos parciais.
- CSV de análise com identificadores de trajeto distintos e tipos tatami,
  lantejoula e micanga. Somente linha isolada habilita o DST experimental.
  A comparação DXF/PLT permanece uma ferramenta separada de linha e lantejoulas.

[Referência visual da malha mista para QA](docs/BL009-malha.svg) gerada por cálculo independente sobre a moldura sintética. Não é uma captura do Windows.

## BL-010 — DST experimental de adornos

- Apenas simulações com reserva explícita de 0,2 mm por lado ao redor do
  maior adorno, para comportar fixação e arredondamento a 0,1 mm.
  A malha continua alternando as posições quando ambos estão presentes.
- O perfil exige código 1 a 15 e lado do primeiro ponto por material ativo,
  sem predefinir os canais da máquina. Não aceitar códigos iguais entre tipos.
- Preservar Tatami, se presente, antes dos adornos. Para cada posição, chegar
  ao primeiro ponto por salto convencional, costurar a entrada, ativar modo
  especial, emitir deslocamento ao centro e código conforme a tabela de
  múltiplas lantejoulas, costurar até o lado oposto e sair do modo.
  Fim único. Limites e convenção do cabeçalho seguem BL-004.
- Destino novo .dst para inspeção somente. Nenhuma escrita se a conversão
  falhar. A validação de códigos, sentido, fixação, cortes, agulhas e máquina
  está pendente na BL-006. Não inferir o canal pelos exemplos privados.

## BL-024 — preservar fixtures de controle

- Cada execução de QA com `--dst-fixture` exige dois destinos novos: o
  caminho indicado e o mesmo caminho com sufixo `.adornos.dst`.
- Criar ambos exclusivamente antes de escrever. Se qualquer abertura
  ou gravação falhar, remover somente arquivos criados nessa tentativa;
  preservar nomes preexistentes e sair com código não zero e aviso.
- A operação pressupõe diretório de QA exclusivo do operador; não é
  transação durável após queda de energia. Use novo diretório a cada execução.
- Não altera os bytes de controle, as asserções ou a verificação independente.

## BL-023 — estrutura da importação DXF e PLT

- DXF: validar a estrutura inteira antes de construir contornos. Exigir
  HEADER e ENTITIES únicos, seções conhecidas sem repetição/aninhamento,
  ENDSEC por seção e EOF único no final físico, sem pares posteriores.
  Comentários 999 antes de EOF não são geometria. HEADER começa por
  variável, não admite entidades e contém exatamente uma declaração
  de $INSUNITS com único grupo 70 = 4. Recusar declaração fora de HEADER.
- CLASSES, TABLES, BLOCKS, OBJECTS, THUMBNAILIMAGE e ACDSDATA podem ser
  encapsulamentos completos, mas não fornecem geometria ao planejador;
  não interpretar o conteúdo interno nem aceitar INSERT/entidades não
  suportadas em ENTITIES. Seção desconhecida é recusada explicitamente.
- PLT: IN conserva seleção implícita da caneta 1 para arquivos legados.
  SP0 termina o caminho e desativa a seleção; PU/PA/PR podem reposicionar
  com caneta levantada, mas PD é recusado até SP1. SP1 não abaixa a caneta
  nem une caminhos separados. Preservar escala original de 40 unidades/mm.
- O original é somente leitura; a tela já invalida desenho/plano e
  exportações antes da tentativa de abertura. Esse contrato estático foi
  registrado em teste; a navegação e reabertura interativas pertencem a #34.

## BL-028 — atualização do programa

- Ao abrir, consulta em segundo plano as releases públicas deste repositório. Sem
  internet, o programa funciona igual e não mostra erro. **Procurar atualização**
  repete a consulta e informa o resultado.
- Só oferece versão maior que a atual, publicada (inclusive pré-lançamento) e com
  executável de nome, endereço, tamanho e SHA-256 esperados. Rascunhos são ignorados.
- Nada é baixado sem confirmação. O diálogo mostra versões, tamanho e novidades.
- O arquivo só substitui o programa depois de conferidos tamanho e SHA-256. Queda,
  cancelamento ou diferença descartam o download e mantêm a versão instalada.
- A troca ocorre no mesmo caminho; a versão anterior fica ao lado, com o nome
  `BordadoLab-<versão>-anterior.exe`. Falha na troca restaura o arquivo original.
- A consulta não envia desenho, nome nem identificação do operador.
- Só o executável único se atualiza; outras montagens recebem o endereço das releases.
- Mudança na `main` só chega ao operador depois de publicada (docs/RELEASE.md).
- O executável não tem assinatura digital: o SHA-256 detecta download corrompido, não
  uma conta do GitHub comprometida.

## BL-027 — conversão em um botão, instruções e retorno visual

- **Converter para bordadeira…** simula, quando preciso, e segue para o DST de linha
  ou de adornos conforme os materiais marcados. Com adornos, marca a reserva de
  0,2 mm, visível ao operador. Revisão de cobertura, avisos, mapeamento dos dosadores
  e conferência do bastidor continuam obrigatórios.
- Sem desenho aberto, a área da prévia recebe o arquivo arrastado e mostra o que fazer, a
  orientação para o CorelDRAW e os atalhos para abrir um desenho ou o exemplo. Não há janela extra nem
  registro no computador. **Como usar** mostra as instruções de novo, sem perder a arte.
- Cada etapa indica concluída (✓) ou atual (número em destaque) também em texto acessível. Salvar conta
  como concluído só depois de gravar CSV ou DST, e volta a pendente se o plano mudar.
- Mensagens finais levam título com símbolo e palavra: Pronto, Atenção ou Não foi
  possível concluir. Uma barra indica operação em andamento, sem porcentagem.
- Nenhum formato de máquina novo: a saída é o DST experimental existente.

## BL-026 — abertura de CDR do CorelDRAW

- **Abrir desenho…** e arrastar aceitam `.cdr`, sem CorelDRAW instalado. A leitura
  fica em `Core/CdrImporter.cs`; o arquivo original não é alterado.
- Só o CDR em ZIP é aceito. As regras vêm de uma única amostra privada autorizada,
  da versão 24 (`vrsn` 2400), sem especificação pública. Outra versão só abre se
  tiver a mesma estrutura e passar na conferência de medidas.
- São lidos dois tipos de objeto: curva (linhas e Bézier, com vários trajetos) e
  B-spline cúbica uniforme fechada. Nesta, um canto equivale a repetir o ponto de
  controle três vezes. Coordenadas em 0,1 µm, com a transformação do objeto.
- Curvas viram poligonais com erro máximo de 0,01 mm. Trajetos fechados sem área ou
  com lacuna são recusados; trajetos abertos continuam fora do preenchimento.
- Cada objeto e a página inteira são comparados com as medidas gravadas no CDR.
  Diferença acima de 0,02 mm em qualquer lado recusa o arquivo. A conferência é das
  medidas externas: não prova cada ponto interno da curva.
- Texto, imagem, retângulo, elipse, polígono, grupo, efeito, camada especial, página
  mestra com objetos e mais de uma página desenhada são recusados com orientação.
  Nada é ignorado em silêncio.
- Limites: 64 MB descompactados, 100.000 vértices, cancelamento cooperativo. ZIP ou
  RIFF corrompido é recusado.
- Não detecta escala de desenho diferente de 1:1. Testes usam CDR sintético gerado
  em código; não provam compatibilidade com arquivos de outras versões.

## BL-020 — precisão das curvas DXF

- SPLINE e CIRCLE viram poligonais cuja distância à curva importada é de no
  máximo 0,01 mm, um décimo da resolução DST e um quinto do erro máximo de
  arredondamento por eixo (0,05 mm). É distância à curva, não diferença
  vertical: em trechos inclinados, a diferença em Y pode ser maior.
- SPLINE: oito trechos iniciais por intervalo não nulo de nós, divididos ao
  meio enquanto algum ponto de controle de Bézier do trecho distar da corda
  mais que a tolerância. Com pesos positivos, a curva está no fecho convexo
  desses pontos, o que limita o erro sem depender de amostras. Os vértices
  ficam sobre a curva. Extremos, orientação e fechamento seguem G1.
- CIRCLE: segmentos suficientes para flecha de até 0,01 mm, sem reduzir a
  quantidade mínima anterior (32, ou uma corda a cada 0,2 mm até 4.096).
- Atingir 100.000 trechos na curva, 100.000 vértices no arquivo ou o limite
  de subdivisão recusa a importação com mensagem. Não reduzir a precisão
  silenciosamente nem importar parte da arte.
- Um vão entre duas curvas pode variar até 0,02 mm. Vãos dessa ordem estão
  abaixo da resolução DST e não têm garantia de separação.
- A tolerância trata só da conversão para poligonal. Não corrige o desenho
  de origem nem inclui o arredondamento DST ou o comportamento da máquina.

## BL-014 — conferência do bastidor na exportação DST

- Usar os mesmos bytes do DST que serão gravados. Reabrir com DstReader
  antes da escolha do destino em ambos os fluxos. Exibir dimensões dos
  contornos importados separadas dos extremos do percurso quantizado,
  origem (0, 0), primeiro registro (inclusive salto), primeira posição de
  costura e posição final.
- A área útil é retangular. O operador informa largura, altura e posição
  da origem DST a partir do canto inferior esquerdo útil, em mm, com
  X para a direita e Y para cima. A referência textual do equipamento e
  bastidor é obrigatória com área informada, sem constituir perfil aprovado.
  Não transformar o arquivo nem preencher valores automaticamente.
- Incluir origem, saltos, pontos de fixação e eventos especiais. Comparar
  em decimal, com bordas inclusivas. Se fora, mostrar o primeiro registro
  físico (a partir de 1), tipo e posição. Origem anterior ao primeiro
  evento tem índice 0. Não usar limites declarados para decidir.
- Campos vazios indicam área desconhecida. Dados parciais ou inválidos
  impedem continuar. Permitir somente cópia de inspeção, exigindo ciência
  explícita de limites desconhecidos ou excedidos. O arquivo novo deve
  terminar em `-experimental.dst`. Nenhum resultado
  indica homologação do equipamento ou aprovação para produção.

## BL-018 — conferência do DST gravado com o plano

- Gravar em arquivo temporário na pasta de destino, fechar, reler do disco com
  DstReader e comparar com o plano e a seleção. Só então mover para o destino,
  sem sobrescrever. O destino nunca recebe um arquivo não conferido.
- A expectativa é derivada do plano por DstVerifier, sem usar DstExport nem os
  bytes gerados em memória. As duas implementações seguem este contrato:
  - Posições no décimo mais próximo de coordenada × 10 em double, metade
    afastando de zero. Trajetos na ordem do plano, um ponto de entrada em cada
    um, sem repetir posições iguais consecutivas.
  - Deslocamento entre trajetos ou peças com o menor número n de saltos de até
    121 unidades por eixo. O salto i para em saída + truncar(distância × i / n).
  - Adornos após a linha, alternando lantejoula e miçanga. Por peça: salto até a
    fixação, ponto, alternância, um salto especial até o centro, código menos um
    saltos zero, ponto oposto e alternância. A fixação fica no primeiro décimo
    estritamente além do raio.
  - Um único fim, na última posição e com modo desligado, sem dados posteriores.
  - Cabeçalho de 512 bytes conferido por inteiro: ST, CO, limites com a origem,
    posição final, rótulo, campos fixos e preenchimento.
- Na divergência, informar o primeiro registro físico (a partir de 1), com tipo e
  posição esperados e lidos, ou o campo do cabeçalho. Registro ilegível usa a
  mensagem do leitor. Remover o temporário e preservar os demais arquivos, também
  em falha de gravação, cancelamento e colisão de nome.
- As regras estritas valem só para o arquivo escrito pelo aplicativo. A inspeção
  de DST de outros programas continua tolerante.
- Mudança no perfil de DstExport exige mudar este contrato e DstVerifier.
- Correspondência digital não valida fixação, dosador ou máquina (BL-006/#6).
  O CI mantém a leitura independente com pyembroidery.

## BL-017 — declaração de mapeamento e evidência BL-006

- Nenhum código, lado, equipamento, firmware ou dosador é predefinido.
  O diálogo informa o material, diâmetro, código/letras e orientação.
  Códigos iguais são recusados; letras compartilhadas são destacadas e
  exigem confirmação explícita apenas para gerar o arquivo de inspeção.
- Identificação de equipamento, firmware e dosador é declarativa e opcional
  para inspeção. Um código informado não significa canal mapeado ou validado.
  Não memorizar a seleção para outro trabalho.
- O modelo de escopo inclui identificação completa, materiais separados,
  diâmetro, código, lado, presença de Tatami e versão da geometria circular
  simétrica com reserva. Comparação exata com uma evidência externa/testada
  pode indicar apenas correspondência do escopo. Qualquer alteração
  pertinente invalida a correspondência; um ensaio isolado não comprova
  a combinação. Nenhuma evidência é criada pelo diálogo.
- Não existe cadastro de perfis homologados nesta versão; não é possível
  liberar produção pelo app. Coleta de evidência física em BL-006 (#6),
  mantendo os arquivos experimentais e o aviso já existente.

## BL-019 — candidato de QA rastreável para Windows

- `tools/qa_package.py` compila uma cópia limpa de um commit em pasta temporária
  nova. Arquivos locais, desenhos privados e builds anteriores não participam.
  A pasta de saída não pode existir. Nenhum pacote é sobrescrito.
- O aplicativo contém somente seis arquivos próprios e cópias idênticas às dos
  pacotes de runtime .NET usados. Qualquer outro arquivo, inclusive DXF, PLT,
  DST, DHE, CSV e PDB, recusa o pacote. O exemplo deve ser igual ao do commit, e
  os binários próprios não podem conter o caminho da compilação.
- Gerar de novo o mesmo commit, com o mesmo SDK e sistema, produz o mesmo ZIP.
  Não há garantia de bytes iguais entre SDKs ou sistemas diferentes.
- A suíte sintética é executada com a Core.dll do pacote. Não cobre a interface.
- O ZIP inclui instruções, licenças, verificadores e MANIFESTO.json com commit,
  SDK, runtimes e SHA-256 dos arquivos. A soma do ZIP fica fora dele e deve chegar
  ao operador por outro canal: o manifesto detecta erro ou mistura de arquivos,
  mas não prova a origem de um pacote trocado por inteiro.
- O CI gera, extrai e verifica um pacote descartável. Não o anexa nem publica.
  O teste em Windows limpo, offline e sem SDK é manual e registrado na BL-006.
- A entrega opcional de QA é um workflow separado, disparado manualmente
  apenas na main. Repete regressões sintéticas, leitor independente e
  interface WinForms e medição sintética de prévia; gera, extrai e verifica
  o ZIP, comprova o commit, estado experimental e SHA-256 antes de anexar exclusivamente ZIP e soma
  como artefato temporário (14 dias). Não publica release, tag ou versão.
  O CI cotidiano continua sem anexos e a estação Windows limpa/offline
  e a DAHAO não são homologadas pelo runner.

## BL-021 — janela principal em etapas

- O painel segue desenho, materiais, simulação e salvar. Só mostra as medidas
  dos materiais marcados, junto de cada um. Ocultar um campo não muda seu valor.
- Resultado, erros e aviso de uso experimental ficam fora da rolagem. Ao fim da
  simulação, os botões de salvar ficam à vista. Quando um arquivo está
  bloqueado, um texto diz o que falta.
- Antes da simulação, a prévia pinta as regiões pela regra par-ímpar. A pintura
  não representa cobertura.
- A prévia tem zoom de 100% (ajuste à tela) a 3.200% e deslocamento por botões,
  mouse e teclado, também na inspeção de DST e na comparação, que mostra a mesma
  área nos dois lados. A vista não altera plano, medidas nem exportação. Abrir
  outra arte volta ao ajuste.
- Soltar um único CDR, DXF ou PLT abre a arte; um DST abre a inspeção. DHE é recusado
  com explicação, sem descartar a arte atual.

## BL-011 — versão e executável único

- `Directory.Build.props` é a fonte única da versão (`MAIOR.MENOR.CORREÇÃO`).
  Ela aparece nos metadados .NET, no título da janela, no nome do executável
  e na tag. O CHANGELOG.md precisa de uma seção com texto para a versão.
- `tools/release_package.py` compila um commit em pasta limpa e gera um EXE
  autocontido para Windows x64, licenças, somas SHA-256 e notas. O EXE deve
  identificar a versão e o commit.
- O CI gera o EXE, abre, confere e fecha a janela, sem anexar nem publicar.
- A release sai sozinha depois do merge (BL-011, #23): começa quando o CI do push
  na main passa e publica o mesmo commit, se a versão ainda não tem tag. Versão já
  publicada termina sem erro e sem publicar. PR, fork, outra branch ou CI com
  falha não publicam.
- Antes de publicar, exige testes, conteúdo do pacote de QA e abertura do EXE
  aprovados. Sai como pré-lançamento. O disparo manual na main serve para
  recuperar uma falha e recusa tag existente.
- O número da versão é escolhido e revisado no PR; não há incremento automático.
  A release não homologa o uso na DAHAO A15.

## BL-015 — coerência na grade DST antes de salvar

- Os trajetos são quantizados na grade do DST (0,1 mm, empate afastando de
  zero). A sequência de avaliação usa os mesmos pontos do escritor. Não
  arredondar, recentrar ou aumentar densidade da simulação silenciosamente.
- Bloquear comprimento colinear sobreposto entre segmentos de **trajetos
  distintos** após quantização, incluindo segmentos oblíquos e coordenadas
  negativas. Contato em um extremo, cruzamento pontual e retorno no próprio
  trajeto não são sobreposição de comprimento; avaliação de acabamento,
  ligações e arremates permanece em BL-025/#38.
- A checagem usa intervalos e ordenação O(n log n) na grade inteira. Em
  caso de conflito, indicar os dois trajetos, comprimento coincidente e
  ajuste possível; trajetos colapsados também são recusados.
- O escritor rejeita deslocamentos acima de 12,1 mm por eixo, fixações
  cujo raio quantizado exceda esse limite e mais de 500.000 registros.
  Não alterar as opções do operador para contornar a rejeição.
- A simulação geométrica e CSV continuam disponíveis. Os dois fluxos DST
  codificam antes de abrir a escolha de destino, portanto não oferecem
  gravação de um DST inconsistente. A conferência visual dos bytes
  quantizados e do bastidor é BL-014/#27; não implica homologação física.

## BL-016 — diagnóstico de cobertura geométrica por contorno

- Sem modificar geometria, malha, paridade ou plano, verificar anéis simples
  e separar regiões preenchíveis (profundidade par) de buracos (ímpar),
  inclusive ilhas dentro de buracos. Contornos abertos são excluídos.
- Toque, cruzamento, coincidência, autointerseção ou fronteira numericamente
  incerta impedem classificar com segurança os anéis envolvidos; marcar
  os demais anéis do grupo de caixas sobrepostas como não classificados.
  Não inferir união. Grupos disjuntos continuam avaliáveis.
- Atribuir os centros de lantejoula/miçanga e os segmentos Tatami do plano
  existente à região preenchível mais interna. Contar posições de linha por
  trajeto atribuído pelo ponto médio do segmento horizontal. Uma linha que
  tangencia um vértice ou coincide com uma borda segue a paridade usada para
  gerá-la e não torna o contorno incerto. Para cada
  material ativo, região sem posição recebe aviso; buraco pela paridade
  não equivale a omissão. Não certificar densidade uniforme ou cobertura física.
- Se a análise atingir 20 milhões de passos, descartar classificações fechadas
  parciais e reportar diagnóstico incompleto, nunca presumir cobertura.
- Mostrar lista e prévia destacando contornos/regiões e permitir revisão
  antes de salvar qualquer CSV ou DST experimental. Aviso de omissões,
  exclusões ou incertezas exige ciência explícita para inspeção. Cancelar
  preserva arquivos; cada exportação exige nova revisão e mudança de arte ou
  parâmetros invalida plano e diagnóstico. BL-014 e BL-015 continuam ativos.

## BL-029 — escolha dos contornos a bordar

- A revisão de cobertura permite marcar um, alguns ou todos os contornos, pela
  lista, pela barra de espaço ou clicando na prévia. Todos começam marcados, e
  nesse caso plano, CSV e DST são idênticos aos de uma arte sem escolha.
- O cálculo usa sempre a arte inteira. Cada trajeto ou adorno pertence ao menor
  contorno fechado que o contém, e só os contornos marcados entram no plano.
  Desmarcar uma peça não desloca as outras, não preenche buraco e não avança
  sobre a vizinha. Isso vale também para peças que encostam ou se cruzam.
- Buraco pela paridade e caminho aberto não têm marcação: nada é gerado neles.
  "Não marcado" não é omissão nem incerteza. O contato com um vizinho continua
  avisado como ambíguo, mesmo que o vizinho não esteja marcado.
- Mudar a escolha bloqueia o salvamento até aplicar, simular e revisar de novo.
  Sem nenhum contorno marcado, não é possível aplicar nem salvar.
- A escolha vale para a arte aberta e se mantém ao mudar medidas ou materiais.
  Volta para todos ao abrir outra arte ou, com aviso, quando a simulação falha.
- Os materiais valem para todos os contornos marcados. O contorno importado não é
  alterado. O DST continua experimental.

## BL-044 — padrão e distâncias escolhidos na tela

- **Padrão das lantejoulas**: Automático, Fileiras horizontais, verticais, diagonais (45°) ou
  Acompanhar o contorno. Vale com lantejoulas e miçangas no contorno; fora disso, não aparece.
- Fora do automático, só entram fileiras na direção pedida, ou anéis. Elas podem se curvar um
  pouco e receber peças a mais nos vãos, mas não há troca por outro arranjo nem procura de
  posições livres, mesmo que cubram mais. O nome do padrão e a cobertura ficam na tela, sem aviso.
- Distância do furo da lantejoula até a linha: do mínimo da agulha (raio mais 0,4 mm ou um
  quarto da miçanga) até 2 mm além dele. Abaixo do mínimo, o cálculo é recusado. A posição das
  miçangas do contorno e a distância entre elas e as lantejoulas não dependem desse valor. Nas
  partes que ficam sem lantejoulas, entram miçangas extras.
- Barra e campo mostram o mesmo valor. A barra começa no mínimo da agulha para as peças
  escolhidas; o passo digitado abaixo dele é recusado com o motivo. No contorno, com a
  reserva do DST, a distância entre miçangas começa em 0,4 mm.
- Mudar o diâmetro aplica o passo sugerido e mantém o que foi afastado da linha além do mínimo.
- Mudar padrão, posição ou distância descarta a simulação. A arte nova volta ao automático e às
  miçangas preenchendo o desenho.
- Sem foco, a roda do mouse sobre um menu ou barra rola o painel e não muda o valor.

## BL-033 — visão realista na prévia

- **Realista** é uma caixa de seleção na barra da prévia da tela principal, que cabe em
  uma linha na janela mínima. Começa desligada e só fica disponível com resultado. Sem
  ele, vale a visão técnica. A escolha se mantém até fechar o programa.
- As peças têm o diâmetro e a posição do plano. Cor, brilho, furo, forma de barril e
  espessura da linha são ilustrativos: não vêm da arte nem do material.
- A luz vem sempre do alto, à esquerda, para qualquer direção da peça. A miçanga mostra
  volume, pontas chanfradas, boca do furo e sombra (BL-038).
- Em cadeia, cada lantejoula cobre a anterior e a linha liga os furos. Nas miçangas, a
  linha passa por dentro e, nas pontas da cadeia, vai até o ponto de fixação do DST. Na
  malha comum, a linha de fixação não aparece, porque o lado só é escolhido ao salvar.
- Os contornos fechados ficam sob as peças, mas não aparecem onde há miçangas no
  contorno. O caminho aberto continua tracejado, por
  cima de tudo. A legenda mostra as peças como na prévia.
- Com muitas peças na tela, cópias por direção mantêm a aparência.
- Desligar a opção devolve a visão técnica idêntica. Cálculo, CSV, DST, quantidades e
  conferências não mudam. Valem as metas de resposta da BL-022.

## BL-032 — tela principal com etapas, cartões e menus

- As etapas Desenho, Materiais, Conferir e Salvar ficam no alto, fora da rolagem.
  Conferir só termina quando o operador fecha a revisão de cobertura ou continua
  dela para salvar. Simular não basta. Mudar material, medida ou arte a reabre.
- Cada material tem um cartão com chave e medidas em mm. A chave é uma caixa de
  seleção: Espaço alterna, e a posição e o ✓ indicam o estado além da cor.
- **Converter para bordadeira…** e os comandos abaixo dele ficam fora da rolagem.
  **Gerar simulação** e **Revisar cobertura…** dividem o mesmo lugar: o segundo
  aparece quando há resultado.
- **Ferramentas** e **Mais opções** são menus nativos com os comandos restantes. O
  menu de salvamento diz por que um arquivo não está disponível.
- Quantidades por material ficam em cartões. A legenda mostra só o que há na prévia.
  Em janela estreita, os cartões mostram só o número e o nome, para não tirar altura
  da prévia.
- Em alto contraste, as cores são as do Windows. O aviso Experimental não some.
- Cálculo, CSV, DST e conferências antes de salvar não mudam.

## BL-031 — tela de adornos com botões

- O código de cada material é marcado nas saídas A, B, C e D, que somam o valor de
  1 a 15 mostrado ao lado. As 15 combinações continuam possíveis, e o DST gerado
  para o mesmo código e lado é idêntico.
- O lado do primeiro ponto tem quatro botões e uma só escolha por material. No modo
  em cadeia da BL-030, ele não aparece.
- Nada vem marcado nem é lembrado. A linha de situação diz o que falta marcar, se os
  códigos são iguais (recusados) ou se há saída em comum (exige confirmação).
- Equipamento, firmware e dosador ficam recolhidos, porque não alteram o arquivo nem
  são salvos. Valem as regras da BL-017.
- Símbolo e cor de cada material são os da legenda da prévia. A situação usa também
  símbolo e texto, e o alto contraste mantém as cores do Windows.

## BL-030, BL-034 a BL-037, BL-039 e BL-043 — miçangas no contorno com lantejoulas sobrepostas

- Opção desligada por padrão. Desligada, plano, CSV e DST são idênticos aos anteriores.
- As miçangas ficam centradas nas linhas que limitam a área bordada, inclusive a
  de um buraco. Há uma peça em cada canto (curva acima de 30° entre segmentos) e em
  cada ponta arredondada (curva de 50° ou mais no comprimento de uma peça, com trechos
  mais retos dos dois lados). O passo entre dois cantos é regular: diâmetro mais a maior
  entre folga e reserva (0,4 mm), ou um pouco mais para fechar o trecho.
- Onde linhas de contornos diferentes se encostam, a forma de maior área recebe a
  fileira contínua, e as outras dividem por igual o trecho entre as peças já postas.
- Duas miçangas nunca ficam a menos de um diâmetro (mais a reserva). Uma linha
  comum a duas peças recebe uma só fileira. Onde duas linhas ficam próximas demais
  para duas fileiras dentro do bordado, como em uma haste, uma fileira no meio cobre as
  duas; no vão vazio entre duas formas, a peça fica na linha. Cantos a
  menos de uma peça de distância dividem uma só, no meio deles.
- Partes estreitas demais para uma lantejoula, em peça bordada: se faltar até 40%
  do diâmetro da miçanga de cada lado (BL-043), as miçangas das duas linhas se afastam
  e a lantejoula cabe. Se faltar mais, elas se aproximam até os mesmos 40%, ainda
  sobre a linha, para fechar o vão. Com outra linha logo atrás, o afastamento só passa de
  um quarto do diâmetro se sobrar dela até a miçanga 1,1 vez a distância mínima entre
  miçangas. Ao lado de um vão do contorno, a miçanga afastada sem lantejoula por perto
  volta para a linha, se isso não descobrir o fundo.
- O recheio de cada peça do desenho prefere a ordem. Primeiro o programa testa
  fileiras retas em várias direções e anéis que acompanham o contorno sem o tremor
  dele. Onde sobra vão, a fileira se curva em conjunto: uma peça sai do lugar e as
  vizinhas acompanham. Sair do alinhamento tem um custo, que diminui a cada tentativa, e
  peças a mais entram onde ainda falta. Entre os arranjos, pesam o fundo coberto, o maior
  vão e o alinhamento. A procura para no primeiro nível que cobre 98% do fundo entre as miçangas
  sem deixar um vão concentrado (mais de 7% da área de uma lantejoula).
  Com o fundo já coberto, ela não passa do segundo nível de flexibilidade.
- Se nenhum nível basta, o programa procura também posições livres. O arranjo ordenado
  ainda vence se cobrir 98% e perder no máximo 2 pontos percentuais, ou 1 ponto abaixo de
  98%, sem vão maior que 12% de uma lantejoula, salvo se o arranjo livre tiver um igual ou maior.
- A ordem de fixação é decidida da última peça para a primeira, para nenhum ponto
  atingir peça já colocada, e segue a fileira ou o anel sempre que possível. A busca é determinística: a mesma arte dá o mesmo resultado. Em arte muito
  detalhada, só fileiras horizontais são testadas.
- Depois das lantejoulas, miçangas do contorno perto de um vão podem deslizar pela
  linha, saindo dela no máximo 10% do diâmetro, e miçangas extras entram onde cobrem ao menos um quarto da
  própria área. As extras vêm por último, cada uma presa sozinha.
- Onde falta pouco para caber mais uma (BL-041), as miçangas próximas abrem espaço: as do
  contorno deslizam pela linha, até um diâmetro por vez, e as extras andam livres. A mudança só
  vale se todas as distâncias mínimas forem mantidas, se cobrir ao menos um décimo da área de
  uma peça e se não abrir no contorno um vão maior que 1,6 vez a distância mínima. Abaixo
  de cerca de 4,2 mm, com miçanga de 2 mm, cabem só duas fileiras.
- Em faixa estreita, a miçanga que não cabe aproximada da linha em frente entra mais perto da
  própria linha.
- Referência: 95 a 98% do fundo coberto com qualquer lantejoula. O fundo é a área
  escolhida a mais de meia miçanga das linhas, com as partes estreitas incluídas. A
  tela mostra a porcentagem, sem arredondar para cima, e ao lado a cobertura com a
  borda: a mesma conta em toda a área escolhida, até a linha, com os vãos entre as
  miçangas (BL-040). Nas duas, cada peça conta como um círculo. A referência e o aviso
  valem só para o fundo. Não há aviso pelo tamanho da
  lantejoula, e o programa não a troca. Partes mais estreitas que a peça ou que duas
  miçangas podem impedir a referência.
- O passo informado é o maior desejado. O usado fica entre o mínimo e ele, para a
  fileira terminar na borda. Só onde nada mais cabe a distância é maior.
- Escolher uma peça do desenho não altera o recheio de outra, exceto pelas miçangas
  de linhas que se tocam.
- O furo da lantejoula fica a pelo menos o raio dela mais 0,4 mm (ou um quarto da
  miçanga, se for maior) das linhas da arte e do furo das miçangas. A distância até
  a linha só diminui no trecho em que as miçangas se afastaram, na mesma medida, e só
  para a peça do desenho de que se afastaram. Isso vale para cada linha: se uma miçanga
  ao lado do ponto ficou para dentro, a distância ali é a inteira; até o furo das miçangas, nunca. A borda
  entra um pouco sob a miçanga, colocada depois. A folga entre peças vale só entre
  miçangas.
- Passo mínimo: raio da lantejoula + 0,4 mm. Com menos, a agulha atingiria a peça
  já colocada, e o cálculo é recusado. Passo sugerido: 75% do diâmetro, sem ficar
  abaixo do mínimo. A tela aplica o sugerido quando o diâmetro muda, e o operador
  pode alterá-lo. Um passo maior que a lantejoula é aceito com aviso de vazios, e as
  peças continuam separadas: não há acabamento.
- A cobertura é testada em desenhos sintéticos. `Tests/FillCoverageTests.cs`: 98% do
  fundo com lantejoulas de 2 e 3 mm, nenhum lugar onde caiba uma peça com metade ou
  mais descoberta (2 a 4 mm) e no máximo 8% das linhas sem miçanga.
  `Tests/AnySizeTests.cs`: sete formas de 40 e 55 mm com lantejoulas de 2 a 5 mm; cada
  caso cobre ao menos 92% do que uma lantejoula alcança sem quebrar as distâncias, e a
  média passa de 96%. `Tests/TidyFillTests.cs`: miçangas alinhadas com a linha,
  distância igual ao lado de outra linha, fileira contínua na forma maior, miçanga na
  ponta arredondada, sequência em anéis ou fileiras, cobertura mínima de 97%, nenhum vão concentrado em
  formas simples, anéis com ao menos 85% das peças alinhadas em um círculo de borda tremida e
  média de 80% em pétalas. É a geometria planejada, não o resultado físico.
- No DST, cada peça é presa pelo furo: ponto logo além da borda, em direção à
  próxima, volta ao furo e nova peça por cima. Uma fileira ou um trecho de contorno
  é uma cadeia dentro de um só modo especial; entre cadeias há salto convencional.
  O lado do primeiro ponto não se aplica. Nenhum ponto atinge peça já colocada.
  Gravação e conferência fazem a mesma conta da fixação, para arredondar igual em
  direções inclinadas.
- A cobertura conta cada miçanga no contorno em que foi colocada; estar sobre a
  linha não é incerteza. A escolha da BL-029 vale também neste modo.
- Não há corte ou arremate. Códigos, fixação e
  dosadores continuam sem evidência física (#6).

## BL-025 — sequência e ligações do DST experimental

- Revisar os registros reais em memória, no diálogo comum de conferência
  antes de escolher o destino. Contar pontos de costura, deslocamento
  de costura, grupos de saltos convencionais contíguos, comprimento de
  cada grupo, origem/destino e primeiros/últimos pontos. Separar a
  aproximação inicial das ligações após o primeiro ponto.
- Saltos após costura podem exigir avaliação do fio. Não inferir cortes,
  arremates, troca de linha/agulha ou quantidade física de aplicações a
  partir dos registros especiais, alternâncias ou mudanças de cor.
- A checagem de contagem do perfil considera os pontos Tatami quantizados
  sem duplicatas consecutivas e a entrada da primeira fixação antes do
  primeiro evento especial; não equivale a verificação evento a evento
  (BL-018/#31). Incompatibilidades ficam explícitas na revisão.
- Todo arquivo segue experimental, sem perfil homologado. Registrar por
  arquivo, material, equipamento, mapeamento e resultado de acabamento
  observado no protocolo BL-006. Não acrescentar comandos de máquina
  nesta etapa nem alterar o escritor.
- Registrar, para cada arquivo, as operações do perfil. A coluna de homologação
  permanece "Não" até existir evidência da #6 vinculada ao arquivo e ao perfil.

| Operação | Linha | Adornos | Misto | Homologada |
| --- | --- | --- | --- | --- |
| Costura | gerada | gerada (fixação) | gerada | não |
| Salto entre trechos | gerado | gerado | gerado | não |
| Aplicação de adornos | — | gerada pelo código declarado | gerada pelo código declarado | não |
| Corte de fio | não gerado; avaliar cada ligação após costura | idem | idem | não |
| Arremate | não gerado; avaliar início e fim de cada trecho | idem | idem | não |
| Troca de linha ou agulha | não gerada | não gerada | não gerada; conferir entre Tatami e adornos | não |

- As quantidades de corte e arremate são locais a avaliar, não comandos do arquivo.
  Sequência inconsistente ou mudança de cor sempre pede conferência do operador.


## BL-022 — cancelamento cooperativo (primeiro recorte)

- Importação DXF/PLT, cálculo de comparação, geração Tatami/adornos e
  diagnóstico de cobertura recebem um token cooperativo; preservar unidades,
  limites, ordem e validação existentes. Verificar cancelamento durante leitura,
  subdivisão, malha, classificação e antes de publicar o resultado.
- Uma única operação ativa; o botão Cancelar operação solicita interrupção
  e permanece desabilitado até o worker terminar. Parâmetros e ações que
  substituem a arte ficam bloqueados durante o trabalho; fechar a janela
  durante trabalho solicita interrupção quando disponível e exige nova tentativa
  após o término. Não descartar controles antes da conclusão.
- Importação cancelada mantém arte/plano vazios; geração cancelada não publica
  plano ou cobertura parcial. Comparação cancelada não abre o resultado.
- CSV usa o plano atual e grava fora da thread gráfica; token verificado
  antes e durante escrita e antes da transferência sem sobrescrita. O arquivo
  temporário desta tentativa é removido ao cancelar; após a última verificação que inicia a transferência definitiva, uma
  solicitação tardia não desfaz um salvamento concluído.
- Neste recorte a codificação/verificação DST e a inspeção DST continuam
  sem cancelamento cooperativo. Modais não são interrompidos, apenas cancelados
  normalmente pelo operador. Medições de desenho da prévia, redimensionamento,
  DPI e ciclos interativos Windows ainda são pendentes em #35/#34.


## BL-022 — resposta das prévias

- As prévias do plano, da comparação e do DST guardam a última imagem.
  Repintar sem mudança copia a imagem. O conteúdo do desenho e as opções
  de exibição fazem parte da chave: mudou qualquer um, redesenhar na hora e
  nunca mostrar a imagem anterior.
- Quando só o tamanho muda e o desenho leva mais de 30 ms, mostrar a
  imagem ajustada e redesenhar uma vez, 150 ms após o último tamanho. A
  imagem final é idêntica à de um desenho novo no mesmo tamanho.
- Metas no CI Windows: repintar em até 50 ms, passo de redimensionamento
  em até 100 ms e voltar ao estado livre em até 500 ms após cancelar o
  cálculo. O primeiro desenho após um cálculo não tem meta e ainda ocupa
  a janela. Medidas e limites em docs/BL022_PREVIA.md.

## BL-021 — regressão automatizada da interface Windows (recorte 1)

- Projeto de QA separado (`UiTests`) executa a janela e os controles WinForms
  reais na thread STA, usando o exemplo sintético e arquivos temporários de QA.
  Exercita estado inicial, importação, sete combinações de materiais, reserva,
  invalidação por parâmetro/nova arte, recusa de arquivo inválido depois de
  válido e reabertura. Não grava arquivo DST nem opera dosadores.
- Aciona os botões de exportação para conferir cancelamento nos diálogos de
  cobertura e de adornos, ausência de códigos predefinidos, recusa de códigos
  iguais e aviso textual sobre ausência de evidência de validação. A seleção
  programática de códigos nessa suíte não representa configuração física.
- Verifica nome acessível e possibilidade de seleção por Tab dos controles
  principais e de dosador. Não equivale a navegação real por teclado/leitor
  de tela. A escolha do segundo arquivo aciona a continuação de importação
  após o diálogo nativo; diálogos nativos e ações de comparação/inspeção não
  são exercitados integralmente neste recorte.
- CI Windows executa a suíte de UI sem suprimir os testes existentes.
  Registrar OS, commit, DPI e área útil observados; timeout explícito e
  falhas não são convertidas em sucesso. Homologação em sessão Windows
  interativa, DPI 100/125/150%, foco, tamanho mínimo, capturas e arquivos reais
  de QA continuam pendentes em #34 e #6.


## BL-021 — teclado, escala e acesso aos controles (recorte 2)

- O fluxo do exemplo até a conferência do bastidor funciona só com Tab, espaço,
  setas e Esc, na janela mínima. Todo controle habilitado da janela principal é
  alcançado por Tab, e o controle com foco fica visível.
- As medidas das janelas valem em 100% e acompanham a escala do Windows. Nenhuma
  janela abre maior que a área útil da tela; o diálogo de adornos passa a rolar
  quando atinge esse limite. A escala é lida ao iniciar o programa: mudá-la com
  ele aberto exige reiniciar.
- Em tamanho normal e mínimo, controles não são cortados na horizontal nem
  sobrepostos, textos quebram em linhas visíveis e não há rolagem horizontal.
  A lista e a prévia mantêm altura utilizável.
- O CI Windows executa essa conferência em 100% (1024×768), 125% (1366×768) e
  150% (1920×1080), e falha se a escala pedida não foi aplicada. As capturas
  usam somente desenhos sintéticos e não são publicadas pelo CI.
- Não cobre leitor de tela, alto contraste, seletores nativos de arquivo nem
  mudança de monitor. Essas conferências são manuais, em Windows cliente.

## BL-022 — cancelamento cooperativo de DST (segundo recorte)

- Inspeção, codificação dos dois perfis, leitura e revisão prévia de DST
  recebem o token da operação. Cancelar antes da conferência exibida não
  abre o diálogo de destino; diálogos modais mantêm seu próprio Cancelar.
- A gravação e a releitura do temporário BL-018 ocorrem no worker, com
  conferência independente e sem sobrescrita. Cancelamento antes da última
  verificação que inicia a transferência tenta remover somente o temporário
  da tentativa, sem ocultar a falha original. Após esse ponto, não desfazer salvamento concluído.
- As regras do escritor, leitor, bastidor, sequência e verificador permanecem
  inalteradas; nenhuma autorização física. Uma chamada isolada de IO ou
  ordenação pode terminar antes de observar o token. #35 ainda exige medir
  pintura, redimensionamento e latência em sessão gráfica Windows.

## BL-022 — regressão da interface ao cancelar (terceiro recorte)

- O runner WinForms usa o importador PLT real; um adaptador somente de
  teste retém a arte já lida até o teste liberar o resultado, inclusive
  depois do pedido de cancelamento. Não usa atrasos aleatórios para provocar
  a corrida e não altera o código de produção.
- Em dois ciclos com plano previamente válido, testa o botão Cancelar e
  o fechamento durante a importação. Exige token sinalizado, controles
  ocupados até a conclusão do worker, recusa do resultado tardio, mensagem
  textual, ausência de exportações obsoletas e nova importação/simulação.
- A execução é obrigatória no runner Windows; build cruzado não comprova
  comportamento gráfico. Não substitui medição de pintura, zoom ajustado,
  importação típica/densa ou cancelamento interativo na estação do operador.
