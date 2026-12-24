#!/usr/bin/env bash
exec python "$(dirname "$0")/../../../check.py" in-game-scoreboard-pp/patched --evidence "$1"
