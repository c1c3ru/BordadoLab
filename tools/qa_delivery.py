"""Check the exact QA ZIP and checksum pair before enabling a CI download."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import sys
import zipfile


def verify_delivery(folder: Path, commit: str) -> str:
    if re.fullmatch(r"[0-9a-f]{40}", commit) is None:
        raise ValueError("Commit de QA inválido.")
    root = f"BordadoLab-QA-{commit[:12]}"
    name = f"{root}-win-x64.zip"
    package, sidecar = folder / name, folder / (name + ".sha256")
    entries = list(folder.iterdir())
    if {entry.name for entry in entries} != {package.name, sidecar.name} or any(
            not entry.is_file() or entry.is_symlink() for entry in entries):
        raise ValueError("A pasta de QA deve conter somente o ZIP e seu SHA-256.")
    hasher = hashlib.sha256()
    with package.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            hasher.update(block)
    digest = hasher.hexdigest()
    if sidecar.read_text(encoding="ascii").splitlines() != [f"{digest}  {name}"]:
        raise ValueError("SHA-256 ou nome do ZIP de QA diverge.")
    with zipfile.ZipFile(package) as archive:
        manifest_path = f"{root}/MANIFESTO.json"
        if archive.namelist().count(manifest_path) != 1:
            raise ValueError("Manifesto de QA ausente ou duplicado.")
        manifest = json.loads(archive.read(manifest_path))
    if not isinstance(manifest, dict) or (
            manifest.get("commit"), manifest.get("status"), manifest.get("target")
    ) != (commit, "experimental-qa", "win-x64"):
        raise ValueError("Commit, estado ou plataforma do manifesto de QA diverge.")
    return digest


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("commit")
    args = parser.parse_args()
    try:
        digest = verify_delivery(args.folder, args.commit)
    except (OSError, ValueError, zipfile.BadZipFile) as error:
        sys.exit(f"Entrega de QA recusada: {error}")
    print(f"QA experimental: commit {args.commit}; SHA-256 {digest}")


if __name__ == "__main__":
    main()
