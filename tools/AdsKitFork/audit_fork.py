"""Verify the internal Assets-based fork without changing the project.

Run --record after reviewing a fork release; commit its lockfile with the patch.
SDK packages retain their own licenses and are intentionally excluded from export.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import tarfile
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FORK = ROOT / "Assets/Plugins/NebulaSoft/AdsKit"
LOCK = FORK / "fork-files.json"
FOLDERS = (FORK, ROOT / "Assets/Plugins/NebulaSoft/CoreLibrary")


def inventory():
    result = {}
    for folder in FOLDERS:
        for path in sorted(folder.rglob("*")):
            if not path.is_file() or path == LOCK or path.name == ".git":
                continue
            raw = path.read_bytes()
            if path.suffix == ".meta":
                match = re.search(rb"^guid: ([0-9a-f]{32})", raw, re.M)
                if not match:
                    raise ValueError(f"Missing GUID: {path}")
                value = {"guid": match.group(1).decode()}
            else:
                # Git can change line endings; content checks are independent of autocrlf.
                if path.suffix.lower() in {".cs", ".json", ".asmdef", ".xml", ".md", ".txt", ".h", ".mm", ".swift", ".gradle", ".properties", ".command"} or not path.suffix:
                    raw = raw.replace(b"\r\n", b"\n")
                value = {"sha256": hashlib.sha256(raw).hexdigest()}
            result[path.relative_to(ROOT).as_posix()] = value
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--record", action="store_true")
    parser.add_argument("--export", type=Path, help="Export fork + integration for an existing NebulaSoft template")
    args = parser.parse_args()
    current = inventory()
    if args.record:
        LOCK.write_text(json.dumps(current, indent=2, sort_keys=True) + "\n", encoding="utf8")
        print(f"Recorded {len(current)} files and GUIDs.")
    else:
        expected = json.loads(LOCK.read_text(encoding="utf8"))
        changed = [name for name in sorted(current.keys() | expected.keys()) if current.get(name) != expected.get(name)]
        if changed:
            raise SystemExit("Fork differs from reviewed release:\n" + "\n".join(changed))
        print(f"PASS: {len(current)} fork files/GUIDs match the reviewed release.")
    package = json.loads((FORK / "package.json").read_text(encoding="utf8"))
    manifest = json.loads((FORK / "fork-manifest.json").read_text(encoding="utf8"))
    assert package["version"] == manifest["forkVersion"], "Fork versions disagree"
    assert (FORK / "LICENSE").read_text(encoding="utf8").startswith("MIT License")
    assert "Copyright (c) 2025 Voxel Busters" in (FORK / "LICENSE").read_text(encoding="utf8")
    dependency = json.loads((ROOT / "Packages/manifest.json").read_text(encoding="utf8"))["dependencies"]
    assert dependency.get("com.unity.services.levelplay") == "9.3.0", "LevelPlay must stay pinned"
    sdk = ROOT / "Assets/MaxSdk/Scripts/MaxSdk.cs"
    if sdk.exists():
        assert '"8.6.2"' in sdk.read_text(encoding="utf-8-sig"), "MAX version differs from tested baseline"
    native = ROOT / "Assets/LevelPlay/Editor/IronSourceSDKDependencies.xml"
    assert "mediation-sdk:9.3.0" in native.read_text(encoding="utf8"), "Native LevelPlay SDK pin is missing"
    print("PASS: attribution, package version, and installed SDK pins.")
    upstream = json.loads((FORK / "upstream-files.json").read_text(encoding="utf8"))
    ui_files = {name: digest for name, digest in upstream.items()
                if name.startswith("AdsKit/Editor/Inspectors/") or name in {
                    "AdsKit/Editor/AdsKitMenuManager.cs", "AdsKit/Editor/AdsKitSettingsEditorUtility.cs"}}
    for name, digest in ui_files.items():
        raw = (ROOT / "Assets/Plugins/NebulaSoft" / name).read_bytes().replace(b"\r\n", b"\n")
        # Branding is intentionally different; the underlying controls/layout stay upstream.
        if name == "AdsKit/Editor/Inspectors/AdsKitSettingsInspector.cs":
            raw = re.sub(rb"        // NEBULASOFT_BRANDING_BEGIN\n.*?        // NEBULASOFT_BRANDING_END\n\n", b"", raw, flags=re.S)
            raw = re.sub(rb"            // NEBULASOFT_CREDITS_BEGIN\n.*?            // NEBULASOFT_CREDITS_END\n", b"", raw, flags=re.S)
            raw = re.sub(rb'new ButtonMeta\(label: "Documentation",  onClick:', b'new ButtonMeta(label: "Tutorials",      onClick:', raw)
            raw = re.sub(rb'new ButtonMeta\(label: "Changelog",      onClick:', b'new ButtonMeta(label: "Discord",        onClick:', raw)
            raw = re.sub(rb'new ButtonMeta\(label: "Third-party notices", onClick:', b'new ButtonMeta(label: "Write Review",\tonClick:', raw)
            raw = re.sub(rb'new ButtonMeta\(label: "Module guide",   onClick:', b'new ButtonMeta(label: "Subscribe",\t\tonClick:', raw)
        elif name == "AdsKit/Editor/AdsKitMenuManager.cs":
            raw = raw.replace(b'"Window/NebulaSoft/Ads"', b'"Window/Voxel Busters/Ads Kit"')
        elif name == "AdsKit/Editor/AdsKitSettingsEditorUtility.cs":
            raw = raw.replace(b'"Project/NebulaSoft/Ads"', b'"Project/Voxel Busters/Ads Kit"')
        raw = re.sub(rb'^[ \t]*\[UnityEngine.Scripting.APIUpdating.MovedFrom\([^\n]+\)\]\n', b'', raw, flags=re.M)
        raw = raw.replace(b'NebulaSoft.AdsKit', b'VoxelBusters.AdsKit').replace(b'NebulaSoft.CoreLibrary', b'VoxelBusters.CoreLibrary')
        raw = raw.replace(b'ENABLE_NEBULASOFT_ADS_KIT', b'ENABLE_VOXELBUSTERS_ADS_KIT')
        raw = raw.replace(b'com.nebulasoft.adskit', b'com.voxelbusters.adskit')
        raw = raw.replace(b'new nebulasoft.adskit()', b'new voxelbusters.adskit()')
        assert hashlib.sha256(raw).hexdigest() == digest, f"Original Ads Kit authoring UI changed: {name}"
    print(f"PASS: {len(ui_files)} Ads Kit authoring files match upstream 2.3.0 after explicit branding substitutions.")
    migration_path = ROOT / "output/AdsKitFork/namespace-migration.json"
    migration = json.loads(migration_path.read_text(encoding="utf8"))
    for name, guid in migration["preservedGuids"].items():
        assert (ROOT / name).exists(), f"Migrated asset is missing: {name}"
        raw = (ROOT / name).read_bytes()
        assert re.search(rb"^guid: " + guid.encode() + rb"\r?$", raw, re.M), f"Migrated GUID changed: {name}"
    for item in migration["removedFiles"]:
        assert not (ROOT / item["path"]).exists(), f"Retired promotion/bridge asset returned: {item['path']}"
    print(f"PASS: {len(migration['preservedGuids'])} migrated GUIDs retained; {len(migration['removedFiles'])} unused assets retired.")
    assert not (ROOT / migration["sourceRoot"]).exists(), "Old plugin root must not remain installed"
    for folder in FOLDERS:
        for path in folder.rglob("*.cs"):
            source = path.read_text(encoding="utf-8-sig")
            assert not re.search(r"^\s*(namespace|using)\s+VoxelBusters\b", source, re.M), f"Old namespace in {path}"
        for path in folder.rglob("*.asmdef"):
            assert "VoxelBusters" not in path.read_text(encoding="utf8"), f"Old assembly reference in {path}"
    for item in migration["typeMappings"]:
        source = (ROOT / item["file"]).read_text(encoding="utf-8-sig")
        assert item["sourceAssembly"] in source and "APIUpdating.MovedFrom" in source, f"Missing type migration: {item['file']}"
    for path in (FORK / "EditorResources/Packages").glob("*Adapter.unitypackage"):
        with tarfile.open(path, "r:gz") as archive:
            for member in archive.getmembers():
                if member.isfile() and member.name.endswith("/pathname"):
                    asset_path = archive.extractfile(member).read().decode("utf-8-sig")
                    assert asset_path.startswith("Assets/Plugins/NebulaSoft/AdsKit/Generated"), f"Old adapter installation path: {asset_path}"
    print("PASS: NebulaSoft namespaces, assembly references, type migrations and adapter install paths.")
    if args.export:
        destination = args.export.resolve()
        destination.parent.mkdir(parents=True, exist_ok=True)
        paths = set(current) | {LOCK.relative_to(ROOT).as_posix()}
        paths.update(["Assets/Plugins/NebulaSoft.meta", "Assets/Plugins/NebulaSoft/AdsKit.meta", "Assets/Plugins/NebulaSoft/CoreLibrary.meta", "output/AdsKitFork/namespace-migration.json"])
        for folder in (ROOT / "Assets/NebulaSoft Core/Modules/Ads", ROOT / "Assets/NebulaSoft Core/Modules/Consent", ROOT / "Assets/NebulaSoft Core/Examples/Example 04 - Ads"):
            paths.update(p.relative_to(ROOT).as_posix() for p in folder.rglob("*") if p.is_file())
        paths.update(["docs/ads-fork.md", "docs/ads-module.md", "docs/consent-module.md", "THIRD_PARTY_NOTICES.md", "tools/AdsKitFork/audit_fork.py", "tools/AdsKitFork/repack_adapters.py", "Assets/LevelPlay/Editor/IronSourceSDKDependencies.xml", "Assets/LevelPlay/Editor/IronSourceSDKDependencies.xml.meta"])
        with zipfile.ZipFile(destination, "w", zipfile.ZIP_DEFLATED) as archive:
            for name in sorted(paths):
                archive.write(ROOT / name, name)
        print(f"Exported {destination}; requires NebulaSoft template + separately installed SDKs.")


if __name__ == "__main__":
    main()
