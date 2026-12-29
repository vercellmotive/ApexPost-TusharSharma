# Git diagram

The branches and pull requests of this repository, drawn from its history on 29 December 2026. [`GIT-HISTORY.md`](GIT-HISTORY.md)
lists the commits behind them.

- The line `master` is the finished work. Every other line is a branch, and it joins `master` where its pull request was merged.
- A label such as `07af09c (6)` is the newest commit of a branch, and the number of commits it brought. A label without a number is one
  commit or one merge.
- Each diagram starts with the commit on `master` where the one before it ended.

## Weeks 1 and 2

The first two merges, `1732255` and `ff21c12`, were made before the pull requests that GitHub counts here.

```mermaid
%%{init: {'gitGraph': {'mainBranchName': 'master'}, 'themeVariables': {'git0': '#3d72b8', 'gitBranchLabel0': '#ffffff', 'git1': '#b85c1f', 'gitBranchLabel1': '#ffffff', 'git2': '#2f8557', 'gitBranchLabel2': '#ffffff', 'git3': '#9156ab', 'gitBranchLabel3': '#ffffff', 'git4': '#bd3f55', 'gitBranchLabel4': '#ffffff', 'git5': '#22808a', 'gitBranchLabel5': '#ffffff', 'git6': '#857218', 'gitBranchLabel6': '#ffffff', 'git7': '#6469b5', 'gitBranchLabel7': '#ffffff', 'commitLabelFontSize': '13px', 'tagLabelFontSize': '12px'}}}%%
gitGraph LR:
  commit id: "07f39c7"
  commit id: "4c5b571"
  branch "develop"
  branch "feature/domain-and-business-rules"
  commit id: "8574cdc (1)"
  checkout "develop"
  merge "feature/domain-and-business-rules" id: "1732255"
  checkout master
  merge "develop" id: "ff21c12"
  commit id: "3065b8e"
  branch "feature/week2-remarks-fixes"
  commit id: "3d55179 (1)"
  checkout master
  merge "feature/week2-remarks-fixes" id: "50a7090" tag: "PR #1"
  branch "feature/week2-close-remaining-gaps"
  commit id: "bc2f5dc (1)"
  checkout master
  merge "feature/week2-close-remaining-gaps" id: "f772f7a" tag: "PR #2"
```

## Week 3: SQL Server and EF Core

Every branch starts from the newest `master`.

```mermaid
%%{init: {'gitGraph': {'mainBranchName': 'master'}, 'themeVariables': {'git0': '#3d72b8', 'gitBranchLabel0': '#ffffff', 'git1': '#b85c1f', 'gitBranchLabel1': '#ffffff', 'git2': '#2f8557', 'gitBranchLabel2': '#ffffff', 'git3': '#9156ab', 'gitBranchLabel3': '#ffffff', 'git4': '#bd3f55', 'gitBranchLabel4': '#ffffff', 'git5': '#22808a', 'gitBranchLabel5': '#ffffff', 'git6': '#857218', 'gitBranchLabel6': '#ffffff', 'git7': '#6469b5', 'gitBranchLabel7': '#ffffff', 'commitLabelFontSize': '13px', 'tagLabelFontSize': '12px'}}}%%
gitGraph LR:
  commit id: "f772f7a" tag: "PR #2"
  branch "feature/week3-sql-server-ef-core"
  commit id: "645175c (1)"
  checkout master
  merge "feature/week3-sql-server-ef-core" id: "fd461a7" tag: "PR #3"
  branch "feature/week3-sql-server-evidence"
  commit id: "5481b0e (1)"
  checkout master
  merge "feature/week3-sql-server-evidence" id: "225fbbc" tag: "PR #4"
  branch "feature/week3-close-remark-gaps"
  commit id: "3f45ba1 (6)"
  checkout master
  merge "feature/week3-close-remark-gaps" id: "4516eb5" tag: "PR #5"
  branch "feature/week3-final-marks"
  commit id: "7f900f9 (4)"
  checkout master
  merge "feature/week3-final-marks" id: "8a11e7f" tag: "PR #6"
  branch "feature/week3-review-fixes"
  commit id: "92af4e2 (2)"
  checkout master
  merge "feature/week3-review-fixes" id: "34ed356" tag: "PR #7"
  branch "feature/week3-w2-estimate"
  commit id: "ea1106d (1)"
  checkout master
  merge "feature/week3-w2-estimate" id: "6194840" tag: "PR #8"
  branch "feature/week3-small-gaps"
  commit id: "44ddec5 (3)"
  checkout master
  merge "feature/week3-small-gaps" id: "02d38c1" tag: "PR #9"
  branch "feature/week3-brief-gaps"
  commit id: "dbfe414 (4)"
  checkout master
  merge "feature/week3-brief-gaps" id: "c77604d" tag: "PR #10"
  branch "feature/week3-problem-details"
  commit id: "bafa304 (2)"
  checkout master
  merge "feature/week3-problem-details" id: "ba7ca99" tag: "PR #11"
  branch "feature/week3-readme-setup"
  commit id: "c439882 (1)"
  checkout master
  merge "feature/week3-readme-setup" id: "3e445e2" tag: "PR #12"
  branch "feature/week3-remaining-remarks"
  commit id: "bc8fe0d (3)"
  checkout master
  merge "feature/week3-remaining-remarks" id: "2196ca7" tag: "PR #13"
  branch "feature/week3-last-gaps"
  commit id: "36164a6 (4)"
  checkout master
  merge "feature/week3-last-gaps" id: "a7d6dd5" tag: "PR #14"
  branch "feature/week3-polish"
  commit id: "8da478b (4)"
  checkout master
  merge "feature/week3-polish" id: "2ed6993" tag: "PR #15"
  branch "feature/week3-final-touches"
  commit id: "3c48ab2 (3)"
  checkout master
  merge "feature/week3-final-touches" id: "7c417cc" tag: "PR #16"
```

## Week 4: the courier's offline store, the API, the client and security

Parts B, C and D, and the two review branches after them, each start from the branch before, not from `master`.

```mermaid
%%{init: {'gitGraph': {'mainBranchName': 'master'}, 'themeVariables': {'git0': '#3d72b8', 'gitBranchLabel0': '#ffffff', 'git1': '#b85c1f', 'gitBranchLabel1': '#ffffff', 'git2': '#2f8557', 'gitBranchLabel2': '#ffffff', 'git3': '#9156ab', 'gitBranchLabel3': '#ffffff', 'git4': '#bd3f55', 'gitBranchLabel4': '#ffffff', 'git5': '#22808a', 'gitBranchLabel5': '#ffffff', 'git6': '#857218', 'gitBranchLabel6': '#ffffff', 'git7': '#6469b5', 'gitBranchLabel7': '#ffffff', 'commitLabelFontSize': '13px', 'tagLabelFontSize': '12px'}}}%%
gitGraph LR:
  commit id: "7c417cc" tag: "PR #16"
  branch "week4-partA"
  commit id: "07af09c (6)"
  checkout master
  merge "week4-partA" id: "b2e35f4" tag: "PR #17"
  checkout "week4-partA"
  branch "week4-partB"
  commit id: "de44b98 (5)"
  checkout master
  merge "week4-partB" id: "ab93c5b" tag: "PR #18"
  checkout "week4-partB"
  branch "week4-partC"
  commit id: "efb5e57 (3)"
  checkout master
  merge "week4-partC" id: "3940310" tag: "PR #19"
  checkout "week4-partC"
  branch "week4-partD"
  commit id: "7dfc3f6 (5)"
  checkout master
  merge "week4-partD" id: "0fea5da" tag: "PR #20"
  checkout "week4-partD"
  branch "week4-review-fixes"
  commit id: "9126fa4 (4)"
  checkout master
  merge "week4-review-fixes" id: "0580d6d" tag: "PR #21"
  checkout "week4-review-fixes"
  branch "week4-final-review-fixes"
  commit id: "aa4d4f3 (3)"
  checkout master
  merge "week4-final-review-fixes" id: "4324f3c" tag: "PR #22"
  branch "week4-review-docs-and-capture"
  commit id: "641d4a9 (1)"
  checkout master
  merge "week4-review-docs-and-capture" id: "3c857f5" tag: "PR #23"
  branch "final-history"
  commit id: "2e4a4b9 (1)"
  checkout master
  merge "final-history" id: "4f04118" tag: "PR #24"
  branch "demo-video"
  commit id: "e168f8f (1)"
  checkout master
  branch "partA-shots"
  commit id: "5a3d5f7 (1)"
  checkout master
  merge "demo-video" id: "9b28c14" tag: "PR #25"
  merge "partA-shots" id: "946a0e9" tag: "PR #26"
```

## Week 5: tests

The last point is 7 commits made directly on `master`: pictures of the test strategy.

```mermaid
%%{init: {'gitGraph': {'mainBranchName': 'master'}, 'themeVariables': {'git0': '#3d72b8', 'gitBranchLabel0': '#ffffff', 'git1': '#b85c1f', 'gitBranchLabel1': '#ffffff', 'git2': '#2f8557', 'gitBranchLabel2': '#ffffff', 'git3': '#9156ab', 'gitBranchLabel3': '#ffffff', 'git4': '#bd3f55', 'gitBranchLabel4': '#ffffff', 'git5': '#22808a', 'gitBranchLabel5': '#ffffff', 'git6': '#857218', 'gitBranchLabel6': '#ffffff', 'git7': '#6469b5', 'gitBranchLabel7': '#ffffff', 'commitLabelFontSize': '13px', 'tagLabelFontSize': '12px'}}}%%
gitGraph LR:
  commit id: "946a0e9" tag: "PR #26"
  branch "week5-testing"
  commit id: "f80c0bb (15)"
  checkout master
  merge "week5-testing" id: "2e1dc34" tag: "PR #27"
  branch "week5-polish"
  commit id: "5fab7c5 (2)"
  checkout master
  merge "week5-polish" id: "e01b489" tag: "PR #28"
  branch "week5-aaa"
  commit id: "28e50ea (2)"
  checkout master
  merge "week5-aaa" id: "615512f" tag: "PR #29"
  branch "week5-doc-fixes"
  commit id: "c54e309 (1)"
  checkout master
  merge "week5-doc-fixes" id: "58edace" tag: "PR #30"
  commit id: "0e8ef31 (7)"
```

## Week 6: security, quality, observability and the admin panel

`week6-security-admin` was merged twice. `week6-vuln-demo` and `week6-debug-repro` are never merged, on purpose: one holds a deliberate
vulnerability and its fix, the other a deliberate memory leak and its fix.

```mermaid
%%{init: {'gitGraph': {'mainBranchName': 'master'}, 'themeVariables': {'git0': '#3d72b8', 'gitBranchLabel0': '#ffffff', 'git1': '#b85c1f', 'gitBranchLabel1': '#ffffff', 'git2': '#2f8557', 'gitBranchLabel2': '#ffffff', 'git3': '#9156ab', 'gitBranchLabel3': '#ffffff', 'git4': '#bd3f55', 'gitBranchLabel4': '#ffffff', 'git5': '#22808a', 'gitBranchLabel5': '#ffffff', 'git6': '#857218', 'gitBranchLabel6': '#ffffff', 'git7': '#6469b5', 'gitBranchLabel7': '#ffffff', 'commitLabelFontSize': '13px', 'tagLabelFontSize': '12px'}}}%%
gitGraph LR:
  commit id: "0e8ef31"
  branch "week6-security-admin"
  commit id: "826dfe9 (10)"
  branch "week6-vuln-demo"
  commit id: "f789ed5 (2)"
  checkout "week6-security-admin"
  commit id: "99f585c (1)"
  branch "week6-debug-repro"
  commit id: "275c782 (2)"
  checkout "week6-security-admin"
  commit id: "ed49145 (7)"
  checkout master
  merge "week6-security-admin" id: "72cc923" tag: "PR #31"
  checkout "week6-security-admin"
  commit id: "71ab692 (10)"
  checkout master
  merge "week6-security-admin" id: "5568234" tag: "PR #32"
  branch "week6-final-gaps"
  commit id: "6fc2634 (9)"
  checkout master
  merge "week6-final-gaps" id: "7afe9a8" tag: "PR #33"
```

## Weeks 7 to 9: the branch app

```mermaid
%%{init: {'gitGraph': {'mainBranchName': 'master'}, 'themeVariables': {'git0': '#3d72b8', 'gitBranchLabel0': '#ffffff', 'git1': '#b85c1f', 'gitBranchLabel1': '#ffffff', 'git2': '#2f8557', 'gitBranchLabel2': '#ffffff', 'git3': '#9156ab', 'gitBranchLabel3': '#ffffff', 'git4': '#bd3f55', 'gitBranchLabel4': '#ffffff', 'git5': '#22808a', 'gitBranchLabel5': '#ffffff', 'git6': '#857218', 'gitBranchLabel6': '#ffffff', 'git7': '#6469b5', 'gitBranchLabel7': '#ffffff', 'commitLabelFontSize': '13px', 'tagLabelFontSize': '12px'}}}%%
gitGraph LR:
  commit id: "7afe9a8" tag: "PR #33"
  branch "week7-8-maui"
  commit id: "eecc5ac (19)"
  checkout master
  merge "week7-8-maui" id: "2df9479" tag: "PR #34"
  branch "week7-8-review-fixes"
  commit id: "6ef7205 (12)"
  checkout master
  merge "week7-8-review-fixes" id: "4b1b516" tag: "PR #35"
  branch "week7-8-loading-fixes"
  commit id: "9ec1e3c (2)"
  checkout master
  merge "week7-8-loading-fixes" id: "2a43fc0" tag: "PR #36"
  branch "week9-branch-ops"
  commit id: "8fd7d32 (21)"
  checkout master
  merge "week9-branch-ops" id: "1d13f29" tag: "PR #37"
  branch "week9-review-fixes"
  commit id: "27a293d (14)"
  checkout master
  merge "week9-review-fixes" id: "b2fac1b" tag: "PR #38"
```

After PR #38, `master` has six more commits, made directly on it: `d02dbf8`, `1eaa0e9`, `f4d7f9d`, `f481180` and `ad1dcf2` edit `DECISIONS.md`,
and `8a99fa9` edits `README.md`.
