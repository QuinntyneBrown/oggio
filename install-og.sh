#!/usr/bin/env bash
# Builds this checkout's og tool and installs it for the current user (L2-254).
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
package=oggio.cli
tools="${DOTNET_CLI_HOME:-$HOME}/.dotnet/tools"
launcher="$tools/og"

stop() {
  echo "install-og: $1" >&2
  echo "$2 Then run ./install-og.sh again." >&2
  exit 1
}

command -v dotnet >/dev/null 2>&1 ||
  stop 'The .NET SDK was not found.' "Install the .NET SDK named in $root/global.json and put dotnet on PATH."
cd "$root" || stop 'The checkout could not be opened.' 'Check the folder permissions.'
dotnet --version >/dev/null 2>&1 ||
  stop 'The .NET SDK this repository needs was not found.' "Install the .NET SDK version named in $root/global.json."

# Never replace a command that belongs to someone else.
listed="$(dotnet tool list --global)" ||
  stop 'Listing your .NET tools failed.' 'Run dotnet tool list --global and fix what it reports.'
installed=""
while read -r id current commands; do
  [ -n "$commands" ] || continue
  if [ "$(printf '%s' "$id" | tr '[:upper:]' '[:lower:]')" = "$package" ]; then
    installed="$current"
  elif printf '%s' "$commands" | tr -d ' ' | tr ',' '\n' | grep -qx og; then
    stop "Another og command is installed by the .NET tool $id." "Run dotnet tool uninstall --global $id if you no longer need it."
  fi
done <<<"$listed"
while IFS= read -r found; do
  [ -n "$found" ] || continue
  [ -n "$installed" ] && [ "$found" -ef "$launcher" ] && continue
  stop "Another og command exists: $found." 'Remove or rename it, or take it off PATH.'
done <<<"$(type -a -p og 2>/dev/null | sort -u)"

work="$(mktemp -d "${TMPDIR:-/tmp}/og-install.XXXXXX")" || stop 'A temporary folder could not be created.' 'Check TMPDIR.'
trap 'rm -rf "$work"' EXIT
feed="$work/feed"
dotnet pack backend/src/Oggio.Cli -c Release -o "$feed" -p:RestoreLockedMode=true --nologo ||
  stop 'Packing failed. Your installed og is unchanged.' 'Fix the build errors above.'

nupkg="$(ls "$feed"/*.nupkg)"
version="$(unzip -p "$nupkg" '*.nuspec' | sed -n 's:.*<version>\(.*\)</version>.*:\1:p' | head -n 1)"
[ -n "$version" ] || stop 'The package version could not be read.' 'Check that unzip is installed.'

# Only the new package is a source, and a private cache keeps an older build of the same version out.
printf '<configuration><packageSources><clear /><add key="og" value="feed" /></packageSources></configuration>\n' >"$work/nuget.config" ||
  stop 'Writing the NuGet configuration failed.' 'Check TMPDIR.'
export NUGET_PACKAGES="$work/packages"
options=(--version "$version" --configfile "$work/nuget.config")

# The macOS app host doesn't search PATH for a Homebrew or per-user runtime.
# Try the caller's configuration first, then the runtime reported by their SDK.
runtime=""
read_version() {
  if reported="$("$1" --version 2>"$work/launch-error")"; then return 0; fi
  if [[ "$OSTYPE" == darwin* ]] && runtime="$(bash "$root/tools/og-runtime.sh")"; then
    export DOTNET_ROOT="$runtime"
    reported="$("$1" --version)" && return 0
  fi
  cat "$work/launch-error" >&2
  return 1
}

# The SDK skips an update to the same version. Check the new build before removing ours.
if [ "$installed" = "$version" ]; then
  dotnet tool install Oggio.Cli --tool-path "$work/check" "${options[@]}" &&
    read_version "$work/check/og" && [ "$reported" = "$version" ] ||
    stop 'The replacement og could not be verified. Your installed og is unchanged.' 'Check the package and .NET runtime.'
  dotnet tool uninstall --global Oggio.Cli ||
    stop 'Removing the previous og failed.' 'Close any running og and check the error above.'
fi
dotnet tool update --global Oggio.Cli --allow-downgrade "${options[@]}" ||
  stop 'Installing the tool failed.' 'Close any running og and check the error above.'

[ -x "$launcher" ] || stop "The og launcher is missing from $tools." 'Run dotnet tool list --global and check the error above.'
read_version "$launcher" || stop 'The installed og did not run.' 'Check the .NET 10 runtime and DOTNET_ROOT.'
[ "$reported" = "$version" ] || stop "og reports version '$reported' instead of $version." 'Run dotnet tool uninstall --global Oggio.Cli.'

echo "Installed og $version."
profile="$HOME/.zprofile"
case "${SHELL:-}" in *bash) profile="$HOME/.bash_profile" ;; esac
if [ -n "$runtime" ]; then
  echo "To run og, run this command now and add it to $profile for future terminals:"
  printf '  export DOTNET_ROOT=%q\n' "$runtime"
fi
case ":$PATH:" in
  *":$tools:"*) ;;
  *)
    echo "To put og on PATH, run this command now and add it to $profile for future terminals:"
    printf "  export PATH=\"\$PATH\":%q\n" "$tools"
    ;;
esac
