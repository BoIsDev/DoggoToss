#!/usr/bin/env bash
# Assisted image generation for the art the kit lacks (you press Send/Save in ChatGPT for each job).
# No reference attachments: ChatGPT's page currently shows them like answers and the extension saved the
# attachment instead of the picture (sawBusy:false). The prompts describe the kit style instead.
set -u
IB=~/Desktop/image-bridge/cli.mjs
G="$(cd "$(dirname "$0")" && pwd)"
for i in $(seq 1 360); do
  node "$IB" status 2>/dev/null | grep -q '"ok":true' && break
  sleep 5
done
node "$IB" status | tail -1
run() { # name, attachments...
  local name=$1; shift
  [[ -f "$G/raw/$name.png" ]] && { echo "{\"skip\":\"$name\"}"; return 0; }
  local args=(--prompt-file "$G/prompts/$name.txt" --out "$G/raw/$name.png" --timeout 1200)
  for a in "$@"; do args+=(--attach "$G/refs/$a"); done
  node "$IB" "${args[@]}"
}
run enemies || exit 1
for it in rubber-chicken kibble-bag mud-ball rope-knot treat-jar; do
  run "$it" || exit 1
done
echo DONE
