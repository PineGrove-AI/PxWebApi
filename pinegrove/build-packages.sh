#!/usr/bin/env bash
# Builds the packages PxWebApi needs that are not on NuGet.org yet, from pinned commits, into
# pinegrove/packages. nuget.config takes them from there. Run it before building PxWebApi:
#
#   pinegrove/build-packages.sh && docker build .
#
# When upstream has released a change, use that version in the .csproj files and remove it here
# and from nuget.config. To try a commit that has not been pushed, set PXAPISPECS_REPO or
# PCAXIS_SQL_REPO to a local clone.
set -euo pipefail

PXAPISPECS_REPO="${PXAPISPECS_REPO:-https://github.com/PineGrove-AI/PxApiSpecs.git}"
# v2.3.2 plus feature/plugins. master has unreleased changes too.
PXAPISPECS_COMMIT=31de2eb1d07ab45dd6ae7df20b45adcd6346ec69 # pinegrove
PXAPISPECS_VERSION=2.3.3-plugins.1

PCAXIS_SQL_REPO="${PCAXIS_SQL_REPO:-https://github.com/PineGrove-AI/PCAxis.Sql.git}"
# feature/postgresql and fix/temp-table-code-length merged.
PCAXIS_SQL_COMMIT=ca75871eb5553d155dcf4cba2b79cac83680ec42 # pinegrove
PCAXIS_SQL_VERSION=1.9.0-postgres.2

cd "$(dirname "$0")"
packages="$PWD/packages"
# The real path: built through a symlink, like macOS's temporary folder, PxWeb.Api2.Server's package
# would not depend on PxWeb.Api2.Server.Models.
work="$(cd "$(mktemp -d)" && pwd -P)"
trap 'rm -rf "${work:?}"' EXIT
mkdir -p "$packages"

checkout() { # repo commit folder
  git init -q "$work/$3"
  git -C "$work/$3" fetch -q --depth 1 "$1" "$2"
  git -C "$work/$3" checkout -q FETCH_HEAD
}

checkout "$PXAPISPECS_REPO" "$PXAPISPECS_COMMIT" PxApiSpecs
for project in PxWeb.Api2.Server.Models PxWeb.Api2.Server; do
  dotnet pack "$work/PxApiSpecs/src/$project" -c Release -p:Version="$PXAPISPECS_VERSION" -o "$packages"
done

# PCAxis.Sql makes its package when it is built. MinVer would otherwise take the version from tags.
checkout "$PCAXIS_SQL_REPO" "$PCAXIS_SQL_COMMIT" PCAxis.Sql
dotnet build "$work/PCAxis.Sql/PCAxis.Sql" -c Release \
  -p:MinVerVersionOverride="$PCAXIS_SQL_VERSION" -p:PackageOutputPath="$packages"
