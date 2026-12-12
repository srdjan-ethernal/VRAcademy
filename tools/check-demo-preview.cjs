// Build the API first. Set PLAYWRIGHT_PATH and CHROME_PATH when using a bundled browser.
const { chromium } = require(process.env.PLAYWRIGHT_PATH || "playwright");
const assert = require("node:assert/strict");
const { spawn } = require("node:child_process");
const { randomBytes } = require("node:crypto");
const fs = require("node:fs");
const os = require("node:os");
const path = require("node:path");
const { once } = require("node:events");

async function check(enableDemo) {
  const root = path.resolve(__dirname, ".."), project = path.join(root, "src/VRAcademy.Api");
  const web = fs.mkdtempSync(path.join(os.tmpdir(), "vracademy-demo-check-"));
  for (const name of ["login.html", "worker.html", "system-admin.html", "system-demo-requests.html", "script.js", "global-languages.js", "styles.css"])
    fs.copyFileSync(path.join(root, name), path.join(web, name));
  let browser, app;
  const email = "employee@example.invalid";
  const body = { firstName: "Test", lastName: "Worker", email, password: randomBytes(20).toString("hex"), companyName: "Ethernal" };
  try {
    app = spawn("dotnet", [path.join(project, "bin", process.env.BUILD_CONFIGURATION || "Debug", "net10.0/VRAcademy.Api.dll"),
      "--urls", "http://127.0.0.1:0", "--webroot", web], {
      cwd: project, windowsHide: true, env: { ...process.env, ASPNETCORE_ENVIRONMENT: "Development",
        Database__Provider: "InMemory", Features__RequestDemo: String(enableDemo), Authentication__Google__ClientId: "test-client" },
      stdio: ["ignore", "pipe", "inherit"]
    });
    const origin = await new Promise((resolve, reject) => {
      const timer = setTimeout(() => reject(Error("API did not start")), 35000);
      app.stdout.on("data", chunk => {
        const url = chunk.toString().match(/Now listening on: (http:\/\/127\.0\.0\.1:\d+)/);
        if (url) { clearTimeout(timer); resolve(url[1]); }
      });
      app.once("exit", () => { clearTimeout(timer); reject(Error("API exited")); });
      app.once("error", reject);
    });
    const post = (url, data, cookie) => fetch(origin + url, {method: "POST", headers: {"Content-Type":"application/json", ...(cookie ? {cookie} : {})}, body:JSON.stringify(data)});
    assert.equal((await (await fetch(origin+"/api/public/features")).json()).requestDemo,enableDemo);
    if (!enableDemo) {
      assert.equal((await post("/api/auth/panel",{email:"tester@test.com"})).status,404);
      assert.equal((await post("/api/auth/register",{...body,companyName:"  "})).status,400);
      assert.equal((await post("/api/demo-requests",{...body,industry:"Energy",company:"Example"})).status,503); // No durable store in this test.
      assert.equal((await fetch(origin+"/api/auth/google/start",{redirect:"manual"})).status,302);
      const google = await fetch(origin+"/api/auth/google/start?mode=register&companyName=Ethernal",{redirect:"manual"});
      const redirect = new URL(google.headers.get("location"));
      assert.equal(redirect.hostname,"accounts.google.com");
      const state = JSON.parse(Buffer.from(redirect.searchParams.get("state"),"base64url"));
      assert.ok(state.RegistrationCompanyId);
      state.RegistrationCompanyId = "00000000-0000-0000-0000-000000000000";
      const altered = Buffer.from(JSON.stringify(state)).toString("base64url");
      const denied = await fetch(origin+"/api/auth/google/callback?code=test&state="+altered,
        {headers:{cookie:google.headers.get("set-cookie").split(";")[0]},redirect:"manual"});
      assert.match(decodeURIComponent(denied.headers.get("location")),/istekla/);
      browser = await chromium.launch({executablePath:process.env.CHROME_PATH,headless:true});
      const page = await browser.newPage();
      await page.route(/^https:\/\//,route=>route.abort());
      await page.addInitScript(()=>{window.SAFETY_SIM_API_BASE_URL=location.origin; localStorage.setItem("siteLanguage","en");});
      await page.goto(origin+"/login.html");
      await page.locator(".header-action").getByText("Sign in",{exact:true}).waitFor();
      assert.equal(await page.locator("[data-demo-panel]").isVisible(),false);
      assert.equal(await page.locator("[data-auth-panel=login]").isVisible(),true);
      await page.getByRole("tab").last().click();
      const register=page.locator("[data-auth-panel=register]");
      for(const [key,value] of Object.entries(body)) await register.locator('[name="'+key+'"]').fill(value);
      let leads=0;
      const demo=page.locator("[data-demo-request]");
      await page.route("**/api/demo-requests", async route => {
        leads++;
        assert.deepEqual(route.request().postDataJSON(), {firstName:body.firstName,lastName:body.lastName,email,industry:"Energy",company:"New Company"});
        await route.fulfill({status:204});
      });
      await register.locator("[name=companyName]").fill("New Company");
      await register.locator("button[type=submit]").click();
      await page.waitForURL("**/login.html?demo=company");
      await page.getByText("Company not found.", {exact:false}).waitFor();
      assert.equal(await demo.locator("[name=email]").inputValue(), email);
      assert.equal(await demo.locator("[name=company]").inputValue(), "New Company");
      assert.equal(await register.locator("[name=password]").inputValue(), "");
      assert.equal(leads,0);
      await demo.locator("[name=industry]").fill("Energy");
      await demo.getByRole("button").click();
      await page.getByText("Thank you! We have received your request.").waitFor();
      assert.equal(leads,1);
      await page.locator("[data-edit-company]").click();
      await register.locator("[name=companyName]").fill("Google Unknown");
      await register.locator("[data-google-auth=register]").click();
      await demo.waitFor();
      assert.equal(await demo.locator("[name=company]").inputValue(), "Google Unknown");
      await page.locator("[data-edit-company]").click();
      for(const [key,value] of Object.entries(body)) await register.locator('[name="'+key+'"]').fill(value);
      await register.locator("button[type=submit]").click();
      await page.waitForURL("**/worker.html");
      await page.evaluate(()=>localStorage.removeItem("safetySimAuth"));
      await page.goto(origin+"/login.html");
      const login=page.locator("[data-auth-panel=login]");
      await login.locator("[name=email]").fill(body.email);
      await login.locator("[name=password]").fill(body.password);
      await login.locator("button[type=submit]").click();
      await page.waitForURL("**/worker.html");
      assert.equal((await page.context().cookies()).some(c=>c.name==="vr_academy_auth_panel"),false);
      console.log("PASS: direct sign-in, company registration, unknown-company demo handoff and Google entry.");
      return;
    }
    assert.equal((await post("/api/auth/register", body)).status,403);
    assert.equal((await post("/api/auth/panel",{email:"test@test.com"})).status,400);
    const entry = await post("/api/auth/panel",{email:" TESTER@test.com "});
    assert.equal(entry.status,204);
    const cookie = entry.headers.get("set-cookie").split(";")[0];
    assert.equal((await post("/api/auth/register",body,cookie)).status,201);
    assert.equal((await post("/api/auth/register",body,cookie)).status,400);
    assert.equal((await post("/api/auth/login",body)).status,403);
    assert.equal((await post("/api/auth/login",body,"vr_academy_auth_panel=invalid")).status,403);
    assert.equal((await post("/api/auth/login",{...body,password:"wrong"},cookie)).status,400);
    const loggedIn = await post("/api/auth/login",body,cookie);
    assert.equal(loggedIn.status,200);
    const session=await loggedIn.json();
    assert.equal((await fetch(origin+"/api/auth/me",{headers:{Authorization:"Bearer "+session.accessToken}})).status,200);
    assert.equal((await fetch(origin+"/api/auth/google/start",{redirect:"manual"})).status,403);
    assert.equal((await fetch(origin+"/api/auth/google/start",{headers:{cookie},redirect:"manual"})).status,302);
    const lead = {firstName:"Demo",lastName:"Visitor",email:"demo@example.invalid",industry:"Energy",company:"Example"};
    assert.equal((await post("/api/demo-requests",{...lead,email:"tester@test.com"})).status,400);
    assert.equal((await post("/api/demo-requests",{...lead,company:" "})).status,400);
    assert.equal((await post("/api/demo-requests",lead)).status,503); // No durable store in this test.
    browser = await chromium.launch({executablePath:process.env.CHROME_PATH, headless:true});
    const page = await browser.newPage({viewport:{width:390,height:844}});
    await page.route(/^https:\/\//, route => route.abort());
    await page.addInitScript(() => { window.SAFETY_SIM_API_BASE_URL=location.origin; localStorage.setItem("siteLanguage","en"); });
    await page.goto(origin+"/login.html");
    const form=page.locator("[data-demo-request]"), panel=page.locator("[data-tester-panel]");
    await form.getByRole("button",{name:"Request Demo"}).waitFor();
    assert.equal(await panel.isVisible(),false);
    let sent=0;
    page.on("request", req => { if(req.url().endsWith("/api/demo-requests")) sent++; });
    await form.locator("[name=email]").fill("test@test.com");
    await form.getByRole("button").click();
    assert.equal(await panel.isVisible(),false);
    await form.locator("[name=email]").fill("TESTER@test.COM");
    assert.equal(await panel.isVisible(),false);
    await form.getByRole("button").click();
    await panel.waitFor();
    assert.equal(sent,0);
    await panel.getByRole("tab").last().click();
    assert.equal(await panel.locator("[name=invitationCode]").count(),0);
    const register = panel.locator('[data-auth-panel="register"]');
    for (const [name,value] of Object.entries({...body,email:"new@example.invalid"}))
      await register.locator('[name="'+name+'"]').fill(value);
    await register.locator('button[type="submit"]').click();
    await page.waitForURL("**/worker.html");
    await page.evaluate(()=>localStorage.removeItem("safetySimAuth"));
    await page.goto(origin+"/login.html");
    await form.getByRole("button").click();
    assert.equal(sent,0);
    for (const [name,value] of Object.entries(lead)) await form.locator('[name="'+name+'"]').fill(value);
    await form.getByRole("button").click();
    await page.getByText("Your request was not sent.",{exact:false}).waitFor();
    assert.equal(await form.locator("[name=email]").inputValue(),lead.email);
    await page.route("**/api/demo-requests", async route => {
      assert.deepEqual(route.request().postDataJSON(), lead);
      await route.fulfill({status:204});
    });
    await form.getByRole("button").click();
    await page.getByText("Thank you! We have received your request.").waitFor();
    assert.equal(await form.locator("[name=email]").inputValue(),"");
    await page.goto(origin+"/system-demo-requests.html");
    await page.waitForURL("**/login.html");
    await page.evaluate(() => {
      localStorage.setItem("safetySimAuth",JSON.stringify({ accessToken:"browser-fixture", user:{role:"SystemAdministrator"} }));
      localStorage.setItem("safetySimApiBaseUrl",location.origin);
    });
    await page.route("**/api/auth/me", route => route.fulfill({json:{role:"SystemAdministrator"}}));
    await page.route("**/api/system/companies", route => route.fulfill({json:[]}));
    let inboxState = "rows";
    await page.route("**/api/system/demo-requests?*", route => {
      assert.equal(route.request().headers().authorization,"Bearer browser-fixture");
      const older = new URL(route.request().url()).searchParams.get("page") === "2";
      if (inboxState==="error") return route.fulfill({status:503});
      return route.fulfill({json:{hasMore:inboxState==="rows" && !older, items:inboxState==="empty" ? [] :
        [{...lead, firstName:older?"Older":"Latest", createdAtUtc:"2026-12-01T07:02:00Z"}]}});
    });
    await page.goto(origin+"/system-admin.html");
    await page.getByRole("link",{name:"Demo requests",exact:true}).click();
    await page.getByRole("cell",{name:"Latest"}).waitFor();
    await page.getByRole("button",{name:"Next",exact:true}).click();
    await page.getByRole("cell",{name:"Older"}).waitFor();
    await page.getByRole("button",{name:"Refresh",exact:true}).click();
    await page.getByRole("cell",{name:"Latest"}).waitFor();
    inboxState="empty";
    await page.getByRole("button",{name:"Refresh",exact:true}).click();
    await page.getByText("No demo requests yet.").waitFor();
    inboxState="error";
    await page.getByRole("button",{name:"Refresh",exact:true}).click();
    await page.getByText("Could not load requests.",{exact:false}).waitFor();
    console.log("PASS: admin navigation, protected page, pagination, refresh, empty state and error state.");
    console.log("PASS: demo intake, submit-only panel entry, registration without invitations, existing login, session and OAuth gating.");
  } finally {
    try { if (browser) await browser.close(); } finally {
      if (app && app.exitCode === null && app.signalCode === null) { const stopped=once(app,"exit"); app.kill(); await stopped; }
      fs.rmSync(web,{recursive:true,force:true});
    }
  }
}
check(false).then(()=>check(true)).catch(error=>{console.error(error);process.exitCode=1;});
