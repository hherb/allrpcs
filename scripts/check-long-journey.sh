#!/bin/sh
# Run after dotnet build game. Both processes share only disposable files.
set -eu
cd "$(dirname "$0")/.."
. scripts/smoke-lib.sh
profile=$(mktemp -d "${TMPDIR:-/tmp}/allrpcs-journey.XXXXXXXX")
trap 'rm -rf -- "$profile"' EXIT
export TMPDIR="$profile/" ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
unset ALLRPCS_SMOKE_CONTINUE
smoke_quarantine_file=
for phase in write resume; do
    run_check 12000 ALLRPCS_INGREDIENT_REMEDY_CHECK=1 ALLRPCS_LONG_JOURNEY="$phase" \
        godot --headless --path game res://IngredientRemedyFlowCheck.tscn
done
