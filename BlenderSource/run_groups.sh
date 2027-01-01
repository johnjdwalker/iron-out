#!/bin/bash
# builds the dummy's groups, three at a time
cd "$(dirname "$0")"; mkdir -p cache
printf '%s\n' ${@:-skin flesh segs1 segs2 bones organs} | xargs -P 3 -I{} sh -c '"/c/New Folder/blender.exe" -b --factory-startup --python-exit-code 1 --python dummy.py -- {} > cache/{}.log 2>&1; echo "{} exit $?"; grep -E "Error|error:|\[Iron\]|line [0-9]+" cache/{}.log | tail -5'
