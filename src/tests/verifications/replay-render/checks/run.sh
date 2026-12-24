#!/usr/bin/env bash
exec python "$(dirname "$0")/../../../check.py" replay-render --evidence "$1" --replay "$2" --speed "${3:-1}"
