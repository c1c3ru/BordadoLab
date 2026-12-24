"""Read-only byte evidence, not a DHE decoder or machine-file generator."""

import argparse
from collections import Counter
import hashlib
import json
import math
from pathlib import Path

MAX_BYTES = 8 * 1024 * 1024
MAX_REGION = 1024 * 1024
MAX_REGIONS = 32


def entropy(data):
    if not data:
        return 0.0
    return round(-sum((count / len(data)) * math.log2(count / len(data))
                      for count in Counter(data).values()), 4)


def region_profile(data, start, end, stride):
    """Measure a caller-selected, complete sequence of fixed-width groups."""
    if not 0 <= start < end <= len(data) or not 1 <= stride <= 16:
        raise ValueError("Região ou largura de grupo inválida.")
    if (end - start) % stride or end - start > MAX_REGION:
        raise ValueError("Região contém grupo incompleto ou excede 1 MiB.")
    region = data[start:end]
    lanes = []
    for i in range(stride):
        lane = region[i::stride]
        lanes.append({"lane": i, "count": len(lane), "distinct": len(set(lane)),
                      "min": min(lane), "max": max(lane), "entropy": entropy(lane)})
    return {"start": start, "end_exclusive": end, "size": len(region),
            "stride": stride, "groups": len(region) // stride,
            "distinct_groups": len({region[i:i+stride] for i in range(0, len(region), stride)}),
            "zero_count": region.count(0), "entropy": entropy(region), "lanes": lanes}


def build_report(data, regions, u32_offsets):
    if not 0 < len(data) <= MAX_BYTES:
        raise ValueError("Amostra vazia ou maior que 8 MiB.")
    if len(regions) > MAX_REGIONS or len(u32_offsets) > MAX_REGIONS:
        raise ValueError("Limite de regiões/campos excedido.")
    values = []
    for offset in u32_offsets:
        if not 0 <= offset <= len(data) - 4:
            raise ValueError("Campo u32 fora dos limites.")
        values.append({"offset": offset, "value": int.from_bytes(data[offset:offset+4], "little")})
    return {"scope": "byte_measurements_only", "size": len(data),
            "sha256": hashlib.sha256(data).hexdigest(), "entropy": entropy(data),
            "zero_count": data.count(0), "trailing_zero_bytes": len(data) - len(data.rstrip(b"\0")),
            "u32le": values, "regions": [region_profile(data, *r) for r in regions]}


def parse_region(text):
    try:
        values = tuple(int(item, 0) for item in text.split(":"))
        if len(values) != 3:
            raise ValueError
        return values
    except ValueError as exc:
        raise argparse.ArgumentTypeError("Use INICIO:FIM:PASSO (fim exclusivo).") from exc


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("file", type=Path)
    parser.add_argument("--region", type=parse_region, action="append", default=[])
    parser.add_argument("--u32le", type=lambda x: int(x, 0), action="append", default=[])
    args = parser.parse_args()
    try:
        if not args.file.is_file():
            raise ValueError("Informe um arquivo regular.")
        with args.file.open("rb") as source:
            data = source.read(MAX_BYTES + 1)
        report = build_report(data, args.region, args.u32le)
    except (OSError, ValueError) as exc:
        parser.exit(2, f"Inspeção recusada: {exc}\n")
    print(json.dumps(report, indent=2, ensure_ascii=False))


if __name__ == "__main__":
    main()
