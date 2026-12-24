"""Exercise the actual Windows binaries in a temporary folder, without game data."""

import shutil
import subprocess
import sys
from pathlib import Path
from tempfile import TemporaryDirectory


def run(root, exe, code, expected=b""):
    command = "--check-assets" if exe == "augustus.exe" else "--check-installation"
    p = subprocess.run([root / exe, command], cwd=root, capture_output=True,
                       timeout=60, creationflags=subprocess.CREATE_NO_WINDOW)
    if p.returncode != code or expected not in p.stdout:
        raise RuntimeError(f"{exe} returned {p.returncode}: {p.stdout[:300]} {p.stderr[:300]}")
    print("OK", exe, expected.decode() or f"exit {code}")


with TemporaryDirectory(prefix="claudius-") as tmp:
    root = Path(tmp) / "Test package"
    shutil.copytree(sys.argv[1], root)
    engine = "augustus.exe"
    manager = "Claudius.exe"
    assets = root / "assets"
    run(root, engine, 0, b"OK\t")
    run(root, manager, 0)
    icon = assets / "Graphics/UI/Empire_Icon_Roman_01.png"
    data = icon.read_bytes()
    icon.write_bytes(data[:-1] + bytes([data[-1] ^ 1]))
    run(root, engine, 2, b"changed\tGraphics/UI/Empire_Icon_Roman_01.png")
    run(root, manager, 2)
    icon.unlink()
    run(root, engine, 2, b"missing\tGraphics/UI/Empire_Icon_Roman_01.png")
    icon.write_bytes(data)
    extra = assets / "Graphics/previous.XML"
    extra.write_text("<assetlist/>")
    run(root, engine, 2, b"unexpected\tGraphics/previous.XML")
    extra.unlink()
    optional = next((assets / "Sounds").rglob("*.ogg"))
    optional.unlink()
    run(root, engine, 0, b"optional\tSounds/")
    run(root, manager, 1)
    assets.rename(root / "old")
    run(root, engine, 2, b"missing\tassets")
    run(root, manager, 2)
    (root / "SDL2_mixer.dll").write_bytes(b"wrong version")
    run(root, manager, 2, b"SDL2_mixer.dll")
    (root / "SDL2_mixer.dll").unlink()
    run(root, manager, 2, b"SDL2_mixer.dll")
    (root / engine).write_bytes(b"wrong version")
    run(root, manager, 2, b"augustus.exe")
