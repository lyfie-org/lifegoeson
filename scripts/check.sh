#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

dotnet build Iamalive.slnx --configuration Release
dotnet format Iamalive.slnx --verify-no-changes --no-restore
dotnet test --project iamalive.api/tests/Iamalive.Tests --configuration Release --no-build

docker buildx build --platform linux/amd64,linux/arm64 --output type=cacheonly .
scripts/smoke.sh
