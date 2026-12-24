#!/bin/bash
# Presentation·Editor(UnityEngine을 쓰는 코드)을 Unity 없이 컴파일해 본다. UnityEngine은 UnityStub/의 빈 껍데기다.
#   tools/unitystub/check.sh
# 준비(한 번): apt-get update && apt-get install -y --no-install-recommends dotnet-sdk-8.0
# 오류가 없으면 "Build succeeded"만 나온다. 대역에 없는 Unity 멤버를 새로 쓰면 CS0117/CS1061이 난다:
# 진짜 Unity API에 있는지 확인한 뒤 UnityStub/에 더한다.
set -e
cd "$(dirname "$0")/../.."
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
mkdir -p ci/out/emptyfeed
FEED="-p:RestoreSources=$PWD/ci/out/emptyfeed -p:NuGetAudit=false"
for p in tools/unitystub/*.csproj; do
  dotnet build "$p" -c Release $FEED -v q 2>&1 | grep -E 'error|Build succeeded' | sed -E 's/ \[[^]]*\]$//' | sort -u
done
