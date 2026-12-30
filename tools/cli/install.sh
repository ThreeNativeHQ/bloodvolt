#!/bin/sh
# install.sh   Installs the engine for the current user into ~/.local/share/unityengine.

main() {
    set -eu
    version='@VERSION@'
    sha256='@SHA256@'
    archive=unityengine-$version-linux-x64.tar.xz
    data=${XDG_DATA_HOME:-$HOME/.local/share}
    target=$data/unityengine/$version
    link=$HOME/.local/bin/engine

    fail() {
        echo "install.sh: $*" >&2
        exit 1
    }

    [ "$(uname -s)" = Linux ] || fail "Linux is needed"
    [ "$(uname -m)" = x86_64 ] || fail "x86_64 is needed"
    libc=$(getconf GNU_LIBC_VERSION 2>/dev/null) || fail "glibc 2.34 or newer is needed"
    set -- $libc
    [ $# -eq 2 ] && [ "$1" = glibc ] || fail "glibc 2.34 or newer is needed"
    major=${2%%.*}
    minor=${2#*.}
    minor=${minor%%[!0-9]*}
    case "$major$minor" in
        ""|*[!0-9]*) fail "glibc 2.34 or newer is needed" ;;
    esac
    if [ "$major" -lt 2 ] || { [ "$major" -eq 2 ] && [ "$minor" -lt 34 ]; }; then
        fail "glibc 2.34 or newer is needed (found $libc)"
    fi
    for tool in curl tar xz sha256sum; do
        command -v "$tool" >/dev/null 2>&1 || fail "$tool is needed"
    done
    if [ -e "$link" ] || [ -L "$link" ]; then
        [ -L "$link" ] || fail "$link is not a link to unityengine"
        case "$(readlink "$link")" in
            */unityengine/*) ;;
            *) fail "$link is a link to another place, not to unityengine" ;;
        esac
    fi
    made=
    dir=$data
    while [ ! -d "$dir" ]; do
        made="$made$dir
"
        dir=$(dirname "$dir")
    done
    mkdir -p "$data/unityengine"
    tmp=$(mktemp -d "$data/unityengine/.install.XXXXXX")
    cleanup() {
        rm -rf "$tmp"
        rmdir "$data/unityengine" 2>/dev/null || true
        printf '%s' "$made" | while IFS= read -r dir; do
            rmdir "$dir" 2>/dev/null || true
        done
    }
    trap cleanup EXIT
    trap 'exit 130' INT
    trap 'exit 129' HUP
    trap 'exit 143' TERM
    url=${ENGINE_URL:-@REPOSITORY@/releases/download/v@VERSION@}/$archive
    curl -fsSL --retry 3 --connect-timeout 20 --speed-limit 1 --speed-time 60 "$url" -o "$tmp/$archive"
    echo "$sha256  $tmp/$archive" | sha256sum -c --quiet || fail "the archive has a wrong SHA-256"
    tar -xJf "$tmp/$archive" -C "$tmp"
    [ -d "$tmp/unityengine-$version" ] || fail "the archive has no unityengine-$version folder"
    rm -rf "$target"
    mv "$tmp/unityengine-$version" "$target"
    mkdir -p "$HOME/.local/bin"
    ln -sfn "$target/tools/cli/engine" "$link"
    case ":$PATH:" in
        *":$HOME/.local/bin:"*) ;;
        *)
            echo 'Add this line to your shell profile:'
            echo 'export PATH="$HOME/.local/bin:$PATH"'
            ;;
    esac
    echo "engine new my-game"
}

main "$@"
