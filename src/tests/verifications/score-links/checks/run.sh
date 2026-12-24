#!/usr/bin/env bash
exec python "$(dirname "$0")/../../../check.py" score-links/patched score-links/control --evidence "$1"
