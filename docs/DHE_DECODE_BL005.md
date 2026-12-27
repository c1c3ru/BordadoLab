# BL-005 — Leitura dos deslocamentos e adornos DHE (recortes 3 e 4)

**Estado: regras de leitura demonstradas em três amostras: A, só com linha, e B1 e B2,
com lantejoulas e miçangas. Não é a especificação do DHE e não autoriza gerar arquivos
(#7).** Complementa os recortes
[1](DHE_EVIDENCE_BL005.md) e [2](DHE_MATERIAL_CORRELATION_BL005.md). O desenho, seu
conteúdo e os bytes das amostras continuam privados.

O recorte 4 **corrige o recorte 3**: a medida usa módulo 61, não 64.

## Resultado

A região 0x538–0x14aa da amostra A contém 1.318 registros de três bytes:
`código, X, Y`. Lidos com as regras abaixo, formam um texto legível em ponto cheio,
com letras fechadas e alinhadas. O recorte 1 não atribuía significado a essa região.
Em B1 e B2, a região equivalente começa em 0x561 e 0x564 e forma o desenho que o
proprietário mostrou em imagem, com as mesmas peças.

### Código: sinais e variante

| Variante 0 | Variante 1 | Sinal X | Sinal Y |
| --- | --- | :---: | :---: |
| 0x6e | 0xa9 | − | + |
| 0x96 | 0xae | + | + |
| 0xc8 | 0xdd | + | − |
| 0x76 | 0x8e | − | − |

Esta tabela é só da amostra A. Cada arquivo tem os próprios códigos, sempre dois por
quadrante nas três amostras. Supondo que o texto de A não esteja espelhado, os sinais só
podem estar todos invertidos, o que gira o desenho em 180°.

### X e Y: soma em módulo 61

`medida = (byte − base) mod 61`, para bytes de 0 a 60.

As duas bases mudam de arquivo para arquivo. O primeiro registro da região vale (0, 0) e
por isso as revela. O fim do arquivo repete o mesmo par, seguido de oito zeros.

As bases de X e Y trocam entre si no registro seguinte a um salto longo em que só um dos
eixos é longo (A: registro 554; B2: 1097). Em B2, dois saltos com os dois eixos longos
não provocaram troca. Com uma troca, o par do fim do arquivo também aparece trocado.

### Adornos

Dois códigos de cada arquivo B não deslocam: aplicam uma peça na posição atual. Lidos
com a mesma regra, os valores de X e Y formam o tipo:

| Medidas | Peça |
| --- | --- |
| (6, 2) | lantejoula |
| (10, 1) | miçanga |
| (0, 0) | nenhuma; aparece uma vez por código |

A atribuição vem da comparação com a imagem. Não se sabe se (6, 2) e (10, 1) dependem
do tamanho da peça ou do dosador.

### Variante: depende da sequência

Chame de `iguais` os quadrantes em que X e Y têm o mesmo sinal e de `canto` o
quadrante (+, −). Entre os registros i−1 e i, contados do início da região:

`v[i] ^ v[i−1] = 1 ^ iguais[i] ^ iguais[i−1] ^ (i ímpar e canto[i] ≠ canto[i−1])`

Vale na amostra A. Em B1 e B2, a mesma regra acerta só cerca de 80% dos pares, portanto
está incompleta. Não altera o desenho. Pode servir como conferência; a finalidade não foi
demonstrada.

## Evidência

| Verificação | Resultado |
| --- | --- |
| Sinais: busca nas 128 combinações por eixo, em cada parte separada | as duas partes escolhem a mesma tabela, em X e em Y |
| Variante: regra obtida em uma parte e aplicada na outra | 753 de 753 e 551 de 551 |
| Registros fora das regras | nenhum em 1.318 |
| Valor inicial e final | registro 0 e bytes após 0xf5 (0x14aa) equivalem a (0, 0) |
| Bytes 61, 62 e 63 | nunca aparecem em X ou Y, em cerca de 4.600 registros das três amostras |
| Medidas ausentes em B1 | com módulo 64, faltam 17, 18 e 19 em Y; com módulo 61, não |
| Adornos em B1 e B2 | todos os registros desses códigos têm uma das três medidas da tabela |
| Posição das lantejoulas | diferença mediana de 0,08 mm em relação à imagem, com 1 unidade = 0,1 mm |

### Resultados descartados

O recorte 3 usava `((byte − base) mod 64) + (byte & 0x40)`. O erro de 3 unidades só
aparecia nos 15 registros em que a conta dava a volta, e o texto continuava legível. A
parcela para valores longos também não se sustenta: em B2, ela afasta partes do desenho.

Um ajuste com sinais dependentes da paridade parecia melhor pelo critério numérico, mas
só alternava o sentido a cada passo, sem usar o código. Foi descartado. O critério de
ponto cheio sozinho não basta; a repetição entre as duas partes é a evidência principal.

## Lacunas

- **Valores longos (61 ou mais): sem regra.** Em B2, os encaixes medidos no desenho são
  de cerca de 74 para o byte 69 (X), 66 para o byte 79 (Y) e 65 para o byte 64 (Y).
  O leitor para nesses registros; a medida pode ser informada com `--long`.
- Escala: 1 unidade = 0,1 mm é coerente com a imagem, mas falta conferir com uma peça real.
- Orientação: ambiguidade de 180° em A. Em B1 e B2, X e Y ficam trocados em relação à imagem.
- Origem dos códigos e das bases de cada arquivo: desconhecida. Sem ela, não há como gerar.
- Outros códigos aparecem no início, no fim e em um ponto de B2, em geral com valores
  longos. Podem ser saltos; não foi demonstrado.
- Os 16 bytes antes de 0x148 diferem entre B1 e B2. Podem ser uma conferência do conteúdo.
- Limites da região: não foi achada contagem ou deslocamento no cabeçalho. Os 64 bytes de
  0x100, os pares repetidos de 0x140–0x532 e 0x532–0x538 seguem sem explicação.
- 0xf5 encerra a amostra A, mas em B1 é um código de adorno: não é um marcador fixo.
  Troca de cor, corte e parada não foram reconhecidos.

## Reprodução local

```bash
python3 tools/decode_dhe.py /caminho/amostra.dhe --start 0x538 --end 0x14aa --swap 554 --long 553=4,82 --svg previa.svg
python3 -B -m unittest discover -s .agent/tests -p test_dhe_decode.py
```

A medida do registro 553 é só uma estimativa: ela afeta a distância entre as duas partes.
Para outro arquivo, informe os códigos com `--codes ++=..,..` (um por quadrante; use
`--codes=-+=..` quando começar com hífen) e `--marks ..,..` para os adornos.

O leitor não altera a entrada, não gera DHE e para no primeiro registro fora das regras.
Manter a prévia fora do Git.

## Próxima evidência necessária

1. O mesmo desenho em DHE e DST, da mesma origem, com partes bem afastadas (saltos longos).
2. O mesmo desenho exportado duas vezes, para ver se códigos e bases mudam.
3. Desenhos mínimos: um ponto, uma lantejoula, uma miçanga, uma troca de cor e um corte.
4. Peças de tamanhos diferentes, para saber o que (6, 2) e (10, 1) representam.

A issue #5 permanece aberta e #7 continua bloqueada.
