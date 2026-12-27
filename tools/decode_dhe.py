#!/usr/bin/env python3
"""Lê deslocamentos e adornos de uma região de registros DHE (BL-005). Só leitura, experimental.

As regras vêm de três amostras. Os limites e os códigos são informados pelo usuário, e
qualquer registro fora das regras interrompe a leitura. Não gera DHE nem comandos de máquina.
"""
import argparse
import json
from pathlib import Path

MAX_BYTES = 16 * 1024 * 1024
MODULUS = 61
KEYS = (0x27, 0x14)
# Tabela da amostra A; os códigos mudam de arquivo para arquivo.
# código: (sinal X, sinal Y, variante). Ambiguidade de 180° não resolvida.
CODES = {0x6E: (-1, 1, 0), 0xA9: (-1, 1, 1), 0x96: (1, 1, 0), 0xAE: (1, 1, 1),
         0xC8: (1, -1, 0), 0xDD: (1, -1, 1), 0x76: (-1, -1, 0), 0x8E: (-1, -1, 1)}
# Par de medidas de um registro de adorno. (0, 0) aparece uma vez por código, sem peça.
PIECES = {(6, 2): "lantejoula", (10, 1): "miçanga", (0, 0): None}


def magnitude(value, key):
    """Medida de um byte curto: subtrai a base em módulo 61."""
    if value >= MODULUS:
        raise ValueError(f"valor longo 0x{value:02x}, sem regra conhecida")
    return (value - key) % MODULUS


def find_bases(first, whole):
    """Bases de X e Y: o registro inicial vale zero, e o arquivo termina com o mesmo par e oito zeros."""
    bases, end = tuple(first[1:3]), tuple(whole[-10:-8])
    if whole[-8:] != bytes(8) or bases not in (end, end[::-1]) or max(bases) >= MODULUS:
        raise ValueError("o início da região não confere com as bases do fim do arquivo")
    return bases


def variant_step(index, previous, current):
    """Diferença esperada entre as variantes de dois registros seguidos."""
    equal = [sign[0] == sign[1] for sign in (previous, current)]
    corner = [sign[:2] == (1, -1) for sign in (previous, current)]
    return 1 ^ equal[0] ^ equal[1] ^ (index & 1 & (corner[0] ^ corner[1]))


def read(data, swaps=(), bases=KEYS, codes=CODES, marks=(), longs=None):
    """Devolve ([(dx, dy)], [(registro, adorno)]) em unidades do arquivo.

    As bases trocam em cada índice de swaps. longs traz as medidas (x, y) dos registros com
    valor longo, obtidas por fora. A variante só é conferida em tabelas que a informam.
    """
    if not data or len(data) % 3:
        raise ValueError("a região deve ter grupos completos de três bytes")
    count, longs = len(data) // 3, longs or {}
    if list(swaps) != sorted(set(swaps)) or any(not 0 < s < count for s in swaps):
        raise ValueError("trocas de base devem ser índices crescentes dentro da região")
    if any(not 0 <= i < count or max(data[3 * i + 1:3 * i + 3]) < MODULUS or min(size) < 0 for i, size in longs.items()):
        raise ValueError("medidas informadas só valem para registros com valor longo")
    moves, pieces, previous = [], [], None
    for index in range(count):
        code, *values = data[3 * index:3 * index + 3]
        flipped = sum(index >= s for s in swaps) & 1
        try:
            size = longs[index] if index in longs else tuple(map(magnitude, values, bases[::-1] if flipped else bases))
        except ValueError as error:
            raise ValueError(f"registro {index}: {error}") from None
        if code in marks:
            if size not in PIECES:
                raise ValueError(f"registro {index}: adorno {size} desconhecido")
            if PIECES[size]:
                pieces.append((index, PIECES[size]))
            moves.append((0, 0))
            continue
        if code not in codes:
            raise ValueError(f"registro {index}: código 0x{code:02x} desconhecido")
        current = codes[code]
        if previous and len(current) == 3 and current[2] != previous[2] ^ variant_step(index, previous, current):
            raise ValueError(f"registro {index}: variante incompatível com a sequência")
        moves.append((current[0] * size[0], current[1] * size[1]))
        previous = current
    return moves, pieces


def decode(data, *args, **options):
    """Só os deslocamentos de read."""
    return read(data, *args, **options)[0]


def points(moves):
    x = y = 0
    result = [(0, 0)]
    for dx, dy in moves:
        x, y = x + dx, y + dy
        result.append((x, y))
    return result


def svg(path, pieces=()):
    xs, ys = [p[0] for p in path], [-p[1] for p in path]
    line = " ".join(f"{x},{y}" for x, y in zip(xs, ys))
    box = f"{min(xs) - 10} {min(ys) - 10} {max(xs) - min(xs) + 20} {max(ys) - min(ys) + 20}"
    marks = "".join(f'<circle cx="{xs[i]}" cy="{ys[i]}" r="8" fill="{"teal" if kind == "lantejoula" else "indigo"}"/>'
                    for i, kind in pieces)
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{box}">'
            f'<polyline points="{line}" fill="none" stroke="navy"/>{marks}</svg>\n')


def signs(text):
    """'++=a6,7c' vira os dois códigos do quadrante, sem conferência de variante."""
    pair, separator, codes = text.partition("=")
    if not separator or len(pair) != 2 or set(pair) - set("+-"):
        raise argparse.ArgumentTypeError("use, por exemplo, ++=a6,7c")
    return {code: tuple(1 if sign == "+" else -1 for sign in pair) for code in hexadecimal(codes)}


def hexadecimal(text):
    return [int(code, 16) for code in text.split(",")]


def measured(text):
    """'553=4,82' informa a medida de um registro longo."""
    index, size = text.split("=")
    x, y = size.split(",")
    return int(index), (int(x), int(y))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("file", type=Path)
    number = lambda text: int(text, 0)
    parser.add_argument("--start", type=number, required=True, help="início dos registros")
    parser.add_argument("--end", type=number, required=True, help="fim exclusivo dos registros")
    parser.add_argument("--swap", type=number, action="append", default=[], help="registro em que as bases trocam")
    parser.add_argument("--codes", type=signs, action="append", help="códigos de um quadrante, como ++=a6,7c; sem isso, a tabela da amostra A")
    parser.add_argument("--marks", type=hexadecimal, default=[], help="códigos dos registros de adorno, como f5,c3")
    parser.add_argument("--long", type=measured, action="append", default=[], help="medida de um registro longo, como 553=4,82")
    parser.add_argument("--svg", type=Path, help="grava a prévia; manter local se o desenho for privado")
    args = parser.parse_args()
    try:
        if args.file.stat().st_size > MAX_BYTES:
            raise ValueError("arquivo maior que o limite")
        data = args.file.read_bytes()
        if not 0 <= args.start < args.end <= len(data):
            raise ValueError("limites fora do arquivo")
        region = data[args.start:args.end]
        codes = {code: sign for group in args.codes for code, sign in group.items()} if args.codes else CODES
        moves, pieces = read(region, args.swap, find_bases(region, data), codes, args.marks, dict(args.long))
        path = points(moves)
        if args.svg:
            with args.svg.open("x", encoding="utf-8") as output:
                output.write(svg(path, pieces))
    except (OSError, ValueError) as error:
        parser.exit(2, f"erro: {error}\n")
    xs, ys = [p[0] for p in path], [p[1] for p in path]
    kinds = [kind for _, kind in pieces]
    print(json.dumps({"registros": len(moves), "lantejoulas": kinds.count("lantejoula"), "miçangas": kinds.count("miçanga"),
                      "extensao": [max(xs) - min(xs), max(ys) - min(ys)],
                      "fim": path[-1], "aviso": "leitura experimental, três amostras"}, ensure_ascii=False))


if __name__ == "__main__":
    main()
