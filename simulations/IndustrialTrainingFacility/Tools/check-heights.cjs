// Run against the served, compiled WebGL player. No simulated Unity state or mocked responses.
const assert=require("node:assert/strict");
const fs=require("node:fs");
const path=require("node:path");
const vm=require("node:vm");
const {chromium}=require("playwright");
const root=path.join(__dirname,"..");
const dictionary=vm.runInNewContext(fs.readFileSync(path.join(root,"Unity/Assets/WebGLTemplates/Heights/content.js"),"utf8")+";heightsContent");
const url=process.argv[2]||"http://127.0.0.1:8096/";
const pictures=path.join(root,"Preview");
async function main(){
 const browser=await chromium.launch({headless:true,executablePath:process.env.BROWSER_PATH||undefined,args:["--enable-unsafe-swiftshader","--use-angle=swiftshader"]});
 const page=await browser.newPage({viewport:{width:1366,height:840},locale:"en-US"});
 const errors=[],writes=[];
 page.on("pageerror",e=>errors.push(e.message));
 page.on("console",m=>{if(m.type()==="error")errors.push(m.text());});
 page.on("request",r=>{if(r.method()!=="GET"&&r.method()!=="HEAD") writes.push(r.url());});
 page.setDefaultTimeout(20000);
 const phase=async name=>page.locator('body[data-phase="'+name+'"]').waitFor();
 async function settle(){await page.waitForTimeout(950);}
 try{
  await page.goto(url+"?Language=en");
  await page.getByRole("button",{name:"Begin inspection"}).waitFor();
  await page.waitForFunction(()=>window.heightsPlayer&&!document.querySelector("#panel .primary").disabled,null,{timeout:120000});
  await settle();
  await page.screenshot({path:path.join(pictures,"Heights-browser.png")});
  const canvas=page.locator("#scene");
  assert((await canvas.boundingBox()).width>700);
  const original=await canvas.screenshot();
  await page.locator("#right").click();await settle();
  assert(!original.equals(await canvas.screenshot()),"Rendered camera moved");
  await page.getByRole("button",{name:"Begin inspection"}).click();
  for(let i=0;i<6;i++){
    const s=dictionary.en.stations[i];
    await phase("Locate");
    await page.locator("#pin:not([hidden])").waitFor();
    await page.locator("#pin").click();
    await phase("Decide");
    if(i===2){
      await page.getByRole("button",{name:s[4][1],exact:true}).click();
      await page.getByText(s[5][0],{exact:true}).waitFor();
      await page.locator("#lang").selectOption("sr");
      await page.getByText(dictionary.sr.stations[i][5][0],{exact:true}).waitFor();
      await page.locator("#lang").selectOption("en");
    }
    await page.getByRole("button",{name:s[4][0],exact:true}).click();
    if(i===0||i===4){
      await phase("Record");await page.locator("#tag-label:not([hidden])").waitFor();
      if(i===0){await page.getByLabel("Asset ID",{exact:true}).fill("NW-0000");await page.getByRole("button",{name:"Record ID"}).click();
        await page.getByText("That ID does not match",{exact:false}).waitFor();}
      await page.getByLabel("Asset ID",{exact:true}).fill(await page.locator("#tag-label").textContent());await page.getByRole("button",{name:"Record ID"}).click();
    }
    await phase("Debrief");
    await page.getByText(s[6],{exact:true}).waitFor();
    if(i===3){await settle();await page.screenshot({path:path.join(pictures,"Heights-gate.png")});}
    await page.getByRole("button",{name:i===5?"Start final assessment":"Next station",exact:true}).click();
  }
  async function sit(correct){
    const ids=[];
    for(let i=0;i<5;i++){
      await phase("Assessment");
      await page.locator(".eyebrow").filter({hasText:"Question "+(i+1)+" of 5"}).waitFor();
      const title=await page.locator("legend").innerText(),id=dictionary.en.exam.findIndex(q=>q[0]===title);
      assert(id>=0);ids.push(id);
      const submit=page.getByRole("button",{name:"Submit answer"});assert(await submit.isDisabled());
      await page.getByLabel(dictionary.en.exam[id][1][i<correct?0:1],{exact:true}).check();
      await submit.click();
    }
    await phase("Result");
    assert.equal(await page.locator(".result strong").innerText(),correct*20+"%");
    assert.equal(await page.locator("h1").innerText(),correct>=4?"Assessment passed":"Assessment not passed");
    await page.getByText("Review your answers").click();
    assert.equal(await page.locator(".review-item").count(),5);
    assert.equal(new Set(ids.map(id=>Math.floor(id/2))).size,5);
    return ids;
  }
  const first=await sit(3);
  await page.getByRole("button",{name:"Retake assessment"}).click();
  const second=await sit(4);
  assert(first.some(id=>!second.includes(id)),"New paper");
  await page.getByRole("button",{name:"Repeat full inspection"}).click();await phase("Locate");
  await page.setViewportSize({width:390,height:844});await page.locator("#lang").selectOption("sr");
  await page.locator("#pin:not([hidden])").waitFor();await settle();
  assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1));
  await page.screenshot({path:path.join(pictures,"Heights-mobile.png")});
  await page.locator("#pin").click();await phase("Decide");
  await page.getByRole("button",{name:dictionary.sr.stations[0][4][0],exact:true}).click();await phase("Record");
  await page.locator("#tag-label:not([hidden])").waitFor();
  await page.getByLabel("Oznaka opreme",{exact:true}).fill(await page.locator("#tag-label").textContent());
  await page.getByRole("button",{name:"Zabeleži oznaku"}).click();await phase("Debrief");
  assert.deepEqual(writes,[]);assert.deepEqual(errors,[]);
  console.log("Verified actual WebGL: six tasks; remedial feedback; fail 3/5; pass 4/5; randomized retake; English/Serbian; mobile; no writes.");
 }catch(e){console.error("Page:",await page.locator("body").innerText().catch(()=>"unavailable"),errors);throw e;}
 finally{await browser.close();}
}
main().catch(e=>{console.error(e);process.exitCode=1;});
