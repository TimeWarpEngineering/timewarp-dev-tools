#!/usr/bin/env bash
# Screenshot every mockup with playwright-cli (headless Chromium). playwright-cli refuses file:
# URLs, so serve design/mockups on loopback first, for example:
#   python3 -I -m http.server 5393 --bind 127.0.0.1 -d design/mockups
# Usage: take-screenshots.sh <evidence-dir> [base-url]
set -euo pipefail

evidence="$1"
base="${2:-http://127.0.0.1:5393}"
session="-s=t018-shots"
architecture="repo=timewarp-architecture"
create_role_handler="#/types/timewarp-architecture-features-admin-roles-application-createrole-handler"

# option|state query|state hash|state name
states=(
  "outline|$architecture|$create_role_handler|"
  "jump|$architecture&q=CreateRole||"
  "endpoint-atlas|$architecture|#/routes/post/api/admin/roles|"
  "slice-board|$architecture||"
)

shot() {
  local option="$1" query="$2" hash="$3" theme="$4" width="$5" height="$6" file="$7"
  playwright-cli "$session" resize "$width" "$height" > /dev/null
  playwright-cli "$session" goto "$base/$option.html?$query&theme=$theme$hash" > /dev/null
  playwright-cli "$session" screenshot --filename="$evidence/$file" > /dev/null
  echo "$file"
}

playwright-cli "$session" open about:blank > /dev/null
for state in "${states[@]}"; do
  IFS='|' read -r option query hash _ <<< "$state"
  for theme in dark light; do
    shot "$option" "$query" "$hash" "$theme" 1886 1030 "$option-architecture-$theme-1886.png"
    shot "$option" "$query" "$hash" "$theme" 1280 800 "$option-architecture-$theme-1280.png"
  done
  # The small repository, to check the mockup's counts against its live page.
  shot "$option" "repo=timewarp-dev-tools" "" light 1886 1030 "$option-dev-tools-light-1886.png"
done

# Second states that show what the first one does not.
shot outline "$architecture" "#/routes/post/api/admin/roles" dark 1280 800 "outline-architecture-route-dark-1280.png"
shot endpoint-atlas "$architecture&tab=features" "" dark 1886 1030 "endpoint-atlas-architecture-features-dark-1886.png"
shot slice-board "$architecture" "#/projects/web-application" dark 1886 1030 "slice-board-architecture-project-dark-1886.png"
shot slice-board "$architecture" "$create_role_handler" light 1280 800 "slice-board-architecture-type-light-1280.png"
shot jump "repo=timewarp-architecture" "" dark 1886 1030 "jump-architecture-start-dark-1886.png"
playwright-cli "$session" close > /dev/null
