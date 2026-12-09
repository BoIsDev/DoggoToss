#!/usr/bin/env bash
# Assisted image generation for the art the kit lacks: the extension fills in each job, you press the
# send arrow, then pick and Save the picture in the page.
# Site: Google Flow by default (IB_SITE=chatgpt for ChatGPT). Flow takes the kit pictures in refs/ as
# reference ingredients. ChatGPT gets no references: its page showed them like answers and the
# extension saved the attachment instead of the picture (sawBusy:false), so its prompts carry the style.
set -u
IB=~/Desktop/image-bridge/cli.mjs
G="$(cd "$(dirname "$0")" && pwd)"
SITE=${IB_SITE:-flow}
FLOW_URL=${IB_FLOW_URL:-https://flow.google.com/project/9328aa1f-ed1e-4c5f-9ef6-443928fa1592}
for i in $(seq 1 360); do
  node "$IB" status --site "$SITE" --flow-url "$FLOW_URL" 2>/dev/null | grep -q '"ok":true' && break
  sleep 5
done
node "$IB" status --site "$SITE" --flow-url "$FLOW_URL" | tail -1
run() { # name, reference pictures in refs/ (Flow only)...
  local name=$1; shift
  [[ -f "$G/raw/$name.png" ]] && { echo "{\"skip\":\"$name\"}"; return 0; }
  local args=(--site "$SITE" --flow-url "$FLOW_URL" --prompt-file "$G/prompts/$name.txt" --out "$G/raw/$name.png" --timeout 1200)
  if [[ $SITE == flow ]]; then for a in "$@"; do args+=(--attach "$G/refs/$a"); done; fi
  node "$IB" "${args[@]}"
}
run enemies enemies-style.png || exit 1
for it in rubber-chicken kibble-bag mud-ball rope-knot treat-jar; do
  run "$it" ranks-tennis-ball.png ranks-bone-boomerang.png || exit 1
done
echo DONE
