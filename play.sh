#!/bin/bash
# plays the workshop scene with the bot:  ./play.sh gun,suit
cd "$(dirname "$0")"; mkdir -p Logs; export IRON_TEST=${1:-all}
"/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe" -batchmode -projectPath "$(pwd -W)" -buildTarget Android -executeMethod Bot.Play -logFile Logs/play.log; echo "exit $?"
grep -E "\[Iron\]|error CS|Shader error|Aborting" Logs/play.log | awk '!s[$0]++' | head -${L:-70}
