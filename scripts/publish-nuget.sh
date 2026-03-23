#!/bin/bash
# Builds, tests, packs, and publishes McpAuth to GitHub Packages.
# Bumps patch version automatically before packaging.
#
# Requires .env file in repo root with:
#   GITHUB_TOKEN=ghp_...  (classic PAT with write:packages scope)
#   GITHUB_OWNER=...      (GitHub username or org)
#
# Usage: ./scripts/publish-nuget.sh
# Requires: dotnet SDK, sed, grep

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

# Step 1: Load credentials from .env
if [ ! -f "$REPO_ROOT/.env" ]; then
  echo "ERROR: .env file not found in repo root. See .env.example." >&2
  exit 1
fi

# shellcheck source=/dev/null
source "$REPO_ROOT/.env"

if [ -z "${GITHUB_TOKEN:-}" ]; then
  echo "ERROR: GITHUB_TOKEN not set in .env" >&2
  exit 1
fi
if [ -z "${GITHUB_OWNER:-}" ]; then
  echo "ERROR: GITHUB_OWNER not set in .env" >&2
  exit 1
fi

# Step 2: Bump patch version
CSPROJ="$REPO_ROOT/src/McpAuth/McpAuth.csproj"

echo "==> Bumping patch version..."
CURRENT=$(grep -oP '<Version>\K[^<]+' "$CSPROJ")
IFS='.' read -r MAJOR MINOR PATCH <<< "$CURRENT"
NEW_VERSION="$MAJOR.$MINOR.$((PATCH + 1))"
sed -i "s|<Version>$CURRENT</Version>|<Version>$NEW_VERSION</Version>|" "$CSPROJ"
echo "    Version: $CURRENT -> $NEW_VERSION"

# Step 3: Build
echo "==> Building McpAuth..."
dotnet build "$REPO_ROOT/src/McpAuth" -c Release

# Step 4: Test
echo "==> Running tests..."
dotnet test "$REPO_ROOT/tests/McpAuth.Tests" -c Release --no-build

# Step 5: Pack
echo "==> Packing..."
dotnet pack "$REPO_ROOT/src/McpAuth" -c Release --no-build -o "$REPO_ROOT/artifacts"

# Step 6: Push
NUPKG="$REPO_ROOT/artifacts/Aretaslab.McpAuth.$NEW_VERSION.nupkg"
if [ ! -f "$NUPKG" ]; then
  echo "ERROR: Expected package not found: $NUPKG" >&2
  exit 1
fi

echo "==> Pushing to GitHub Packages..."
dotnet nuget push "$NUPKG" \
  --api-key "$GITHUB_TOKEN" \
  --source "https://nuget.pkg.github.com/$GITHUB_OWNER/index.json"

# Step 7: Summary
echo ""
echo "=== Published Aretaslab.McpAuth $NEW_VERSION ==="
echo ""
echo "Install with:"
echo "  dotnet add package Aretaslab.McpAuth --version $NEW_VERSION --source github"
