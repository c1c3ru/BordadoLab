# BL-005 — Leitura dos deslocamentos DHE (recorte 3)

**Estado: regras de leitura demonstradas em uma única amostra, só com linha. Não é a
especificação do DHE e não autoriza gerar arquivos (#7).** Complementa os recortes
[1](DHE_EVIDENCE_BL005.md) e [2](DHE_MATERIAL_CORRELATION_BL005.md). O desenho, seu
conteúdo e os bytes da amostra continuam privados.

## Resultado

A região 0x538–0x14aa da amostra A contém 1.318 registros de três bytes:
`código, X, Y`. Lidos com as regras abaixo, formam um texto legível em ponto cheio,
com letras fechadas e alinhadas. O recorte 1 não atribuía significado a essa região.

### Código: sinais e variante

| Variante 0 | Variante 1 | Sinal X | Sinal Y |
| --- | --- | :---: | :---: |
| 0x6e | 0xa9 | − | + |
| 0x96 | 0xae | + | + |
| 0xc8 | 0xdd | + | − |
| 0x76 | 0x8e | − | − |

Supondo que o texto não esteja espelhado, os sinais só podem estar todos invertidos,
o que gira o desenho em 180°.

### X e Y: soma em 6 bits

`medida = ((byte − base) mod 64) + (byte & 0x40)`

As bases são 0x27 e 0x14. X usa 0x27 e Y usa 0x14 nos registros 0 a 553; a partir do
554 é o contrário. A troca coincide com o único salto longo (registro 553, com o bit 6
ligado). O que provoca a troca não foi demonstrado.

### Variante: depende da sequência

Chame de `iguais` os quadrantes em que X e Y têm o mesmo sinal e de `canto` o
quadrante (+, −). Entre os registros i−1 e i, contados do início da região:

`v[i] ^ v[i−1] = 1 ^ iguais[i] ^ iguais[i−1] ^ (i ímpar e canto[i] ≠ canto[i−1])`

Não altera o desenho. Pode servir como conferência; a finalidade não foi demonstrada.

## Evidência

| Verificação | Resultado |
| --- | --- |
| Sinais: busca nas 128 combinações por eixo, em cada parte separada | as duas partes escolhem a mesma tabela, em X e em Y |
| Variante: regra obtida em uma parte e aplicada na outra | 753 de 753 e 551 de 551 |
| Registros fora das regras | nenhum em 1.318 |
| Valor inicial e final | registro 0 e bytes após 0xf5 (0x14aa) equivalem a (0, 0) |
| Módulo 64, em 15 registros | alinha as letras; as alternativas "valor absoluto" e "sinal oposto" as deformam |

### Resultado descartado

Um ajuste com sinais dependentes da paridade parecia melhor pelo critério numérico, mas
só alternava o sentido a cada passo, sem usar o código. Foi descartado. O critério de
ponto cheio sozinho não basta; a repetição entre as duas partes é a evidência principal.

## Lacunas

- Escala: 1 unidade = 0,1 mm é provável pela densidade do ponto cheio, mas falta conferir
  com a medida real do desenho.
- Orientação: ambiguidade de 180°.
- Troca das bases: um único caso. Outra amostra pode ter outras bases ou códigos.
- Limites da região: não foi achada contagem ou deslocamento no cabeçalho. Os 64 bytes de
  0x100, os pares repetidos de 0x140–0x532 e 0x532–0x538 seguem sem explicação.
- 0xf5 parece marcar o fim. Troca de cor, corte, parada, salto, lantejoula e miçanga não
  aparecem de forma reconhecível nesta amostra.
- Os códigos podem ser específicos deste arquivo ou da ferramenta que o gerou.

## Reprodução local

```bash
python3 tools/decode_dhe.py /caminho/amostra.dhe --start 0x538 --end 0x14aa --swap 554 --svg previa.svg
python3 -B -m unittest discover -s .agent/tests -p test_dhe_decode.py
```

O leitor não altera a entrada, não gera DHE e para no primeiro registro fora das regras.
Manter a prévia fora do Git.

## Próxima evidência necessária

1. Medida real e número de pontos do desenho da amostra A.
2. Um segundo DHE só com linha, para testar bases, códigos e limites.
3. O mesmo desenho em DHE e DST, da mesma origem.
4. Um DHE com lantejoulas ou miçangas, com a contagem por dispositivo.

A issue #5 permanece aberta e #7 continua bloqueada.
