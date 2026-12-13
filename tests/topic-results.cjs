const assert = require("node:assert/strict");
const fs = require("node:fs/promises");
const path = require("node:path");
const { chromium } = require("playwright");

const origin = "https://preview.example";
const user = { firstName:"Ana", lastName:"Test", companyName:"North Works", role:"CompanyAdministrator" };
const courses = ["forklift-safety","working-at-heights","confined-space-entry","gas-leak-response","fire-protection"]
  .map((code,i) => ({id:"c"+i, code, nameEn:code}));
const workers = ["Mila","Ana","Dan","Nikola"].map((firstName,i) => ({
  firstName, lastName:"Test", department:i < 2 ? "Operations" : "Sales", id:"w"+i,
}));
const enrollments = [0,1,2,3,0].map((w,i) => ({
  id:"e"+i, workerId:"w"+w, courseId:"c0", status:i===3 ? "Enrolled" : "Passed",
  enrolledAt:i===4 ? "2025-01-04T12:00:00Z" : "2026-02-03T12:00:00Z",
}));
const results = [
  {enrollmentId:"e0", firstMissed:[0,3], latestMissed:[3]},
  {enrollmentId:"e1", firstMissed:[0,3], latestMissed:[]},
  {enrollmentId:"e2", firstMissed:null, latestMissed:null},
  {enrollmentId:"e4", firstMissed:[2], latestMissed:[2]},
];

async function main() {
  const browser = await chromium.launch({ executablePath:process.env.BROWSER_PATH || undefined });
  try {
    const page = await browser.newPage({viewport:{width:1366,height:900}});
    const errors = [];
    page.setDefaultTimeout(6000);
    page.on("pageerror", e => errors.push(e.message));
    await page.addInitScript(user => {
      localStorage.setItem("siteLanguage","en");
      localStorage.setItem("safetySimAuth", JSON.stringify({accessToken:"fixture",user}));
    },user);
    await page.route("**/*", route => {
      const url = new URL(route.request().url());
      if (url.origin !== origin) return route.abort();
      const responses = {"/api/auth/me":user,"/api/workers":workers,"/api/enrollments":enrollments,
        "/api/courses":courses,"/api/enrollments/topic-results":results,
        "/api/enrollments/e0/attempts":[{status:"Passed",score:80,missedTopics:[3]}]};
      if (url.pathname.startsWith("/api/")) return route.fulfill({json:responses[url.pathname] || []});
      if (url.pathname.startsWith("/assets/") || ["/platform-assigned-training.html","/script.js","/styles.css","/global-languages.js"].includes(url.pathname))
        return route.fulfill({path:path.join(__dirname,"..",url.pathname)});
      return route.abort();
    });
    const report = page.locator("[data-topic-report]");
    const $ = selector => report.locator(selector);
    const counts = () => $(".topic-counts strong").allTextContents();
    await page.goto(origin+"/platform-assigned-training.html");
    await $("table").waitFor();
    assert.deepEqual(await counts(),["4","3","2"]);
    assert.equal(await $("[data-topic-course] option").count(),4);
    assert.equal(await $("summary").innerText(),"Pedestrians and aisles");
    assert.deepEqual(await $("tbody tr").first().locator("bdi").allTextContents(),["2 / 2","1 / 2"]);
    if (process.env.TOPIC_PREVIEW) await report.screenshot({path:path.join(process.env.TOPIC_PREVIEW,"topics.png")});
    await $("summary").click();
    await $("details button").click();
    assert.equal(await page.locator(".attempt-topics").innerText(),"Review: Pedestrians and aisles");
    await page.keyboard.press("Escape");
    const downloading = page.waitForEvent("download");
    await $("[data-topic-export]").click();
    const csv = await fs.readFile(await (await downloading).path(),"utf8");
    assert.match(csv,/Pedestrians and aisles,2,2,1,2/);
    assert.doesNotMatch(csv,/Mila/);
    await $("[data-topic-to]").fill("2025-12-31");
    await $("[data-topic-to]").dispatchEvent("change");
    assert.deepEqual(await counts(),["1","1","1"]);
    await $("[data-topic-to]").fill("");
    await $("[data-topic-department]").selectOption(":Sales");
    assert.deepEqual(await counts(),["2","1","0"]);
    assert(await $("[data-topic-export]").isDisabled());
    await $("[data-topic-department]").selectOption("");
    await $("[data-topic-course]").selectOption("c1");
    assert.equal(await $("tbody").count(),0);
    await $("[data-topic-course]").selectOption("c0");
    await page.setViewportSize({width:375,height:820});
    const lang = page.locator("[data-language-select]");
    const codes = await lang.locator("option").evaluateAll(list => list.map(item => item.value));
    assert.equal(codes.length,10);
    for (const code of codes) {
      await lang.selectOption(code);
      await page.waitForFunction(code => document.querySelector("[data-topic-report] summary")?.textContent ===
        assessmentTopics["forklift-safety"][code][3],code);
      assert(await report.evaluate(el => el.scrollWidth <= el.clientWidth + 1),code);
      if (code==="sr" && process.env.TOPIC_PREVIEW) await report.screenshot({path:path.join(process.env.TOPIC_PREVIEW,"topics-mobile.png")});
    }
    assert.deepEqual(errors,[]);
    console.log("Passed: latest assignment, missing details, review list, CSV, filters and ten mobile languages.");
  } finally { await browser.close(); }
}
main().catch(error => { console.error(error); process.exitCode = 1; });
