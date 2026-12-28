#!/usr/bin/env bash
# Offline art only. Recreate all four geometry, surface and contact banks together.
set -euo pipefail
cd "$(dirname "$0")/.."
stage=$(mktemp -d)
trap 'rm -rf -- "$stage"' EXIT
export OPENBLAS_NUM_THREADS=1
export MAGICK_THREAD_LIMIT=${MAGICK_THREAD_LIMIT:-3}
function run_blender_job() {
  blender -b -t "${NOC_THREADS:-4}" --python-exit-code 1 --python "$@"
}
run_blender_job Art/BuildModels.py -- --parts "$stage/parts"
for level in 1 2 3; do
  run_blender_job Art/Levels.py -- "$stage/parts" "$level" "$stage/set$level"
done
python3 Art/Materials/Surface.py
bash Art/LodMaps.sh
for level in 0 1 2 3; do
  run_blender_job Art/Contact.py -- "$level" "$stage" 0 1
  run_blender_job Art/Contact.py -- "$level" "$stage" 0 -1
done
python3 Art/ContactBalance.py
python3 Art/Reproject.py --write
python3 Tests/prism.py
python3 Tests/exterior.py
python3 Tests/lod_contract.py
python3 Tests/weave.py
python3 Tests/budgets.py > WEAVE-MESHES.md
python3 Tests/lustre.py
run_blender_job Tests/surface_distance.py
run_blender_job Tests/kap.py
python3 Tests/kap_topology.py
run_blender_job Tests/weave_threads.py
run_blender_job Tests/q4_mount.py
python3 Tests/bias.py
run_blender_job Art/PrismStudio.py -- kap-set 3100 18 NOC-KAP-02.blend --oidn --pads
blender -b NOC-KAP-02.blend -t 3 --python-exit-code 1 --python Tests/kap_study.py
run_blender_job Art/BuildModels.py -- --preview --render-only --blend
run_blender_job Art/PrismStudio.py -- full 2048 14 NOC-Weave.blend --oidn --study
blender -b NOC-Model.blend -t 3 --python-exit-code 1 --python Art/CheckBlend.py
blender -b NOC-Weave.blend -t 3 --python-exit-code 1 --python Tests/study.py
if [[ "${NOC_PORTFOLIO:-0}" == 1 ]]; then
  run_blender_job Art/PrismStudio.py -- exterior-set 2048 16 NOC-Exterior-R3.blend --oidn
  blender -b NOC-Exterior-R3.blend -t 3 --python-exit-code 1 --python Tests/portfolio.py
fi
