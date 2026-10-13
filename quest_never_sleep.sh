#!/usr/bin/env bash
# ==============================================================================
# Meta Quest Keep-Awake Utility (Never Sleep)
# ==============================================================================
# This script configures a connected Meta Quest headset to NEVER sleep or turn off
# its screen when taken off your head or left on a desk.
#
# Usage:
#   ./quest_never_sleep.sh           # Configure and run background keep-awake heartbeat
#   ./quest_never_sleep.sh --stream  # Configure never-sleep AND immediately launch scrcpy
#   ./quest_never_sleep.sh --once    # Apply max timeout settings once and exit
#   ./quest_never_sleep.sh --revert  # Restore normal sleep and timeout behavior
# ==============================================================================

set -euo pipefail

# ANSI Colors
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
RED='\033[0;31m'
NC='\033[0m'

echo -e "${CYAN}======================================================${NC}"
echo -e "${CYAN}        Meta Quest Never-Sleep Keep-Awake Tool        ${NC}"
echo -e "${CYAN}======================================================${NC}"

# 1. Check if adb is installed
if ! command -v adb &> /dev/null; then
    echo -e "${RED}[Error] 'adb' is not installed or not in PATH.${NC}"
    echo "Install it via your package manager:"
    echo "  Arch / CachyOS : sudo pacman -S android-tools"
    echo "  Ubuntu / Debian : sudo apt install android-tools-adb"
    exit 1
fi

# 2. Check for connected device
echo -e "${YELLOW}[*] Checking for connected Meta Quest headset...${NC}"
DEVICE_COUNT=$(adb devices | grep -v "List" | grep -c "device$" || true)

if [ "$DEVICE_COUNT" -eq 0 ]; then
    echo -e "${RED}[!] No authorized Meta Quest device found.${NC}"
    echo "Please ensure:"
    echo "  1. The Quest is powered on and connected via USB or Wi-Fi (adb connect <IP>:5555)."
    echo "  2. Developer Mode is enabled."
    echo "  3. You accepted 'Allow USB Debugging' inside the headset."
    exit 1
fi

DEVICE_ID=$(adb devices | grep -v "List" | grep "device$" | head -n 1 | awk '{print $1}')
echo -e "${GREEN}[✓] Found connected device: ${DEVICE_ID}${NC}"

# Revert mode
if [ "${1:-}" = "--revert" ]; then
    echo -e "${YELLOW}[*] Restoring standard headset power & sleep settings...${NC}"
    adb -s "$DEVICE_ID" shell settings put system screen_off_timeout 60000 || true
    adb -s "$DEVICE_ID" shell settings put global stay_on_while_plugged_in 0 || true
    adb -s "$DEVICE_ID" shell svc power stayon false || true
    adb -s "$DEVICE_ID" shell am broadcast -a com.oculus.vrpowermanager.automation_disable > /dev/null 2>&1 || true
    echo -e "${GREEN}[✓] Headset sleep settings restored to normal (1 min timeout).${NC}"
    exit 0
fi

# 3. Apply maximum sleep timeouts and power policies
echo -e "${YELLOW}[*] Applying permanent never-sleep power policies...${NC}"

# Set screen timeout to maximum (~24.8 days / 2,147,483,647 ms)
adb -s "$DEVICE_ID" shell settings put system screen_off_timeout 2147483647
echo "  • Screen Off Timeout set to: Maximum (~25 days)"

# Stay on while plugged in (1=AC, 2=USB, 4=Wireless -> 7=All)
adb -s "$DEVICE_ID" shell settings put global stay_on_while_plugged_in 7
echo "  • Stay On While Plugged In: Enabled (AC + USB + Wireless)"

# Force Android system power service to stay on
adb -s "$DEVICE_ID" shell svc power stayon true
echo "  • System Power Service: Forced ON"

# Disable Guardian pausing on headset idle
adb -s "$DEVICE_ID" shell setprop debug.oculus.guardian_pause 0
echo "  • Guardian Idle Pause: Disabled"

# Fake proximity sensor detection (tells Quest OS someone is wearing it)
adb -s "$DEVICE_ID" shell am broadcast -a com.oculus.vrpowermanager.prox_close > /dev/null 2>&1 || true
echo "  • Proximity Sensor: Spoofed to 'closed' (always worn)"

echo -e "${GREEN}[✓] Never-sleep settings applied successfully!${NC}"

if [ "${1:-}" = "--once" ]; then
    echo -e "${CYAN}Exiting (--once mode specified).${NC}"
    exit 0
fi

if [ "${1:-}" = "--stream" ] || [ "${1:-}" = "--scrcpy" ]; then
    # Find scrcpy binary: check env variable, known custom directory paths, or system PATH
    SCRCPY_EXE="${SCRCPY_BIN:-}"

    if [ -z "$SCRCPY_EXE" ] || [ ! -x "$SCRCPY_EXE" ]; then
        POSSIBLE_PATHS=(
            "/home/deepcool2/Documents/unity/scrcpy-linux-x86_64-v4.1/scrcpy"
            "/home/bill/Documents/unity6g/stream/scrcpy-linux-x86_64-v4.1/scrcpy"
            "$HOME/Documents/unity/scrcpy-linux-x86_64-v4.1/scrcpy"
            "$HOME/Documents/unity6g/stream/scrcpy-linux-x86_64-v4.1/scrcpy"
            "$(command -v scrcpy 2>/dev/null || true)"
        )
        for p in "${POSSIBLE_PATHS[@]}"; do
            if [ -n "$p" ] && [ -x "$p" ]; then
                SCRCPY_EXE="$p"
                break
            fi
        done
    fi

    if [ -z "$SCRCPY_EXE" ] || [ ! -x "$SCRCPY_EXE" ]; then
        echo -e "${RED}[Error] Could not find executable 'scrcpy'.${NC}"
        echo "Set SCRCPY_BIN=/path/to/scrcpy or install it on your system."
        exit 1
    fi

    echo -e "\n${CYAN}------------------------------------------------------${NC}"
    echo -e "${GREEN}[*] Using scrcpy from: ${SCRCPY_EXE}${NC}"
    echo -e "${GREEN}[*] Launching scrcpy with active USB Keep-Awake...${NC}"
    echo -e "Press ${YELLOW}Alt+F${NC} for fullscreen, close window to exit."
    echo -e "${CYAN}------------------------------------------------------${NC}\n"

    # Start background proximity heartbeat while scrcpy runs
    (
        while true; do
            adb -s "$DEVICE_ID" shell am broadcast -a com.oculus.vrpowermanager.prox_close > /dev/null 2>&1 || true
            sleep 20
        done
    ) &
    HEARTBEAT_PID=$!

    trap 'kill $HEARTBEAT_PID 2>/dev/null || true; echo -e "\n${YELLOW}Stream closed.${NC}"; exit 0' EXIT INT TERM

    # Optional: auto-launch game if --game or --launch was passed
    for arg in "$@"; do
        if [ "$arg" = "--game" ] || [ "$arg" = "--launch" ]; then
            echo -e "${GREEN}[*] Launching DroneLabXR game on headset...${NC}"
            adb -s "$DEVICE_ID" shell monkey -p com.UnityTechnologies.com.unity.template.urpblank 1 > /dev/null 2>&1 || true
            break
        fi
    done

    # Ensure portable scrcpy-server in the same folder is discovered
    SCRCPY_DIR="$(dirname "$SCRCPY_EXE")"
    if [ -f "$SCRCPY_DIR/scrcpy-server" ]; then
        export SCRCPY_SERVER_PATH="$SCRCPY_DIR/scrcpy-server"
    fi

    # Run scrcpy with -K (--keyboard=uhid) so keyboard keystrokes from PC/AnyDesk are forwarded as physical HID keys to Quest
    "$SCRCPY_EXE" -s "$DEVICE_ID" -K -w --crop=1600:900:68:495 -b 16M --max-fps=60
    exit 0
fi

# 4. Continuous keep-alive heartbeat loop
echo -e "\n${CYAN}------------------------------------------------------${NC}"
echo -e "${GREEN}Running background keep-alive heartbeat loop.${NC}"
echo -e "Headset will stay awake indefinitely even when off-head."
echo -e "Press ${YELLOW}Ctrl+C${NC} to stop."
echo -e "${CYAN}------------------------------------------------------${NC}\n"

trap 'echo -e "\n${YELLOW}Keep-alive loop stopped. Settings remain active until headset reboot.${NC}"; exit 0' INT TERM

COUNT=1
while true; do
    TIMESTAMP=$(date +"%H:%M:%S")
    # Poke proximity sensor and send wake event
    adb -s "$DEVICE_ID" shell am broadcast -a com.oculus.vrpowermanager.prox_close > /dev/null 2>&1 || true
    adb -s "$DEVICE_ID" shell input keyevent 224 > /dev/null 2>&1 || true # KEYCODE_WAKEUP
    
    echo -e "[$TIMESTAMP] Heartbeat #$COUNT: Headset kept awake."
    COUNT=$((COUNT + 1))
    sleep 30
done
