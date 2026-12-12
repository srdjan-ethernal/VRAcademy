const assert = require("node:assert/strict");
const path = require("node:path");
const fs = require("node:fs");
const { chromium } = require("playwright");

async function run() {
  const root = path.resolve(__dirname, "..");
  const browser = await chromium.launch({ executablePath: process.env.BROWSER_PATH || undefined });
  try {
    const page = await browser.newPage({ locale: "en", hasTouch: true });
    await page.route("**/*", route => {
      const url = new URL(route.request().url());
      if (url.hostname !== "preview.example") return route.abort();
      if (url.pathname.startsWith("/api/")) return route.fulfill({ json: {} });
      const file = path.join(root, url.pathname === "/" ? "index.html" : url.pathname);
      return fs.existsSync(file) && /\.(html|css|js|svg)$/.test(file)
        ? route.fulfill({ path: file }) : route.abort();
    });
    await page.goto("https://preview.example/");
    const action = page.locator(".header-action");
    const language = page.locator("[data-language-select]");
    const menu = page.locator("[data-nav-toggle]");
    const languages = await language.locator("option").evaluateAll(items => items.map(item => item.value));
    for (const width of [320, 390, 768, 1080]) {
      await page.setViewportSize({ width, height: 812 });
      for (const lang of languages) {
        await language.selectOption(lang);
        assert(await action.isVisible(), width + "px: " + lang);
        assert.equal(await action.getAttribute("href"), "login.html");
        const fits = await page.locator(".site-header").evaluate(header => {
          const controls = [...header.querySelectorAll(".brand, .header-action, .language-switch, .nav-toggle")];
          const boxes = controls.map(el => el.getBoundingClientRect()).sort((a, b) => a.left - b.left);
          return boxes.every((b, i) => b.left >= 0 && b.right <= innerWidth && (!i || boxes[i-1].right <= b.left))
            && controls.every(el => el.scrollWidth <= el.clientWidth + 1)
            && controls[1].getBoundingClientRect().height >= 44;
        });
        assert(fits, "Header controls overlap or clip at " + width + "px: " + lang);
      }
    }
    await page.setViewportSize({ width: 390, height: 812 });
    await language.selectOption("sr");
    assert.equal(await action.innerText(), "Prijava");
    await menu.tap();
    assert(await page.locator(".main-nav").isVisible());
    assert((await page.locator(".main-nav").boundingBox()).y >= (await action.boundingBox()).y + (await action.boundingBox()).height);
    await menu.tap();
    await action.tap();
    await page.waitForURL("**/login.html");
    await language.selectOption("en");
    await page.evaluate(() => localStorage.setItem("safetySimAuth", JSON.stringify({ accessToken: "fixture", user: { role: "User" } })));
    await page.goto("https://preview.example/");
    assert.equal(await action.innerText(), "Sign out");
    assert(await action.isVisible());
    await page.setViewportSize({ width: 1440, height: 900 });
    assert(await action.isVisible());
    assert.equal(await menu.isVisible(), false);
    console.log("Passed: mobile sign-in, tap navigation, menu, languages, signed-in action and desktop header.");
  } finally { await browser.close(); }
}

run().catch(error => { console.error(error); process.exitCode = 1; });
