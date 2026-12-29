#!/bin/bash
# Runs the rule tests (Assets/Omnivex/Tests) in a few seconds without starting Unity: bash tools/quicktest/run.sh [part of a test's name]
# The full run inside Unity (unity test . --mode EditMode) still decides before a release.
cd "$(dirname "$0")/../.." || exit 1
E="${UNITY_DATA:-C:/Program Files/Unity/Hub/Editor/6000.6.9f1/Editor/Data}"; D="$E/DotNetSdk"; O="Temp_quicktest"; O="${TMPDIR:-/tmp}/omx_quicktest"; mkdir -p "$O"; O="$(cygpath -m "$O" 2>/dev/null || echo "$O")"
V=$(ls "$D/shared/Microsoft.NETCore.App" | tail -1); S=$(ls "$D/sdk" | tail -1); N=$(ls -d Library/PackageCache/com.unity.ext.nunit@*/net472/unity-custom/nunit.framework.dll | head -1)
REF=(); for f in "$D/shared/Microsoft.NETCore.App/$V"/System*.dll "$D/shared/Microsoft.NETCore.App/$V"/{mscorlib,netstandard,Microsoft.CSharp}.dll; do case "$f" in *Native*) ;; *) REF+=(-r:"$f");; esac; done
"$D/dotnet.exe" exec "$D/sdk/$S/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib -target:exe -langversion:9 -nowarn:0169,0414,0649,0168,0219,1998,1701,1702,0436 "${REF[@]}" -r:"$N" -out:"$O/quicktest.dll" $(find Assets/Omnivex/Core Assets/Omnivex/Tests -name "*.cs") tools/quicktest/Stubs.cs || exit 2
cp "$N" "$O/"; echo "{\"runtimeOptions\":{\"tfm\":\"net8.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$V\"}}}" > "$O/quicktest.runtimeconfig.json"
"$D/dotnet.exe" exec "$O/quicktest.dll" "$@"
