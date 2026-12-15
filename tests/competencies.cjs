const assert = require("node:assert/strict");
const path = require("node:path");

module.exports = async ({page,origin,id,accounts,switchTo,passed,post}) => {
  const url = origin+"/platform-competencies.html";
  const report = who => page.request.get(origin+"/api/competencies", {
    headers:{Authorization:"Bearer "+accounts[who].accessToken}
  });
  const capture = async name => {
    if (process.env.SKILLS_PREVIEW) await page.screenshot({path:path.join(process.env.SKILLS_PREVIEW,name+".png"),fullPage:true});
  };
  const status = page.locator("[data-skills-message]");
  page.on("pageerror",err=>console.error(err.message));
  assert.equal((await report("heights")).status(),403);
  assert.equal((await post("heights","/api/job-roles",{})).status(),403);
  const before = await (await report("admin")).json();
  const catalog = await (await page.request.get(origin+"/api/courses")).json();
  const fire = catalog.find(c=>c.code==="fire-protection");
  const aid = catalog.find(c=>c.code==="first-aid");
  const unavailable = catalog.find(c=>!c.isAvailable);
  assert.equal((await post("admin","/api/job-roles",{name:"blocked",requirements:[{courseId:unavailable.id,days:1}]})).status(),400);
  assert(before.workers.some(w=>w.id===id));
  await switchTo("admin",url);
  const dialog = page.locator(".skills-dialog");
  const submit = () => dialog.locator("[type=submit]").click();
  const wait = async selector => {
    try { await page.locator(selector).first().waitFor(); }
    catch(err) { console.log(page.url(),await status.allTextContents(),await dialog.locator("[role=alert]").allTextContents()); throw err; }
  };
  await wait("[data-new]");
  await page.locator("[data-new]").click();
  await dialog.locator("[name=roleName]").fill("Warehouse");
  for(const course of [passed.courseId,fire.id,aid.id]) await dialog.locator('[value="'+course+'"]').check();
  await dialog.locator('[name="check-'+passed.courseId+'"]').check();
  await submit();
  await wait("[data-place]");
  assert.equal((await (await report("other")).json()).roles.length,0);
  await page.locator("[data-place]").click();
  await dialog.locator("[name=site]").fill("Novi Sad");
  await dialog.locator('[value="'+id+'"][name=person]').check();
  await submit();
  await wait("[data-review]");
  const after = await (await report("admin")).json();
  const row = after.workers.find(w=>w.id===id);
  assert.equal(row.cells.filter(c=>c.canAssign).length,2);
  assert(row.cells.some(c=>c.practical==="Passed" && c.ready));
  assert.equal(await page.locator(".skills-table tbody tr").count(),1);
  await capture("desktop");
  await page.emulateMedia({media:"print"});
  assert.equal(await page.locator(".platform-subnav").isVisible(),false);
  assert.equal(await page.locator("[data-review]").isVisible(),false);
  assert.equal(await page.locator(".skills-table tbody tr:visible").count(),1);
  const pdf = await page.pdf({preferCSSPageSize:true});
  assert.equal(pdf.subarray(0,4).toString(),"%PDF");
  await page.emulateMedia({media:"screen"});
  await page.locator("[data-filter=query]").fill("not-in-test-data");
  assert.equal(await page.locator(".skills-table tbody tr").count(),0);
  await page.locator("[data-filter=query]").fill("");
  const download = page.waitForEvent("download");
  await page.locator("[data-excel]").click();
  const bytes = require("node:fs").readFileSync(await (await download).path());
  assert.equal(bytes.subarray(0,2).toString(),"PK");
  const body = {currency:after.currency,totalCents:1,items:[{workerId:id,courseId:fire.id,dueAt:new Date(Date.now()+86400000)}]};
  assert.equal((await post("admin","/api/competencies/assign",body)).status(),409);
  await page.locator("[data-review]").click();
  assert.equal(await dialog.locator("[name=select]").count(),2);
  await dialog.locator("[name=select]").last().uncheck();
  const sending = page.waitForRequest(req=>req.url().endsWith("/competencies/assign"));
  await submit();
  const payload = (await sending).postDataJSON();
  assert.equal(payload.totalCents,2999);
  await wait("[data-review]:has-text('(1)')");
  assert.equal((await post("admin","/api/competencies/assign",payload)).status(),409);
  await page.locator("[data-tab=dashboard]").click();
  assert.equal(await page.locator(".skill-metrics dd").count(),7);
  await capture("dashboard");
  await page.setViewportSize({width:375,height:812});
  await page.locator(".skills-switch").selectOption("matrix");
  await capture("mobile");
  await page.locator("[data-toggle]").click();
  await page.locator("[data-filter=location]").selectOption("Novi Sad");
  await page.locator("[data-toggle]").click();
  const lang = page.locator("[data-language-select]");
  for(const code of await lang.locator("option").evaluateAll(opts=>opts.map(o=>o.value))) {
    await lang.selectOption(code);
    await wait("[data-review]");
    assert(await page.evaluate(()=>document.documentElement.scrollWidth <= innerWidth+1),code);
    assert.doesNotMatch(await page.locator("[data-skills]").innerText(),/undefined/);
  }
  await page.locator(".skills-switch").selectOption("roles");
  await page.locator("[data-edit]").click();
  assert.equal(await dialog.locator("[name=course]:checked").count(),3);
  await capture("edit-mobile");
  console.log("Competencies passed: roles, tenant isolation, practical assessment, assignment costs, duplicate prevention, workbook and ten languages.");
};
