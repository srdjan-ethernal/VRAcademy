const assert = require("node:assert/strict");
const path = require("node:path");
const { chromium } = require("playwright");
const origin = "https://preview.example";
const user = {firstName:"Test", lastName:"Worker", role:"User", companyName:"North Works"};
const plan = {enrollmentId:"e1", examId:"exam-1", questions:[7], completedAt:null};
const portal = {
  worker:user, certificates:[], practicePlans:[plan],
  courses:[{id:"c1", code:"forklift-safety", nameEn:"Forklift Safety", nameSr:"Bezbednost viljuškara"}],
  enrollments:[{id:"e1",courseId:"c1",examId:"exam-1",status:"Passed",score:80,durationMinutes:7}],
};

async function run() {
  const browser = await chromium.launch({executablePath:process.env.BROWSER_PATH || undefined});
  try {
    const page = await browser.newPage({viewport:{width:375,height:812}});
    page.setDefaultTimeout(7000);
    const errors = [], posts = [];
    page.on("pageerror",e => errors.push(e.message));
    await page.addInitScript(user => {
      localStorage.setItem("siteLanguage","sr");
      localStorage.setItem("safetySimAuth",JSON.stringify({accessToken:"fixture",user}));
    },user);
    await page.route("**/*", route => {
      const request = route.request(), url = new URL(request.url());
      if (url.origin !== origin) return route.abort();
      if (request.method() === "POST") {
        posts.push({url:url.pathname, body:request.postDataJSON()});
        if (posts.length === 1) return route.fulfill({status:503,json:{}});
        plan.completedAt = new Date().toISOString();
        return route.fulfill({json:plan});
      }
      if (url.pathname === "/api/worker-portal/me") return route.fulfill({json:portal});
      if (url.pathname === "/api/auth/me") return route.fulfill({json:user});
      if (url.pathname.startsWith("/assets/") || ["/script.js","/styles.css","/global-languages.js",
          "/worker.html","/unity/field-training/field-lessons.js","/unity/working-at-heights/content.js"].includes(url.pathname))
        return route.fulfill({path:path.join(__dirname,"..",url.pathname)});
      return route.abort();
    });
    await page.goto(origin+"/worker.html");
    const start = page.locator("[data-practice]");
    const modal = page.locator(".practice-dialog");
    const submit = modal.locator("form button");
    await start.click();
    assert.equal(await modal.locator("select").inputValue(),"sr");
    assert(await submit.isDisabled());
    assert(await modal.evaluate(el => el.scrollWidth <= el.clientWidth + 1));
    if (process.env.TOPIC_PREVIEW) await modal.screenshot({path:path.join(process.env.TOPIC_PREVIEW,"practice.png")});
    await modal.locator('input[value="0"]').check();
    await modal.locator("select").selectOption("en");
    assert(await modal.locator('input[value="0"]').isChecked());
    await submit.click();
    await submit.click();
    await modal.getByText(/Završetak nije sačuvan/).waitFor();
    await submit.click();
    await modal.getByText("Vežba završena",{exact:true}).waitFor();
    await submit.click();
    assert.equal(posts.length,2);
    assert.deepEqual(posts[0],posts[1]);
    assert.deepEqual(posts[0],{url:"/api/worker-portal/enrollments/e1/practice",
      body:{examId:"exam-1",answers:[{question:7,choice:0}]}});
    const lang = page.locator("[data-language-select]");
    const codes = await lang.locator("option").evaluateAll(list => list.map(item => item.value));
    for (const code of codes) {
      await lang.selectOption(code);
      await page.waitForFunction(code => document.querySelector("[data-practice]")?.textContent === translations[code].practice.replay,code);
      await start.click();
      assert(await modal.evaluate(el => el.scrollWidth <= el.clientWidth + 1),code);
      await page.keyboard.press("Escape");
    }
    portal.practicePlans = [];
    await page.reload();
    await page.locator("[data-attempt-history]").waitFor();
    assert.equal(await start.count(),0);
    assert.deepEqual(errors,[]);
    console.log("Practice: mobile, UI languages, answer preserved, retry without new exam, no plan.");
  } finally { await browser.close(); }
}
run().catch(error => { console.error(error); process.exitCode=1; });
