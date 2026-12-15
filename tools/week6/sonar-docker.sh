#!/usr/bin/env bash
# Week 6, A1: one SonarQube analysis (build, tests with coverage, upload) inside a throwaway .NET SDK container.
# Used when the SonarScanner's Java engine cannot open sockets on the host. The commit is cloned read-only from this
# repository, so nothing in the working tree changes. The SonarQube server is a container on the same Docker network.
#
#   bash tools/week6/sonar-docker.sh <commit> <project-key> <version> [extra build args]
#
# Environment: SONAR_CONTAINER (default apexpost-sonar-w6), SONAR_NETWORK (default apexpost-sonar-net),
# SONAR_TOKEN_FILE (default %USERPROFILE%\.apexpost-sonar-token). The token is passed as an environment variable,
# never on a command line that is printed, and every output line is masked.
set -euo pipefail
cd "$(dirname "$0")/../.."
REPO="$(pwd -W 2>/dev/null || pwd)"
COMMIT=${1:?commit}; KEY=${2:?project key}; VERSION=${3:?version}; EXTRA=${4:-}
CONTAINER=${SONAR_CONTAINER:-apexpost-sonar-w6}; NETWORK=${SONAR_NETWORK:-apexpost-sonar-net}
SONAR_TOKEN="$(tr -d '\r\n ' < "${SONAR_TOKEN_FILE:-$USERPROFILE/.apexpost-sonar-token}")"
export SONAR_TOKEN
mask() { sed -E 's/(squ|sqa|sqp)_[A-Za-z0-9]+/\1_***/g; s/(sonar\.(token|login)=)[^ "]+/\1***/g'; }

MSYS2_ARG_CONV_EXCL='*' docker run --rm --network "$NETWORK" -e SONAR_TOKEN -e COMMIT="$COMMIT" -e KEY="$KEY" -e VERSION="$VERSION" \
  -e EXTRA="$EXTRA" -e HOST="http://$CONTAINER:9000" -v "$REPO:/repo:ro" mcr.microsoft.com/dotnet/sdk:10.0 bash -c '
set -uo pipefail
export PATH="$PATH:/root/.dotnet/tools" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
git config --global --add safe.directory "*"
git clone -q /repo /src && cd /src && git -c advice.detachedHead=false checkout -q "$COMMIT" || exit 1
echo "analysing $(git rev-parse --short HEAD) as $KEY $VERSION"
dotnet tool install -g dotnet-sonarscanner --version 12.1.0 > /dev/null
dotnet sonarscanner begin /k:"$KEY" /n:"ApexPost Logistics" /v:"$VERSION" /d:sonar.host.url="$HOST" /d:sonar.token="$SONAR_TOKEN" \
  /d:sonar.cs.opencover.reportsPaths="TestResults/**/coverage.opencover.xml" \
  /d:sonar.exclusions="**/Migrations/**,**/Generated/**,**/wwwroot/lib/**,docs/**,contracts/**,sql/**" \
  /d:sonar.coverage.exclusions="ApexPost.UnitTests/**,ApexPost.IntegrationTests/**,ApexPost.Specs/**,ApexPost.Testing/**,tools/**,ApexPost.Client/Generated/**,ApexPost.Client.Consumer/**,ApexPost.Courier.Offline.Harness/**" \
  /d:sonar.cpd.exclusions="**/*Tests.cs,ApexPost.Client/Generated/**" 2>&1 | grep -E -i "error|failed|succe" || true
dotnet build ApexPost.slnx --no-incremental -nologo -v q $EXTRA 2>&1 | grep -E "Warn|Error|rror\(s\)" | tail -3
dotnet test ApexPost.slnx --no-build -nologo -v q --collect:"XPlat Code Coverage;Format=opencover" --results-directory TestResults 2>&1 | grep -E "Passed!|Failed!|\[FAIL\]" || true
dotnet sonarscanner end /d:sonar.token="$SONAR_TOKEN" 2>&1 | grep -E -i "analysis successful|execution success|error|failed|caused|post-processing" | head -20 || true
' 2>&1 | mask | grep -v -i 'sonar.token'
