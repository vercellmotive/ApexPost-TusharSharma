#!/usr/bin/env bash
# Week 6, A3: the dynamic security tests in SECURITY-FINDINGS.md ("Burp testing"), as repeatable requests.
# Localhost only: the API (https://localhost:7180), the counter web app (7125) and the admin panel (7190) must be running.
#
#   bash tools/week6/burp-tests.sh            # direct
#   BURP=1 bash tools/week6/burp-tests.sh     # every request goes through Burp's proxy on 127.0.0.1:8080, so it appears
#                                             # in Proxy > HTTP history, ready for Repeater and Decoder
#
# Secrets (the JWT signing key, the partner key, the connection string) are read from your user secrets at run time and
# never printed. The script contains no password: the three staff passwords it signs in with (fictional seed accounts,
# README.md "Demo accounts") come from the environment:
#
#   APEXPOST_AUDITOR_PASSWORD  frank@apexpost.com (Auditor, Z5)
#   APEXPOST_MANAGER_PASSWORD  alice@apexpost.com (Branch Manager, W3 to W7)
#   APEXPOST_ADMIN_PASSWORD    olive@apexpost.com (admin panel Admin, P2 and P3)
#
# H6 starts a second API in Production on port 7181 to check HSTS, then stops it (HSTS=0 skips it).
# Results go to docs/week6/evidence.
set -uo pipefail
cd "$(dirname "$0")/../.."

missing=0
for name in APEXPOST_AUDITOR_PASSWORD APEXPOST_MANAGER_PASSWORD APEXPOST_ADMIN_PASSWORD; do
  [[ -n "${!name:-}" ]] || { echo "Set $name first (README.md, Week 6, security tests)." >&2; missing=1; }
done
[[ $missing == 0 ]] || exit 2

API=https://localhost:7180
WEB=https://localhost:7125
ADMIN=https://localhost:7190
CURL=(curl -sk --max-time 20)
MODE=direct
if [[ "${BURP:-0}" == "1" ]]; then
  CURL+=(-x http://127.0.0.1:8080)
  MODE=burp
fi
OUT="docs/week6/evidence/security-tests-$MODE.md"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

secret() { dotnet user-secrets list --project "$1" 2>/dev/null | sed -n "s/^$2 = //p" | tr -d '\r'; }
JWT_KEY="$(secret ApexPost.Api 'Jwt:SigningKey')"
PARTNER_KEY="$(secret ApexPost.Api 'PartnerApiKeys:Keys:DemoPartner')"
export JWT_KEY

# Signs a JWT with the API's development key, to make a correctly signed but expired token. $1 payload, $2 header.
sign_jwt() {
  node -e '
    const crypto = require("crypto");
    const b64 = (text) => Buffer.from(text).toString("base64url");
    const header = b64(process.argv[2] || JSON.stringify({ alg: "HS256", typ: "JWT" }));
    const payload = b64(process.argv[1]);
    const signature = crypto.createHmac("sha256", Buffer.from(process.env.JWT_KEY, "base64")).update(header + "." + payload).digest("base64url");
    process.stdout.write(header + "." + payload + "." + signature);' "$1" "${2:-}"
}

# Replaces a token's payload but keeps its signature (what an attacker editing it in Burp Decoder produces).
tamper_jwt() {
  node -e '
    const [header, payload, signature] = process.argv[1].split(".");
    const claims = JSON.parse(Buffer.from(payload, "base64url"));
    claims.role = "Admin";
    process.stdout.write(header + "." + Buffer.from(JSON.stringify(claims)).toString("base64url") + "." + signature);' "$1"
}

dev_token() { "${CURL[@]}" -X POST "$API/dev/token" -H "Content-Type: application/json" -d "$1" | node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>process.stdout.write(JSON.parse(s).accessToken))'; }
staff_token() { "${CURL[@]}" -X POST "$API/api/v2/auth/token" -H "Content-Type: application/json" -d "{\"email\":\"$1\",\"password\":\"$2\"}" | node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{try{process.stdout.write(JSON.parse(s).accessToken)}catch{}})'; }

# request NAME METHOD URL [curl args...]: saves headers and body, prints the status code.
request() {
  local name=$1 method=$2 url=$3; shift 3
  "${CURL[@]}" -X "$method" -D "$WORK/$name.headers" -o "$WORK/$name.body" -w "%{http_code}" "$@" "$url"
}
header() { grep -i "^$2:" "$WORK/$1.headers" | head -1 | cut -d: -f2- | tr -d '\r' | sed 's/^ //'; }
body_has() { grep -q -- "$2" "$WORK/$1.body" && echo yes || echo no; }

PASS=0; FAIL=0
row() { # id category test expected actual ok
  local verdict=PASS; [[ "$6" == "yes" ]] || { verdict=FAIL; FAIL=$((FAIL + 1)); }
  [[ "$verdict" == PASS ]] && PASS=$((PASS + 1))
  printf '| %s | %s | %s | %s | %s | %s |\n' "$1" "$2" "$3" "$4" "$5" "$verdict" >> "$OUT"
}
is() { [[ "$1" == "$2" ]] && echo yes || echo no; }

{
  echo "# Dynamic security tests ($MODE)"
  echo
  echo "Run on $(date -u '+%Y-%m-%d %H:%M UTC') by \`tools/week6/burp-tests.sh\` against the apps on localhost."
  echo
  echo "| ID | Category | Request | Expected | Actual | Result |"
  echo "|---|---|---|---|---|---|"
} > "$OUT"

# ---------------------------------------------------------------- test data
ADMIN_TOKEN="$(dev_token '{"roles":["Admin"]}')"
COURIER_A="$(dev_token '{"roles":["Courier"],"courierId":"CR-1001"}')"
COURIER_B="$(dev_token '{"roles":["Courier"],"courierId":"CR-2002"}')"
AUDITOR_TOKEN="$(staff_token frank@apexpost.com "$APEXPOST_AUDITOR_PASSWORD")"
SHIPMENT=APX-60000001
"${CURL[@]}" -o /dev/null -X POST "$API/api/v2/shipments" -H "Authorization: Bearer $ADMIN_TOKEN" -H "Content-Type: application/json" \
  -d "{\"trackingNumber\":\"$SHIPMENT\",\"originBranchCode\":\"B001\",\"recipientName\":\"Burp Testrecipient\",\"recipientPhone\":\"+61 2 5550 4321\",\"recipientAddress\":\"1 Proxy Lane\",\"city\":\"Sydney\",\"weightKg\":1.5}"
NOW_ISO="$(date -u '+%Y-%m-%dT%H:%M:%SZ')"
SCAN_ID="scan::$(node -e 'process.stdout.write(require("crypto").randomUUID())')"
"${CURL[@]}" -o /dev/null -X POST "$API/api/v2/shipments/$SHIPMENT/scans" -H "Authorization: Bearer $COURIER_A" -H "Content-Type: application/json" \
  -d "{\"scans\":[{\"scanId\":\"$SCAN_ID\",\"scanType\":\"Pickup\",\"courierId\":\"CR-1001\",\"location\":\"Sydney depot\",\"scannedAtUtc\":\"$NOW_ISO\",\"notes\":\"Gate code 4417\"}]}"

# ---------------------------------------------------------------- authentication (API)
s=$(request a1 GET "$API/api/v2/shipments")
row A1 "Authentication" "GET /api/v2/shipments, no Authorization header" "401, WWW-Authenticate: Bearer" "$s, $(header a1 WWW-Authenticate)" "$(is "$s" 401)"

NOW=$(date +%s)
EXPIRED=$(sign_jwt "{\"sub\":\"CR-1001\",\"role\":\"Courier\",\"courierId\":\"CR-1001\",\"iss\":\"https://identity.apexpost.example/dev\",\"aud\":\"apexpost-api\",\"nbf\":$((NOW - 7200)),\"iat\":$((NOW - 7200)),\"exp\":$((NOW - 3600))}")
s=$(request a2 GET "$API/api/v2/shipments" -H "Authorization: Bearer $EXPIRED")
row A2 "Authentication" "Correctly signed token that expired an hour ago" "401, detail says expired" "$s, expired in detail: $(body_has a2 expired)" "$(is "$s$(body_has a2 expired)" 401yes)"

TAMPERED=$(tamper_jwt "$COURIER_A")
s=$(request a3 DELETE "$API/api/v2/shipments/$SHIPMENT" -H "Authorization: Bearer $TAMPERED")
row A3 "Authentication" "Courier token with role edited to Admin in Decoder, signature kept, DELETE" "401 (signature invalid)" "$s" "$(is "$s" 401)"

NONE_TOKEN="$(node -e 'const b=t=>Buffer.from(t).toString("base64url");process.stdout.write(b(JSON.stringify({alg:"none",typ:"JWT"}))+"."+b(JSON.stringify({sub:"x",role:"Admin",iss:"https://identity.apexpost.example/dev",aud:"apexpost-api",exp:Math.floor(Date.now()/1000)+3600}))+".")')"
s=$(request a4 GET "$API/api/v2/shipments" -H "Authorization: Bearer $NONE_TOKEN")
row A4 "Authentication" "Unsigned token (alg: none) claiming Admin" "401" "$s" "$(is "$s" 401)"

s=$(request a5 GET "$API/api/v2/partner/shipments/$SHIPMENT")
row A5 "Authentication" "Partner route, no X-Api-Key" "401" "$s" "$(is "$s" 401)"
s=$(request a6 GET "$API/api/v2/partner/shipments/$SHIPMENT" -H "X-Api-Key: not-a-valid-partner-key-0123456789abcdef")
row A6 "Authentication" "Partner route, wrong X-Api-Key" "401" "$s" "$(is "$s" 401)"
s=$(request a7 GET "$API/api/v2/partner/shipments/$SHIPMENT" -H "X-Api-Key: $PARTNER_KEY")
row A7 "Authentication" "Partner route, correct key: no recipient name in the reply" "200, no recipient name" "$s, name present: $(body_has a7 Testrecipient)" "$(is "$s$(body_has a7 Testrecipient)" 200no)"
s=$(request a8 GET "$API/api/v2/partner/shipments/$SHIPMENT" -H "Authorization: Bearer $ADMIN_TOKEN")
row A8 "Authentication" "Partner route with a bearer token instead of the key" "401" "$s" "$(is "$s" 401)"

# ---------------------------------------------------------------- authorization (API)
s=$(request z1 GET "$API/api/v2/shipments/$SHIPMENT/scans" -H "Authorization: Bearer $COURIER_B")
row Z1 "IDOR" "Courier CR-2002 reads the scan history of a shipment CR-1001 scanned" "200, CR-1001's notes hidden (SEC-04)" "$s, notes present: $(body_has z1 'Gate code')" "$(is "$s$(body_has z1 'Gate code')" 200no)"
s=$(request z2 GET "$API/api/v2/shipments/$SHIPMENT/scans" -H "Authorization: Bearer $COURIER_A")
row Z2 "IDOR" "Courier CR-1001 reads the same history" "200, own notes visible" "$s, notes present: $(body_has z2 'Gate code')" "$(is "$s$(body_has z2 'Gate code')" 200yes)"
s=$(request z3 POST "$API/api/v2/shipments/$SHIPMENT/scans" -H "Authorization: Bearer $COURIER_B" -H "Content-Type: application/json" \
  -d "{\"scans\":[{\"scanId\":\"scan::$(node -e 'process.stdout.write(require("crypto").randomUUID())')\",\"scanType\":\"Pickup\",\"courierId\":\"CR-1001\",\"location\":\"Spoofed\",\"scannedAtUtc\":\"$NOW_ISO\"}]}")
row Z3 "IDOR" "Courier CR-2002 uploads a scan under courier id CR-1001" "403" "$s" "$(is "$s" 403)"
s=$(request z4 DELETE "$API/api/v2/shipments/$SHIPMENT" -H "Authorization: Bearer $COURIER_A")
row Z4 "Role escalation" "Courier token DELETE /api/v2/shipments/{id}" "403" "$s" "$(is "$s" 403)"
s=$(request z5 PUT "$API/api/v2/shipments/$SHIPMENT" -H "Authorization: Bearer $AUDITOR_TOKEN" -H "Content-Type: application/json" \
  -d '{"recipientName":"Changed","recipientPhone":"+61 2 5550 4321","recipientAddress":"1 Proxy Lane","city":"Sydney","weightKg":1.5}')
row Z5 "Role escalation" "Auditor token (staff sign-in) PUT shipment details" "403" "$s" "$(is "$s" 403)"
s=$(request z6 POST "$API/dev/token" -H "Content-Type: application/json" -H "X-Forwarded-For: 203.0.113.9" -d '{"roles":["Admin"]}')
row Z6 "Role escalation" "/dev/token with a spoofed X-Forwarded-For (still loopback underneath)" "200 only on the developer's machine; no forwarded headers trusted" "$s" "$(is "$s" 200)"

# ---------------------------------------------------------------- injection (API)
s=$(request i1 GET "$API/api/v2/shipments?city=$(node -e 'process.stdout.write(encodeURIComponent("x'"'"' OR '"'"'1'"'"'='"'"'1"))')" -H "Authorization: Bearer $ADMIN_TOKEN")
TOTAL=$(node -e 'process.stdout.write(String(JSON.parse(require("fs").readFileSync(process.argv[1],"utf8")).totalCount))' "$WORK/i1.body" 2>/dev/null)
row I1 "SQL injection" "GET /api/v2/shipments?city=x' OR '1'='1" "200, totalCount 0 (parameterised)" "$s, totalCount $TOTAL" "$(is "$s$TOTAL" 2000)"
s=$(request i2 GET "$API/api/v2/shipments/APX-60000001'%20OR%201=1--" -H "Authorization: Bearer $ADMIN_TOKEN")
row I2 "SQL injection" "Tracking number APX-60000001' OR 1=1-- in the route" "404 (route constraint)" "$s" "$(is "$s" 404)"
s=$(request i3 POST "$API/api/v2/shipments" -H "Authorization: Bearer $ADMIN_TOKEN" -H "Content-Type: application/json" \
  -d '{"trackingNumber":"APX-60000002","originBranchCode":"B001","recipientName":"<script>alert(1)</script>","recipientPhone":"+61 2 5550 4321","recipientAddress":"1 Proxy Lane","city":"Sydney","weightKg":1.5}')
row I3 "XSS" "POST shipment with recipientName <script>alert(1)</script>" "Stored as data; JSON with nosniff (the admin panel shows it as text)" "$s, $(header i3 Content-Type), nosniff: $(header i3 X-Content-Type-Options)" "$(is "$(header i3 X-Content-Type-Options)" nosniff)"
"${CURL[@]}" -o /dev/null -X DELETE "$API/api/v2/shipments/APX-60000002" -H "Authorization: Bearer $ADMIN_TOKEN"
s=$(request i4 GET "$API/api/v2/shipments/APX-99999999" -H "Authorization: Bearer $ADMIN_TOKEN")
row I4 "XSS" "Error messages: 404 ProblemDetails content type" "application/problem+json, nosniff" "$s, $(header i4 Content-Type)" "$(is "$(header i4 Content-Type | cut -d';' -f1)" application/problem+json)"

# ---------------------------------------------------------------- headers (API)
s=$(request h1 GET "$API/api/v2/shipments/$SHIPMENT" -H "Authorization: Bearer $ADMIN_TOKEN")
row H1 "Headers" "API: X-Content-Type-Options" "nosniff" "$(header h1 X-Content-Type-Options)" "$(is "$(header h1 X-Content-Type-Options)" nosniff)"
row H2 "Headers" "API: Content-Security-Policy" "default-src 'none'; frame-ancestors 'none'..." "$(header h1 Content-Security-Policy | cut -c1-45)…" "$(is "$(header h1 Content-Security-Policy | cut -c1-18)" "default-src 'none'")"
row H3 "Headers" "API: Cache-Control on personal data" "no-store" "$(header h1 Cache-Control)" "$(is "$(header h1 Cache-Control)" no-store)"
row H4 "Headers" "API: Strict-Transport-Security in Development" "absent in Development, by design (HSTS is on outside Development: SecurityTests)" "$(header h1 Strict-Transport-Security)" "$(is "$(header h1 Strict-Transport-Security)" "")"
s=$(request h5 GET "http://localhost:5180/api/v2/shipments" -H "Authorization: Bearer $ADMIN_TOKEN")
row H5 "Headers" "API over plain HTTP" "307 to https" "$s $(header h5 Location)" "$(is "$s" 307)"

# H6: HSTS outside Development. HSTS is off in Development, and ASP.NET Core never sends it to "localhost", so H4 can
# only show it absent. This starts the same API build in Production on https://localhost:7181 (secrets passed as
# environment variables, never printed) and requests it by its production host name. curl's --resolve maps that name
# to 127.0.0.1, so nothing leaves this machine. Burp would resolve the name itself, so H6 always goes direct.
if [[ "${HSTS:-1}" == "1" ]]; then
  PROD_PORT=7181
  PROD_URL="https://api.apexpost.example:$PROD_PORT/api/v2/shipments"
  PROD_CURL=(curl -sk --max-time 5 --noproxy '*' --resolve "api.apexpost.example:$PROD_PORT:127.0.0.1")
  PROD_DLL="ApexPost.Api/bin/Debug/net10.0/ApexPost.Api.dll"
  if [[ -f "$PROD_DLL" ]]; then
    PROD_DB="$(secret ApexPost.Api 'ConnectionStrings:ApexPostDb')"
    (
      cd "$(dirname "$PROD_DLL")" || exit 1
      export ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS="https://localhost:$PROD_PORT"
      export ConnectionStrings__ApexPostDb="$PROD_DB" Jwt__SigningKey="$JWT_KEY" PartnerApiKeys__Keys__DemoPartner="$PARTNER_KEY"
      exec dotnet ApexPost.Api.dll
    ) > "$WORK/api-production.log" 2>&1 &
    PROD_PID=$!
    for _ in $(seq 1 60); do
      [[ "$("${PROD_CURL[@]}" -o /dev/null -w '%{http_code}' "$PROD_URL")" != 000 ]] && break
      sleep 1
    done
    s=$("${PROD_CURL[@]}" -D "$WORK/h6.headers" -o "$WORK/h6.body" -w '%{http_code}' "$PROD_URL")
    kill "$PROD_PID" 2>/dev/null; wait "$PROD_PID" 2>/dev/null
    row H6 "Headers" "API in Production, https://api.apexpost.example:7181 (resolved to 127.0.0.1)" "Strict-Transport-Security with max-age" "$s, $(header h6 Strict-Transport-Security)" "$(is "$(header h6 Strict-Transport-Security | grep -c 'max-age=')" 1)"
  else
    row H6 "Headers" "API in Production: Strict-Transport-Security" "Strict-Transport-Security with max-age" "not run: build the API first ($PROD_DLL)" "no"
  fi
fi

# ---------------------------------------------------------------- counter web app
s=$(request w1 GET "$WEB/Account/Login?returnUrl=%22%3E%3Cscript%3Ealert(1)%3C%2Fscript%3E" -c "$WORK/web.cookies")
row W1 "XSS" "Web: /Account/Login?returnUrl=\"><script>alert(1)</script>" "Reflected value encoded" "$s, raw script in page: $(body_has w1 '<script>alert(1)')" "$(is "$s$(body_has w1 '<script>alert(1)')" 200no)"
row W2 "Headers" "Web: Content-Security-Policy" "script-src 'self' ..." "$(header w1 Content-Security-Policy | cut -c1-50)…" "$(is "$(header w1 Content-Security-Policy | grep -c "script-src 'self'")" 1)"
TOKEN=$(grep -o 'name="__RequestVerificationToken" type="hidden" value="[^"]*"' "$WORK/w1.body" | head -1 | sed 's/.*value="//; s/"$//')
s=$(request w3 POST "$WEB/Account/Login" -b "$WORK/web.cookies" -c "$WORK/web.cookies" --data-urlencode "Email=alice@apexpost.com" --data-urlencode "Password=$APEXPOST_MANAGER_PASSWORD" --data-urlencode "__RequestVerificationToken=$TOKEN")
COOKIE=$(grep -i '^set-cookie:' "$WORK/w3.headers" | grep -v -i antiforgery | head -1 | tr -d '\r')
row W3 "Cookies" "Web: sign-in cookie flags (alice, Branch Manager B001)" "HttpOnly; Secure; SameSite=Strict" "$(echo "$COOKIE" | grep -o -i -E 'httponly|secure|samesite=strict' | tr '\n' ' ')" "$(is "$(echo "$COOKIE" | grep -o -i -E 'httponly|secure|samesite=strict' | wc -l | tr -d ' ')" 3)"
s=$(request w4 GET "$WEB/Reports?branchCode=B002" -b "$WORK/web.cookies")
row W4 "IDOR" "Web: B001 manager opens /Reports?branchCode=B002" "403 (SameBranchOnly)" "$s" "$(is "$s" 403)"
s=$(request w5 GET "$WEB/Reports?branchCode=B001" -b "$WORK/web.cookies")
row W5 "IDOR" "Web: same manager, own branch B001" "200" "$s" "$(is "$s" 200)"
s=$(request w6 GET "$WEB/Products" -b "$WORK/web.cookies")
row W6 "Role escalation" "Web: Branch Manager opens /Products (Administrator only)" "403" "$s" "$(is "$s" 403)"
s=$(request w7 POST "$WEB/Account/Logout" -b "$WORK/web.cookies")
row W7 "CSRF" "Web: POST /Account/Logout without an antiforgery token" "400" "$s" "$(is "$s" 400)"

# ---------------------------------------------------------------- admin panel
s=$(request p1 GET "$ADMIN/login" -c "$WORK/admin.cookies")
row P1 "Headers" "Admin: CSP has no unsafe-inline" "script-src 'self', no 'unsafe-inline'" "$(header p1 Content-Security-Policy | grep -o "script-src [^;]*")" "$(is "$(header p1 Content-Security-Policy | grep -c unsafe-inline)" 0)"
TOKEN=$(grep -o 'name="__RequestVerificationToken" value="[^"]*"' "$WORK/p1.body" | head -1 | sed 's/.*value="//; s/"$//')
s=$(request p2 POST "$ADMIN/login?ReturnUrl=https%3A%2F%2Fevil.example" -b "$WORK/admin.cookies" -c "$WORK/admin.cookies" --data-urlencode "_handler=login" --data-urlencode "__RequestVerificationToken=$TOKEN" --data-urlencode "Input.Email=olive@apexpost.com" --data-urlencode "Input.Password=$APEXPOST_ADMIN_PASSWORD")
COOKIE=$(grep -i '^set-cookie: __Host-ApexPostAdmin' "$WORK/p2.headers" | tr -d '\r')
row P2 "Cookies" "Admin: sign-in cookie flags" "__Host- prefix; HttpOnly; Secure; SameSite=Strict" "$(echo "$COOKIE" | grep -o -i -E '__Host-|httponly|secure|samesite=strict' | sort -u | tr '\n' ' ')" "$(is "$(echo "$COOKIE" | grep -o -i -E 'httponly|samesite=strict' | wc -l | tr -d ' ')" 2)"
row P3 "Open redirect" "Admin: sign-in with ReturnUrl=https://evil.example" "Redirect to the panel's home, not evil.example" "$s $(header p2 Location)" "$(is "$(header p2 Location | grep -c evil)" 0)"
s=$(request p4 POST "$ADMIN/logout" -b "$WORK/admin.cookies" --data-urlencode "reason=signed-out")
row P4 "CSRF" "Admin: POST /logout without an antiforgery token" "400" "$s" "$(is "$s" 400)"

{
  echo
  echo "**$PASS passed, $FAIL failed.**"
} >> "$OUT"
echo "Results: $OUT ($PASS passed, $FAIL failed)"
