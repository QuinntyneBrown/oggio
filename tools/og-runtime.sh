#!/usr/bin/env bash
# Print the macOS runtime directory used by the dotnet on PATH, including paths with spaces.
runtime="$(dotnet --list-runtimes | sed -n 's|^Microsoft\.NETCore\.App 10\.[^ ]* \[\(.*\)/shared/Microsoft\.NETCore\.App\]$|\1|p' | tail -n 1)"
[ -n "$runtime" ] || exit 1

# Prefer Homebrew's stable symlink so an SDK patch doesn't invalidate the shell setting.
prefix="${runtime%%/Cellar/*}"
if [ "$prefix" != "$runtime" ] && [ "$prefix/opt/dotnet/libexec" -ef "$runtime" ]; then
  runtime="$prefix/opt/dotnet/libexec"
fi
printf '%s\n' "$runtime"
