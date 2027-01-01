#!/usr/bin/env bash
set -euo pipefail

usage() {
  echo "Usage: tools/write-reports.sh <patch>" >&2
  echo "       tools/write-reports.sh --sim <results file> <profile>..." >&2
  echo "       tools/write-reports.sh --merge <patch> <results file>..." >&2
  exit 2
}

simfell() {
  if [ -n "${SIMFELL:-}" ]; then
    dotnet "$SIMFELL" "$@"
  else
    dotnet run --project src/FellowshipSim.Cli -c Release -- "$@"
  fi
}

sim() {
  local output=$1 profiles=()
  shift
  for file in "$@"; do profiles+=(--profile "$file"); done
  simfell "${profiles[@]}" --dungeon Default --iterations 5000 --threads 4 ${REPORTS_SEED:+--seed "$REPORTS_SEED"} --format results --output "$output"
}

merge() {
  local patch=$1
  shift
  for format in html json; do
    simfell merge "$@" --format "$format" --output "reports/$patch.$format"
  done
}

cd "$(dirname "$0")/.."
case "${1:-}" in
  --sim)
    [ $# -ge 3 ] || usage
    sim "${@:2}"
    ;;
  --merge)
    [ $# -ge 3 ] || usage
    merge "${@:2}"
    ;;
  *)
    [ $# -eq 1 ] && [ -n "$1" ] || usage
    if [ ! -d "profiles/$1" ]; then
      echo "profiles/ has no $1 folder." >&2
      exit 1
    fi
    results="artifacts/results/$1.json"
    sim "$results" "profiles/$1"/*.simc
    merge "$1" "$results"
    ;;
esac
