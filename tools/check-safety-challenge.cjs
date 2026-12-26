// Run with Node and Playwright. The production origin is simulated; no requests leave the test.
const assert = require("node:assert/strict");
const path = require("node:path");
const fs = require("node:fs");
const { chromium } = require(process.env.PLAYWRIGHT_PATH || "playwright");

async function check(browser, mobile) {
  const page = await browser.newPage({
    locale: "en-US", hasTouch: mobile,
    viewport: mobile ? { width: 360, height: 780 } : { width: 1366, height: 820 },
  });
  const errors = [];
  let tags = 0;
  page.on("pageerror", e => errors.push(e.message));
  page.setDefaultTimeout(5000);
  await page.route("**/*", route => {
    const url = new URL(route.request().url());
    if (url.hostname === "www.googletagmanager.com") {
      tags++;
      return route.fulfill({ contentType: "text/javascript", body: "" });
    }
    if (url.origin !== "https://vracademy.io") return route.abort();
    if (url.pathname === "/api/public/features") return route.fulfill({json: {requestDemo: false}});
    const file = path.join(__dirname, "..", url.pathname, url.pathname.endsWith("/") ? "index.html" : "");
    return fs.existsSync(file) ? route.fulfill({ path: file }) : route.abort();
  });
  await page.goto("https://vracademy.io/");
  assert.equal(tags, 0);
  await page.getByRole("button", { name: mobile ? "Decline" : "Allow", exact: true }).click();
  await page.click("[data-challenge-link]");
  await page.waitForURL("https://vracademy.io/challenge/");
  await page.clock.install();
  const score = () => page.innerText("#score");
  async function point(x, y) {
    const box = await page.locator("#scene").boundingBox();
    const device = mobile ? page.touchscreen : page.mouse;
    await device[mobile ? "tap" : "click"](box.x + box.width * x, box.y + box.height * y);
  }
  await page.click("#start");
  await point(0.24, 0.19);
  await point(0.24, 0.19);
  assert.equal(await score(), "1 / 5");
  await point(0.5, 0.55);
  assert.ok(Number((await page.innerText("#time")).slice(-2)) <= 57);
  await page.clock.fastForward(60000);
  assert.equal(await page.locator("#answers .miss").count(), 4);
  assert.equal(await page.innerText("#time"), "00:00");
  await page.click("#retry");
  assert.equal(await score(), "0 / 5");
  await point(0.84, 0.35);
  await page.selectOption(".language-select", "ar");
  await point(0.85, 0.53);
  await point(0.23, 0.8);
  await point(0.24, 0.19);
  await point(0.82, 0.72);
  assert.equal(await score(), "5 / 5");
  assert.ok(await page.locator("#scene").isDisabled());
  assert.equal(await page.locator("#markers .hit").count(), 5);
  for (const lang of ["ar","de","es","fr","ja","zh","pt","hi","sr","en"]) {
    await page.selectOption(".language-select", lang);
    assert.equal(await page.locator("html").getAttribute("lang"), lang);
    assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), lang);
    assert.equal(await page.locator("#answers li").count(), 5);
  }
  const download = page.waitForEvent("download");
  await page.click("#download");
  const bytes = fs.readFileSync(await (await download).path());
  assert.deepEqual([bytes.readUInt32BE(16), bytes.readUInt32BE(20)], [1200,630]);
  await page.evaluate(() => {
    Object.defineProperty(navigator, "share", { value: data => { window.shared = data; } });
    Object.defineProperty(navigator, "clipboard", { value: undefined });
  });
  await page.click("#share");
  const shared = await page.evaluate(() => window.shared);
  assert.match(shared.text, /5 \/ 5/);
  assert.ok(shared.url.startsWith("https://vracademy.io/challenge/?utm_source=peer"));
  await page.click("#copy");
  assert.ok((await page.inputValue("#manual")).includes(shared.url));
  const events = await page.evaluate(() => (window.dataLayer || []).filter(e => e[0] === "event").map(e => e[1]));
  assert.deepEqual(events, mobile ? [] : ["challenge_start","challenge_finish","challenge_start","challenge_finish","challenge_download","challenge_share"]);
  assert.equal(tags, mobile ? 0 : 2);
  await page.click("[data-challenge-demo]");
  await page.locator("[data-demo-request]").waitFor({ state: "visible" });
  assert.ok(await page.locator("[data-tester-panel]").isHidden());
  assert.deepEqual(errors, []);
  await page.close();
  console.log("PASS:", mobile ? "mobile" : "desktop");
}
(async () => {
  const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
  try {
    await check(browser, false);
    await check(browser, true);
  } finally {
    await browser.close();
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
