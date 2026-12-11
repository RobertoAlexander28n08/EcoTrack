import { cp, mkdir, writeFile } from "node:fs/promises";
import { resolve } from "node:path";
import { fileURLToPath } from "node:url";

const root = resolve(fileURLToPath(new URL("..", import.meta.url)));
const output = resolve(root, "dist");
const apiBaseUrl = process.env.ECOTRACK_API_URL?.trim();

if (!apiBaseUrl) {
  throw new Error("Set ECOTRACK_API_URL to the deployed HTTPS API URL ending in /api.");
}

let parsedApiUrl;
try {
  parsedApiUrl = new URL(apiBaseUrl);
} catch {
  throw new Error("ECOTRACK_API_URL must be a valid absolute URL.");
}

const apiPath = parsedApiUrl.pathname.replace(/\/+$/, "");
if (
  parsedApiUrl.protocol !== "https:" ||
  !apiPath.endsWith("/api") ||
  parsedApiUrl.username ||
  parsedApiUrl.password ||
  parsedApiUrl.search ||
  parsedApiUrl.hash
) {
  throw new Error("ECOTRACK_API_URL must be an HTTPS API URL ending in /api without credentials or query parameters.");
}

await mkdir(output, { recursive: true });
for (const item of ["index.html", "css", "js"]) {
  await cp(resolve(root, item), resolve(output, item), { recursive: true });
}

const normalizedApiUrl = `${parsedApiUrl.origin}${apiPath}`;
await writeFile(
  resolve(output, "js/runtime-config.js"),
  `window.ECOTRACK_API_URL = ${JSON.stringify(normalizedApiUrl)};\n`
);
