#!/bin/sh
set -eu

SCRIPT_DIR=$(CDPATH= cd "$(dirname "$0")" && pwd -P)

if [ ! -x "$SCRIPT_DIR/tomstats" ]; then
    echo "The tomstats executable is missing or not executable in $SCRIPT_DIR." >&2
    exit 1
fi

if ! command -v file >/dev/null 2>&1; then
    echo "The macOS 'file' command is required to identify this build's architecture." >&2
    exit 1
fi

case "$(file -b "$SCRIPT_DIR/tomstats")" in
    *arm64*)
        PACKAGE_NAME=tomstats-osx-arm64
        ;;
    *x86_64*)
        PACKAGE_NAME=tomstats-osx-x64
        ;;
    *)
        echo "This tomstats executable is not a supported macOS ARM64 or Intel build." >&2
        exit 1
        ;;
esac

HOST_ARCH=$(uname -m)
case "$HOST_ARCH:$PACKAGE_NAME" in
    x86_64:tomstats-osx-x64|arm64:tomstats-osx-arm64)
        ;;
    x86_64:tomstats-osx-arm64)
        echo "This is the Apple Silicon build, but this Mac is Intel. Download tomstats-osx-x64.zip." >&2
        exit 1
        ;;
    arm64:tomstats-osx-x64)
        echo "This is the Intel build, but this Mac is Apple Silicon. Download tomstats-osx-arm64.zip." >&2
        exit 1
        ;;
    *)
        echo "Unsupported macOS architecture: $HOST_ARCH." >&2
        exit 1
        ;;
esac

printf '%s\n' \
    "This release is not signed or notarized by Apple." \
    "Only continue if you downloaded it from the official GitHub release."
printf 'Install tomstats as a command for your macOS user? [y/N] '
IFS= read -r answer
case "$answer" in
    y|Y|yes|YES)
        ;;
    *)
        echo "Installation cancelled."
        exit 1
        ;;
esac

APP_DIR="$HOME/.local/opt/tomstats/$PACKAGE_NAME"
BIN_DIR="$HOME/.local/bin"
mkdir -p "$APP_DIR" "$BIN_DIR"
cp -R "$SCRIPT_DIR"/. "$APP_DIR"/

if xattr -lr "$APP_DIR" 2>/dev/null | grep -q 'com.apple.quarantine'; then
    xattr -dr com.apple.quarantine "$APP_DIR"
fi

ln -sfn "$APP_DIR/tomstats" "$BIN_DIR/tomstats"

case ":$PATH:" in
    *":$BIN_DIR:"*)
        echo "$BIN_DIR is already on PATH."
        ;;
    *)
        case "${SHELL##*/}" in
            zsh)
                PROFILE="$HOME/.zprofile"
                ;;
            bash)
                PROFILE="$HOME/.bash_profile"
                ;;
            *)
                PROFILE=""
                ;;
        esac

        if [ -n "$PROFILE" ]; then
            touch "$PROFILE"
            if ! grep -Fqx 'export PATH="$HOME/.local/bin:$PATH"' "$PROFILE"; then
                printf '\nexport PATH="$HOME/.local/bin:$PATH"\n' >> "$PROFILE"
            fi
            echo "Added $BIN_DIR to PATH in $PROFILE. Open a new Terminal window to use tomstats."
        else
            echo "Add $BIN_DIR to your shell PATH, then open a new Terminal window."
        fi
        ;;
esac

echo "Installed tomstats. Run: tomstats --help"
