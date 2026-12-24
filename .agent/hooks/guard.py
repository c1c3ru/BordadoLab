"""Test protection and end-of-turn verification for BordadoLab."""
import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import re
import subprocess
import sys


def git(*args, data=None):
    return subprocess.run(
        ["git", *args], input=data, stdout=subprocess.PIPE, check=True
    ).stdout


def protected(path):
    name = path.casefold()
    return (name.startswith(("tests/", ".agent/tests/"))
            or name in {"test.ps1", "build-windows.ps1", "samples/example.plt"})


def audit(event, **details):
    location = os.fsdecode(git("rev-parse", "--git-path", "governed-agent").rstrip(b"\n"))
    directory = Path(location)
    directory.mkdir(parents=True, exist_ok=True)
    record = {"utc": datetime.now(timezone.utc).isoformat(), **details}
    with (directory / (event + ".jsonl")).open("a", encoding="utf-8") as log:
        print(json.dumps(record, ensure_ascii=False), file=log)


def pre_edit(root, file):
    path = file.resolve().relative_to(root).as_posix()
    if not protected(path):
        return 0
    tracked = git("ls-tree", "--full-tree", "-rz", "--name-only", "HEAD").split(b"\0")
    if path.casefold() not in {os.fsdecode(p).casefold() for p in tracked}:
        return 0
    reason = os.getenv("GOVERNED_AGENT_OVERRIDE_REASON", "").strip()
    if len(reason) < 10 or len(reason.splitlines()) != 1:
        print("TESTE PROTEGIDO. Registre uma justificativa aprovada de pelo menos "
              "10 caracteres em GOVERNED_AGENT_OVERRIDE_REASON.", file=sys.stderr)
        return 2
    audit("overrides", path=path, reason=reason)
    return 0


def integrity(base, head):
    def commit(ref):
        return git("rev-parse", "--verify", "--end-of-options", ref + "^{commit}").strip().decode("ascii")

    tip = commit(head)
    common = git("merge-base", commit(base), tip).strip().decode("ascii")
    # A rename becomes a deletion plus an addition, even outside Tests/.
    changed = git("diff", "--no-renames", "--name-only", "--diff-filter=MDT",
                  "-z", common, tip, "--").split(b"\0")
    existing = [os.fsdecode(p) for p in changed if protected(os.fsdecode(p))]
    if not existing:
        print("Nenhum teste existente alterado.")
        return 0
    message = git("log", "-1", "--format=%B", tip)
    trailers = git("interpret-trailers", "--parse", data=message).decode("utf-8", "replace")
    for line in trailers.splitlines():
        key, _, reason = line.partition(":")
        if key.casefold() in {"test-only", "test-change"} and len(reason.strip()) >= 10:
            print(f"Justificativa encontrada para {len(existing)} arquivo(s). Revisão humana pendente.")
            return 0
    print("Teste existente alterado. No último commit, deixe uma linha vazia antes "
          "do bloco de trailers e inclua Test-Change: ou Test-Only: com pelo menos "
          "10 caracteres de justificativa.", file=sys.stderr)
    return 1


def validate_report(output):
    lines = output.strip().splitlines()
    if any(line.startswith("FAIL ") for line in lines):
        raise ValueError("O relatório contém uma falha explícita.")
    result = re.fullmatch(r"([1-9][0-9]*)/([1-9][0-9]*) passaram", lines[-1] if lines else "")
    if not result or result[1] != result[2] or int(result[1]) != sum(
            line.startswith("PASS ") for line in lines):
        raise ValueError("Suíte vazia, incompleta ou sem resumo válido.")


def verify(root):
    def execute(*args):
        result = subprocess.run(args, cwd=root, timeout=900, stdout=subprocess.PIPE,
                                stderr=subprocess.STDOUT)
        output = result.stdout.decode("utf-8", "replace")
        print(output, end="", flush=True)
        result.check_returncode()
        return output

    has_private = all((root / "samples" / name).is_file()
                      for name in ("FRUTAS.dxf", "FRUTAS.plt"))
    status = "failed"
    try:
        report = execute(sys.executable, "-B", "-m", "unittest", "discover", "-s", ".agent/tests")
        if not re.search(r"Ran [1-9][0-9]* tests? in ", report):
            raise ValueError("Suíte de governança vazia.")
        runner = ("dotnet", "run", "--project", "Tests", "-c", "Release")
        validate_report(execute(*runner, "--", "--synthetic-only"))
        execute("dotnet", "build", "Desktop", "-c", "Release")
        if has_private:
            validate_report(execute(*runner))
        else:
            print("Regressão privada pendente. Amostras locais incompletas.")
        status = "passed" if has_private else "public-only"
    finally:
        audit("verification", status=status, private_samples=has_private)
    return 0


def main():
    parser = argparse.ArgumentParser()
    actions = parser.add_subparsers(dest="action", required=True)
    actions.add_parser("pre-edit").add_argument("path", type=Path)
    diff = actions.add_parser("integrity")
    diff.add_argument("base")
    diff.add_argument("head", nargs="?", default="HEAD")
    actions.add_parser("verify")
    args = parser.parse_args()
    root = Path(os.fsdecode(git("rev-parse", "--show-toplevel").rstrip(b"\n"))).resolve()
    if args.action == "pre-edit":
        return pre_edit(root, args.path)
    if args.action == "integrity":
        return integrity(args.base, args.head)
    return verify(root)


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (OSError, ValueError, subprocess.SubprocessError) as error:
        print(f"Verificação interrompida. {error}", file=sys.stderr)
        sys.exit(1)
