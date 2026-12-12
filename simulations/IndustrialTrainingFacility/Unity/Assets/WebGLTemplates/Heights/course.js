"use strict";
const words = {
  en: {
    title:"Working at Heights", brief:"Field briefing", locate:"Field task", decide:"Decision", debrief:"Task complete", assessment:"Final assessment", result:"Attempt result",
    record:"Record asset ID", readTag:"Read the tag on the marked equipment and enter its full ID in the work order.", tag:"Asset ID", saveTag:"Record ID", mismatch:"That ID does not match the tag. Check the letters and digits.",
    intro:"Inspect two asset tags at North Works. Decide what stays at ground level, protect the work area and respond when the job changes.",
    facts:["Field tasks","Test questions","Pass mark"], begin:"Begin inspection", inspect:"Inspect", find:"Observation point", observed:"Inspection finding",
    proceed:"Next station", test:"Start final assessment", done:"Recorded", sequence:"Inspection route", q:"Question", of:"of", choose:"Choose one answer",
    submit:"Submit answer", feedback:"Reconsider this action", pass:"Assessment passed", fail:"Assessment not passed", score:"Correct answers",
    retry:"Retake assessment", restart:"Repeat full inspection", review:"Review your answers", your:"Your answer", correct:"Correct action",
    footer:"Practice session · No certificate issued", safety:"This exercise does not replace site-specific training or practical authorization.",
    start:"Starting point", loading:"Loading the North Works mezzanine…", loadFail:"The 3D scene could not start. Check WebGL support and reload the page.", reload:"Reload", lang:"Language",
    left:"Rotate left",right:"Rotate right",zoom:"Change zoom", attempt:"Attempt", scene:"Mezzanine M-01", examIntro:"Five questions from the assessment bank. Four correct answers are needed to pass.",
    practical:"Practical inspection", adjust:"Practice corrections", source:"Safety reference: HSE", notice:"This preview does not send results to your company."
  },
  sr: {
    title:"Rad na visini", brief:"Radni nalog", locate:"Praktični zadatak", decide:"Odluka", debrief:"Zadatak završen", assessment:"Završni test", result:"Rezultat pokušaja",
    record:"Evidentiraj oznaku", readTag:"Očitaj oznaku na obeleženoj opremi i upiši ceo broj u radni nalog.", tag:"Oznaka opreme", saveTag:"Zabeleži oznaku", mismatch:"Uneta oznaka ne odgovara pločici. Proveri slova i cifre.",
    intro:"Proveri dve oznake opreme u hali North Works. Odluči šta možeš da uradiš sa poda, obezbedi zonu i reaguj kada se uslovi promene.",
    facts:["Zadataka","Pitanja na testu","Prag prolaza"],begin:"Započni pregled",inspect:"Pregledaj", find:"Mesto pregleda",observed:"Nalaz pregleda",
    proceed:"Sledeća stanica",test:"Pokreni završni test",done:"Zabeleženo",sequence:"Tok pregleda",q:"Pitanje",of:"od",choose:"Izaberi jedan odgovor",
    submit:"Potvrdi odgovor",feedback:"Razmotri odluku ponovo",pass:"Test je položen",fail:"Test nije položen",score:"Tačni odgovori",
    retry:"Ponovi test",restart:"Ponovi celu obuku",review:"Pregled odgovora",your:"Tvoj odgovor",correct:"Ispravan postupak",
    footer:"Probna obuka · Bez izdavanja sertifikata",safety:"Ova vežba ne zamenjuje obuku na radnom mestu ni praktično ovlašćenje.",
    start:"Početna pozicija",loading:"Učitavanje platforme North Works…",loadFail:"3D scena nije pokrenuta. Proveri da li je WebGL dostupan i ponovo učitaj stranicu.",reload:"Učitaj ponovo",lang:"Jezik",
    left:"Rotiraj ulevo",right:"Rotiraj udesno",zoom:"Promeni uvećanje",attempt:"Pokušaj",scene:"Platforma M-01",examIntro:"Pet pitanja iz baze. Za prolaz su potrebna četiri tačna odgovora.",
    practical:"Praktični deo",adjust:"Korekcije tokom vežbe",source:"Smernice za bezbednost: HSE",notice:"Rezultat ove probne verzije ne šalje se tvojoj kompaniji."
  }
};
const $=id=>document.getElementById(id);
selectFieldLesson();
if(window.fieldLesson){
  for(const l of ["en","sr"]){
    const {title,scene,intro}=fieldLesson[l];
    Object.assign(words[l],{title,scene,intro,
      loading:l==="sr"?"Učitavanje zone: "+scene:"Loading zone: "+scene,
      source:l==="sr"?"Izvor za bezbednost":"Safety reference",
      readTag:l==="sr"?"Očitaj oznaku iz simuliranog zapisa na ekranu. Nije potrebno prilaziti opasnoj zoni.":"Read the ID from the simulated record on screen. Do not approach a hazard to obtain it."});
  }
}
const assigned=parent!==window && new URLSearchParams(location.search).has("EnrollmentId");
const officialCopy={
  en:{foot:"Assigned training · Official assessment",saving:"Saving your test result…",error:"Your result could not be confirmed. Keep this page open and try again.",retry:"Retry saving",saved:"Your result is recorded in My Portal.",cert:"Open certificate",check:"View recorded result"},
  sr:{foot:"Dodeljena obuka · Zvanični test",saving:"Čuvanje rezultata testa…",error:"Upis rezultata nije potvrđen. Ostavi ovu stranicu otvorenu i pokušaj ponovo.",retry:"Pokušaj upis ponovo",saved:"Rezultat je evidentiran na tvom portalu.",cert:"Otvori sertifikat",check:"Pogledaj upisani rezultat"}
};
const startedAt=Date.now();
let submissionState="idle",receipt=null;
async function submitTest(){
  if (!assigned || view?.phase!=="Result" || !["idle","error"].includes(submissionState)) return;
  submissionState="sending";render();
  try{
    const answers=view.paper.map((question,i)=>({question,choice:view.given[i]}));
    receipt=await parent.submitHeightsAssessment(window,answers,Math.min(1440,Math.max(1,Math.ceil((Date.now()-startedAt)/60000))));
    submissionState="saved";
  }catch{ submissionState="error"; }
  render();
}
let saved;try{saved=localStorage.getItem("siteLanguage");}catch{}
let lang=(new URLSearchParams(location.search).get("Language")||saved||navigator.language).toLowerCase().startsWith("sr")?"sr":"en";
let view=null, chosen=-1, failure=false;
const txt=()=>words[lang], bank=()=>(window.fieldLesson||heightsContent)[lang];
const node=(tag,cls,text)=>{const el=document.createElement(tag); if(cls)el.className=cls;if(text!=null)el.textContent=text;return el;};
function command(s){if(window.heightsPlayer)window.heightsPlayer.SendMessage("HeightsTraining","Command",s);}
function btn(label,action,cls="primary"){const b=node("button",cls,label);b.type="button";b.addEventListener("click",action);return b;}
function action(label,cmd,cls){return btn(label,()=>command(cmd),cls);}
function originalOrder(v){return v.order||[];}
function localize(){
  const t=txt();document.documentElement.lang=lang==="sr"?"sr-Latn":"en";document.title=t.title+" | VR Academy";
  $("lang").value=lang;$("lang-label").textContent=t.lang;$("foot").textContent=assigned?officialCopy[lang].foot:t.footer;
  $("load-text").textContent=failure?t.loadFail:t.loading;$("reload").textContent=t.reload;
  for(const id of ["left","right","zoom"]){$(id).title=t[id];$(id).setAttribute("aria-label",t[id]);}
  $("scene").setAttribute("aria-label",t.scene+" · North Works");
  $("scene-title").textContent=t.scene;
  render();
}
function render(){
  const t=txt(),b=bank(),v=view||{phase:"Brief",step:0,order:[]};
  const phase=v.phase, step=b.stations[v.step], panel=$("panel");
  panel.replaceChildren();$("trail").replaceChildren();$("pin").hidden=true;$("tag-label").hidden=true;
  const captions={Brief:t.brief,Locate:t.locate,Decide:t.decide,Record:t.record,Debrief:t.debrief,Assessment:t.assessment,Result:t.result};
  $("phase").textContent=captions[phase];document.body.dataset.phase=phase;
  $("scene-title").textContent=["Locate","Decide","Debrief"].includes(phase)?step[0]:t.scene;
  const heading=s=>panel.append(node("h1",null,s)), para=s=>panel.append(node("p","lead",s));
  const small=s=>panel.append(node("p","eyebrow",s));
  if(phase==="Brief"){
    heading(t.title);para(t.intro);
    const stats=node("dl","facts");[6,5,"80%"].forEach((n,i)=>{const f=node("div");f.append(node("dt",null,t.facts[i]),node("dd",null,n));stats.append(f);});panel.append(stats);
    const go=action(t.begin,"begin");go.disabled=!view||!window.heightsPlayer;panel.append(go);
  }else if(["Locate","Decide","Debrief","Record"].includes(phase)){
    small(t.practical+"   /   "+String(v.step+1).padStart(2,"0")+" : 06");heading(step[1]);
    if(phase==="Locate"){
      para(step[2]);panel.append(action(t.inspect+" · "+step[0],"inspect"));
      $("pin-num").textContent=String(v.step+1).padStart(2,"0");$("pin-text").textContent=step[0];$("pin").setAttribute("aria-label",t.inspect+" · "+step[0]);
    }else if(phase==="Decide"){
      para(step[3]);
      if(v.incorrectChoice>0){const f=node("div","feedback warn");f.append(node("b",null,t.feedback),node("p",null,step[5][v.incorrectChoice-1]));panel.append(f);}
      const options=node("div","options");originalOrder(v).forEach((a,i)=>options.append(action(step[4][a],"answer:"+i,"option")));panel.append(options);
    }else if(phase==="Record"){
      para(t.readTag);$("tag-label").textContent=v.tag;
      const form=node("form","record-form"),label=node("label",null,t.tag),input=node("input"),go=node("button","primary",t.saveTag);
      label.htmlFor=input.id="asset-code";input.maxLength=12;input.autocomplete="off";input.spellcheck=false;input.required=true;input.setAttribute("aria-describedby","tag-label");
      go.type="submit";form.append(label,input,go);
      if(v.incorrectChoice===3)panel.append(node("p","feedback warn",t.mismatch));
      form.addEventListener("submit",e=>{e.preventDefault();if(input.value.trim())command("record:"+input.value.trim());});panel.append(form);
    }else{
      const f=node("div","feedback ok");f.append(node("b",null,t.done),node("p",null,step[6]));panel.append(f);
      panel.append(action(v.step===5?t.test:t.proceed,"next"));
    }
  }else if(phase==="Assessment"){
    const question=b.exam[v.question];
    small(t.q+" "+(v.number+1)+" "+t.of+" 5  /  "+t.attempt+" "+v.attempts);
    heading(t.assessment);
    const meter=node("progress","exam-progress");meter.max=5;meter.value=v.number;meter.setAttribute("aria-label",t.assessment);panel.append(meter);
    const form=node("form","exam-form"),set=node("fieldset");set.append(node("legend",null,question[0]));
    const submit=node("button","primary",t.submit);submit.type="submit";submit.disabled=chosen<0;
    originalOrder(v).forEach((a,i)=>{const label=node("label","radio");const input=node("input"); input.type="radio";input.name="answer";input.checked=chosen===i;
      input.addEventListener("change",()=>{chosen=i;submit.disabled=false;});label.append(input,node("span",null,question[1][a]));set.append(label);});
    form.append(set,submit);form.addEventListener("submit",e=>{e.preventDefault();if(chosen>=0){submit.disabled=true;command("answer:"+chosen);}});panel.append(form);
    $("trail").append(node("p","muted",t.examIntro));
  }else if(phase==="Result"){
    const official=officialCopy[lang];
    if(assigned && !receipt){
      heading(t.result);para(submissionState==="error"?official.error:official.saving);
      if(submissionState==="error")panel.append(btn(official.retry,submitTest));
      return;
    }
    const score=assigned?receipt.score:v.correct*20,passed=assigned?receipt.passed:v.correct>=4;
    small(t.attempt+" "+v.attempts);heading(passed?t.pass:t.fail);
    const f=node("div","result "+(passed?"ok":"warn"));f.append(node("strong",null,score+"%"),node("span",null,t.score+": "+(score/20)+" / 5"));panel.append(f);
    if(assigned){
      para(official.saved);
      for(const [url,label] of [[receipt.certificateUrl,official.cert],[receipt.checkUrl,official.check]]){
        if(url){const a=node("a","primary",label);a.href=url;a.target="_top";panel.append(a);}
      }
    }else{para(t.notice);panel.append(action(t.retry,"retry"),action(t.restart,"begin","secondary"));}
    const review=node("details","review");review.append(node("summary",null,t.review));
    v.paper.forEach((id,i)=>{const q=b.exam[id],a=v.given[i];const item=node("section","review-item");
      item.append(node("b",null,(i+1)+". "+q[0]),node("p",a===0?"positive":"negative",t.your+": "+q[1][a]));
      if(a!==0)item.append(node("p",null,t.correct+": "+q[1][0]));item.append(node("small",null,q[2]));review.append(item);});
    $("trail").append(review,node("p","muted",t.adjust+": "+v.misses));
  }
  if(["Brief","Locate","Decide","Record","Debrief"].includes(phase)){
    const route=node("ol","route");b.stations.forEach((s,i)=>{const li=node("li",i<v.step||i===v.step&&phase==="Debrief"?"complete":i===v.step&&phase!=="Brief"?"active":"");
      li.append(node("span","route-number",String(i+1).padStart(2,"0")),node("span",null,s[0]));route.append(li);});
    $("trail").append(node("h2","eyebrow",t.sequence),route);
  }
  if(phase==="Brief"||phase==="Result"){
    const a=node("a","source",t.source);a.href=window.fieldLesson?.source||"https://www.hse.gov.uk/work-at-height/step-by-step-guide.htm";a.target="_blank";a.rel="noopener noreferrer";
    $("trail").append(node("p","note",t.safety),a);
  }
  document.querySelectorAll(".camera-tools button").forEach(el=>el.disabled=!view);
}
window.heightsView=v=>{
  const old=view;view=v;chosen=-1;
  if(!failure)$("loading").hidden=true;
  render();
  if(assigned && v.phase==="Result" && submissionState==="idle") void submitTest();
  if(old && (old.phase!==v.phase||old.step!==v.step||old.number!==v.number)){
    const heading=$("panel").querySelector("h1");heading.tabIndex=-1;heading.focus({preventScroll:true});
  }
};
window.heightsPin=(x,y,visible)=>{
  const p=$("pin"),tag=$("tag-label");p.hidden=!visible||view?.phase!=="Locate";tag.hidden=!visible||view?.phase!=="Record";
  const target=p.hidden?tag:p;
  if(!target.hidden){target.style.left=(x*100)+"%";target.style.top=(y*100)+"%";}
};
window.heightsError=message=>{failure=true;console.error("Heights player:",message);$("loading").hidden=false;$("progress").hidden=true;$("load-text").textContent=txt().loadFail;$("reload").hidden=false;};
$("lang").addEventListener("change",e=>{lang=e.target.value;localize();});
$("pin").addEventListener("click",()=>command("inspect"));$("reload").addEventListener("click",()=>location.reload());
document.querySelectorAll("[data-command]").forEach(el=>el.addEventListener("click",()=>command(el.dataset.command)));
localize();
