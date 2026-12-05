"""Verify sample output and malformed inputs with an already built project."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent
COMMAND = ["dotnet", str(ROOT / "bin/Release/net8.0/App.dll")]


def run(path, expected_code=0):
    result = subprocess.run([*COMMAND, str(path)], cwd=ROOT, text=True, capture_output=True, timeout=20)
    assert result.returncode == expected_code, (result.returncode, result.stdout, result.stderr)
    return json.loads(result.stdout) if expected_code == 0 else result.stderr.strip()


def variant(data, expected_code=0):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "input.json"
        path.write_text(json.dumps(data), encoding="utf-8")
        return run(path, expected_code)


sample = json.loads((ROOT / "sample.json").read_text(encoding="utf-8"))
report = run(ROOT / "sample.json")
assert variant({}, 2), "Expected a clear error for missing input fields"

assert report["intersections"] == [
    {"first": "Lower B", "second": "Lower C", "area": 2.25},
    {"first": "Lower C", "second": "Upper B", "area": .75},
]
assert [span["openWidth"] for span in report["spans"]] == [3, 2, 1, 0, 1, None]
assert report["narrowestOpenWidth"] == 0
assert [(span["fromX"], span["toX"], span["signedGap"]) for span in report["constrictions"]] == [(8, 11, -.25)]
assert variant({"stalls": sample["stalls"][:1]})["narrowestOpenWidth"] is None
touch = variant({"stalls": [sample["stalls"][0], {"id": "Upper", "row": "upper",
    "x": 0, "y": 2, "width": 6, "depth": 1}]})
assert touch["intersections"] == [] and touch["narrowestOpenWidth"] == 0
assert "positive dimensions" in variant({"stalls": [dict(sample["stalls"][0], depth=0)]}, 2)
print("Sample, edge case and invalid input checks passed.")
