"""Run from any directory. Errors propagate as a nonzero exit."""

import json
from pathlib import Path
from subprocess import run
import sys
from tempfile import TemporaryDirectory
from check47 import ROOT, check, require


def main():
    for test in (
        "property",
        "verify",
        "tenure",
        "catalog",
        "demand",
        "profit",
        "landDemand",
    ):
        data = run(["node", test + "47.cjs"], cwd=ROOT, stdout=-1, check=True).stdout
        if test in ("demand", "profit"):
            reference = ROOT.parent.parent / "Docs" / "Research" / (test + "47.json")
            require(json.loads(data) == json.loads(reference.read_bytes()), test)
        print("PASS", test, flush=True)
    run(
        [
            sys.executable,
            "-B",
            "-m",
            "unittest",
            "test_packet47",
            "test_layout47",
            "test_sync47",
        ],
        cwd=ROOT,
        check=True,
    )
    for script in ("trial47", "packet47", "sync47"):
        run([sys.executable, "-B", script + ".py"], cwd=ROOT, check=True)
    with TemporaryDirectory() as folder:
        out = Path(folder)
        run(
            [sys.executable, "-B", "land47.py", "--seed", "47", "--out", folder],
            cwd=ROOT,
            check=True,
        )
        check(out)
        for f in out.iterdir():
            require(f.read_bytes() == (ROOT / "out47" / f.name).read_bytes(), f.name)
        for name in ("height.raw", "sectors.json", "woods.bytes"):
            path = out / name
            before = path.read_bytes()
            path.write_bytes(before[:2])
            try:
                check(out)
            except ValueError:
                print("rejected", name)
            else:
                raise AssertionError(name)
            path.write_bytes(before)
    print("PASS 47E")


if __name__ == "__main__":
    main()
