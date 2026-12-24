#!/usr/bin/env bash
exec python "$(dirname "$0")/../../../check.py" friend-ranking/patched --evidence "$1"
