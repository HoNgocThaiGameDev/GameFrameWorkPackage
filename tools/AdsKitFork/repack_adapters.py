"""Rebuild the bundled adapter sources while retaining upstream archive paths/GUIDs."""
import gzip
import io
import tarfile
from pathlib import Path

root = Path(__file__).resolve().parents[2]
packages = root / "Assets/Plugins/VoxelBusters/AdsKit/EditorResources/Packages"
for name in ("GoogleMobileAds", "AppLovin", "LevelPlay"):
    archive_path = packages / (name + "Adapter.unitypackage")
    output = io.BytesIO()
    with tarfile.open(archive_path, "r:gz") as source, tarfile.open(fileobj=output, mode="w") as destination:
        members = source.getmembers()
        lookup = {member.name: member for member in members}
        updated = 0
        for member in members:
            content = source.extractfile(member).read() if member.isfile() else None
            if member.name.endswith("/asset"):
                path_member = lookup.get(member.name.rsplit("/", 1)[0] + "/pathname")
                if path_member is not None:
                    relative = source.extractfile(path_member).read().decode("utf-8-sig")
                    asset = (root / relative).resolve()
                    allowed = root / "Assets/Plugins/VoxelBusters/AdsKit/Generated"
                    if not asset.is_relative_to(allowed):
                        raise ValueError("Unexpected adapter archive path: " + relative)
                    if asset.suffix == ".cs":
                        content = asset.read_bytes()
                        updated += 1
            if content is not None:
                member.size = len(content)
            member.mtime = 0
            destination.addfile(member, io.BytesIO(content) if content is not None else None)
    archive_path.write_bytes(gzip.compress(output.getvalue(), mtime=0))
    print(f"Updated {archive_path.name}: {updated} source files; original GUIDs preserved.")
