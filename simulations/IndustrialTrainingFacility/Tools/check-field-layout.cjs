const assert=require("node:assert/strict");
const path=require("node:path");
const {chromium}=require("playwright");
const url=process.argv[2]||"http://127.0.0.1:8097/";
async function main(){
 const browser=await chromium.launch({executablePath:process.env.BROWSER_PATH||undefined,args:["--enable-unsafe-swiftshader","--use-angle=swiftshader"]});
 try{
  for(const code of ["forklift-safety","confined-space-entry","gas-leak-response"]){
   const page=await browser.newPage({viewport:{width:1280,height:800}});
   try{
    await page.goto(url+"?Scenario="+code+"&Language=sr");
    await page.getByRole("button",{name:"Započni pregled"}).click({timeout:120000});
    await page.locator("#pin:visible").waitFor();
    const folder=path.resolve(__dirname,"../Preview");
    await page.screenshot({path:path.join(folder,code+"-desktop.png")});
    await page.setViewportSize({width:390,height:844});
    await page.locator("#right").click();
    await page.locator("#pin:visible").click();
    await page.waitForFunction(()=>document.body.dataset.phase==="Decide");
    assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1));
    await page.locator(".option").first().scrollIntoViewIfNeeded();
    await page.screenshot({path:path.join(folder,code+"-mobile.png"),fullPage:true});
    assert.equal(await page.locator(".option:visible").count(),3);
    console.log("Verified desktop and mobile: "+code);
   }finally{await page.close();}
  }
 }finally{await browser.close();}
}
main().catch(e=>{console.error(e);process.exitCode=1;});
