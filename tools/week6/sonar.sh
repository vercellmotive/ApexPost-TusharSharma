#!/usr/bin/env bash
# Week 6, A1: SonarQube analysis of the whole solution with test coverage (coverlet, OpenCover format).
# SonarQube Community runs locally (http://localhost:9000, or SONAR_HOST). The token is read from
# %USERPROFILE%\.apexpost-sonar-token (tools/week6/save-sonar-token.ps1 writes it), or from SONAR_TOKEN_FILE, and never printed.
#
#   bash tools/week6/sonar.sh gate       # create the "ApexPost Week 6" quality gate and the new-code definition
#   bash tools/week6/sonar.sh baseline   # analyse the Week 5 code (master, in ../apx-baseline) as version week5-baseline
#   bash tools/week6/sonar.sh after      # analyse this checkout as version week6
#   bash tools/week6/sonar.sh demo       # analyse the vulnerable demo commit as a separate project, apexpost-vuln-demo
#   bash tools/week6/sonar.sh report     # print the measures, gate status and issue counts for QUALITY-REPORT.md
set -euo pipefail
cd "$(dirname "$0")/../.."
REPO="$(pwd)"
HOST="${SONAR_HOST:-http://localhost:9000}"
KEY=apexpost
TOKEN="$(tr -d '\r\n ' < "${SONAR_TOKEN_FILE:-$USERPROFILE/.apexpost-sonar-token}")"
api() { curl -s -u "$TOKEN:" "$@"; }
mask() { sed -E 's/(squ|sqa|sqp)_[A-Za-z0-9]+/\1_***/g; s/(sonar\.(token|login)=)[^ "]+/\1***/g'; }

analyse() { # directory key version extra-build-args
  local dir=$1 key=$2 version=$3 extra=${4:-}
  ( cd "$dir"
    rm -rf TestResults .sonarqube
    # Git Bash would rewrite /k: and /d: as Windows paths; MSYS2_ARG_CONV_EXCL stops it. stderr is filtered too, and any
    # token-looking text is masked, so the token cannot reach a log even when the scanner reports a bad argument.
    MSYS2_ARG_CONV_EXCL='*' dotnet sonarscanner begin /k:"$key" /n:"ApexPost Logistics" /v:"$version" /d:sonar.host.url="$HOST" /d:sonar.token="$TOKEN" \
      /d:sonar.cs.opencover.reportsPaths="TestResults/**/coverage.opencover.xml" \
      /d:sonar.exclusions="**/Migrations/**,**/Generated/**,**/wwwroot/lib/**,docs/**,contracts/**,sql/**" \
      /d:sonar.coverage.exclusions="ApexPost.UnitTests/**,ApexPost.IntegrationTests/**,ApexPost.Specs/**,ApexPost.Testing/**,tools/**,ApexPost.Client/Generated/**,ApexPost.Client.Consumer/**,ApexPost.Courier.Offline.Harness/**" \
      /d:sonar.cpd.exclusions="**/*Tests.cs,ApexPost.Client/Generated/**" 2>&1 | mask | grep -E -i "SonarScanner for|error|warn|failed|exit code|success" | grep -v -i token || true
    dotnet build ApexPost.slnx --no-incremental -nologo -v q $extra | grep -E "Warn|Error|rror\(s\)" | tail -3
    dotnet test ApexPost.slnx --no-build -nologo -v q --collect:"XPlat Code Coverage;Format=opencover" --results-directory TestResults | grep -E "Passed!|Failed!" || true
    MSYS2_ARG_CONV_EXCL='*' dotnet sonarscanner end /d:sonar.token="$TOKEN" 2>&1 | mask | grep -E -i "analysis successful|execution success|error|failed|exit code|quality gate|post-processing succeeded" | grep -v -i token || true
  )
}

case "${1:-}" in
  gate)
    GATE="ApexPost Week 6"
    api -X POST "$HOST/api/qualitygates/create" --data-urlencode "name=$GATE" > /dev/null || true
    # Conditions on new code only, so the gate judges the change, not Week 1 to 5 (QUALITY-REPORT.md explains each one).
    for condition in "new_coverage LT 90" "new_duplicated_lines_density GT 3" "new_security_hotspots_reviewed LT 100" \
                     "new_software_quality_blocker_issues GT 0" "new_software_quality_high_issues GT 0" \
                     "new_blocker_violations GT 0" "new_critical_violations GT 0" \
                     "new_reliability_rating GT 1" "new_security_rating GT 1" "new_maintainability_rating GT 1"; do
      set -- $condition
      api -X POST "$HOST/api/qualitygates/create_condition" --data-urlencode "gateName=$GATE" -d "metric=$1&op=$2&error=$3" \
        | grep -q '"id"' && echo "condition $1 $2 $3" || echo "skipped $1 (not a metric in this SonarQube mode)"
    done
    # Newer SonarQube versions start a gate with "Clean as You Code" conditions (coverage 80%, no new issues of any kind).
    # Set them to the conditions QUALITY-REPORT.md section 3 documents: coverage 90%, and no "any new issue" condition.
    api -G "$HOST/api/qualitygates/show" --data-urlencode "name=$GATE" | node -e '
      let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{for(const c of JSON.parse(s).conditions){
        if(c.metric==="new_coverage"&&c.error!=="90")console.log("update "+c.id+" new_coverage LT 90");
        if(c.metric==="new_violations")console.log("delete "+c.id+" new_violations");}})' |
    while read -r action id metric op error; do
      if [[ $action == update ]]; then api -X POST "$HOST/api/qualitygates/update_condition" -d "id=$id&metric=$metric&op=$op&error=$error" > /dev/null
      else api -X POST "$HOST/api/qualitygates/delete_condition" -d "id=$id" > /dev/null; fi
      echo "$action condition $metric"
    done
    api -X POST "$HOST/api/projects/create" -d "project=$KEY&name=ApexPost%20Logistics" > /dev/null || true
    api -X POST "$HOST/api/qualitygates/select" --data-urlencode "gateName=$GATE" -d "projectKey=$KEY"
    # New code = lines whose git blame date is after the last Week 5 commit (0e8ef31, master before Week 6). "Previous
    # version" would treat nothing as new when old commits are analysed after the fact, because it compares blame dates
    # with the date of the previous analysis.
    DAYS=$(node -e 'console.log(Math.floor((Date.now()-new Date(process.argv[1]))/864e5))' "$(git log -1 --format=%cI 0e8ef31)")
    api -X POST "$HOST/api/new_code_periods/set" -d "project=$KEY&branch=main&type=NUMBER_OF_DAYS&value=$DAYS"
    echo "gate '$GATE' selected for $KEY; new code = lines changed in the last $DAYS days, after the last Week 5 commit"
    ;;
  baseline)
    [[ -d ../apx-baseline ]] || git worktree add ../apx-baseline 0e8ef31
    git -C ../apx-baseline config core.longpaths true
    # The Week 5 restore fails NuGet audit (SEC-01), so the audit is a warning for this one build.
    analyse ../apx-baseline "$KEY" week5-baseline "-p:WarningsNotAsErrors=NU1903"
    ;;
  after)
    analyse "$REPO" "$KEY" week6
    ;;
  demo)
    [[ -d ../apx-vuln-demo ]] || git worktree add ../apx-vuln-demo ad11fb4
    # EF1002 fails the build on purpose (that is the analyzer catching DEMO-01), so warnings stay warnings here.
    analyse ../apx-vuln-demo apexpost-vuln-demo demo "-p:TreatWarningsAsErrors=false"
    ;;
  report)
    METRICS=alert_status,bugs,vulnerabilities,security_hotspots,code_smells,coverage,line_coverage,branch_coverage,duplicated_lines_density,sqale_index,sqale_debt_ratio,ncloc,new_coverage,new_violations,new_security_hotspots_reviewed,software_quality_maintainability_issues,software_quality_reliability_issues,software_quality_security_issues
    for key in "$KEY" apexpost-vuln-demo; do
      echo "== $key"
      api "$HOST/api/measures/component?component=$key&metricKeys=$METRICS" | node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{try{for(const m of JSON.parse(s).component.measures)console.log("  "+m.metric+": "+(m.value??JSON.stringify(m.period??m.periods)))}catch{console.log("  (no analysis)")}})'
      api "$HOST/api/qualitygates/project_status?projectKey=$key" | node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{try{const p=JSON.parse(s).projectStatus;console.log("  gate: "+p.status);for(const c of p.conditions)console.log("    "+c.metricKey+" "+c.comparator+" "+c.errorThreshold+" actual "+c.actualValue+" -> "+c.status)}catch{}})'
      api "$HOST/api/hotspots/search?project=$key&ps=100" | node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{try{for(const h of JSON.parse(s).hotspots)console.log("  hotspot "+h.ruleKey+" "+h.status+(h.resolution?"/"+h.resolution:"")+" "+h.component.split(":").pop()+":"+h.line+" "+h.message)}catch{}})'
    done
    ;;
  *) echo "usage: bash tools/week6/sonar.sh gate|baseline|after|demo|report"; exit 2 ;;
esac
