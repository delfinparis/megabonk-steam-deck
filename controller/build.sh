#!/usr/bin/env bash
# Tests and builds the controller plugin, then embeds it in install-bonkqol.sh.
# Needs the .NET 8 SDK. Usage: controller/build.sh <path to BepInEx/core>
set -euo pipefail
core=$(realpath "$1"); here=$(cd "$(dirname "$0")" && pwd)
dotnet run --project "$here/tests"
rm -rf "$here/bin" "$here/obj"
dotnet build "$here/BonkQoLController.csproj" -c Release -p:BepInExCore="$core"
python3 - "$here/bin/Release/net6.0/BonkQoLController.dll" "$here/../install-bonkqol.sh" <<'PY'
import base64, re, sys
b64 = base64.encodebytes(open(sys.argv[1], "rb").read()).decode()
s = open(sys.argv[2]).read()
s, n = re.subn(r'(?s)(CONTROLLER_DLL = """\n).*?(""")', lambda m: m[1] + b64 + m[2], s)
assert n == 1, "marker not found"
open(sys.argv[2], "w").write(s)
PY
