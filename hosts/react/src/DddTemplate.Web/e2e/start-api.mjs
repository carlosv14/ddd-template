import { spawn } from "node:child_process";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";

// Starts the app for a Playwright run exactly as it is deployed: a production `vite build` served by the API from its
// web root (static files, SPA fallback, and cache headers included), on a throwaway database. The build goes to a temp
// directory, never into the source tree, and the host applies migrations at startup, so the database only has to exist.
const webDir = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const appUrl = process.env.E2E_APP_URL ?? "http://127.0.0.1:4175";

// Everything the run creates lives in one temp directory, removed when the API exits.
const tempDir = fs.mkdtempSync(path.join(os.tmpdir(), "dddtemplate-e2e-"));
const webRoot = path.join(tempDir, "wwwroot");
const cleanup = () => fs.rmSync(tempDir, { recursive: true, force: true });

//#if (IsSqlite)
const connectionString = `Data Source=${path.join(tempDir, "e2e.db")}`;
//#else
// Point the run at a disposable PostgreSQL database; the suite writes to it.
const connectionString = process.env.ConnectionStrings__DefaultConnection;
if (!connectionString) {
  console.error("Set ConnectionStrings__DefaultConnection to a disposable PostgreSQL database for the E2E run.");
  cleanup();
  process.exit(1);
}
//#endif

let current;

for (const signal of ["SIGINT", "SIGTERM"]) {
  process.on(signal, () => {
    if (current && current.exitCode === null && current.signalCode === null) {
      current.kill(signal);
    } else {
      cleanup();
      process.exit(1);
    }
  });
}

const start = (command, args, env) => {
  current = spawn(command, args, { cwd: webDir, stdio: "inherit", env: { ...process.env, ...env } });
  return current;
};

const build = start(process.execPath, [
  path.join(webDir, "node_modules", "vite", "bin", "vite.js"),
  "build",
  "--outDir",
  webRoot,
  "--emptyOutDir",
]);

build.on("exit", (code, signal) => {
  if (code !== 0) {
    console.error(`vite build failed (${signal ?? `exit code ${code}`}).`);
    cleanup();
    process.exit(1);
  }

  const api = start("dotnet", ["run", "--project", "../DddTemplate.Api/DddTemplate.Api.csproj", "--no-launch-profile"], {
    ASPNETCORE_URLS: appUrl,
    ASPNETCORE_ENVIRONMENT: "Production",
    ASPNETCORE_WEBROOT: webRoot,
    ConnectionStrings__DefaultConnection: connectionString,
  });

  api.on("exit", (apiCode) => {
    cleanup();
    process.exit(apiCode ?? 1);
  });
});
