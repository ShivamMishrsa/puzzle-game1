// Renders every .svg in a folder to a .png of the same size with headless Microsoft Edge (Chromium's SVG renderer,
// the same engine that draws preview.html). Transparent background, so it works for both the world art and the animals.
// usage: node render_svgs.mjs <svgFolder> <pngFolder> [port]
import { spawn } from "node:child_process";
import { rmSync, writeFileSync, readFileSync, readdirSync, mkdirSync } from "node:fs";
import { resolve } from "node:path";
import { tmpdir } from "node:os";
const DIR = resolve(process.argv[2]).replace(/\\/g, "/"), OUT = resolve(process.argv[3]), PORT = +(process.argv[4] || 9431);
mkdirSync(OUT, { recursive: true });
const EDGE = "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe";
const PROFILE = tmpdir() + "/cgb_render_profile";
try { rmSync(PROFILE, { recursive: true, force: true }); } catch (e) {}
const edge = spawn(EDGE, ["--headless=new", "--remote-debugging-port=" + PORT, "--user-data-dir=" + PROFILE, "about:blank"], { stdio: "ignore" });
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
let target = null;
for (let i = 0; i < 40 && !target; i++) { try { const l = await (await fetch("http://127.0.0.1:" + PORT + "/json/list")).json(); target = l.find((t) => t.type === "page"); } catch (e) {} if (!target) await sleep(500); }
const ws = new WebSocket(target.webSocketDebuggerUrl); await new Promise((r) => (ws.onopen = r));
let id = 0; const pending = new Map();
ws.onmessage = (ev) => { const m = JSON.parse(ev.data); if (m.id && pending.has(m.id)) { pending.get(m.id)(m.result || m.error); pending.delete(m.id); } };
const send = (method, params = {}) => new Promise((res) => { const i = ++id; pending.set(i, res); ws.send(JSON.stringify({ id: i, method, params })); });
await send("Page.enable");
await send("Emulation.setDefaultBackgroundColorOverride", { color: { r: 0, g: 0, b: 0, a: 0 } });
for (const f of readdirSync(DIR).filter((f) => f.endsWith(".svg")).sort()) {
  const svg = readFileSync(DIR + "/" + f, "utf8");
  const w = +svg.match(/width="(\d+)"/)[1], h = +svg.match(/height="(\d+)"/)[1];
  await send("Emulation.setDeviceMetricsOverride", { width: w, height: h, deviceScaleFactor: 1, mobile: false });
  await send("Page.navigate", { url: "file:///" + DIR + "/" + f }); await sleep(f.startsWith("world_") ? 2500 : 600);
  const s = await send("Page.captureScreenshot", { format: "png", clip: { x: 0, y: 0, width: w, height: h, scale: 1 } });
  writeFileSync(OUT + "/" + f.replace(/\.svg$/, ".png"), Buffer.from(s.data, "base64"));
}
console.log("rendered", readdirSync(DIR).filter((f) => f.endsWith(".svg")).length, "files");
spawn("taskkill", ["/PID", String(edge.pid), "/T", "/F"], { stdio: "ignore" }); await sleep(1000); process.exit(0);
