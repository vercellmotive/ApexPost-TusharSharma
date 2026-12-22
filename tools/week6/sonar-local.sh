#!/usr/bin/env bash
# Week 6, A1: SonarQube's C# rules (SonarAnalyzer.CSharp) run locally on any commit, with the same scope every time,
# so before and after numbers can be compared like for like. It needs no SonarQube server or token.
#
#   bash tools/week6/sonar-local.sh <git-ref> <name>
#   bash tools/week6/sonar-local.sh master week5-baseline
#   bash tools/week6/sonar-local.sh 946b8d8~1 before-a1-fixes
#   bash tools/week6/sonar-local.sh HEAD after
#
# The commit is checked out in a temporary worktree, so the working copy is not touched. The analyzer is added there
# only, with S3776 (cognitive complexity, on in the "Sonar way" profile) and S1541 switched on. Scope: every project in
# ApexPost.slnx at that commit. Application code and test code (ApexPost.*Tests, ApexPost.Testing, ApexPost.Specs) are
# counted separately. Output: docs/week6/sonar/sonaranalyzer-<name>.txt
set -euo pipefail
cd "$(dirname "$0")/../.."

REF=${1:?git ref}
NAME=${2:?output name}
VERSION=10.38.0.16364
ROOT="$(pwd)"
SHA="$(git rev-parse --short "$REF")"
TREE="$(mktemp -d)/apx-sonar-$NAME"
OUT="$ROOT/docs/week6/sonar/sonaranalyzer-$NAME.txt"
RAW="$(dirname "$TREE")/build.log"

git worktree add --detach --quiet "$TREE" "$REF"
trap 'git -C "$ROOT" worktree remove --force "$TREE" >/dev/null 2>&1 || true' EXIT
cp global.json "$TREE/global.json"   # build every commit with the same .NET 10 SDK

printf 'is_global = true\ndotnet_diagnostic.S3776.severity = warning\ndotnet_diagnostic.S1541.severity = warning\n' > "$TREE/sonar-local.globalconfig"
node -e '
  const fs = require("fs");
  const file = process.argv[1] + "/Directory.Build.props";
  const item = `  <ItemGroup>\n    <PackageReference Include="SonarAnalyzer.CSharp" Version="${process.argv[2]}" PrivateAssets="all" />\n` +
               `    <GlobalAnalyzerConfigFiles Include="$(MSBuildThisFileDirectory)sonar-local.globalconfig" />\n  </ItemGroup>\n</Project>`;
  fs.writeFileSync(file, fs.readFileSync(file, "utf8").replace("</Project>", item));' "$TREE" "$VERSION"

echo "Analysing $REF ($SHA) in $TREE ..."
# Without the MAUI branch app, which is in ApexPost.slnx since Week 7.
(cd "$TREE" && SLN=ApexPost.slnx && { [ ! -f ApexPost.Backend.slnf ] || SLN=ApexPost.Backend.slnf; } && dotnet build "$SLN" --no-incremental -nologo -v q -p:TreatWarningsAsErrors=false -p:NuGetAudit=false) > "$RAW" 2>&1 || true

node -e '
  const fs = require("fs");
  const [raw, tree, out, ref, sha, version] = process.argv.slice(1);
  const prefix = tree.replace(/\//g, "\\").replace(/^\\([a-z])\\/i, "$1:\\").toLowerCase();
  const issues = new Map();
  for (const line of fs.readFileSync(raw, "utf8").split(/\r?\n/)) {
    const m = line.match(/^(.*?)\((\d+),\d+\): warning (S\d+): (.*?) \[/);
    if (!m) continue;
    let path = m[1].replace(/\//g, "\\");
    const at = path.toLowerCase().indexOf("apx-sonar-");
    if (at >= 0) path = path.slice(path.indexOf("\\", at) + 1);
    path = path.replace(/\\/g, "/");
    issues.set(`${path}:${m[2]} ${m[3]} ${m[4]}`, { path, rule: m[3] });
  }
  const isTest = p => /^ApexPost\.[A-Za-z.]*Tests\/|^ApexPost\.Testing\/|^ApexPost\.Specs\//.test(p);
  const all = [...issues.entries()].sort(([a], [b]) => a.localeCompare(b));
  const app = all.filter(([, v]) => !isTest(v.path)), test = all.filter(([, v]) => isTest(v.path));
  const byRule = list => { const c = {}; for (const [, v] of list) c[v.rule] = (c[v.rule] || 0) + 1; return Object.entries(c).sort((a, b) => b[1] - a[1] || a[0].localeCompare(b[0])); };
  const errors = (fs.readFileSync(raw, "utf8").match(/error [A-Z]+\d+/g) || []).length;
  const lines = [
    `# SonarAnalyzer.CSharp ${version} on ${ref} (${sha}), tools/week6/sonar-local.sh`,
    `# Scope: every project in ApexPost.slnx at that commit. Rules: the package defaults plus S3776 and S1541.`,
    `# Issues: ${all.length} (application code ${app.length}, test code ${test.length}). Build errors: ${errors}.`,
    `# Application code by rule: ${byRule(app).map(([r, n]) => `${r} ${n}`).join(", ") || "none"}`,
    `# Test code by rule: ${byRule(test).map(([r, n]) => `${r} ${n}`).join(", ") || "none"}`,
    "", "## Application code", ...app.map(([k]) => k), "", "## Test code", ...test.map(([k]) => k), ""];
  fs.writeFileSync(out, lines.join("\n"));
  console.log(lines.slice(0, 5).join("\n"));' "$RAW" "$TREE" "$OUT" "$REF" "$SHA" "$VERSION"
echo "Written: ${OUT#$ROOT/}"
