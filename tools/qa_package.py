"""Gera o candidato de QA para Windows x64 a partir de um commit identificado.

Uso: python tools/qa_package.py PASTA_NOVA [--commit REF]

Compila uma cópia limpa do commit, sem arquivos locais nem builds anteriores.
Não publica release, não envia arquivos e não aprova uso em máquina.
"""
import argparse
from datetime import datetime, timezone
import hashlib
import io
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile

MANIFEST = "MANIFESTO.json"
SAMPLE = "samples/example.plt"
OWN_FILES = {"BordadoLab.exe", "BordadoLab.dll", "BordadoLab.deps.json",
             "BordadoLab.runtimeconfig.json", "Core.dll", SAMPLE}


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def files_in(root):
    return sorted((p for p in root.rglob("*") if not p.is_dir()),
                  key=lambda p: p.relative_to(root).as_posix())


def snapshot(repo, ref, destination):
    """Extrai só o que está no commit. Retorna o hash completo e a data em segundos."""
    def git(*args):
        return subprocess.run(["git", "-c", "core.autocrlf=false", *args], cwd=repo, check=True,
                              stdout=subprocess.PIPE).stdout

    commit = git("rev-parse", "--verify", "--end-of-options", ref + "^{commit}").decode("ascii").strip()
    with zipfile.ZipFile(io.BytesIO(git("archive", "--format=zip", commit))) as archive:
        archive.extractall(destination)
    return commit, int(git("log", "-1", "--format=%ct", commit))


def check_contents(app, runtime_packs, sample, commit, source):
    """Recusa o que não for arquivo próprio esperado ou cópia exata do runtime .NET."""
    runtime = {(p.name, sha256(p)) for pack in runtime_packs for p in files_in(pack)}
    found = {p.relative_to(app).as_posix(): p for p in files_in(app)}
    problems = [f"ausente: {name}" for name in sorted(OWN_FILES - found.keys())]
    problems += [f"não permitido: {name}" for name, path in found.items()
                 if name not in OWN_FILES and (path.name, sha256(path)) not in runtime]
    if SAMPLE in found and found[SAMPLE].read_bytes() != sample:
        problems.append(f"exemplo diferente do commit: {SAMPLE}")
    if "BordadoLab.dll" in found and commit.encode("utf-16-le") not in found["BordadoLab.dll"].read_bytes():
        problems.append("BordadoLab.dll não identifica o commit " + commit)
    for name in sorted(OWN_FILES & found.keys()):
        data = found[name].read_bytes()
        if any(str(source).encode(encoding) in data for encoding in ("utf-8", "utf-16-le")):
            problems.append(f"caminho da máquina de compilação em {name}")
    if problems:
        raise ValueError("Conteúdo do pacote recusado.\n" + "\n".join(problems))


def write_manifest(root, details):
    files = [{"path": p.relative_to(root).as_posix(), "size": p.stat().st_size, "sha256": sha256(p)}
             for p in files_in(root) if p != root / MANIFEST]
    # ASCII para ser lido igual pelo Windows PowerShell 5.1.
    (root / MANIFEST).write_text(json.dumps({**details, "files": files}, indent=1), encoding="ascii")


def write_zip(root, destination, moment):
    """Ordem, datas e permissões fixas. Nunca sobrescreve um pacote existente."""
    date = datetime.fromtimestamp(moment, timezone.utc).timetuple()[:6]
    with zipfile.ZipFile(destination, "x", zipfile.ZIP_DEFLATED) as archive:
        for path in files_in(root):
            entry = zipfile.ZipInfo((Path(root.name) / path.relative_to(root)).as_posix(), date)
            entry.compress_type = zipfile.ZIP_DEFLATED
            entry.create_system = 0
            archive.writestr(entry, path.read_bytes())


def dotnet(source, *args):
    # Sem servidores residentes, que manteriam a pasta temporária aberta no Windows.
    environment = dict(os.environ, MSBUILDDISABLENODEREUSE="1", UseSharedCompilation="false", DOTNET_NOLOGO="1")
    result = subprocess.run(["dotnet", *args], cwd=source, env=environment, timeout=900,
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    output = result.stdout.decode("utf-8", "replace")
    if result.returncode:
        raise ValueError(f"dotnet {args[0]} falhou.\n{output}")
    return output


def runtime_packs(source):
    """Pastas dos pacotes de runtime usados na publicação, informadas pelo próprio MSBuild."""
    report = json.loads(dotnet(source, "msbuild", "Desktop", "-t:ResolveFrameworkReferences",
                               "-getItem:ResolvedRuntimePack", "-p:RuntimeIdentifier=win-x64",
                               "-p:SelfContained=true", "-p:Configuration=Release"))
    return {item["FrameworkName"]: Path(item["PackageDirectory"])
            for item in report["Items"]["ResolvedRuntimePack"]}


def copy_licenses(source, packs, licenses):
    licenses.mkdir()
    shutil.copyfile(source / "LICENSE", licenses / "BordadoLab-LICENSE.txt")
    for name, pack in packs.items():
        texts = [p for p in pack.iterdir() if re.match(r"(LICENSE|THIRD-PARTY-NOTICES)", p.name, re.I)]
        if not any(p.name.upper().startswith("LICENSE") for p in texts):
            raise ValueError(f"Licença ausente no runtime {name}.")
        for text in texts:
            shutil.copyfile(text, licenses / f"{name}-{text.stem}.txt")


def test_packaged_core(source, app, work):
    """Executa a suíte sintética com a Core.dll do pacote no lugar da compilada para os testes."""
    sys.path.insert(0, str(source / ".agent/hooks"))
    from guard import validate_report

    tests = work / "tests"
    dotnet(source, "build", "Tests", "-c", "Release", "-o", str(tests))
    shutil.copyfile(app / "Core.dll", tests / "Core.dll")
    report = dotnet(source, str(tests / "Tests.dll"), "--synthetic-only")
    validate_report(report)
    return report.strip().splitlines()[-1]


def build(repo, ref, output):
    if output.exists():
        raise ValueError(f"Use uma pasta de saída que ainda não exista: {output}")
    with tempfile.TemporaryDirectory(prefix="bordadolab-qa-", ignore_cleanup_errors=True) as directory:
        work = Path(directory).resolve()
        source = work / "source"
        commit, moment = snapshot(repo, ref, source)
        root = work / f"BordadoLab-QA-{commit[:12]}"
        app = root / "app"
        print(f"Commit {commit}", flush=True)
        dotnet(source, "publish", "Desktop", "-c", "Release", "-r", "win-x64", "--self-contained", "true",
               "-p:DebugType=none", "-p:DebugSymbols=false", f"-p:SourceRevisionId={commit}",
               # A pasta temporária muda a cada execução e alteraria o identificador das DLLs.
               f"-p:PathMap={source}=/bordadolab", "-o", str(app))
        packs = runtime_packs(source)
        runtimes = {f["name"]: f["version"] for f in json.loads(
            (app / "BordadoLab.runtimeconfig.json").read_text("utf-8"))["runtimeOptions"]["includedFrameworks"]}
        used = {name: packs[name] for name in runtimes}
        check_contents(app, used.values(), (source / SAMPLE).read_bytes(), commit, source)
        tests = test_packaged_core(source, app, work)
        print(f"Core.dll do pacote: {tests}", flush=True)

        copy_licenses(source, used, root / "licenses")
        for script in ("verify_package.ps1", "verify_windows.ps1"):
            shutil.copyfile(source / "tools" / script, root / script)
        shutil.copyfile(source / "tools/LEIA-ME-QA.txt", root / "LEIA-ME.txt")
        write_manifest(root, {
            "commit": commit,
            "commit_date": datetime.fromtimestamp(moment, timezone.utc).isoformat(),
            "status": "experimental-qa", "target": "win-x64",
            "sdk": dotnet(source, "--version").strip(), "runtimes": runtimes, "synthetic_tests": tests})
        output.mkdir(parents=True)
        package = output / f"{root.name}-win-x64.zip"
        write_zip(root, package, moment)
        digest = sha256(package)
        package.with_name(package.name + ".sha256").write_text(f"{digest}  {package.name}\n", encoding="ascii")
        print(f"{package}\nSHA-256 {digest}\nArquivos {len(files_in(root))}")
    return package


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("output", type=Path, help="pasta que ainda não existe")
    parser.add_argument("--commit", default="HEAD")
    args = parser.parse_args()
    repo = Path(__file__).resolve().parents[1]
    if subprocess.run(["git", "status", "--porcelain"], cwd=repo, check=True, stdout=subprocess.PIPE).stdout:
        print("Aviso: há alterações locais fora do commit. Elas não entram no pacote.", file=sys.stderr)
    build(repo, args.commit, args.output.resolve())


if __name__ == "__main__":
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8")
    try:
        main()
    except (OSError, ValueError, KeyError, subprocess.SubprocessError) as error:
        sys.exit(f"Pacote de QA não gerado. {error}")
