// Build the API first. Set PLAYWRIGHT_PATH and CHROME_PATH when using a bundled browser.
const { chromium } = require(process.env.PLAYWRIGHT_PATH || "playwright");
const assert = require("node:assert/strict");
const { spawn } = require("node:child_process");
const { randomBytes } = require("node:crypto");
const fs = require("node:fs");
const os = require("node:os");
const path = require("node:path");
const { once } = require("node:events");

(async () => {
  const root = path.resolve(__dirname, ".."), project = path.join(root, "src/VRAcademy.Api");
  const web = fs.mkdtempSync(path.join(os.tmpdir(), "vracademy-demo-check-"));
  for (const name of ["login.html", "script.js", "global-languages.js", "styles.css"])
    fs.copyFileSync(path.join(root, name), path.join(web, name));
  let browser, app;
  const code = randomBytes(24).toString("hex"), email = "employee@example.invalid";
  const body = { firstName: "Test", lastName: "Worker", email, password: randomBytes(20).toString("hex") };
  try {
    app = spawn("dotnet", [path.join(project, "bin/Debug/net10.0/VRAcademy.Api.dll"),
      "--urls", "http://127.0.0.1:0", "--webroot", web], {
      cwd: project, windowsHide: true, env: { ...process.env, ASPNETCORE_ENVIRONMENT: "Development",
        Database__Provider: "InMemory", TesterAccess__Emails: email, TesterAccess__RegistrationCode: code },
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
    const post = (url, data) => fetch(origin + url, {method: "POST", headers: {"Content-Type":"application/json"}, body:JSON.stringify(data)});
    assert.equal((await post("/api/auth/register", {...body, email:"outside@example.invalid", invitationCode:code})).status,403);
    assert.equal((await post("/api/auth/register", body)).status,403);
    assert.equal((await post("/api/auth/register", {...body, invitationCode:code})).status,201);
    assert.equal((await post("/api/auth/login", body)).status,200);
    assert.equal((await post("/api/auth/login", {...body,email:"test@test.com"})).status,403);
    assert.equal((await post("/api/auth/login", {...body,email:"outside@example.invalid"})).status,403);
    const lead = {firstName:"Demo",lastName:"Visitor",email:"demo@example.invalid",industry:"Energy",company:"Example"};
    assert.equal((await post("/api/demo-requests",{...lead,email:"test@test.com"})).status,400);
    assert.equal((await post("/api/demo-requests",{...lead,company:" "})).status,400);
    assert.equal((await post("/api/demo-requests",lead)).status,503); // No durable store in this test.
    browser = await chromium.launch({executablePath:process.env.CHROME_PATH, headless:true});
    const page = await browser.newPage({viewport:{width:390,height:844}});
    await page.route(/^https:\/\//, route => route.abort());
    await page.addInitScript(() => localStorage.setItem("siteLanguage","en"));
    await page.goto(origin+"/login.html");
    const form=page.locator("[data-demo-request]"), panel=page.locator("[data-tester-panel]");
    await form.getByRole("button",{name:"Request Demo"}).waitFor();
    assert.equal(await panel.isVisible(),false);
    let sent=0;
    page.on("request", req => { if(req.url().endsWith("/api/demo-requests")) sent++; });
    await form.locator("[name=email]").fill("TEST@test.COM");
    assert.equal(await panel.isVisible(),false);
    await form.getByRole("button").click();
    await panel.waitFor();
    assert.equal(sent,0);
    await panel.getByRole("tab").last().click();
    assert.equal(await panel.locator("[name=invitationCode]").isVisible(),true);
    await page.reload();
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
    console.log("PASS: public intake validation, outage handling, confirmation UI, submit-only reveal, restricted registration and login.");
  } finally {
    try { if (browser) await browser.close(); } finally {
      if (app && app.exitCode === null && app.signalCode === null) { const stopped=once(app,"exit"); app.kill(); await stopped; }
      fs.rmSync(web,{recursive:true,force:true});
    }
  }
})().catch(error=>{console.error(error);process.exitCode=1;});
