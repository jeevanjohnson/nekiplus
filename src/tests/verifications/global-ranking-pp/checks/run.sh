#!/usr/bin/env bash
exec python "$(dirname "$0")/../../../check.py" global-ranking-pp/patched --evidence "$1"
