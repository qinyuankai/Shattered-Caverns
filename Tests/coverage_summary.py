"""Summarise only linked production C# files, excluding test and SDK code."""
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

files = list(Path(sys.argv[1]).rglob("coverage.cobertura.xml"))
if len({path.read_bytes() for path in files}) != 1:
    raise SystemExit("Specify a single test run directory containing one Cobertura file")
root = ET.parse(files[0]).getroot()
expected = {"GameConfiguration.cs", "GameSaveStore.cs", "WinterMirror.cs"}
counts = {}
for cls in root.findall(".//class"):
    name = cls.get("filename").replace(chr(92), "/").split("/")[-1]
    if name not in expected:
        raise SystemExit(f"Unexpected coverage source: {name}")
    values = counts.setdefault(name, [0, 0])
    for line in cls.findall("./lines/line"):
        values[0] += int(int(line.get("hits")) > 0)
        values[1] += 1
if set(counts) != expected:
    raise SystemExit("Coverage does not include all production files")
for name, (hits, total) in sorted(counts.items()):
    print(f"{name}: {hits}/{total} lines ({hits/total:.2%})")
for unit in ("lines", "branches"):
    hits, total = (int(root.get(f"{unit}-{key}")) for key in ("covered", "valid"))
    print(f"{unit}: {hits}/{total} ({hits/total:.2%})")
