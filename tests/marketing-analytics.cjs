const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const { chromium } = require("playwright");

async function run() {
  const root = path.resolve(__dirname, "..");
  const browser = await chromium.launch({ executablePath: process.env.BROWSER_PATH || undefined });
  try {
    const page = await browser.newPage({ locale: "en", viewport: { width: 390, height: 844 } });
    const tags = [];
    await page.context().route("**/*", async route => {
      const url = new URL(route.request().url());
      if (url.hostname === "www.googletagmanager.com") {
        tags.push(url.href);
        return route.fulfill({ contentType: "text/javascript", body: "" });
      }
      if (!["vracademy.io", "preview.example"].includes(url.hostname)) return route.abort();
      if (url.pathname.startsWith("/api/")) return route.fulfill({ json: {} });
      const file = path.join(root, url.pathname === "/" ? "index.html" : url.pathname);
      if (/\.(html|css|js)$/.test(file) && fs.existsSync(file)) return route.fulfill({ path: file });
      return route.fulfill({ status: 404, body: "" });
    });
    await page.goto("https://vracademy.io/?utm_source=linkedin&utm_campaign=launch&private=do-not-send");
    await page.getByRole("button", { name: "Decline", exact: true }).click();
    assert.equal(tags.length, 0);
    await page.reload();
    assert.equal(await page.locator(".analytics-consent").isVisible(), false);
    await page.getByRole("button", { name: "Analytics cookies", exact: true }).click();
    await page.locator("[data-language-select]").first().selectOption("sr");
    const requested = page.waitForRequest("**/gtag/js?id=*");
    await page.getByRole("button", { name: "Dozvoli", exact: true }).click();
    await requested;
    assert.deepEqual(tags, ["https://www.googletagmanager.com/gtag/js?id=G-H0FD4MKEYC"]);
    const config = await page.evaluate(() => window.dataLayer.find(args => args[0] === "config")[2]);
    assert.equal(config.campaign_source, "linkedin");
    assert.equal(config.campaign_name, "launch");
    assert.equal(config.page_location, "https://vracademy.io/");
    assert(!JSON.stringify(config).includes("do-not-send"));
    await page.evaluate(() => document.addEventListener("click", e => e.preventDefault(), { once: true, capture: true }));
    await page.locator(".scenario-demo-link").first().dispatchEvent("click");
    assert(await page.evaluate(() => window.dataLayer.some(args => args[1] === "demo_click")));
    await page.goto("https://vracademy.io/pricing.html");
    assert.equal(tags.length, 2);
    await page.goto("https://vracademy.io/certificates.html");
    assert.equal(tags.length, 3);
    await page.locator(".analytics-settings").click();
    await Promise.all([page.waitForEvent("load"), page.getByRole("button", { name: "Odbij" }).click()]);
    assert.equal(tags.length, 3);
    await page.evaluate(() => localStorage.setItem("vracademy.analytics.v1", "allow"));
    await page.goto("https://vracademy.io/login.html");
    assert.equal(await page.locator(".analytics-consent").count(), 0);
    await page.evaluate(() => localStorage.setItem("safetySimAuth", JSON.stringify({ accessToken: "fixture" })));
    await page.goto("https://vracademy.io/");
    assert.equal(await page.locator(".analytics-consent").count(), 0);
    await page.goto("https://preview.example/");
    assert.equal(await page.locator(".analytics-consent").count(), 0);
    assert.equal(tags.length, 3);
    console.log("Passed: opt-in, decline, saved choice, language, campaign, demo click, withdrawal and public-only scope.");
  } finally { await browser.close(); }
}

run().catch(error => { console.error(error); process.exitCode = 1; });
