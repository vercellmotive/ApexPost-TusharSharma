// Week 6: captures the docs/week6 screenshots of the admin panel and the Aspire dashboard with headless Microsoft Edge,
// over the Chrome DevTools Protocol (Node 22+ built-ins only, no packages). Localhost only.
//
//   node tools/week6/screenshots.mjs <plan.json>
//
// The plan is a list of steps: {"goto": url}, {"fill": {"#css": "value"}}, {"click": "#css"}, {"submitForm": "#css"},
// {"wait": ms}, {"shot": "docs/week6/....png", "fullPage": true}. Values starting with "env:" are read from the environment, so a
// password is never written into the plan or the repository.
import { spawn } from "node:child_process";
import { mkdtempSync, readFileSync, writeFileSync, mkdirSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";

const plan = JSON.parse(readFileSync(process.argv[2], "utf8"));
const edge = process.env.EDGE ?? "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe";
const port = 9333;
const profile = mkdtempSync(join(tmpdir(), "apexpost-shots-"));
const browser = spawn(edge, [
  "--headless=new", `--remote-debugging-port=${port}`, `--user-data-dir=${profile}`,
  "--window-size=1440,900", "--hide-scrollbars", "--no-first-run", "about:blank",
], { stdio: "ignore" });

const delay = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
async function json(path, method = "GET") {
  for (let attempt = 0; attempt < 50; attempt++) {
    try { return await (await fetch(`http://127.0.0.1:${port}${path}`, { method })).json(); } catch { await delay(200); }
  }
  throw new Error("Edge did not start");
}

const target = await json("/json/new?about:blank", "PUT");
const socket = new WebSocket(target.webSocketDebuggerUrl);
await new Promise((resolve) => socket.addEventListener("open", resolve, { once: true }));
let nextId = 0;
const pending = new Map();
socket.addEventListener("message", (event) => {
  const message = JSON.parse(event.data);
  if (message.id && pending.has(message.id)) {
    pending.get(message.id)(message);
    pending.delete(message.id);
  }
});
const send = (method, params = {}) => new Promise((resolve, reject) => {
  const id = ++nextId;
  pending.set(id, (message) => (message.error ? reject(new Error(`${method}: ${message.error.message}`)) : resolve(message.result)));
  socket.send(JSON.stringify({ id, method, params }));
});
const evaluate = async (expression) => (await send("Runtime.evaluate", { expression, awaitPromise: true, returnByValue: true })).result?.value;
const value = (text) => (typeof text === "string" && text.startsWith("env:") ? process.env[text.slice(4)] ?? "" : text);

await send("Page.enable");
await send("Runtime.enable");
await send("Emulation.setDeviceMetricsOverride", { width: 1440, height: 900, deviceScaleFactor: 1, mobile: false });

for (const step of plan) {
  if (step.goto) {
    await send("Page.navigate", { url: step.goto });
    await delay(step.settle ?? 2500);
  } else if (step.fill) {
    for (const [selector, text] of Object.entries(step.fill)) {
      // Sets the value and raises input and change, so both plain forms and Blazor's bindings see it.
      await evaluate(`(() => { const e = document.querySelector(${JSON.stringify(selector)}); e.value = ${JSON.stringify(value(text))};
        e.dispatchEvent(new Event("input", { bubbles: true })); e.dispatchEvent(new Event("change", { bubbles: true })); })()`);
    }
    await delay(300);
  } else if (step.click) {
    await evaluate(`document.querySelector(${JSON.stringify(step.click)}).click()`);
    await delay(step.settle ?? 2500);
  } else if (step.submitForm) {
    await evaluate(`document.querySelector(${JSON.stringify(step.submitForm)}).requestSubmit()`);
    await delay(step.settle ?? 3000);
  } else if (step.wait) {
    await delay(step.wait);
  } else if (step.shot) {
    const height = step.fullPage ? Math.min(await evaluate("document.documentElement.scrollHeight"), 3000) : 900;
    await send("Emulation.setDeviceMetricsOverride", { width: 1440, height, deviceScaleFactor: 1, mobile: false });
    await delay(400);
    const { data } = await send("Page.captureScreenshot", { format: "png" });
    await send("Emulation.setDeviceMetricsOverride", { width: 1440, height: 900, deviceScaleFactor: 1, mobile: false });
    mkdirSync(dirname(step.shot), { recursive: true });
    writeFileSync(step.shot, Buffer.from(data, "base64"));
    console.log(`saved ${step.shot}  (${await evaluate("location.pathname + location.search")})`);
  }
}

socket.close();
browser.kill();
await delay(1500);
try {
  rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 500 });
} catch {
  // Edge can hold the temporary profile a little longer. It is in the temp folder, so it is left for Windows to clean.
}
