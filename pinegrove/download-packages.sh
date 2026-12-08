#!/usr/bin/env bash
# Downloads the packages PxWebApi needs that are not on NuGet.org yet into pinegrove/packages, where
# nuget.config takes them from. Run it before building PxWebApi:
#
#   pinegrove/download-packages.sh && docker build .
#
# Each version is the one PxWeb/PxWeb.csproj names, and comes from the release v<version> of our fork
# (its .github/workflows/pinegrove-package.yml makes it from a tag on its pinegrove branch). To use a new
# one, tag the fork and change the version in the .csproj files. A version that isn't a prerelease is
# upstream's, from NuGet.org, so it is skipped: once upstream has released everything, remove this script
# and the pinegrove source in nuget.config.
#
# To try a change that has no release, pack it into pinegrove/packages yourself with a version of its own,
# and use that version in the .csproj files.
set -euo pipefail

cd "$(dirname "$0")"
packages="$PWD/packages"
# Where the forks are, for a test or a mirror.
releases=${RELEASES:-https://github.com/PineGrove-AI}
csproj=../PxWeb/PxWeb.csproj
mkdir -p "$packages"

version_of() { # package
  sed -nE "s/.*<PackageReference Include=\"$1\" Version=\"([^\"]+)\".*/\1/p" "$csproj"
}

download() { # repository package version
  local file="$2.$3.nupkg"
  [ -s "$packages/$file" ] && return
  echo "$file from PineGrove-AI/$1"
  curl -fsSL --retry 3 -o "$packages/$file.part" "$releases/$1/releases/download/v$3/$file" ||
    { echo "No $file in the release v$3 of PineGrove-AI/$1" >&2; rm -f "$packages/$file.part"; exit 1; }
  mv "$packages/$file.part" "$packages/$file"
}

# repository, then its packages; the first one's version is the one PxWeb.csproj names.
while read -r repository package others; do
  version=$(version_of "$package")
  [ -n "$version" ] || { echo "$csproj doesn't reference $package" >&2; exit 1; }
  [[ "$version" == *-* ]] || continue
  for p in "$package" $others; do download "$repository" "$p" "$version"; done
done <<'LIST'
PCAxis.Sql PCAxis.Sql
PxApiSpecs PxWeb.Api2.Server PxWeb.Api2.Server.Models
LIST
