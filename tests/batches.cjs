const assert = require("node:assert/strict");
const path = require("node:path");

module.exports = async ({page,origin,id,accounts,switchTo,passed,post}) => {
  const capture = async name => {
    if (process.env.BATCH_PREVIEW) await page.screenshot({path:path.join(process.env.BATCH_PREVIEW,name+".png")});
  };
  const get = (who,route) => page.request.get(origin+route,{headers:{Authorization:"Bearer "+accounts[who].accessToken}});
  assert.equal((await get("peer","/api/campaigns")).status(),403);
  assert.equal((await get("peer","/api/workers/import/template")).status(),403);
  await page.setViewportSize({width:1366,height:960});
  await switchTo("admin",origin+"/platform-workers.html");
  await page.locator("[data-platform-logout]").waitFor();
  const download = page.waitForEvent("download");
  await page.locator("[data-template]").click();
  assert.match((await download).suggestedFilename(),/xlsx$/);
  const file = {name:"workers.csv",mimeType:"text/csv",buffer:Buffer.from(
    'firstName,lastName,email,employeeNumber,department,jobRole,location\n' +
    'Ana,Smith,ana@example.invalid,0007,"QA, West",Warehouse,Belgrade\n' +
    'Mia,Test,ANA@example.invalid,0008,Ops,,\n' +
    'Marko,Test,invalid,0009,Ops,,\n' +
    'Ivan,Test,ivan@example.invalid,0007,Ops,,\n' +
    'Lea,Test,lea@example.invalid,0011,Ops,Unknown role,\n'
  )};
  await page.locator("[data-worker-import]").setInputFiles(file);
  const modal = page.locator(".batch-dialog");
  await modal.locator("[data-commit-import]").waitFor();
  assert.equal(await modal.locator(".batch-bad").count(),4);
  const rejected = page.waitForEvent("download");
  await modal.locator("[data-rejected] button").click();
  const rejectedText = require("node:fs").readFileSync(await (await rejected).path(),"utf8");
  assert.match(rejectedText,/Mia/);
  assert.doesNotMatch(rejectedText,/Ana"/);
  await capture("import");
  const list = async () => (await get("admin","/api/campaigns")).json();
  const imported = data => data.workers.find(w=>w.employeeNumber==="0007");
  assert(!imported(await list()));
  await modal.locator("[data-commit-import]").click();
  await modal.locator("[data-invite-import]").waitFor();
  const worker = imported(await list());
  assert.equal(worker.department,"QA, West");
  assert.equal(worker.jobRole,"Warehouse");
  assert(!worker.hasAccount);
  await modal.locator("[data-invite-import]").click();
  await modal.locator("[data-codes] p").waitFor();
  assert.match(await modal.locator("[data-codes]").innerText(),/login.html/);
  assert.equal((await list()).workers.filter(w=>w.employeeNumber==="0007").length,1);
  assert.equal(imported(await list()).hasAccount,false);
  await modal.locator("[data-close]").click();
  await page.locator('a[href="platform-campaigns.html"]').click();
  const courses = await (await get("admin","/api/courses")).json();
  const course = courses.find(c=>c.code==="fire-protection");
  const draft = {name:"Team A",workerIds:[id],courseIds:[passed.courseId],dueAt:new Date(Date.now()+86400000),notify:false};
  const preview = "/api/campaigns/preview";
  assert.equal((await post("peer",preview,draft)).status(),403);
  assert.equal((await post("other",preview,draft)).status(),400);
  assert.equal((await post("admin",preview,{...draft,courseIds:[courses.find(c=>!c.isAvailable).id]})).status(),400);
  const plan = await (await post("admin",preview,draft)).json();
  assert.equal(plan.costCents,0);
  assert.equal(plan.items[0].kind,"Covered");
  await page.locator("[data-new-campaign]").click();
  await modal.locator("[name=title]").fill("Team A");
  await modal.locator("[name=location]").selectOption("Belgrade");
  await modal.locator("[data-all]").check();
  await modal.locator('[name=course][value="'+course.id+'"]').check();
  assert(await modal.locator("[name=notify]").isDisabled());
  await capture("campaign");
  await modal.locator('[type=submit]').click();
  await modal.locator("[data-launch]").waitFor();
  assert.equal(await modal.locator("tbody tr").count(),1);
  assert.equal((await list()).items.length,0);
  await capture("review");
  const sending = page.waitForRequest(req=>req.url().endsWith("/api/campaigns") && req.method()==="POST");
  await modal.locator("[data-launch]").click();
  const payload = (await sending).postDataJSON();
  await modal.locator("[data-export]").waitFor();
  assert.equal((await post("admin","/api/campaigns",payload)).status(),409);
  assert.equal((await list()).items[0].costCents,2999);
  assert.equal((await (await get("other","/api/campaigns")).json()).items.length,0);
  const csv = page.waitForEvent("download");
  await modal.locator("[data-export]").click();
  assert.match((await csv).suggestedFilename(),/csv$/);
  await modal.locator("[data-close]").click();
  await page.setViewportSize({width:375,height:812});
  const lang = page.locator("[data-language-select]");
  for (const code of await lang.locator("option").evaluateAll(opts=>opts.map(o=>o.value))) {
    await lang.selectOption(code);
    await page.locator("[data-detail]").waitFor();
    await page.locator("[data-new-campaign]").click();
    assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1 &&
        document.querySelector("dialog").scrollWidth<=document.querySelector("dialog").clientWidth+1),code);
    assert.doesNotMatch(await modal.innerText(),/undefined/);
    if (code==="en") await capture("campaign-mobile");
    await modal.locator("[data-close]").click();
  }
  console.log("PASS: employee import preview, invitations, campaign costs, access, replay, export, ten languages.");
};
