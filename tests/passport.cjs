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
    const accounts = {};
    for (const [name,status] of [["heights",200],["peer",404],["admin",200],["other",404]]) {
      const login = await page.request.post(origin+"/api/auth/login",{data:{email:name+"@example.invalid",password}});
      assert(login.ok(), name);
      const auth = await login.json();
      accounts[name] = auth;
      if (name === "heights") owner = auth;
      const response = await get(auth.accessToken);
      assert.equal(response.status(),status,name);
      assert.match(response.headers()["cache-control"],/no-store/);
      if (status !== 200) continue;
      const passport = await response.json();
      assert.equal(passport.certificates.length,2);
      assert.equal(passport.assignments.length,4);
      assert.equal(passport.assignments.filter(item => item.status === "Enrolled").length,3);
      assert.equal(passport.assignments.filter(item => item.status === "Passed").length,1);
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
    assert.equal(await page.locator(".passport-state.valid").count(),2);
    assert.equal(await page.locator("[data-passport-training] article").count(),4);
    for (const link of await page.locator("[data-passport-certificates] a").all())
      assert.match(await link.getAttribute("href"),/verify.html\?certificate=SS-/);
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
    const post = (who,route,data) => page.request.post(origin+route,{
      headers:{Authorization:"Bearer "+accounts[who].accessToken},data
    });
    const switchTo = async (who, where = url) => {
      await page.evaluate(auth=>localStorage.setItem("safetySimAuth",JSON.stringify(auth)),accounts[who]);
      await page.goto(where);
      if (where === url) await page.reload();
    };
    const current = await (await get(accounts.admin.accessToken)).json();
    const passed = current.assignments.find(item => item.status === "Passed");
    const assignment = {enrollmentId:passed.id,digitalPassedAt:passed.completedAt,location:"HQ",
      formVersion:"1",criteria:["A","B"],assessorId:owner.user.id};
    const assignUrl = "/api/passports/"+id+"/practical";
    assert.equal((await post("heights",assignUrl,assignment)).status(),403);
    assert.equal((await post("admin",assignUrl,assignment)).status(),400);
    assert.equal((await post("other",assignUrl,assignment)).status(),404);
    assert.equal((await post("admin",assignUrl,{...assignment,assessorId:accounts.other.user.id})).status(),400);
    await lang.selectOption("sr");
    await page.locator("[data-practical-jump]").click();
    await page.locator('[data-practical="assign"]').click();
    const dialog = page.locator(".practical-dialog");
    await dialog.locator("select").selectOption(accounts.peer.user.id);
    await dialog.locator("[name=site]").fill("Hall A");
    assert.equal((await dialog.locator("textarea").inputValue()).split("\n").length,5);
    await dialog.locator("textarea").fill("A\nB");
    await dialog.locator("[type=submit]").click();
    await page.locator('[data-practical="cancel"]').waitFor();
    const pending = (await (await get(owner.accessToken)).json()).assessments[0];
    assert.equal(pending.canAssess,false);
    assert.equal((await get(accounts.peer.accessToken)).status(),404);
    const finish = "/api/practical/"+pending.id+"/complete";
    for (const who of ["heights","other","admin"])
      assert.equal((await post(who,finish,{checks:[true,true]})).status(),404);
    for (const checks of [[true],[null,true],[true,false]])
      assert.equal((await post("peer",finish,{checks})).status(),400);
    await switchTo("peer",origin+"/worker.html");
    await page.locator("[data-practical-inbox] a").click();
    await page.locator('[data-practical="complete"]').click();
    assert.equal(await page.locator("[data-passport-body]").isVisible(),false);
    await dialog.locator("[name=check0][value=yes]").check();
    await dialog.locator("[name=check1][value=no]").check();
    assert(await dialog.locator("textarea").evaluate(el => el.required));
    await dialog.locator("textarea").fill("Repeat B <b>tomorrow</b>");
    await capture("practical-mobile",".practical-dialog");
    await dialog.locator("[type=submit]").click();
    await page.getByText("Procena je sačuvana.").waitFor();
    assert.equal((await post("peer",finish,{checks:[true,true]})).status(),409);
    await switchTo("admin");
    await page.locator('[data-practical="assign"]').click();
    await dialog.locator("select").selectOption(accounts.admin.user.id);
    await dialog.locator("[type=submit]").click();
    await page.locator('[data-practical="complete"]').click();
    for (const radio of await dialog.locator("[value=yes]").all()) await radio.check();
    await dialog.locator("[type=submit]").click();
    await page.locator('[data-practical="assign"]').waitFor();
    const updated = await (await get(owner.accessToken)).json();
    assert.deepEqual(updated.assessments.map(a=>a.passed),[true,false]);
    assert.deepEqual(updated.certificates,current.certificates);
    assert.deepEqual(updated.assignments,current.assignments);
    await page.goto(origin+"/platform-workers.html");
    await page.locator('a[href="passport.html#'+id+'"]').first().waitFor();
    await page.evaluate(auth=>localStorage.setItem("safetySimAuth",JSON.stringify(auth)),owner);
    await page.goto(origin+"/worker.html");
    await page.locator("[data-worker-passport]").click();
    await page.waitForURL(url);
    await page.locator("[data-passport-body]").waitFor();
    assert.equal(await page.locator("[data-practical]").count(),0);
    assert.match(await page.locator(".practical-note").innerText(),/<b>tomorrow<\/b>/);
    await page.setViewportSize({width:1366,height:940});
    await capture("practical","[data-practical-section]");
    const repeat = await post("admin",assignUrl,{...assignment,assessorId:accounts.peer.user.id,previousId:updated.assessments[0].id});
    assert.equal(repeat.status(),200);
    const task = "/api/practical/"+(await repeat.json()).id;
    assert.equal((await post("peer",task+"/cancel")).status(),403);
    assert.equal((await post("admin",task+"/cancel")).status(),204);
    assert.equal((await post("peer",task+"/complete",{checks:[true,true]})).status(),409);
    const afterCancel = await (await get(owner.accessToken)).json();
    assert.deepEqual(afterCancel.assessments.map(a=>a.passed),[null,true,false]);
    assert(afterCancel.assessments[0].closedAt);
    await require("./competencies.cjs")({page,origin,id,accounts,switchTo,passed,post});
    await require("./batches.cjs")({page,origin,id,accounts,switchTo,passed,post});
    assert.deepEqual(errors,[]);
    console.log("Passport checks passed: "+url);
  } finally { await browser.close(); }
}
run().catch(e=>{console.error(e);process.exitCode=1});
