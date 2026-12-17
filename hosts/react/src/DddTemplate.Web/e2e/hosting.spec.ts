//#if (IsPwa)
import { expect, test, type Page } from "@playwright/test";
//#else
import { expect, test } from "@playwright/test";
//#endif

// How the API serves the production build: client routes deep-link, caching lets a deploy reach every user,
// and unknown API routes answer as an API rather than with the app shell.
//#if (IsPwa)
// The installed app is checked too: manifest, service worker, and the offline app shell.
//#endif

test("a deep link to a client route serves the app shell", async ({ page }) => {
  const response = await page.goto("/some/client/route?tab=details");

  expect(response?.status()).toBe(200);
  await expect(page).toHaveURL("/some/client/route?tab=details");
  await expect(page.getByRole("heading", { level: 1, name: "DddTemplate" })).toBeVisible();
});

test("the app shell is revalidated on every load", async ({ request }) => {
  for (const path of ["/", "/index.html", "/some/client/route"]) {
    const response = await request.get(path);

    expect(response.status(), path).toBe(200);
    expect(response.headers()["content-type"], path).toContain("text/html");
    expect(response.headers()["cache-control"], path).toBe("no-cache");
  }
});

test("hashed assets are cached as immutable", async ({ request }) => {
  const html = await (await request.get("/")).text();
  const assets = [...html.matchAll(/(?:src|href)="(\/assets\/[^"]+)"/g)].map((match) => match[1]);

  expect(assets.some((asset) => asset.endsWith(".js"))).toBe(true);
  expect(assets.some((asset) => asset.endsWith(".css"))).toBe(true);
  for (const asset of assets) {
    const response = await request.get(asset);

    expect(response.status(), asset).toBe(200);
    expect(response.headers()["cache-control"], asset).toBe("public, max-age=31536000, immutable");
  }
});

test("an unknown API route returns a not-found problem instead of the app shell", async ({ request }) => {
  const response = await request.get("/api/does-not-exist");

  expect(response.status()).toBe(404);
  expect(response.headers()["content-type"]).toContain("application/problem+json");
  const problem = (await response.json()) as { errors: { code: string }[] };
  expect(problem.errors[0]?.code).toBe("api.not_found");
});
//#if (IsPwa)

test.describe("installed app", () => {
  // Resolves once the service worker has installed (precaching the app shell), activated, and claimed the page.
  const waitForServiceWorkerControl = (page: Page) =>
    page.evaluate(
      () =>
        new Promise<string>((resolve) => {
          const { serviceWorker } = navigator;
          if (serviceWorker.controller) {
            resolve(serviceWorker.controller.scriptURL);
            return;
          }
          serviceWorker.addEventListener("controllerchange", () => resolve(serviceWorker.controller!.scriptURL), {
            once: true,
          });
        }),
    );

  test("the web app manifest is linked and served", async ({ page, request }) => {
    await page.goto("/");
    const href = await page.locator('link[rel="manifest"]').getAttribute("href");

    expect(href).toBe("/manifest.webmanifest");
    const response = await request.get(href!);
    expect(response.status()).toBe(200);
    expect(response.headers()["content-type"]).toContain("application/manifest+json");
    expect(response.headers()["cache-control"]).toBe("no-cache");
    expect(await response.json()).toMatchObject({ name: "DddTemplate", start_url: "/", display: "standalone" });
  });

  test("the service worker registers and controls the page", async ({ page, request, baseURL }) => {
    await page.goto("/");

    expect(await waitForServiceWorkerControl(page)).toBe(`${baseURL}/sw.js`);
    for (const path of ["/sw.js", "/registerSW.js"]) {
      const response = await request.get(path);
      expect(response.status(), path).toBe(200);
      expect(response.headers()["cache-control"], path).toBe("no-cache");
    }
  });

  test("the app shell loads offline once the service worker is ready", async ({ page, context }) => {
    await page.goto("/");
    await waitForServiceWorkerControl(page);
    await context.setOffline(true);

    await page.reload();
    await expect(page.getByRole("heading", { level: 1, name: "DddTemplate" })).toBeVisible();

    await page.goto("/some/client/route");
    await expect(page.getByRole("heading", { level: 1, name: "DddTemplate" })).toBeVisible();
  });

  test("server routes never fall back to the cached app shell", async ({ page, context }) => {
    await page.goto("/");
    await waitForServiceWorkerControl(page);
    await context.setOffline(true);

    // Offline, a route the service worker leaves to the network fails instead of showing the app.
    for (const path of ["/api/orders", "/health", "/health/live", "/health/ready", "/openapi/v1.json"]) {
      await expect(page.goto(path), path).rejects.toThrow();
    }
  });
});
//#endif
