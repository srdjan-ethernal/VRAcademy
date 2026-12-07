// Run against a served portal PPE build; set PPE_PLAYWRIGHT / PPE_CHROME for a bundled browser.
const { chromium, devices } = require(process.env.PPE_PLAYWRIGHT || "playwright");
const assert = require("node:assert/strict");
const path = require("node:path");
const fs = require("node:fs");
const base = new URL(process.argv[2]);
const out = path.resolve(__dirname, "../Builds/Checks/Rooms");
const rooms = ["Foundry", "Precision", "Fieldworks"];
fs.mkdirSync(out, {recursive: true});

async function run(browser, index) {
  const mobile = index === 1;
  const page = await browser.newPage(mobile ? devices["Pixel 7"] : {viewport: {width: 1200, height: 800}});
  const picks = [], errors = [];
  const rawBuild = process.env.PPE_RAW_BUILD;
  const rawResponses = new Set();
  if (rawBuild && index > 0) {
    // Reproduce a plain static host: Brotli bytes, no Content-Encoding or WASM MIME.
    await page.route("**/Build/*.br", route => {
      const name=path.posix.basename(new URL(route.request().url()).pathname);
      assert.match(name,/^[a-f0-9]{32}\.(framework\.js|data|wasm)\.br$/);
      rawResponses.add(name);
      return route.fulfill({path:path.join(rawBuild,name),contentType:"application/octet-stream"});
    });
  }
  page.on("console", m => {
    const match = m.text().match(/PPE room: (Foundry|Precision|Fieldworks)/);
    if (match) picks.push(match[1]);
    if (/Exception:|RuntimeError:|Missing PPE model/.test(m.text())) errors.push(m.text());
  });
  page.on("pageerror", e => errors.push(e.message));
  const url = new URL(base);
  if (index) url.searchParams.set("Room", rooms[(index + 1) % 3]);
  url.searchParams.set("Language", mobile ? "sr" : "en");
  url.searchParams.set("ExamId", "room-test");
  await page.goto(url.href, {waitUntil: "domcontentloaded"});
  await page.waitForFunction(() => window.vrAcademyUnityReady, null, {timeout: 120000});
  await page.waitForTimeout(1400);
  assert.ok(rooms.includes(picks[0]), "room selected on load: " + JSON.stringify({picks,errors}));
  if (index) assert.equal(picks[0], rooms[(index+1)%3]);
  const canvas = page.locator("canvas");
  const {w,h} = await canvas.evaluate(c => ({w:c.width,h:c.height}));
  const rect = await canvas.boundingBox();
  assert.ok(rect.width <= (await page.evaluate(()=>innerWidth)) + 1);
  const inset = w < 560 ? 14 : 24, compact = w < 630 && h > 510;
  const touch = mobile ? await page.context().newCDPSession(page) : null;
  const tap = async (x,y) => {
    const pos = [rect.x+x*rect.width/w,rect.y+y*rect.height/h];
    if (mobile) {
      await touch.send("Input.dispatchTouchEvent",{type:"touchStart",touchPoints:[{x:pos[0],y:pos[1]}]});
      await page.waitForTimeout(255);
      await touch.send("Input.dispatchTouchEvent",{type:"touchEnd",touchPoints:[]});
    }
    else {
      await page.mouse.move(...pos);
      await page.mouse.down();
      await page.waitForTimeout(100);
      await page.mouse.up();
    }
    await page.waitForTimeout(280);
  };
  const shot = async label => {
    const png = await canvas.screenshot({path:path.join(out,rooms[index]+"-"+label+".png")});
    const colors = await page.evaluate(async encoded => {
      const image = new Image(); image.src = "data:image/png;base64,"+encoded; await image.decode();
      const c = document.createElement("canvas"); c.width=48; c.height=32;
      const ctx = c.getContext("2d");ctx.drawImage(image,0,0,48,32);
      const p=ctx.getImageData(0,0,48,32).data, unique=new Set();
      for(let i=0;i<p.length;i+=4) unique.add((p[i]>>4)*256+(p[i+1]>>4)*16+(p[i+2]>>4));
      return unique.size;
    }, png.toString("base64"));
    assert.ok(colors>12, "nonblank canvas: "+colors);
    if (label === "result") {
      const passedRows = await page.evaluate(async ({encoded,w,h,inset}) => {
        const image = new Image(); image.src="data:image/png;base64,"+encoded; await image.decode();
        const c=document.createElement("canvas"); c.width=w; c.height=h;
        const ctx=c.getContext("2d");ctx.drawImage(image,0,0,w,h);
        return [0,1,2,3,4].map(i=>{
          const [r,g,b]=ctx.getImageData(inset+4,209+i*36,1,1).data;
          return g>r+40 && b>r+30 && Math.abs(g-b)<45;
        });
      },{encoded:png.toString("base64"),w,h,inset});
      assert.ok(passedRows.every(Boolean),"five correct station markers on the score sheet: "+passedRows);
    }
  };
  const menu = page.getByRole("combobox",{name: mobile ? "Prostor za obuku" : "Training environment"});
  assert.equal(await menu.inputValue(),picks[0]);
  assert.equal(await menu.locator("option").count(),3);
  await menu.selectOption(rooms[index]);
  await page.waitForTimeout(1250);
  assert.equal(picks.at(-1),rooms[index],"manual change");
  assert.equal(await page.evaluate(()=>window.vrAcademyTrainingContext.examId),"room-test");
  const pickCount = picks.length;
  await shot("dispatch");
  const answers=[[1],[0,2],[1],[0],[1]];
  for(const [step, answer] of answers.entries()) {
    if(step===1) await shot("issue");
    if(step===2){
      await tap(inset+60,h-37);await page.waitForTimeout(950);
      await shot("lens");await tap(inset+60,h-37);
    }
    const span=(w-inset*2-16)/3;
    for(const i of answer) await tap(compact?w/2:inset+i*(span+8)+span/2,compact?h-193+i*49:h-88);
    await tap(w-inset-82,h-37);
    if(step===0) assert.ok(await menu.isHidden(),"room locked after submission");
    await tap(w-inset-82,h-31);
    await page.waitForTimeout(800);
  }
  await shot("result");
  assert.equal(picks.length,pickCount,"room unchanged across five stations");
  if (rawBuild && index > 0) assert.equal(rawResponses.size,3,"all three raw Brotli payloads played");
  await tap(inset+82,477);
  await menu.waitFor({state:"visible"});
  assert.deepEqual(errors,[]);
  await page.close();
  console.log(rooms[index]+": load, room selector, five stations, inspection and result captured.");
}

(async()=>{
 const browser=await chromium.launch({executablePath:process.env.PPE_CHROME,headless:true,
   args:["--ignore-gpu-blocklist","--no-proxy-server","--mute-audio","--disable-background-networking"]});
 try { for(let i=0;i<rooms.length;i++) await run(browser,i); } finally { await browser.close(); }
})().catch(e=>{console.error(e);process.exitCode=1;});
