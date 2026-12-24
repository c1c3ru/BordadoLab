# BL-002 — Inspeção DST, somente leitura

Na janela principal, usar **Visualizar DST (somente leitura)…** e escolher
um arquivo DST já existente. A prévia fica em diálogo separado, sem substituir
o desenho DXF/PLT atual ou os planos de simulação. Não permite converter
esse arquivo em contornos, reexportá-lo ou enviar comandos à máquina.

## Contrato de leitura

- Subconjunto com cabeçalho ASCII de 512 bytes, prefixo LA:, marcador 0x1a,
  campos numéricos conhecidos e registros de três bytes. Declarações ST e CO
  são metadados, não autoridade para descartar ou fabricar registros.
- Coordenadas acumuladas em 0,1 mm; Y positivo para cima. Preservar
  deslocamentos, posições e bytes do registro (inteiro little-endian).
- Distinguir ponto, salto, alternância de modo especial, salto dentro desse
  modo, mudança de cor e fim. Saltos sem deslocamento continuam no inventário.
  A classificação não descreve ação física nem quantidade de aplicações.
- Fim estrito 00 00 F3, com 0x1a final opcional e sem outros bytes depois.
  Rejeitar cabeçalho inválido, bits opostos de mesmo peso, registros truncados,
  fim ausente e entradas acima de 500.000 registros. Outras variantes
  exigem evidência adicional, não tolerância implícita.
- Limites incluem a origem. Comparar com os valores +X/-X/+Y/-Y e AX/AY
  quando todos os respectivos campos estiverem presentes. Mostrar divergência
  de ST, aceitando a convenção com ou sem fim. Nenhuma divergência é corrigida
  automaticamente.
- Exibir pontos em verde, saltos convencionais em cinza (alternável), saltos
  durante modo especial em roxo (alternável) e alternâncias como marcadores.
  Os saltos não são desenhados como costura; zero não cria deslocamento visual.

Veja também [pyembroidery DstReader](https://github.com/EmbroidePy/pyembroidery/blob/main/pyembroidery/DstReader.py).
O decodificador convencional de deslocamento foi usado independentemente
para verificar a amostra, não para interpretar acionamento.

## Validação privada

A amostra DST autorizada pelo usuário contém:

| Medida | Resultado |
| --- | ---: |
| ST declarado | 29.490 |
| Registros físicos (incluindo fim) | 92.430 |
| Registros de ponto | 22.996 |
| Saltos fora do modo especial | 181 |
| Registros de alternância | 18 |
| Saltos durante o modo especial | 69.234 |
| Dos anteriores, deslocamento zero | 62.940 |
| Mudança de cor | 0 |
| Fim | 1 |
| Dimensões observadas | 707,8 × 165,9 mm |

Os limites do cabeçalho e a posição final coincidiram. A leitura independente
com as funções de deslocamento do pyembroidery 1.5.1 confirmou todos os
92.430 registros (bytes, coordenadas, ordem e classificação sob o contrato
de leitura convencional, sem interpolação de cortes). Não pressupor que
6.294 grupos de registros zero correspondem a 6.294 aplicações físicas.
A amostra original e seu desenho não são publicados.

## QA pendente no Windows

Abrir arquivo sintético válido; alternar as camadas de saltos; conferir
dimensões e contagens; abrir arquivo danificado e confirmar mensagem sem
perder o plano principal; redimensionar e testar navegação por teclado.
Verificar legibilidade em 100%, 125% e 150% de DPI. O build cruzado não é
evidência de execução da interface. Validação na DAHAO continua em BL-006.
