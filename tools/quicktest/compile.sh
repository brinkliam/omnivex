#!/bin/bash
# Checks in about a minute that the code compiles, without starting Unity: bash tools/quicktest/compile.sh [core|game|editor|all]
#   game: Core and Game. editor: also the Editor tools. all: also the parts only an Android phone runs, and the tests.
# Needs a Library folder from an earlier Unity start. With "editor" three errors are normal: AndroidPlatformIconKind (twice) and AndroidExternalToolsSettings.
cd "$(dirname "$0")/../.." || exit 1
E="${UNITY_DATA:-C:/Program Files/Unity/Hub/Editor/6000.6.9f1/Editor/Data}"; O="${TMPDIR:-/tmp}/omx_compile"; mkdir -p "$O"; O="$(cygpath -m "$O" 2>/dev/null || echo "$O")"; V=$(ls "$E/DotNetSdk/sdk" | tail -1); LIB="${OMX_LIBRARY:-Library}"; L=$LIB/ScriptAssemblies
CSC=("$E/DotNetSdk/dotnet.exe" exec "$E/DotNetSdk/sdk/$V/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib -target:library -langversion:9 -nowarn:0169,0414,0649,0168,0219,1998 -r:"$E/NetStandard/ref/2.1.0/netstandard.dll")
"${CSC[@]}" -out:"$O/OMX.Core.dll" $(find Assets/Omnivex/Core -name "*.cs") 2>&1 | grep -E "error|warning CS8" | head -40; echo "--- core done"
[ "$1" == "core" ] && exit 0
REFS=(); for f in "$E"/Managed/UnityEngine/UnityEngine*.dll $L/Unity.InputSystem.dll $L/Unity.RenderPipelines.Universal.Runtime.dll $L/Unity.RenderPipelines.Core.Runtime.dll $L/Unity.Mathematics.dll $L/UnityEngine.UI.dll; do [ -f "$f" ] && REFS+=(-r:"$f"); done
"${CSC[@]}" -r:"$O/OMX.Core.dll" "${REFS[@]}" -out:"$O/OMX.Game.dll" $(find Assets/Omnivex/Game -name "*.cs") 2>&1 | grep error | head -60; echo "--- game done"
[ "$1" == "all" ] && { "${CSC[@]}" -define:UNITY_ANDROID -r:"$O/OMX.Core.dll" "${REFS[@]}" -out:"$O/OMX.Game.Android.dll" $(find Assets/Omnivex/Game -name "*.cs") 2>&1 | grep error | head -30; echo "--- game for Android done"; }
[ "$1" == "editor" ] || [ "$1" == "all" ] || exit 0
for f in "$E"/Managed/UnityEngine/UnityEditor*.dll "$E/NetStandard/compat/2.1.0/shims/netfx/mscorlib.dll" $L/OMX.Monetization.dll; do [ -f "$f" ] && REFS+=(-r:"$f"); done
"${CSC[@]}" -define:UNITY_EDITOR -r:"$O/OMX.Core.dll" -r:"$O/OMX.Game.dll" "${REFS[@]}" -out:"$O/OMX.Editor.dll" $(find Assets/Omnivex/Editor -name "*.cs") 2>&1 | grep error | cut -c1-260 | head -30; echo "--- editor done"
[ "$1" == "all" ] || exit 0
NUNIT=$(ls -d "$LIB"/PackageCache/com.unity.ext.nunit@*/net472/unity-custom/nunit.framework.dll | head -1)
"${CSC[@]}" -define:UNITY_INCLUDE_TESTS -r:"$O/OMX.Core.dll" "${REFS[@]}" -r:"$NUNIT" -out:"$O/OMX.Tests.dll" $(find Assets/Omnivex/Tests -name "*.cs") 2>&1 | grep error | cut -c1-260 | head -30; echo "--- tests done"
