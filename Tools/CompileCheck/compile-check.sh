#!/usr/bin/env bash
# ─────────────────────────────────────────────────────────────────────────────
# Compile-check every C# script of IRON FRONT 3D with a real C# compiler,
# outside Unity. Exits non-zero on the first error.
#
#   bash Tools/CompileCheck/compile-check.sh
#
# Requires: .NET SDK 8+ on PATH (or ~/.dotnet), internet for the NuGet restore.
# What it does NOT do: build an APK, run Unity tests, or prove runtime
# behaviour. It only proves the code type-checks against real Unity APIs.
#
# Why the temporary copy: the reference assemblies available offline are
# Unity 2022.3, where Rigidbody.velocity is the current name. Unity 6 renamed
# it to linearVelocity, which is what the project uses (and 2022 does not have).
# So the check copy rewrites linearVelocity -> velocity. The project itself is
# never modified.
# ─────────────────────────────────────────────────────────────────────────────
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

export PATH="$HOME/.dotnet:$PATH"
command -v dotnet >/dev/null || {
  echo "dotnet not found. Install with:" >&2
  echo '  curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0 --install-dir ~/.dotnet' >&2
  exit 1
}

# ---- 1. Unity-6 -> 2022.3 name normalisation (verification copy only) ----
mkdir -p "$WORK/src"
cp -r "$ROOT/Assets/Scripts/." "$WORK/src/"
rm -rf "$WORK/src/Editor"
find "$WORK/src" -name '*.cs' -exec sed -i 's/\.linearVelocity/.velocity/g' {} +
cp -r "$ROOT/Assets/Tests/." "$WORK/tests/" 2>/dev/null || mkdir -p "$WORK/tests" && cp -r "$ROOT/Assets/Tests/." "$WORK/tests/" 2>/dev/null || true

# ---- 2. Runtime + tests (InputSystem stand-in, no UnityEditor needed) ----
cat > "$WORK/runtime.csproj" <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Nullable>disable</Nullable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <NoWarn>CS0618;CS0649;CS0169;CS0414;CS0162;CS0108;CS0114;CS1591;CS0219;CS0693;CS0067</NoWarn>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <DefineConstants>UNITY_INCLUDE_TESTS</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="RocketModFix.UnityEngine.Redist" Version="2022.3.62.3" />
    <PackageReference Include="NUnit" Version="3.14.0" />
  </ItemGroup>
  <ItemGroup>
    <Compile Include="stubs/**/*.cs" />
    <Compile Include="src/**/*.cs" />
    <Compile Include="tests/**/*.cs" />
  </ItemGroup>
</Project>
XML
cp -r "$ROOT/Tools/CompileCheck/stubs" "$WORK/stubs"

echo "▶ [1/3] runtime + tests ($(find "$WORK/src" "$WORK/tests" -name '*.cs' | wc -l) files)"
( cd "$WORK" && dotnet build runtime.csproj -v q --nologo ) | sed 's/^/    /'

# ---- 3. Editor scripts (needs the real UnityEditor.dll) ----
cat > "$WORK/editor.csproj" <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Nullable>disable</Nullable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <NoWarn>CS0618;CS0649;CS0169;CS0414;CS0162;CS0108;CS0114;CS1591;CS0219;CS0693;CS0067</NoWarn>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="RocketModFix.UnityEngine.Redist" Version="2022.3.62.3" />
    <Reference Include="UnityEditor">
      <HintPath>editorref/UnityEditor.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
  <ItemGroup>
    <Compile Include="stubs/**/*.cs" />
    <Compile Include="src/**/*.cs" />
    <Compile Include="edit/**/*.cs" />
  </ItemGroup>
</Project>
XML
mkdir -p "$WORK/edit"
cp -r "$ROOT/Assets/Scripts/Editor/." "$WORK/edit/"
mkdir -p "$WORK/editorref"
if [ ! -f "$WORK/editorref/UnityEditor.dll" ]; then
  curl -sSL -m 300 -o "$WORK/sdk.nupkg" \
    "https://www.nuget.org/api/v2/package/Unity3D.SDK/2021.1.14.1"
  ( cd "$WORK" && unzip -o -q sdk.nupkg -d sdk && cp sdk/lib/UnityEditor.dll editorref/ )
fi

echo "▶ [2/3] editor scripts ($(find "$WORK/edit" -name '*.cs' | wc -l) files)"
( cd "$WORK" && dotnet build editor.csproj -v q --nologo ) | sed 's/^/    /'

echo
echo "✅ compile-check finished: 0 errors (see the two 'Build succeeded' lines above)"
echo "   runtime+tests: $(find "$WORK/src" "$WORK/tests" -name '*.cs' | wc -l) files"
echo "   editor:        $(find "$WORK/edit" -name '*.cs' | wc -l) files"
