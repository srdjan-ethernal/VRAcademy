// Run with dotnet run --project tools/CourseAvailabilityChecks -- --passport
const assert = require("node:assert/strict");
const path = require("node:path");
const {chromium} = require("playwright");
const origin = process.argv[2];
const password = process.env.HEIGHTS_FIXTURE_PASSWORD;
const id = process.env.PASSPORT_WORKER;
const url = origin + "/passport.html#" + id;

async function run() {
  const browser = await chromium.launch({executablePath:process.env.BROWSER_PATH || undefined});
  try {
    const page = await browser.newPage({viewport:{width:1366,height:940}});
    page.setDefaultTimeout(6000);
    const errors = [];
    page.on("pageerror",e => errors.push(e.message));
    await page.route("**/*",r => new URL(r.request().url()).origin === origin ? r.continue() : r.abort());
    const get = token => page.request.get(origin+"/api/passports/"+id, {
      headers:token ? {Authorization:"Bearer "+token} : {}
    });
    assert.equal((await get()).status(),401);
    let owner;
    for (const [name,status] of [["heights",200],["peer",404],["admin",200],["other",404]]) {
      const login = await page.request.post(origin+"/api/auth/login",{data:{email:name+"@example.invalid",password}});
      assert(login.ok(), name);
      const auth = await login.json();
      if (name === "heights") owner = auth;
      const response = await get(auth.accessToken);
      assert.equal(response.status(),status,name);
      assert.match(response.headers()["cache-control"],/no-store/);
      if (status !== 200) continue;
      const passport = await response.json();
      assert.equal(passport.certificates.length,1);
      assert.equal(passport.assignments.length,4);
      assert(passport.assignments.every(item => item.status === "Enrolled"));
      assert.doesNotMatch(JSON.stringify(passport),/"(email|examId|priceCents|answers|score|employeeNumber)"/i);
      assert.equal(Buffer.from(passport.qrPng,"base64").subarray(1,4).toString(),"PNG");
    }
    await page.addInitScript(() => {
      localStorage.setItem("siteLanguage","sr");
      localStorage.setItem("safetySimApiBaseUrl",location.origin);
    });
    await page.goto(url);
    await page.waitForURL(origin+"/login.html#passport="+id);
    const form = page.locator('[data-auth-panel="login"]');
    await form.locator('[name="email"]').fill("admin@example.invalid");
    await form.locator('[name="password"]').fill(password);
    await form.locator('[type="submit"]').click();
    await page.waitForURL(url);
    await page.locator("[data-passport-body]").waitFor();
    assert.equal(await page.locator("#passport-worker").innerText(),"Test Worker");
    assert.equal(await page.locator(".passport-state.valid").count(),1);
    assert.equal(await page.locator("[data-passport-training] article").count(),4);
    assert.match(await page.locator("[data-passport-certificates] a").getAttribute("href"),/verify.html\?certificate=SS-/);
    const capture = async (name,selector) => {
      if (process.env.PASSPORT_PREVIEW) await page.locator(selector).screenshot({
        path:path.join(process.env.PASSPORT_PREVIEW,name+".png")
      });
    };
    await capture("passport","main");
    await capture("passport-qr",".passport-qr");
    await page.emulateMedia({media:"print"});
    assert.equal(await page.locator(".passport-top").isVisible(),false);
    assert(await page.locator(".passport-qr").isVisible());
    await page.emulateMedia({media:"screen"});
    await page.setViewportSize({width:375,height:850});
    await capture("passport-mobile","main");
    const lang = page.locator("[data-language-select]");
    for(const code of await lang.locator("option").evaluateAll(opts=>opts.map(o=>o.value))) {
      await lang.selectOption(code);
      await page.locator("[data-passport-body]").waitFor();
      assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth+1),code);
    }
    await page.goto(origin+"/platform-workers.html");
    await page.locator('a[href="passport.html#'+id+'"]').first().waitFor();
    await page.evaluate(auth=>localStorage.setItem("safetySimAuth",JSON.stringify(auth)),owner);
    await page.goto(origin+"/worker.html");
    await page.locator("[data-worker-passport]").click();
    await page.waitForURL(url);
    await page.locator("[data-passport-body]").waitFor();
    assert.deepEqual(errors,[]);
    console.log("Passport checks passed: "+url);
  } finally { await browser.close(); }
}
run().catch(e=>{console.error(e);process.exitCode=1});
