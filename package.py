"""Build the Thunderstore zip from the Release build and the package folder."""
import json
import zipfile
from pathlib import Path

root = Path(__file__).resolve().parent
manifest = json.loads((root / "package/manifest.json").read_text(encoding="utf-8"))
name = manifest["name"]
version = manifest["version_number"]

if f'Version = "{version}"' not in (root / "Plugin.cs").read_text(encoding="utf-8"):
    raise SystemExit("Plugin.cs and manifest.json have different versions")

out = root / "dist" / f"{name}-{version}.zip"
out.parent.mkdir(exist_ok=True)
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
    for file in ("manifest.json", "README.md", "CHANGELOG.md", "icon.png"):
        z.write(root / "package" / file, file)
    z.write(root / "LICENSE", "LICENSE")
    z.write(root / f"bin/Release/netstandard2.1/{name}.dll", f"plugins/{name}.dll")
print(out)
