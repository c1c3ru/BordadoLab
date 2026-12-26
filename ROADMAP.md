# Roadmap 0.2 — backlog
Issues no [GitHub](https://github.com/c1c3ru/BordadoLab/issues).
Arquivos reais de cliente ficam privados.

| ID | Prioridade | Tarefa | Critério de aceitação |
|---|---|---|---|
| [BL-001](https://github.com/c1c3ru/BordadoLab/issues/1) | P0 | Importador PLT | FRUTAS: 10 fechados, 0 abertos; 226 × 43,925 mm; rejeição explícita de comandos não suportados |
| [BL-002](https://github.com/c1c3ru/BordadoLab/issues/2) | P0 | Leitor e visualizador DST | Decodificar cabeçalho e comandos; distinguir pontos, saltos, alternância e fim; conferir limites e coordenadas reais |
| [BL-003](https://github.com/c1c3ru/BordadoLab/issues/3) | P0 | Planejador de lantejoulas | Espaçamento e raio; verificação de vazios; representar trajetos sem assumir sequência de acionamento |
| [BL-004](https://github.com/c1c3ru/BordadoLab/issues/4) | P0 | Exportador DST experimental | Round-trip independente, validação de limites e registro de comandos; não copiar repetições da amostra sem validar significado |
| [BL-005](https://github.com/c1c3ru/BordadoLab/issues/5) | P1 | Especificação DHE | Correlacionar amostras autorizadas e documentação; identificar estrutura sem presumir equivalência com DST |
| [BL-006](https://github.com/c1c3ru/BordadoLab/issues/6) | P0 | Validação DAHAO A15 | Operador verifica na máquina limites, modo, dosador e operação em teste controlado; sem liberação antecipada |
| [BL-007](https://github.com/c1c3ru/BordadoLab/issues/7) | P1 | Exportador DHE | Apenas após especificação comprovada e validações |
| [BL-008](https://github.com/c1c3ru/BordadoLab/issues/8) | P1 | Comparação visual DXF/PLT | Comparar dimensões, regiões e preenchimento em ambos os formatos |

## Evidência de referência (sem publicar os desenhos)
- FRUTAS.dxf: 9 fechados, 3 abertos, 226,04 × 43,96 mm.
- FRUTAS.plt: 10 fechados, zero abertos, 226 × 43,925 mm.
- FLORES.DST: cabeçalho 29.490; 92.430 registros físicos; 62.940 registros
  de deslocamento zero em grupos de dez no modo de lantejoulas. Não inferir
  número de aplicações físicas nem clonar o padrão sem validação.
- ROSA BIJOUX.DHE: 5.312 bytes; estrutura diferente de DST; deslocamentos lidos, demais campos em aberto (`docs/DHE_DECODE_BL005.md`).
- Usuário confirmou funcionamento de ambos os arquivos de bordado na
  Sun Special DAHAO A15 e que ambos são de lantejoulas.
