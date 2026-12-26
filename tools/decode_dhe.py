#!/usr/bin/env python3
"""Lê deslocamentos de uma região de registros DHE (BL-005). Só leitura, experimental.

As regras vêm de uma única amostra. Os limites são informados pelo usuário e qualquer
registro fora das regras interrompe a leitura. Não gera DHE nem comandos de máquina.
"""
import argparse
import json
from pathlib import Path

MAX_BYTES = 16 * 1024 * 1024
KEYS = (0x27, 0x14)
# código: (sinal X, sinal Y, variante). Ambiguidade de 180° não resolvida.
CODES = {0x6E: (-1, 1, 0), 0xA9: (-1, 1, 1), 0x96: (1, 1, 0), 0xAE: (1, 1, 1),
         0xC8: (1, -1, 0), 0xDD: (1, -1, 1), 0x76: (-1, -1, 0), 0x8E: (-1, -1, 1)}


def magnitude(value, key):
    """Desfaz a soma em 6 bits. O bit 6 acrescenta 64; o bit 7 nunca foi observado."""
    if value & 0x80:
        raise ValueError(f"valor 0x{value:02x} fora do observado")
    return ((value - key) & 0x3F) | (value & 0x40)


def variant_step(index, previous, current):
    """Diferença esperada entre as variantes de dois registros seguidos."""
    equal = [sign[0] == sign[1] for sign in (previous, current)]
    corner = [sign[:2] == (1, -1) for sign in (previous, current)]
    return 1 ^ equal[0] ^ equal[1] ^ (index & 1 & (corner[0] ^ corner[1]))


def decode(data, swaps=()):
    """Devolve [(dx, dy)] em unidades do arquivo. As bases de X e Y trocam em cada índice de swaps."""
    if not data or len(data) % 3:
        raise ValueError("a região deve ter grupos completos de três bytes")
    count = len(data) // 3
    if list(swaps) != sorted(set(swaps)) or any(not 0 < s < count for s in swaps):
        raise ValueError("trocas de base devem ser índices crescentes dentro da região")
    moves, previous = [], None
    for index in range(count):
        code, x, y = data[3 * index:3 * index + 3]
        if code not in CODES:
            raise ValueError(f"registro {index}: código 0x{code:02x} desconhecido")
        current = CODES[code]
        if previous and current[2] != previous[2] ^ variant_step(index, previous, current):
            raise ValueError(f"registro {index}: variante incompatível com a sequência")
        flipped = sum(index >= s for s in swaps) & 1
        kx, ky = KEYS[::-1] if flipped else KEYS
        moves.append((current[0] * magnitude(x, kx), current[1] * magnitude(y, ky)))
        previous = current
    return moves


def points(moves):
    x = y = 0
    result = [(0, 0)]
    for dx, dy in moves:
        x, y = x + dx, y + dy
        result.append((x, y))
    return result


def svg(path):
    xs, ys = [p[0] for p in path], [-p[1] for p in path]
    line = " ".join(f"{x},{y}" for x, y in zip(xs, ys))
    box = f"{min(xs) - 10} {min(ys) - 10} {max(xs) - min(xs) + 20} {max(ys) - min(ys) + 20}"
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{box}">'
            f'<polyline points="{line}" fill="none" stroke="navy"/></svg>\n')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("file", type=Path)
    number = lambda text: int(text, 0)
    parser.add_argument("--start", type=number, required=True, help="início dos registros")
    parser.add_argument("--end", type=number, required=True, help="fim exclusivo dos registros")
    parser.add_argument("--swap", type=number, action="append", default=[], help="registro em que as bases trocam")
    parser.add_argument("--svg", type=Path, help="grava a prévia; manter local se o desenho for privado")
    args = parser.parse_args()
    try:
        if args.file.stat().st_size > MAX_BYTES:
            raise ValueError("arquivo maior que o limite")
        data = args.file.read_bytes()
        if not 0 <= args.start < args.end <= len(data):
            raise ValueError("limites fora do arquivo")
        moves = decode(data[args.start:args.end], args.swap)
        path = points(moves)
        if args.svg:
            with args.svg.open("x", encoding="utf-8") as output:
                output.write(svg(path))
    except (OSError, ValueError) as error:
        parser.exit(2, f"erro: {error}\n")
    xs, ys = [p[0] for p in path], [p[1] for p in path]
    print(json.dumps({"registros": len(moves), "extensao": [max(xs) - min(xs), max(ys) - min(ys)],
                      "fim": path[-1], "aviso": "leitura experimental, uma amostra"}, ensure_ascii=False))


if __name__ == "__main__":
    main()
