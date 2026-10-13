#!/usr/bin/env bash
# Quick launcher: Keeps Quest awake over USB and opens scrcpy stream
DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
exec "$DIR/quest_never_sleep.sh" --stream "$@"
