const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const { chromium } = require("playwright");

async function run() {
  const root = path.resolve(__dirname, ".."), origin = "https://preview.example";
  const browser = await chromium.launch({ executablePath: process.env.BROWSER_PATH || undefined });
  try {
    const page = await browser.newPage({ locale: "en" });
    const field = ["forklift-safety","confined-space-entry","gas-leak-response"];
    const codes = ["chemical-waste", "first-aid", "fire-protection", "radioactive-materials", "personal-protective-equipment", "working-at-heights", ...field];
    const courses = codes.map(code => ({ id: code, code, nameEn: code }));
    const worker = { id: "w", firstName: "Test", lastName: "Worker" };
    const enrollments = codes.map(courseId => ({ id: "e-" + courseId, workerId: "w", courseId, status: "InProgress" }));
    courses.push({ id:"electronic-waste", code:"electronic-waste", nameEn:"Electronic Waste" });
    let role = "CompanyAdministrator", writes = 0;
    await page.route("**/*", route => {
      const url = new URL(route.request().url());
      if (url.origin !== origin) return route.abort();
      if (url.pathname.startsWith("/api/")) {
        if (route.request().method() !== "GET") writes++;
        const fixtures = {
          "/api/auth/me": { role }, "/api/courses": courses, "/api/workers": [worker],
          "/api/enrollments": enrollments, "/api/certificates": [], "/api/users": [],
          "/api/worker-portal/me": {worker, courses, enrollments, certificates: []},
          "/api/billing/summary": { items: courses.map(c => ({ courseCode: c.code, courseNameEn: c.nameEn })) },
        };
        return route.fulfill({ json: fixtures[url.pathname] || {} });
      }
      if (url.pathname.startsWith("/unity/")) return route.fulfill({ body: "", contentType: "text/html" });
      const file = path.join(root, url.pathname);
      return fs.existsSync(file) && /\.(html|css|js|svg)$/.test(file) ? route.fulfill({path:file}) : route.abort();
    });
    await page.goto(origin + "/index.html");
    const select = page.locator("[data-language-select]");
    for (const lang of await select.locator("option").evaluateAll(options => options.map(o => o.value))) {
      await select.selectOption(lang);
      const badges = page.locator(".scenario-card .course-coming-soon");
      assert.equal(await badges.count(), 16);
      assert.ok((await badges.first().textContent()).trim());
      assert.equal(await page.locator("[data-scenario-count]").textContent(), "8");
    }
    await select.selectOption("en");
    assert.deepEqual(await page.locator(".scenario-card:not(:has(.course-coming-soon)) h3").allTextContents(),
      ["Fire protection", "Radioactive material handling", "First Aid Training", "Working at Heights", "Forklift Safety", "Personal Protective Equipment", "Confined Space Entry", "Gas Leak Response"]);
    const signIn = () => page.evaluate(r => localStorage.setItem("safetySimAuth", JSON.stringify({
      accessToken:"fixture", user:{role:r}
    })), role);
    await signIn();
    await page.goto(origin + "/platform-training.html");
    await page.locator(".course-item .course-coming-soon").first().waitFor();
    assert.equal(await page.locator(".course-item .status-pill").count(),8);
    await page.goto(origin + "/platform-assigned-training.html");
    const upcoming = page.locator("label").filter({hasText:"chemical-waste"});
    await upcoming.waitFor();
    assert(await upcoming.locator("input").isDisabled());
    assert(await upcoming.locator("input").isChecked());
    const newCourse = page.locator("label").filter({hasText:"Electronic Waste"});
    assert(await newCourse.locator("input").isDisabled());
    assert(!(await newCourse.locator("input").isChecked()));
    assert.equal(await page.locator("[data-enrollment-records] .course-coming-soon").count(),1);
    await page.goto(origin + "/platform-finance.html");
    await page.locator("[data-billing-items] .course-coming-soon").first().waitFor();
    role = "User";
    await signIn();
    await page.goto(origin + "/worker.html");
    const pending = page.locator("[data-worker-enrollments] .course-item").filter({hasText:"Coming soon"});
    await pending.waitFor();
    assert.equal(await pending.locator("button").count(),0);
    assert.equal(await page.locator("[data-worker-start-enrollment]").count(),8);
    const query = "?courseId=chemical-waste&enrollmentId=e-chemical-waste";
    await page.goto(origin + "/training.html" + query);
    await page.locator("[data-training-message]").filter({hasText:"Coming soon"}).waitFor();
    assert.equal(await page.locator("[data-training-unity-frame]").getAttribute("src"),null);
    await page.goto(origin + "/check.html" + query);
    await page.locator("[data-check-message]").filter({hasText:"Coming soon"}).waitFor();
    assert.equal(writes,0);
    for (const [code, entry] of Object.entries({
      "first-aid":"unity/cpr/index.html", "fire-protection":"unity/index.html",
      "radioactive-materials":"unity/radioactive-materials/index.html", "personal-protective-equipment":"unity/ppe/index.html",
      "working-at-heights":"unity/working-at-heights/index.html", ...Object.fromEntries(field.map(code=>[code,"unity/field-training/index.html"]))
    })) {
      assert(fs.existsSync(path.join(root, entry)));
      await page.goto(origin + "/training.html?courseId=" + code);
      const frame = page.locator("[data-training-unity-frame][src]");
      await frame.waitFor({state:"attached"});
      assert.equal((await frame.getAttribute("src")).split("?")[0],entry);
      if(field.includes(code)) {
        assert.equal(new URL(await frame.getAttribute("src"),origin).searchParams.get("Scenario"),code);
        await page.goto(origin+"/check.html?courseId="+code+"&enrollmentId=e-"+code);
        await page.locator("[data-check-result].is-pending").waitFor();
      }
    }
    await page.goto(origin + "/check.html?courseId=working-at-heights&enrollmentId=e-working-at-heights");
    await page.locator("[data-check-result].is-pending").waitFor();
    assert.equal(writes,0,"Opening the Heights result must not submit a grade");
    console.log("Passed: all catalog languages, assignments, billing, worker portal, check page and eight Unity courses.");
  } finally { await browser.close(); }
}
run().catch(err => { console.error(err); process.exitCode = 1; });
