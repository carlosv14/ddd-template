import { spawn } from "node:child_process";
//#if (IsSqlite)
import fs from "node:fs";
import os from "node:os";
//#endif
import path from "node:path";
import { fileURLToPath } from "node:url";

// Starts the API for a Playwright run. The host applies migrations at startup, so the database only has to exist.
const webDir = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const apiUrl = process.env.E2E_API_URL ?? "http://127.0.0.1:4175";

//#if (IsSqlite)
// A throwaway SQLite database per run, deleted when the API exits.
const tempDir = fs.mkdtempSync(path.join(os.tmpdir(), "dddtemplate-e2e-"));
const connectionString = `Data Source=${path.join(tempDir, "e2e.db")}`;
const cleanup = () => fs.rmSync(tempDir, { recursive: true, force: true });
//#else
// Point the run at a disposable PostgreSQL database; the suite writes to it.
const connectionString = process.env.ConnectionStrings__DefaultConnection;
if (!connectionString) {
  console.error("Set ConnectionStrings__DefaultConnection to a disposable PostgreSQL database for the E2E run.");
  process.exit(1);
}
const cleanup = () => {};
//#endif

const child = spawn(
  "dotnet",
  ["run", "--project", "../DddTemplate.Api/DddTemplate.Api.csproj", "--no-launch-profile"],
  {
    cwd: webDir,
    stdio: "inherit",
    env: {
      ...process.env,
      ASPNETCORE_URLS: apiUrl,
      ASPNETCORE_ENVIRONMENT: "Testing",
      ConnectionStrings__DefaultConnection: connectionString,
    },
  },
);

for (const signal of ["SIGINT", "SIGTERM"]) {
  process.on(signal, () => {
    if (!child.killed) {
      child.kill(signal);
    }
  });
}

child.on("exit", (code, signal) => {
  cleanup();
  if (signal) {
    process.kill(process.pid, signal);
    return;
  }
  process.exit(code ?? 0);
});
