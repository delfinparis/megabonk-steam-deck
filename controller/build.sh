#!/usr/bin/env bash
# Tests and builds the controller plugin, embeds it in install-bonkqol.sh, and packs that as dist/install-bonkqol.tar.gz.
# Needs the .NET 8 SDK. Usage: controller/build.sh <path to BepInEx/core> <path to BepInEx/interop>
set -euo pipefail
core=$(realpath "$1"); interop=$(realpath "$2"); here=$(cd "$(dirname "$0")" && pwd)
dotnet run --project "$here/tests"
rm -rf "$here/bin" "$here/obj"
dotnet build "$here/BonkQoLController.csproj" -c Release -p:BepInExCore="$core" -p:GameInterop="$interop"
python3 - "$here/bin/Release/net6.0/BonkQoLController.dll" "$here/../install-bonkqol.sh" <<'PY'
import base64, os, re, sys, tarfile
b64 = base64.encodebytes(open(sys.argv[1], "rb").read()).decode()
s = open(sys.argv[2]).read()
s, n = re.subn(r'(?s)(CONTROLLER_DLL = """\n).*?(""")', lambda m: m[1] + b64 + m[2], s)
assert n == 1, "marker not found"
open(sys.argv[2], "w").write(s)

# Browsers drop a file's permission to run. An archive keeps it.
dist = os.path.join(os.path.dirname(sys.argv[2]), "dist")
os.makedirs(dist, exist_ok=True)
def runnable(t):
    t.mode, t.uid, t.gid, t.uname, t.gname = 0o755, 0, 0, "", ""
    return t
with tarfile.open(os.path.join(dist, "install-bonkqol.tar.gz"), "w:gz") as tar:
    tar.add(sys.argv[2], "install-bonkqol.sh", filter=runnable)
PY
