"""Gera o executável único do BordadoLab para Windows x64 a partir de um commit.

Uso: python tools/release_package.py PASTA_NOVA [--commit REF]

A versão vem de Directory.Build.props e as notas, da seção igual no CHANGELOG.md.
Não cria tag nem publica: isso é feito pelo workflow manual release.yml.
"""
import argparse
from pathlib import Path
import re
import subprocess
import sys
import tempfile
from xml.etree import ElementTree

from qa_package import copy_licenses, dotnet, files_in, runtime_packs, sha256, snapshot

FRAMEWORKS = ("Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App")


def read_version(source):
    version = ElementTree.parse(source / "Directory.Build.props").findtext(".//Version") or ""
    if not re.fullmatch(r"(0|[1-9]\d*)(\.(0|[1-9]\d*)){2}", version):
        raise ValueError(f"Versão inválida em Directory.Build.props: '{version}'. Use MAIOR.MENOR.CORREÇÃO.")
    return version


def release_notes(source, version):
    changelog = (source / "CHANGELOG.md").read_text(encoding="utf-8")
    sections = re.findall(rf"^## {re.escape(version)}[ \t]*\n(.*?)(?=^## |\Z)", changelog, re.M | re.S)
    if len(sections) != 1 or not sections[0].strip():
        raise ValueError(f"O CHANGELOG.md precisa de uma única seção '## {version}' com texto.")
    return sections[0].strip() + "\n"


def build(repo, ref, output):
    if output.exists():
        raise ValueError(f"Use uma pasta de saída que ainda não exista: {output}")
    with tempfile.TemporaryDirectory(prefix="bordadolab-release-", ignore_cleanup_errors=True) as directory:
        work = Path(directory).resolve()
        source, app, licenses = work / "source", work / "app", work / "licenses"
        commit, _ = snapshot(repo, ref, source)
        version = read_version(source)
        notes = release_notes(source, version)
        print(f"Versão {version}, commit {commit}", flush=True)
        dotnet(source, "publish", "Desktop", "-c", "Release", "-r", "win-x64", "--self-contained", "true",
               "-p:PublishSingleFile=true", "-p:EnableCompressionInSingleFile=true",
               # Extrai também samples/example.plt, usado pelo botão "Abrir exemplo".
               "-p:IncludeAllContentForSelfExtract=true",
               "-p:DebugType=none", "-p:DebugSymbols=false", f"-p:SourceRevisionId={commit}",
               f"-p:PathMap={source}=/bordadolab", "-o", str(app))
        found = [p.relative_to(app).as_posix() for p in files_in(app)]
        if found != ["BordadoLab.exe"]:
            raise ValueError(f"A publicação deveria conter só BordadoLab.exe: {found}")
        data = (app / "BordadoLab.exe").read_bytes()
        if f"{version}+{commit}".encode("utf-16-le") not in data:
            raise ValueError("O executável não identifica a versão e o commit.")
        packs = runtime_packs(source)
        copy_licenses(source, {name: packs[name] for name in FRAMEWORKS}, licenses)

        output.mkdir(parents=True)
        assets = [output / f"BordadoLab-{version}-win-x64.exe", output / "LICENCAS.txt"]
        assets[0].write_bytes(data)
        assets[1].write_bytes(b"\n".join(
            f"===== {p.stem} =====\n\n".encode() + p.read_bytes() for p in files_in(licenses)))
        (output / "SHA256SUMS.txt").write_text(
            "".join(f"{sha256(p)}  {p.name}\n" for p in assets), encoding="ascii", newline="\n")
        (output / "NOTAS.md").write_text(
            f"{notes}\nCommit `{commit}` · SHA-256 do executável `{sha256(assets[0])}`\n",
            encoding="utf-8", newline="\n")
        print(f"{assets[0]}\nSHA-256 {sha256(assets[0])}")
    return assets[0]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("output", type=Path, nargs="?", help="pasta que ainda não existe")
    parser.add_argument("--commit", default="HEAD")
    parser.add_argument("--check", action="store_true", help="só confere versão e notas locais e mostra a versão")
    args = parser.parse_args()
    repo = Path(__file__).resolve().parents[1]
    if args.check:
        version = read_version(repo)
        release_notes(repo, version)
        print(version)
    elif args.output is None:
        parser.error("informe a pasta de saída")
    else:
        build(repo, args.commit, args.output.resolve())


if __name__ == "__main__":
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8")
    try:
        main()
    except (OSError, ValueError, KeyError, ElementTree.ParseError, subprocess.SubprocessError) as error:
        sys.exit(f"Release não gerada. {error}")
