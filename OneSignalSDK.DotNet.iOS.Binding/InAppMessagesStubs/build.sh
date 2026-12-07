#!/bin/bash
# Rebuilds OneSignalInAppMessagesStubs.xcframework. Run after the binding's in-app message classes change.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
NAME=OneSignalInAppMessagesStubs
OUTPUT="$SCRIPT_DIR/../$NAME.xcframework"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

build_lib() {
  local sdk="$1" target="$2" dir="$WORK/$3"
  mkdir -p "$dir"
  xcrun -sdk "$sdk" clang -c -fobjc-arc -target "$target" \
    "$SCRIPT_DIR/$NAME.m" -o "$dir/$NAME.$(basename "$target").o"
}

build_lib iphoneos arm64-apple-ios12.2 device
build_lib iphonesimulator arm64-apple-ios12.2-simulator simulator
build_lib iphonesimulator x86_64-apple-ios12.2-simulator simulator

xcrun libtool -static -o "$WORK/device/lib$NAME.a" "$WORK"/device/*.o
xcrun libtool -static -o "$WORK/simulator/lib$NAME.a" "$WORK"/simulator/*.o

rm -rf "$OUTPUT"
xcodebuild -create-xcframework \
  -library "$WORK/device/lib$NAME.a" \
  -library "$WORK/simulator/lib$NAME.a" \
  -output "$OUTPUT"
