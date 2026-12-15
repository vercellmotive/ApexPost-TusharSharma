#!/usr/bin/env bash
# Week 6, A2: Semgrep (open source, in Docker) with the project rules in tools/week6/semgrep/ and the community C#
# security rules, on any commit. The commit is checked out read-only into the container, so the working tree is untouched.
#
#   bash tools/week6/semgrep.sh [commit]     # default HEAD; exits 1 when a finding is reported
set -euo pipefail
cd "$(dirname "$0")/../.."
REPO="$(pwd -W 2>/dev/null || pwd)"
COMMIT=${1:-HEAD}
MSYS2_ARG_CONV_EXCL="*" docker run --rm -e COMMIT="$COMMIT" -e EXTRA_CONFIG="${SEMGREP_EXTRA:-}" -v "$REPO:/repo:ro" semgrep/semgrep sh -c '
git config --global --add safe.directory "*"
git clone -q /repo /src && cd /src && git -c advice.detachedHead=false checkout -q "$COMMIT" || exit 2
echo "semgrep $(semgrep --version) on $(git rev-parse --short HEAD)"
cp /repo/tools/week6/semgrep/apexpost-rules.yml /tmp/rules.yml
semgrep scan --metrics=off --disable-version-check --quiet --error --config /tmp/rules.yml ${EXTRA_CONFIG:-} \
  --exclude "**/Generated/**" --exclude "**/Migrations/**" --exclude "**/wwwroot/lib/**" --exclude "docs" .
'
