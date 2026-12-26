# BL-005 — Evidência estática do formato DHE (recorte 1)

**Estado: parcial. Não é especificação de DHE nem autorização para gerar arquivos.**
Escopo: uma amostra DHE autorizada pelo proprietário, identificada aqui como
amostra A; uma amostra DST diferente (B). O proprietário informou que ambas
funcionam na Sun Special com controladora DAHAO A15, firmware 8.0.0.4656;
não houve execução ou observação da máquina nesta investigação.
Os desenhos, bytes brutos e relatórios privados não são versionados.
O auditor disponibilizado abaixo calcula o SHA-256 da entrada local.

## Evidência A — DHE

Arquivo de 5.312 bytes (0x14c0), 223 bytes zero e entropia global de
5,3375 bits/byte. Não começa pela assinatura textual `LA:` do DST.
Não foi reconhecido como BMP ou formato convencional pelo utilitário `file`.
Entropia descreve distribuição dos bytes e não estabelece criptografia,
compressão ou finalidade.

| Região (fim exclusivo) | Medição observada | Interpretação ainda não demonstrada |
| --- | --- | --- |
| 0x10–0x14 | u32 little-endian = 20 | Possível contagem da tabela seguinte. |
| 0x1c–0x58 | 60 bytes; 20 grupos de 3 distintos | Configuração/paleta candidata, ordem dos componentes desconhecida. |
| 0x58–0x100 | 168 bytes zero | Reserva ou dados vazios possíveis. |
| 0x100–0x140 | 64 bytes; 59 valores distintos; entropia 5,8438 | Natureza e finalidade desconhecidas. |
| 0x140–0x528 | 1.000 bytes; 500 pares iguais | Região repetitiva, sem semântica atribuída. |
| 0x528–0x532 | 10 bytes; cinco pares iguais entre si | Outra região repetitiva. |
| 0x532–0x538 | Seis bytes, dois grupos de 3 distintos | Transição candidata. |
| 0x538–0x14aa | 3.954 bytes; 1.318 grupos de 3, 931 grupos distintos | Estrutura periódica candidata, não comandos decodificados. |
| 0x14aa–0x14c0 | 22 bytes; últimos oito zero | Sufixo candidato, não terminador comprovado. |

A divisão em três lanes no intervalo 0x538–0x14aa tem distribuição desigual:
a primeira possui **8** valores distintos, a segunda 42 e a terceira 44.
Cada lane contém 1.318 bytes. Entropias respectivas: 2,9519 / 4,7883 / 5,1496
bits/byte. Isso é compatível com um campo categórico e outros campos variáveis,
mas não demonstra significado, ordenação, escala, coordenadas, número de
pontos ou dosador. Nem o valor de 20 nem os oito valores distintos podem
ser interpretados como quantidade de agulhas, lantejoulas ou dispositivos.

## Evidência B — DST diferente, não par de exportação

Em B, o cabeçalho declara ST=29.490, mas o corpo tem 92.430 registros
de três bytes até o fim (exclui cabeçalho de 512 bytes e byte 0x1a final).
Encontramos 18 registros de mudança de modo sob interpretação DST convencional
e 62.940 registros de salto de deslocamento zero dentro do modo, todos em
6.294 grupos de dez. A diferença entre registros físicos e ST é 62.940.
Não inferir número de aplicações, canal, slot ou significado da repetição,
nem transferir esse padrão para DHE. A e B são desenhos diferentes.

## Referências externas

- [Wilcom — DHE em EmbroideryStudio 2025](https://docs.wilcom.com/embroiderystudio/27/en/OnlineHelp/Release/rn-27-notes/rn-27-notes-24.htm):
  confirma suporte a DHE para controladoras Dahao, múltiplas lantejoulas e
  miçangas; alerta sobre compatibilidade de arquivos de terceiros.
- [Wilcom — Export Dahao DHE Files](https://wilcom.com/embroiderystudio/export-dahao-dhe-files/):
  descreve formato nativo e atribuição de agulhas, sem especificar layout.
- [Wilcom — formatos de lantejoulas](https://docs.wilcom.com/embroiderystudio/28/en/OnlineHelp/Mixed/sequin_basics/sequin_basics-4.htm):
  distingue Dahao multi-sequin DST de DST convencional e indica que o
  controlador deve ser configurado de acordo com os dispositivos instalados.
  Não é especificação binária de DHE.

Nenhuma destas fontes confirma os offsets observados em A.

## Reprodução local

O auditor Python não altera a entrada, não extrai conteúdo executável,
não interpreta comandos e não produz arquivos de máquina. A saída JSON
contém hash, tamanhos e estatísticas agregadas; manter local. Todas as
regiões são explicitamente selecionadas, não detecção universal de DHE.

```bash
python3 tools/inspect_dhe.py /caminho/amostra.dhe \
  --u32le 0x10 \
  --region 0x1c:0x58:3 --region 0x58:0x100:1 \
  --region 0x100:0x140:1 --region 0x140:0x528:2 \
  --region 0x528:0x532:2 --region 0x532:0x538:3 \
  --region 0x538:0x14aa:3 --region 0x14aa:0x14c0:1
python3 -B -m unittest discover -s .agent/tests -p test_dhe_evidence.py
```

Não executar o comando com offsets fixos em outra amostra presumindo
mesma estrutura; comparar tamanhos, limites e grupos primeiro.

## Critérios antes de implementar BL-007

Adquirir amostras produzidas por ferramenta licenciada ou pelo fornecedor,
com desenho sintético conhecido e configuração registrada. Não requer
modificar o software de origem. Priorizar três casos mínimos:

1. Desenho de linha simples, em DHE e DST da mesma origem e mesmas opções,
   acompanhados de dimensões, número de pontos e configurações documentadas.
2. Variação controlada do mesmo desenho com uma única alteração conhecida
   de posição ou dimensões, para observar quais regiões respondem.
3. Mesmo desenho em versão de referência com lantejoulas, acompanhado de
   contagem e associação de dispositivo conforme ficha do fornecedor.

Para cada par, preservar originais, registrar SHA-256, versão da ferramenta,
controladora/firmware, dimensões, opções e resultado de leitura. Confirmar
estrutura em amostras adicionais antes de declarar qualquer campo. Os dados
devem esclarecer unidades, origem, sinais, contagem, limites, eventos,
integridade e regra de finalização. Nenhuma análise aqui contorna
licenciamento, nem faz modificações em executáveis.

- [x] Evidência observacional inicial da amostra A; hipóteses e limites.
- [x] Referências oficiais distinguem DHE de DST multi-sequin.
- [ ] Pares de amostras comparáveis e anotados.
- [ ] Campos e comandos comprovados, sem dependência de suposições.
- [ ] Decodificador independente, testes negativos e especificação validada.
- [ ] Validação controlada com operador (BL-006).

O [recorte 3](DHE_DECODE_BL005.md) demonstra a leitura dos deslocamentos da amostra A.

A issue BL-005 permanece aberta. BL-007 não deve emitir DHE antes dos
critérios acima. Não carregar arquivos experimentais na máquina.
