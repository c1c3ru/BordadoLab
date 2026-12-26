# BL-022 (#35) · Resposta das prévias

## Problema medido

Cada repintura refazia o desenho inteiro, inclusive ao descobrir a janela e a cada passo do redimensionamento.

Medições de 25/12/2026 UTC nos executores Windows Server 2025 (build 26100) do GitHub Actions, .NET 10.0.16, 4 CPUs, 96 DPI, área de 1000 × 650 px. Tempos em ms. Repetir é a mediana de cinco; redimensionar é o pior de oito passos.

| Desenho sintético | Repetir antes | Repetir depois | Redimensionar antes | Redimensionar depois | Primeiro desenho antes / depois |
| --- | ---: | ---: | ---: | ---: | ---: |
| Plano 30 mm · 3.660 posições, 822 adornos | 25 | 3 | 33 | 10 | 53 / 71 |
| Plano 120 mm · 57.840 posições, 13.563 adornos | 182 | 3 | 191 | 8 | 212 / 263 |
| Plano 350 mm · 490.700 posições, 116.523 adornos | 449 | 2 | 458 | 8 | 488 / 632 |
| DST 30 mm · 2.701 registros | 3 | 2 | 7 | 31 | 5 / 9 |
| DST 120 mm · 41.761 registros | 48 | 2 | 52 | 8 | 37 / 55 |
| DST 350 mm · 352.101 registros | 654 | 2 | 664 | 6 | 692 / 1.266 |

Antes: commit `ede2cfd`, AMD Family 25 Model 17. Depois: commit `0a03a2a`, Intel Family 6 Model 207. Os processadores são diferentes, então o primeiro desenho não é comparável entre as colunas. A queda ao repetir e redimensionar vem de não redesenhar. O pico de memória do processo foi de 252 MiB antes e 274 MiB depois.

Cancelar o cálculo do plano de 350 mm devolveu a janela em até 27 ms, em seis cancelamentos seguidos na janela principal real (commit `8b07adf`). O cálculo seguinte terminou normalmente. A medida anterior à mudança não foi feita.

As impressões digitais das seis imagens são iguais antes e depois.

## Metas

| Ação | Meta no CI |
| --- | ---: |
| Repintar sem mudança | 50 ms |
| Passo de redimensionamento | 100 ms |
| Janela livre após cancelar o cálculo | 500 ms |

O medidor falha se uma meta não for atingida, se a imagem final diferir de um desenho novo ou se o conteúdo anterior aparecer após uma mudança.

```powershell
dotnet run --project tools/Bl022Paint -c Release
```

## Limites

- O primeiro desenho após calcular ou abrir um DST ainda ocupa a janela, por cerca de 0,5 a 1,3 s perto do limite. Levar esse desenho para segundo plano só se o operador sentir a pausa.
- Durante o redimensionamento de uma arte pesada, a prévia aparece ajustada e menos nítida até o tamanho estabilizar.
- O medidor cobre só o ajuste à janela. O zoom manual (BL-021) usa a mesma imagem guardada: durante o gesto, a arte pesada aparece ampliada e menos nítida, e é refeita quando a vista estabiliza.
- O CI não representa a estação do operador. Falta repetir em Windows cliente, com 125% e 150% de escala.

## Reversão

Reverter o PR devolve o desenho direto. Planos, CSV e DST não mudam.
