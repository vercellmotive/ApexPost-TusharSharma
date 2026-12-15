// DEBUGGING-LOG investigations: sends N authenticated GET /api/v2/shipments/{trackingNumber} requests to the API on
// this machine, a few at a time. Localhost only. The token comes from the API's own /dev/token (Development only).
//
//   node tools/week6/load-get-shipment.mjs 3000 APX-10000001
//
// The development certificate is trusted by Windows but not by Node's own certificate store, so certificate checks are
// skipped for https://localhost only. Never use this setting against any other host.
import https from "node:https";

const total = Number(process.argv[2] ?? 1000);
const trackingNumber = process.argv[3] ?? "APX-10000001";
const base = "https://localhost:7180";
const agent = new https.Agent({ rejectUnauthorized: false, keepAlive: true, maxSockets: 8 });

function request(method, path, token, body) {
  return new Promise((resolve, reject) => {
    const data = body ? JSON.stringify(body) : undefined;
    const req = https.request(base + path, {
      method,
      agent,
      headers: {
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...(data ? { "Content-Type": "application/json", "Content-Length": Buffer.byteLength(data) } : {}),
      },
    }, (res) => {
      let text = "";
      res.on("data", (chunk) => (text += chunk));
      res.on("end", () => resolve({ status: res.statusCode, text }));
    });
    req.on("error", reject);
    if (data) req.write(data);
    req.end();
  });
}

const tokenResponse = await request("POST", "/dev/token", null, { roles: ["Admin"] });
if (tokenResponse.status !== 200) throw new Error(`/dev/token answered ${tokenResponse.status}`);
const token = JSON.parse(tokenResponse.text).accessToken;

const started = Date.now();
let sent = 0;
const statuses = {};
async function worker() {
  while (sent < total) {
    sent++;
    const { status } = await request("GET", `/api/v2/shipments/${trackingNumber}`, token);
    statuses[status] = (statuses[status] ?? 0) + 1;
  }
}
await Promise.all(Array.from({ length: 8 }, worker));
const seconds = (Date.now() - started) / 1000;
console.log(`${total} requests in ${seconds.toFixed(1)} s (${(total / seconds).toFixed(0)}/s), statuses ${JSON.stringify(statuses)}`);
