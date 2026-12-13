// Driven by CourseAvailabilityChecks --browser against an isolated, loopback-only API.
const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");
const { chromium } = require("playwright");
const heights = vm.runInNewContext(fs.readFileSync("unity/working-at-heights/content.js", "utf8") + "; heightsContent.en");
const courses = vm.runInNewContext(fs.readFileSync("unity/field-training/field-lessons.js","utf8")+"; fieldCourses");
const origin = process.argv[2];
async function main() {
  const browser = await chromium.launch({ executablePath: process.env.BROWSER_PATH || undefined,
    args: ["--enable-unsafe-swiftshader", "--use-angle=swiftshader"] });
  try {
    const page = await browser.newPage({ locale: "en-US", viewport:{width:1366,height:850} });
    const errors = [];
    page.on("pageerror", error => errors.push(error.message));
    await page.route("**/*", r => new URL(r.request().url()).origin === origin ? r.continue() : r.abort());
    const login = await page.request.post(origin + "/api/auth/login", {
      data: { email:"heights@example.invalid", password:process.env.HEIGHTS_FIXTURE_PASSWORD } });
    assert(login.ok());
    const auth = await login.json();
    assert.equal((await page.request.get(origin + "/api/enrollments/topic-results")).status(), 401);
    assert.equal((await page.request.get(origin + "/api/enrollments/topic-results", {
      headers: {Authorization:"Bearer " + auth.accessToken}
    })).status(), 403);
    await page.addInitScript(({origin,auth}) => {
      if(location.origin !== origin) return;
      localStorage.setItem("safetySimApiBaseUrl", origin);
      localStorage.setItem("siteLanguage", "en");
      localStorage.setItem("safetySimAuth", JSON.stringify(auth));
    }, {origin,auth});
    for(const [code,bank,title] of [["working-at-heights",heights,"Working at Heights"],...Object.entries(courses).map(([code,c])=>[code,c.en,c.en.title])]){
    for (const correct of [3,4]) {
      await page.goto(origin + "/worker.html");
      await page.locator(".is-worker-course").filter({has:page.getByRole("heading",{name:title,exact:true})}).locator("[data-worker-start-enrollment]").click();
      const frame = page.frameLocator("[data-training-unity-frame]");
      const begin=frame.getByRole("button",{name:"Begin inspection"});
      await begin.click({timeout:120000});
      if(courses[code] && correct===3){
        await frame.locator("#pin:not([hidden])").waitFor();
        await frame.locator("#lang").selectOption("sr");
        await frame.getByRole("heading",{name:courses[code].sr.stations[0][1]}).waitFor();
        await frame.locator("#lang").selectOption("en");
        const canvas=frame.locator("canvas"),first=await canvas.screenshot();
        await frame.locator("#right").click();await page.waitForTimeout(600);
        const second=await canvas.screenshot();
        assert(!first.equals(second),"Camera moves: "+code);
        const colours=await page.evaluate(async data=>{
          const img=new Image();img.src="data:image/png;base64,"+data;await img.decode();
          const c=document.createElement("canvas");c.width=80;c.height=60;
          const ctx=c.getContext("2d");ctx.drawImage(img,0,0,80,60);
          return new Set(new Uint32Array(ctx.getImageData(0,0,80,60).data.buffer)).size;
        },second.toString("base64"));assert(colours>100,"Nonblank scene: "+code);
      }
      for (let i=0; i<bank.stations.length; i++) {
        await frame.locator("#panel button").filter({hasText:"Inspect"}).click();
        await frame.getByRole("button",{name:bank.stations[i][4][0],exact:true}).click();
        if (i===0 || i===4) {
          await frame.locator("#tag-label:not([hidden])").waitFor();
          await frame.getByLabel("Asset ID",{exact:true}).fill(await frame.locator("#tag-label").innerText());
          await frame.getByRole("button",{name:"Record ID"}).click();
        }
        await frame.getByRole("button",{name:i===5?"Start final assessment":"Next station",exact:true}).click();
      }
      for(let i=0;i<5;i++){
        await frame.locator(".eyebrow").filter({hasText:"Question "+(i+1)+" of 5"}).waitFor();
        const title = await frame.locator("legend").innerText();
        const answer = bank.exam.find(q => q[0] === title)[1][i<correct?0:1];
        await frame.getByLabel(answer,{exact:true}).check();
        if(correct===4 && i===4) {
          await page.route(code==="working-at-heights"?"**/heights-test":"**/field-test/"+code, async route => {
            const saved=await route.fetch(); assert(saved.ok());
            await route.abort("failed");
          }, {times:1});
        }
        await frame.getByRole("button",{name:"Submit answer"}).click();
      }
      if(correct===4) await frame.getByRole("button",{name:"Retry saving"}).click();
      await frame.getByText("Your result is recorded in My Portal.").waitFor();
      assert.equal(await frame.locator(".result strong").innerText(), correct*20+"%");
      assert.equal(await frame.getByRole("link",{name:"Open certificate"}).count(),correct===4?1:0);
      await frame.getByRole("link",{name:"View recorded result"}).click();
      await page.locator("[data-check-content]:not([hidden])").waitFor();
      assert.equal(await page.locator("[data-check-score]").innerText(),correct*20+"%");
      const cert = page.locator("[data-check-certificate]");
      assert.equal(await cert.isVisible(),correct===4);
      if(correct===4){
        await page.goto(new URL(await cert.getAttribute("href"),origin).href);
        assert.equal(await page.locator("[data-certificate-preview-name]").textContent(),"Test Worker");
        assert.equal(await page.locator("[data-certificate-preview-course]").textContent(),title);
      }
      await page.goto(origin + "/worker.html");
      const practice = page.locator(`[data-practice][data-course-code="${code}"]`);
      await practice.click();
      const dialog = page.locator(".practice-dialog");
      const action = dialog.locator("form button");
      for (let q = 0; q < 5 - correct; q++) {
        if (correct === 3 && q === 0) {
          await dialog.locator("select").selectOption("sr");
          assert.equal(await dialog.locator("fieldset").getAttribute("lang"), "sr");
          await dialog.locator("select").selectOption("en");
          await dialog.locator('input[value="1"]').check();
          await action.click();
          await dialog.locator(".practice-feedback.wrong span").waitFor();
          await action.click();
        }
        const prompt = await dialog.locator("legend").innerText();
        const item = bank.exam.find(item => item[0] === prompt);
        assert(item, prompt);
        await dialog.getByLabel(item[1][0], {exact:true}).check();
        await action.click();
        await dialog.locator(".practice-feedback.correct span").waitFor();
        await action.click();
      }
      await dialog.getByText("Practice completed",{exact:true}).waitFor();
      await action.click();
      await page.reload();
      assert.equal(await practice.innerText(),"Practice again");
    }
    await page.goto(origin + "/worker.html");
    await page.locator(`[data-attempt-history][data-course-code="${code}"]`).click();
    const reviews = page.locator(".attempt-topics");
    await reviews.nth(1).waitFor();
    assert.equal(await reviews.count(), 2);
    assert.match(await reviews.first().innerText(), /^Review: .+/);
    console.log("Verified WebGL, fail, pass, certificate, retry and topic feedback: "+code);
    }
    assert.deepEqual(errors,[]);
    console.log("Passed: portal launch, real WebGL, 60% failed, retake 80% passed, lost response retried, named certificate.");
  } finally { await browser.close(); }
}
main().catch(error=>{console.error(error);process.exitCode=1;});
