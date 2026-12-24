# BL-008 — Comparação visual DXF/PLT

Na janela principal, clique **Comparar DXF e PLT…**, selecione os dois
desenhos e aguarde o cálculo. A janela de comparação usa os mesmos
parâmetros de preenchimento configurados na janela principal, informa
os limites e as contagens de cada desenho e permite alternar contornos,
Tatami e lantejoulas. O desenho principal e seus planos ficam intactos.
Cancelar seleção ou recusar um arquivo não substitui o desenho principal.

## Contrato

- Comparar somente importações completas e válidas; não alinhar, redimensionar
  ou fechar contornos automaticamente.
- Exibir dimensões e origem mínima em mm, contornos abertos/fechados, quantidade
  de trajetos e posições de Tatami e centros de lantejoulas.
- Usar a união dos limites e uma escala calculada com a menor largura/altura
  disponível dos dois painéis. Manter as coordenadas originais e Y para cima.
  Um desenho deslocado permanece deslocado; a vista não normaliza a origem.
- Exibir diferença PLT menos DXF; uma diferença pequena de dimensões não prova
  equivalência geométrica ou física. Centros são simulação, não comandos.
- Sem exportação na comparação. Desenhos privados ficam locais.

## QA

Regressões sintéticas com DXF e PLT equivalentes, deslocamento, contorno
aberto, escala comum, entrada vazia/NaN e parâmetros inválidos; regressão
privada somente quando ambas as amostras reais estão disponíveis. Testar
abertura, cancelamento, redimensionamento, alternância e navegação por
teclado em Windows em escalas de 100%, 125% e 150%. Verificar que a legenda
permanece legível e as duas réguas correspondem à mesma escala.
Nenhuma aceitação interativa Windows ou física DAHAO é inferida do build.

Na comparação privada com espaçamento 0,4 mm, ponto 3 mm, lantejoula 3 mm
e folga 0,4 mm, os formatos têm dimensões próximas, mas não equivalem:
DXF contém 9 fechados e 3 abertos, PLT 10 fechados e zero abertos.
As quantidades de preenchimento devem ser comparadas como simulação.
Não publicar capturas ou dados geométricos do desenho real.

| Medida agregada | DXF | PLT |
| --- | ---: | ---: |
| Largura (mm) | 226,044 | 226,000 |
| Altura (mm) | 43,960 | 43,925 |
| Contornos fechados | 9 | 10 |
| Contornos abertos | 3 | 0 |
| Trajetos Tatami | 615 | 726 |
| Posições Tatami | 3.670 | 4.055 |
| Centros de lantejoulas | 221 | 229 |

Assim, as dimensões externas diferem menos de 0,05 mm, mas a quantidade
de contornos e o preenchimento divergem. Não unir os contornos abertos
nem considerar um dos formatos como fonte universal da verdade.
