const assert = require("node:assert/strict");
const path = require("node:path");
const os = require("node:os");
const { chromium } = require("playwright");

const origin = "https://preview.example";
const root = path.resolve(__dirname, "..");
const user = { firstName:"Ana", lastName:"Test", companyName:"North Works", role:"CompanyAdministrator" };
const courses = ["fire-protection", "first-aid", "working-at-heights", "forklift-safety", "chemical-waste"]
  .map((code, id) => ({id, code, nameEn: ["Fire protection", "First Aid Training", "Working at Heights", "Forklift Safety", "Chemical waste"][id]}));
const workers = ["Olivia", "Amir", "Mila", "Leo", "Park", "Eli"].map((firstName, id) => ({
  id: "w" + id, firstName, lastName: "Test", department: ["Operations", "Operations", "Operations", "Sales", "Sales", "-"][id],
  email: firstName + "@example.invalid"
}));
const date = days => new Date(Date.now() + days * 86400000).toISOString();
const enrollments = [
  [0,0,"Passed",90], [0,1,"Passed",100], [1,0,"InProgress"], [1,0,"Passed",100,-90],
  [2,0,"Passed",80], [2,2,"Passed",90], [3,3,"Failed",60], [4,4,"Enrolled"],
].map(([worker,courseId,status,score = null, days = -5]) => ({workerId:"w"+worker,courseId,status,score,enrolledAt:date(days)}));
const certificates = [22, 7.5, 4, 3, 1, 8, 60, -1, 6, 120].map((days,i) => ({
  certificateNumber:"SS-COURSE-000" + i, status: i === 8 ? "Revoked" : "Active",
  issuedAt:date(-200), validUntil:date(days), workerId: "w" + i%3, courseId:i%4
}));

async function run() {
  const browser = await chromium.launch({executablePath:process.env.BROWSER_PATH || undefined});
  try {
    const page = await browser.newPage({viewport:{width:1440,height:1000}});
    page.setDefaultTimeout(6000);
    const errors = [], sent = [];
    let empty = false, offline = false;
    let reminders = { configured:true, training:false, certificates:false, language:"en", sent:3, pending:1, failed:2 };
    page.on("pageerror", e => errors.push(e.message));
    await page.addInitScript(profile => {
      localStorage.setItem("siteLanguage", "en");
      localStorage.setItem("safetySimAuth", JSON.stringify({accessToken:"fixture",user:profile}));
    }, user);
    await page.route("**/*", route => {
      const req = route.request();
      const {origin:host,pathname} = new URL(req.url());
      if (host !== origin) return route.abort();
      if (pathname === "/api/notifications/settings") {
        if (req.method() === "PUT") reminders = {...reminders,...req.postDataJSON()};
        return route.fulfill({json:reminders});
      }
      if (pathname === "/api/notifications/reminders") {
        sent.push(req.postDataJSON());
        return route.fulfill({json:{}});
      }
      if (pathname === "/api/auth/me") return route.fulfill({json:user});
      if (pathname === "/api/workers" && offline) return route.fulfill({status:503,json:{}});
      if (pathname.startsWith("/api/")) {
        const data = {"/api/courses":courses,"/api/workers":workers,"/api/enrollments":enrollments,"/api/certificates":certificates};
        return route.fulfill({json:empty ? [] : data[pathname] || {}});
      }
      if (pathname.startsWith("/assets/") || ["/platform.html","/platform-account.html","/script.js","/styles.css","/global-languages.js"].includes(pathname))
        return route.fulfill({path:path.join(root,pathname)});
      return route.abort();
    });
    const $ = sel => page.locator(sel);
    const text = sel => $(sel).innerText();
    const metrics = () => $("[data-platform-metric]").allTextContents();
    const capture = async name => {
      if (process.env.OVERVIEW_PREVIEW)
        await page.screenshot({path:path.join(os.tmpdir(),"vr-overview-"+name+".png"),fullPage:true});
    };
    await page.goto(origin + "/platform.html");
    await $("[data-overview]").waitFor();
    assert.deepEqual(await metrics(), ["6","6","8","84%"]);
    assert.equal(await text("[data-coverage-rate]"),"33%");
    assert.deepEqual(await $("[data-coverage-count]").allTextContents(),["2","2","2"]);
    assert.equal(await $("progress").count(),4);
    assert.equal(await $("progress").first().getAttribute("value"),"2");
    assert.equal(await $("progress").first().getAttribute("max"),"3");
    assert.equal(await text("[data-expiry-count]"),"6");
    assert.equal(await $(".expiry-row").count(),5);
    assert.match(await $(".expiry-row a").first().getAttribute("href"), /certificateNumber=SS-COURSE-0004/);
    await page.waitForFunction(() => [...document.querySelectorAll(".course-progress img")].every(img => img.naturalWidth > 0));
    await capture("desktop");
    await $("[data-expiry-next]").click();
    assert.equal(await $(".expiry-row").count(),1);
    await $("[data-expiry-prev]").click();
    await $("[data-expiry-range]").selectOption("7");
    assert.equal(await text("[data-expiry-count]"),"3");
    const reminder = page.waitForResponse(origin + "/api/notifications/reminders");
    await $(".expiry-row button").first().click();
    await reminder;
    assert.equal(sent[0].workerId,"w1");
    await $("[data-expiry-range]").selectOption("90");
    assert.equal(await text("[data-expiry-count]"),"7");
    await $("[data-department-filter]").selectOption({label:"Operations"});
    assert.deepEqual(await metrics(),["3","5","8","90%"]);
    assert.equal(await text("[data-coverage-rate]"),"67%");
    await $("[data-department-filter]").selectOption({label:"Sales"});
    assert.deepEqual(await metrics(),["2","1","0","60%"]);
    assert.equal(await text("[data-expiry-count]"),"0");
    await $("[data-department-filter]").selectOption({label:"No department"});
    assert.deepEqual(await metrics(),["1","0","0","–"]);
    await $("[data-department-filter]").selectOption("");
    await $("[data-expiry-range]").selectOption("30");
    await page.setViewportSize({width:390,height:844});
    await page.evaluate(() => window.scrollTo({top:0,behavior:"instant"}));
    await capture("mobile");
    const lang = $("[data-language-select]");
    const languages = await lang.locator("option").evaluateAll(items => items.map(o => o.value));
    assert.equal(languages.length,10);
    for (const code of languages) {
      await lang.selectOption(code);
      await page.waitForFunction(code => document.documentElement.lang === code &&
        document.querySelector("[data-department-filter]").options[0].text === translations[code].overview.all,code);
      assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth),true,code);
      assert.doesNotMatch(await text("[data-overview]"), /undefined|NaN|\{passed\}|\{days\}/);
      if (code !== "en") {
        assert.doesNotMatch(await text("[data-overview]"), /Send reminder|Training was not passed|Worker without training/);
      }
      if (code === "sr" && process.env.OVERVIEW_PREVIEW) {
        await capture("sr-mobile");
        await page.setViewportSize({width:1440,height:1000});
        await capture("sr-desktop");
        await page.setViewportSize({width:390,height:844});
      }
      if (code === "ar") {
        assert.equal(await $(".expiry-row button").first().innerText(),"إرسال تذكير");
        assert.equal(await $(".expiry-row > span").first().innerText(),await $(".course-progress-row span").first().innerText());
        await capture("rtl");
      }
    }
    empty = true;
    await page.reload();
    await $("[data-overview]").waitFor();
    assert.deepEqual(await metrics(),["0","0","0","–"]);
    assert.equal(await text("[data-coverage-rate]"),"–");
    assert.equal(await $("[data-reminder-action]").count(),0);
    offline = true;
    await page.reload();
    await $("[data-platform-session]").filter({hasText:"unavailable"}).waitFor();
    assert(await $("[data-overview]").isHidden());
    offline = false;
    empty = false;
    await page.goto(origin + "/platform-account.html");
    const settings = $("[data-reminder-settings]");
    await $("[data-reminder-stats]").filter({hasText:"3 sent"}).waitFor();
    await settings.locator("[name=training]").check();
    await settings.locator("[name=language]").selectOption("sr");
    await settings.locator("button").click();
    await $("[data-reminder-status]").filter({hasText:"Settings saved"}).waitFor();
    assert(reminders.training && !reminders.certificates && reminders.language === "sr");
    await page.reload();
    await $("[data-reminder-stats]").filter({hasText:"3 sent"}).waitFor();
    assert(await settings.locator("[name=training]").isChecked());
    assert.equal(await settings.locator("[name=language]").inputValue(),"sr");
    for (const code of languages) {
      await lang.selectOption(code);
      await page.waitForFunction(code => document.documentElement.lang === code &&
        !document.querySelector("[data-reminder-settings] fieldset").disabled, code);
      assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth),true,code);
      assert.doesNotMatch(await text("[data-reminder-settings]"), /undefined|\{sent\}|\{failed\}/);
      if (code === "sr") {
        await page.evaluate(() => window.scrollTo({top:0,behavior:"instant"}));
        await capture("reminder-mobile");
        await page.setViewportSize({width:1440,height:960});
        await capture("reminder-desktop");
        await page.setViewportSize({width:390,height:844});
      }
    }
    reminders = {...reminders, configured:false, training:false};
    await page.reload();
    await $("[data-reminder-status]").filter({hasText:"not configured"}).waitFor();
    assert(await settings.locator("button").isDisabled());
    assert.deepEqual(errors,[]);
    console.log("PASS: overview totals, renewals, departments, expiry windows, paging, reminders, SMTP settings, empty and error states, 10 mobile locales.");
  } finally {
    await browser.close();
  }
}
run().catch(e => { console.error(e); process.exitCode = 1; });
