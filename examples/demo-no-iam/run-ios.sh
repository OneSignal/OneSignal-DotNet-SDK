#!/bin/bash
set -e

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

for app_bundle in "$SCRIPT_DIR"/bin/Debug/net10.0-ios/iossimulator-*/demo-no-iam.app; do
  [ -d "$app_bundle" ] || continue

  executable="$app_bundle/demo-no-iam"
  framework="$app_bundle/Frameworks/OneSignalInAppMessages.framework"
  if [ -d "$framework" ] || { [ -f "$executable" ] && otool -L "$executable" 2>/dev/null | grep -q "OneSignalInAppMessages.framework"; }; then
    echo "Removing stale iOS build output that references OneSignalInAppMessages.framework..."
    rm -rf "$SCRIPT_DIR/bin" "$SCRIPT_DIR/obj"
    break
  fi
done

"$SCRIPT_DIR/../run-ios.sh" "$SCRIPT_DIR/demo-no-iam.csproj" -p:OneSignalDisableInAppMessages=true
