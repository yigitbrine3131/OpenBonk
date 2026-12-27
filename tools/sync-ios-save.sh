#!/usr/bin/env bash
set -euo pipefail

# Bidirectional save sync between a local Steam/Wine Megabonk Saves folder and an iOS device.
# Always creates a timestamped backup before overwriting either side.
DEVICE_UDID="${IOS_DEVICE_UDID:-}"
BUNDLE_ID="${IOS_BUNDLE_ID:-com.openbonk.ios}"
STEAM_ID="${STEAM_ID:-}"
STEAM_SAVES="${STEAM_SAVES_DIR:-}"
BACKUP_ROOT="${OPENBONK_SAVE_BACKUPS:-$PWD/ios-save-backups}"

usage() {
  cat <<EOF
Usage:
  IOS_DEVICE_UDID=<udid> IOS_BUNDLE_ID=<bundle.id> STEAM_ID=<steam64> STEAM_SAVES_DIR=<path/to/Megabonk/Saves> \\
    $0 <pc-to-ios | ios-to-pc>

Commands:
  pc-to-ios   Copy progression & stats from Steam/PC to iOS (applies mobile-safe video defaults).
  ios-to-pc   Pull progression & stats from iOS back to Steam/PC (preserves Steam achievements sync).
EOF
  exit 1
}

[ $# -eq 1 ] && [ -n "$DEVICE_UDID" ] && [ -n "$STEAM_ID" ] && [ -n "$STEAM_SAVES" ] || usage
TS="$(date +%Y%m%d-%H%M%S)"
STAGE_DIR="$(mktemp -d)"
trap 'rm -rf "$STAGE_DIR"' EXIT

case "$1" in
  pc-to-ios)
    mkdir -p "$BACKUP_ROOT" "$STAGE_DIR/LocalDir" "$STAGE_DIR/CloudDir/0"
    # Prepare and validate every PC-side source before touching the device.
    python3 -c '
import json, shutil, sys
src, dst, sid = sys.argv[1], sys.argv[2], sys.argv[3]
with open(f"{src}/LocalDir/config.json", "r", encoding="utf-8") as f:
    cfg = json.load(f)
video = cfg.setdefault("cfVideoSettings", {})
video["resolution"] = 1
video["vsync"] = 0
video["fps_limit"] = 60.0
video["ambient_occlusion"] = 0
video["soft_particles"] = 0
with open(f"{dst}/LocalDir/config.json", "w", encoding="utf-8") as f:
    json.dump(cfg, f, indent=2)
shutil.copy2(f"{dst}/LocalDir/config.json", f"{dst}/LocalDir/config.json.bak")
for fn in ["progression.json", "progression.json.bak", "stats.json", "stats.json.bak", "controller_config.json"]:
    shutil.copy2(f"{src}/CloudDir/{sid}/{fn}", f"{dst}/CloudDir/0/{fn}")
' "$STEAM_SAVES" "$STAGE_DIR" "$STEAM_ID"

    # Never overwrite iOS saves unless a readable device backup has been verified.
    xcrun devicectl device copy from --device "$DEVICE_UDID" --domain-type appDataContainer --domain-identifier "$BUNDLE_ID" \
      --source Documents/Saves --destination "$STAGE_DIR/device-backup"
    python3 -c '
from pathlib import Path
import sys
root = Path(sys.argv[1])
required = ["LocalDir/config.json", "CloudDir/0/progression.json", "CloudDir/0/stats.json"]
missing = [name for name in required if not any(p.is_file() for p in root.rglob(name))]
if missing:
    raise SystemExit("Device backup is incomplete; refusing to overwrite iOS saves: " + ", ".join(missing))
' "$STAGE_DIR/device-backup"
    mv "$STAGE_DIR/device-backup" "$BACKUP_ROOT/ios-$TS"

    xcrun devicectl device copy to --device "$DEVICE_UDID" --domain-type appDataContainer --domain-identifier "$BUNDLE_ID" \
      --source "$STAGE_DIR/LocalDir" --source "$STAGE_DIR/CloudDir" --destination Documents/Saves --remove-existing-content true
    echo "Synced PC -> iOS. Backup saved to $BACKUP_ROOT/ios-$TS"
    ;;

  ios-to-pc)
    mkdir -p "$BACKUP_ROOT/pc-$TS" "$STAGE_DIR/pull"
    xcrun devicectl device copy from --device "$DEVICE_UDID" --domain-type appDataContainer --domain-identifier "$BUNDLE_ID" \
      --source Documents/Saves/CloudDir/0/progression.json --destination "$STAGE_DIR/pull/progression.json"
    xcrun devicectl device copy from --device "$DEVICE_UDID" --domain-type appDataContainer --domain-identifier "$BUNDLE_ID" \
      --source Documents/Saves/CloudDir/0/stats.json --destination "$STAGE_DIR/pull/stats.json"

    # Validate both pulled saves before creating or replacing any PC-side files.
    python3 -c '
import json, sys
for path in sys.argv[1:]:
    with open(path, "r", encoding="utf-8") as f:
        json.load(f)
' "$STAGE_DIR/pull/progression.json" "$STAGE_DIR/pull/stats.json"

    cp -R "$STEAM_SAVES/CloudDir/$STEAM_ID" "$BACKUP_ROOT/pc-$TS/"
    PC_SAVE_DIR="$STEAM_SAVES/CloudDir/$STEAM_ID"
    cp "$STAGE_DIR/pull/progression.json" "$PC_SAVE_DIR/.progression.json.$TS.tmp"
    cp "$STAGE_DIR/pull/stats.json" "$PC_SAVE_DIR/.stats.json.$TS.tmp"
    mv "$PC_SAVE_DIR/.progression.json.$TS.tmp" "$PC_SAVE_DIR/progression.json"
    mv "$PC_SAVE_DIR/.stats.json.$TS.tmp" "$PC_SAVE_DIR/stats.json"
    cp "$PC_SAVE_DIR/progression.json" "$PC_SAVE_DIR/progression.json.bak"
    cp "$PC_SAVE_DIR/stats.json" "$PC_SAVE_DIR/stats.json.bak"
    echo "Synced iOS -> PC. Backup saved to $BACKUP_ROOT/pc-$TS"
    ;;

  *)
    usage
    ;;
esac
