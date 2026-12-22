#!/usr/bin/env bash
# Week 6, A1: one SonarQube analysis (build, tests with coverage, upload) inside a throwaway .NET SDK container.
# Used when the SonarScanner's Java engine cannot open sockets on the host. The commit is cloned read-only from this
# repository, so nothing in the working tree changes. The SonarQube server is a container on the same Docker network.
#
#   bash tools/week6/sonar-docker.sh <commit> <project-key> <version> [extra build args]
#
# Variables passed into the container start with SQ_: MSBuild reads environment variables as properties, so a
# variable called VERSION would become the package version and break the restore.
#
# SONAR_PROJECT_DATE (yyyy-MM-dd) dates the analysis, so a baseline of an old commit can be analysed today and still be
# older than the code that came after it.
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

MSYS2_ARG_CONV_EXCL='*' docker run --rm --network "$NETWORK" -e SONAR_TOKEN -e SQ_COMMIT="$COMMIT" -e SQ_KEY="$KEY" -e SQ_VERSION="$VERSION" \
  -e SQ_EXTRA="$EXTRA" -e SQ_DATE="${SONAR_PROJECT_DATE:-}" -e SQ_HOST="http://$CONTAINER:9000" -v "$REPO:/repo:ro" mcr.microsoft.com/dotnet/sdk:10.0 bash -c '
set -uo pipefail
export PATH="$PATH:/root/.dotnet/tools" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 LANG=C.UTF-8 LC_ALL=C.UTF-8
# File names in the repository are UTF-8 (one PDF has an en dash), and the scanner Java must read them as UTF-8.
export JAVA_TOOL_OPTIONS="-Dsun.jnu.encoding=UTF-8 -Dfile.encoding=UTF-8"
git config --global --add safe.directory "*"
git clone -q /repo /src && cd /src && git -c advice.detachedHead=false checkout -q "$SQ_COMMIT" || exit 1
echo "analysing $(git rev-parse --short HEAD) as $SQ_KEY $SQ_VERSION"
dotnet tool install -g dotnet-sonarscanner --version 12.1.0 > /dev/null
dotnet sonarscanner begin /k:"$SQ_KEY" /n:"ApexPost Logistics" /v:"$SQ_VERSION" ${SQ_DATE:+/d:sonar.projectDate=$SQ_DATE} /d:sonar.host.url="$SQ_HOST" /d:sonar.token="$SONAR_TOKEN" \
  /d:sonar.cs.opencover.reportsPaths="TestResults/**/coverage.opencover.xml" \
  /d:sonar.exclusions="**/Migrations/**,**/Generated/**,**/wwwroot/lib/**,docs/**,contracts/**,sql/**,**/*.pdf" \
  /d:sonar.coverage.exclusions="ApexPost.UnitTests/**,ApexPost.IntegrationTests/**,ApexPost.Specs/**,ApexPost.Testing/**,tools/**,ApexPost.Client/Generated/**,ApexPost.Client.Consumer/**,ApexPost.Courier.Offline.Harness/**" \
  /d:sonar.cpd.exclusions="**/*Tests.cs,ApexPost.Client/Generated/**" 2>&1 | grep -E -i "error|failed|succe" || true
# The scanner adds its analyzers to the build; their findings belong in SonarQube, so they must not fail the build that
# the repository otherwise runs with TreatWarningsAsErrors.
# The NuGet audit is reported separately (SECURITY-FINDINGS.md, SEC-01); the Week 5 commit fails it on purpose.
# ApexPost.slnx also holds the MAUI branch app since Week 7, which this container has no workload for.
SLN=ApexPost.slnx; [ -f ApexPost.Backend.slnf ] && SLN=ApexPost.Backend.slnf
dotnet restore "$SLN" -nologo -v q -p:NuGetAudit=false -p:TreatWarningsAsErrors=false > build.log 2>&1
dotnet build "$SLN" --no-restore --no-incremental -nologo -v q -p:TreatWarningsAsErrors=false -p:NuGetAudit=false $SQ_EXTRA >> build.log 2>&1
grep -E " error " build.log | sort -u | head -5; grep -E "Warning\(s\)|Error\(s\)" build.log | tail -2
dotnet test "$SLN" --no-build -nologo -v q --collect:"XPlat Code Coverage;Format=opencover" --results-directory TestResults 2>&1 | grep -E "Passed!|Failed!|\[FAIL\]" || true
dotnet sonarscanner end /d:sonar.token="$SONAR_TOKEN" > end.log 2>&1
if grep -q -i "post-processing succeeded" end.log; then grep -E -i "analysis successful|post-processing succeeded|scm|blame" end.log | head -12
else grep -v -i "^\s*at " end.log | grep -E -i "error|caused|exception|failed|warn" | head -25; fi
' 2>&1 | mask | grep -v -i 'sonar.token'
