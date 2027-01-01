#!/bin/bash
# runs one editor method:  ./unity.sh Studio.DummyShots
cd "$(dirname "$0")"; mkdir -p Logs
"/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe" -batchmode -projectPath "$(pwd -W)" -buildTarget ${T:-Android} -executeMethod $1 $X -quit -logFile Logs/$1.log; echo "exit $?"
grep -E "\[Iron\]|error CS|Shader error|NullRef|Exception:|Aborting|No valid|invalid dep" Logs/$1.log | sort -u | head -${L:-30}; df -h /c | tail -1
