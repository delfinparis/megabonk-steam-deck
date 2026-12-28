#!/usr/bin/env bash
# Installs BepInEx + BonkQoL 1.0.0 into the Proton (Windows) copy of Megabonk on SteamOS.
# Usage: bash install-bonkqol.sh [optional path to the Megabonk folder]
#        bash install-bonkqol.sh --off   (turn mods off)   --on   (turn them back on)
set -euo pipefail
export MOD_SHA=21e692ed6542462f406aaedeab1936cbc500b846b088b3941c781e93645761d4
export BEP_SHA=d475eb6c481a9c117adfad6c8580508e384de242518207c704a184a0e4062217
exec python3 -I - "$@" <<'PY'
import hashlib, io, os, re, shutil, subprocess, sys, time, zipfile
from pathlib import Path

BASE = "https://thunderstore.io/package/download/"
BEP = (BASE + "BepInEx/BepInExPack_IL2CPP/6.0.794/", os.environ["BEP_SHA"])
MOD = (BASE + "NoHurry/BonkQoL/1.0.0/", os.environ["MOD_SHA"])
home = Path.home()

def find_game():
    libs = []
    for root in (home/".local/share/Steam", home/".steam/steam"):
        libs.append(root)
        vdf = root/"steamapps/libraryfolders.vdf"
        if vdf.is_file():
            libs += [Path(p) for p in re.findall(r'"path"\s+"([^"]+)"', vdf.read_text(errors="replace"))]
    found = [l/"steamapps/common/Megabonk" for l in libs]
    found = [g for g in found if g.is_dir()]
    if not found:
        sys.exit("Couldn't find Megabonk. Is it installed? You can also pass its folder as an argument.")
    return next((g for g in found if (g/"Megabonk.exe").is_file()), found[0])

def fetch(url, sha):
    print("Downloading", url)
    data = subprocess.run(["curl", "-fsSL", "--retry", "3", url], check=True, stdout=subprocess.PIPE).stdout
    if hashlib.sha256(data).hexdigest() != sha:
        sys.exit("Download doesn't match the file this script was tested with. Nothing was changed.")
    return zipfile.ZipFile(io.BytesIO(data))

def extract(z, prefix, dest):
    for i in z.infolist():
        name = i.filename.replace("\\", "/")   # the mod's zip uses Windows separators
        if not name.startswith(prefix) or name.endswith("/"):
            continue
        rel = Path(name[len(prefix):])
        if rel.is_absolute() or ".." in rel.parts:
            sys.exit("Unsafe path in zip: " + name)
        out = dest/rel
        if out.exists() and "config" in rel.parts:
            continue                            # keep existing settings
        out.parent.mkdir(parents=True, exist_ok=True)
        out.write_bytes(z.read(i))

args = sys.argv[1:]
flag = args.pop(0) if args and args[0] in ("--on", "--off") else None
game = Path(args[0]).expanduser() if args else find_game()
print("Game folder:", game)

if flag:
    on, off = game/"winhttp.dll", game/"winhttp.dll.off"
    src, dst = (off, on) if flag == "--on" else (on, off)
    if src.exists():
        src.replace(dst)
    elif not dst.exists():
        sys.exit("The mod loader isn't installed.")
    print("Mods are", flag[2:] + ".")
    sys.exit()

if not (game/"Megabonk.exe").is_file():
    sys.exit("""
This is the native Linux version, which this mod loader can't use. Switch it to Proton first:
  Steam > Megabonk > Properties > Compatibility
  > Force the use of a specific Steam Play compatibility tool > Proton 9.0
Let Steam finish the download, then run this script again.""")

bep, mod = fetch(*BEP), fetch(*MOD)

for save in (home/".config/unity3d").glob("*/Megabonk"):
    backup = home/f"Megabonk-save-backup-{time.strftime('%Y%m%d-%H%M%S')}"
    shutil.copytree(save, backup)
    print("Backed up native Linux save data to", backup)

extract(bep, "BepInExPack/", game)
extract(mod, "plugins/", game/"BepInEx/plugins")
(game/"winhttp.dll.off").unlink(missing_ok=True)

print('''
Installed. Last step: Steam > Megabonk > Properties > General > Launch Options, paste:

  WINEDLLOVERRIDES="winhttp=n,b" %command%
''')
PY
