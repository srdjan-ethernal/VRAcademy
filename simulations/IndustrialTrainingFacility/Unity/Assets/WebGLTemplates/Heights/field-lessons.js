"use strict";
const fieldCourses = {};
function addField(code,zone,ref,source,en,sr){
  function pack([title,scene,intro,stations,exam]){
    return {title,scene,intro,stations:stations.map(([label,task,finding,choice,note])=>
      [label,task,finding,finding,choice,[note,note],note]),exam};
  }
  fieldCourses[code]={zone,ref,source,en:pack(en),sr:pack(sr)};
}
addField("forklift-safety",1,"LOG / 02","https://www.hse.gov.uk/workplacetransport/lift-trucks/managing-lift-trucks.htm",
[
  "Forklift Safety",
  "Logistics bay",
  "Dispatch wants pallet P-17 moved before a delivery arrives. As shift lead, decide whether truck, load and route can be released. You will not drive the truck.",
  [
    ["Operator seat","Release the work order","The replacement driver is trained on a different truck.",["Hold the job until authorization for this truck is confirmed.","Accept their driving licence.","Approve one short trip."],"Experience elsewhere is not authorization for this truck."],
    ["Fork assembly","Inspect the truck record","The inspection note flags a damaged fork.",["Remove the truck from service and report the defect.","Release it for light duties.","Leave the note for the next shift."],"The truck remains unavailable until a competent person releases it."],
    ["Freight pallet","Assess the load separately","One carton has shifted beyond the pallet edge.",["Hold the load for safe repacking.","Rely on the remaining strap.","Mark the load as ready."],"A replacement truck does not make an unstable load safe."],
    ["Pedestrian crossing","Check the crossing","A visitor is inside the intended travel lane.",["Keep the movement on hold until the route is separated and clear.","Treat the horn as clearance.","Rely on the visitor seeing the truck."],"Physical separation protects people better than a warning alone."],
    ["Receiving rack","Confirm the destination","The destination bay has a damage notice.",["Block that bay and ask for an approved alternative.","Assume the notice has expired.","Accept the bay because it is empty."],"Available space is not evidence that a rack is fit for use."],
    ["Dispatch","Hand over the shift","Dispatch asks which items are still blocked.",["List the truck, load and bay holds and their owners.","Report only the delivery time.","Mark the move complete."],"A handover distinguishes unresolved defects from released equipment."]
  ],
  [
    ["Who may operate the replacement truck?",["A trained operator authorized for that type","Any licensed car driver","Any experienced warehouse worker"],"Check task-specific authorization."],
    ["The supervisor is late. Who can waive authorization?",["Do not release the job without authorization.","The customer","The delivery driver"],"Deadlines do not change release conditions."],
    ["A pre-use check reveals steering trouble. What next?",["Withdraw and report the truck.","Finish one delivery.","Use it on a quieter aisle."],"A safety-critical defect blocks use."],
    ["When may a truck on defect hold return?",["After repair and competent release","At the next shift change","When the label falls off"],"A missing label is not a release."],
    ["Load weight is unknown. What is the decision?",["Verify load and rated capacity before approval.","Estimate by carton size.","Approve because the pallet is standard."],"Appearance does not establish capacity."],
    ["A pallet is visibly broken. What follows?",["Hold for safe replacement or repacking.","Move it during a quiet period.","Pass it to another driver."],"Changing drivers does not correct a load defect."],
    ["A pedestrian barrier is missing. Which control comes first?",["Hold traffic and restore separation.","Rely on high-visibility jackets.","Put up a delivery schedule."],"Separate people and trucks."],
    ["The planned aisle is blocked. What should dispatch approve?",["Only an assessed, clear alternative route","The pedestrian walkway","Any aisle that looks wide enough"],"Routes need assessment before use."],
    ["Who should hear about an unresolved rack defect?",["The responsible supervisor and incoming shift","Only the customer","Nobody until the next audit"],"Handovers preserve the hold."],
    ["What does this simulation certify?",["Completion of this awareness assessment","A forklift driving licence","Fitness of every truck on site"],"Practical authorization is a separate process."]
  ]
],
[
  "Bezbednost pri radu sa viljuškarom",
  "Logistička zona",
  "Paletu P-17 treba premestiti pre isporuke. Kao vođa smene proveri vozilo, teret i trasu. U ovoj vežbi ne voziš viljuškar.",
  [
    ["Sedište vozača","Odobri radni nalog","Zamenski vozač je obučen za drugi tip viljuškara.",["Zadrži nalog dok se ne potvrdi ovlašćenje za ovaj tip.","Prihvati vozačku dozvolu.","Odobri jednu kratku vožnju."],"Iskustvo na drugom vozilu nije ovlašćenje za ovaj tip."],
    ["Viljuške","Proveri zapis o vozilu","U zapisu o pregledu navedeno je oštećenje viljuške.",["Isključi vozilo iz upotrebe i prijavi kvar.","Odobri ga za lake poslove.","Ostavi belešku sledećoj smeni."],"Vozilo ostaje van upotrebe dok nadležno stručno lice ne odobri rad."],
    ["Paleta tereta","Proceni teret zasebno","Jedna kutija je pomerena preko ivice palete.",["Zadrži teret dok se bezbedno ne prepakuje.","Osloni se na preostalu traku.","Označi teret kao spreman."],"Ispravna zamena vozila ne čini nestabilan teret bezbednim."],
    ["Pešački prelaz","Proveri prelaz","Posetilac je u planiranoj voznoj traci.",["Zadrži kretanje dok put ne bude odvojen i slobodan.","Smatraj sirenu dozvolom za prolaz.","Osloni se na to da će posetilac videti vozilo."],"Odvajanje ljudi od vozila štiti bolje od samog upozorenja."],
    ["Prijemni regal","Proveri odredište","Na regalu je obaveštenje o oštećenju.",["Zatvori to mesto i zatraži odobrenu alternativu.","Pretpostavi da je obaveštenje zastarelo.","Prihvati mesto jer je prazno."],"Slobodan prostor nije dokaz da je regal ispravan."],
    ["Otprema","Predaj smenu","Otprema pita šta još nije odobreno.",["Navedi zabrane za vozilo, teret i regal i odgovorne osobe.","Navedi samo vreme isporuke.","Označi premeštanje kao završeno."],"Primopredaja razlikuje nerešene nedostatke od odobrene opreme."]
  ],
  [
    ["Ko sme da upravlja zamenskim vozilom?",["Obučeni vozač ovlašćen za taj tip","Svako sa dozvolom za automobil","Svaki iskusan magacioner"],"Proveri odgovarajuće ovlašćenje."],
    ["Nadzornik kasni. Ko može da zanemari ovlašćenje?",["Ne odobravaj nalog bez ovlašćenja.","Kupac","Vozač dostave"],"Rok ne menja uslove odobrenja."],
    ["Provera pre rada otkriva problem sa upravljanjem. Šta dalje?",["Povuci vozilo i prijavi kvar.","Završi jednu isporuku.","Koristi ga u mirnijem prolazu."],"Kvar bitan za bezbednost sprečava upotrebu."],
    ["Kada se vozilo povučeno zbog kvara vraća u rad?",["Posle popravke i stručnog odobrenja","Pri sledećoj smeni","Kada otpadne oznaka"],"Nestala oznaka nije odobrenje."],
    ["Masa tereta nije poznata. Koja je odluka?",["Proveri teret i dozvoljenu nosivost pre odobrenja.","Proceni po veličini kutije.","Odobri jer je paleta standardna."],"Izgled ne određuje nosivost."],
    ["Paleta je vidno polomljena. Šta sledi?",["Zadrži teret radi bezbedne zamene ili prepakivanja.","Pomeri je kada nema gužve.","Predaj je drugom vozaču."],"Promena vozača ne rešava oštećenje."],
    ["Nedostaje pešačka barijera. Koja mera ima prednost?",["Zaustavi saobraćaj i obnovi razdvajanje.","Osloni se na reflektujuće prsluke.","Objavi raspored isporuka."],"Odvoji ljude od vozila."],
    ["Planirani prolaz je blokiran. Šta otprema može da odobri?",["Samo proverenu i slobodnu alternativnu trasu","Pešačku stazu","Svaki naizgled dovoljno širok prolaz"],"Trase se procenjuju pre upotrebe."],
    ["Ko treba da zna za nerešeno oštećenje regala?",["Odgovorni nadzornik i sledeća smena","Samo kupac","Niko do sledeće kontrole"],"Primopredaja čuva zabranu upotrebe."],
    ["Šta potvrđuje ova simulacija?",["Završetak ove provere znanja","Dozvolu za upravljanje viljuškarom","Ispravnost svih vozila na lokaciji"],"Praktično ovlašćenje se stiče odvojeno."]
  ]
]);
addField("confined-space-entry",2,"V-204 / 03","https://www.hse.gov.uk/confinedspace/introduction.htm",
[
  "Confined Space Entry",
  "Vessel V-204",
  "You are outside V-204 reviewing an inspection request. Decide which work can stay outside and when the entry team must stand down.",
  [
    ["Permit desk","Challenge the entry request","The job is to read a serial plate visible with an external camera.",["Use the remote inspection.","Issue an entry permit by default.","Ask a volunteer to look inside."],"Complete work from outside when this is reasonably practicable."],
    ["Manway","Review a second work order","A different task is requested; the isolation record is unsigned.",["Withhold entry pending verified controls.","Reuse last week's clearance.","Rely on the open manway."],"Neither an open cover nor an old permit verifies current conditions."],
    ["Gas monitor","Check the monitoring record","The work pack has no current atmospheric assessment.",["Keep people out; request testing by a competent person.","Accept the absence of smell.","Use another vessel's readings."],"Missing or irrelevant readings do not establish a safe atmosphere."],
    ["Ventilation unit","Respond to changed conditions","During a simulated authorized job, required ventilation stops.",["Stop work and have entrants leave under the site plan.","Continue until the next break.","Wait inside for a maintenance update."],"Changed conditions invalidate the earlier decision to enter."],
    ["Rescue station","Verify rescue readiness","A tripod is present but no trained rescue team is available.",["Keep entry suspended until the rescue arrangements are ready.","Count the tripod as a rescue plan.","Assign the nearest bystander."],"Equipment alone is not a staffed and rehearsed rescue arrangement."],
    ["Attendant desk","Act on a loss of contact","In a separate drill an entrant stops responding. You are the attendant.",["Activate the rescue plan and remain outside.","Enter alone to check.","Wait for the next scheduled call."],"Escalate immediately without creating a second casualty."]
  ],
  [
    ["The task can be completed remotely. What is preferred?",["Avoid entry.","Enter briefly.","Enter with a colleague."],"Start by eliminating the need to enter."],
    ["An entry request lists no reason to go inside. Next step?",["Examine alternatives from outside.","Approve if the vessel is large.","Approve if the shift is short."],"The work method matters before the permit."],
    ["Which permit is relevant to today's entry?",["One valid for this task and current conditions","Any permit for the same area","Yesterday's signed permit"],"Authorization has limits."],
    ["Isolation cannot be confirmed. What happens?",["Entry remains on hold.","A sign replaces verification.","A short visit is exempt."],"Do not enter on an assumption."],
    ["What establishes whether the atmosphere is acceptable?",["Competent assessment and appropriate current tests","Normal-looking air","An open hatch"],"Atmospheric hazards may be imperceptible."],
    ["The monitor alarms during authorized work. What now?",["Stop work and exit under the plan.","Finish before responding.","Ignore it if nobody feels ill."],"Respond to the alarm, not symptoms."],
    ["Required ventilation is interrupted. What allows a restart?",["Restored controls, reassessment and authorization","Elapsed time alone","A colleague's guess"],"Revalidate the conditions first."],
    ["Why keep an attendant outside?",["To maintain contact and initiate the agreed response","To replace a missing entrant","To sign blank permits"],"The attendant has a defined role."],
    ["A worker collapses inside. What should an untrained colleague do?",["Raise the alarm and stay outside.","Enter immediately.","Wait silently."],"Use the planned rescue response."],
    ["When are rescue arrangements needed?",["Before entry is authorized","Only after a distress call","At the end of the shift"],"The plan must be ready before it is needed."]
  ]
],
[
  "Ulazak u zatvoren prostor",
  "Posuda V-204",
  "Sa spoljne strane posude V-204 proveravaš zahtev za pregled. Odluči šta može da se uradi spolja i kada se ulazak mora obustaviti.",
  [
    ["Sto za dozvole","Preispitaj potrebu za ulaskom","Cilj je očitati pločicu vidljivu spoljnom kamerom.",["Obavi pregled daljinski.","Odmah izdaj dozvolu za ulazak.","Zamoli dobrovoljca da pogleda unutra."],"Kada se zadatak može razumno obaviti spolja, ulazak nije potreban."],
    ["Otvor posude","Proveri drugi radni nalog","Zatražen je drugi posao; potvrda izolacije nije potpisana.",["Zabrani ulaz dok mere ne budu potvrđene.","Iskoristi prošlonedeljno odobrenje.","Osloni se na otvorenu posudu."],"Otvoren poklopac i stara dozvola ne potvrđuju sadašnje uslove."],
    ["Merač gasova","Proveri zapis merenja","Dokumentacija ne sadrži aktuelnu procenu atmosfere.",["Zadrži ljude napolju i zatraži merenje stručnog lica.","Prihvati odsustvo mirisa.","Preuzmi očitavanja druge posude."],"Nedostajuća ili tuđa merenja ne dokazuju bezbednu atmosferu."],
    ["Uređaj za ventilaciju","Reaguj na promenu uslova","Tokom simuliranog odobrenog posla prestaje potrebna ventilacija.",["Zaustavi rad i sprovedi izlazak po planu lokacije.","Nastavi do pauze.","Sačekaj izveštaj održavanja unutra."],"Promena uslova poništava ranije odobrenje."],
    ["Mesto za spasavanje","Proveri spremnost spasavanja","Tronožac je prisutan, ali obučena spasilačka ekipa nije dostupna.",["Ne odobravaj ulazak dok spasavanje nije organizovano.","Smatraj tronožac planom spasavanja.","Odredi najbližeg prolaznika."],"Sama oprema ne zamenjuje uvežbanu ekipu i plan."],
    ["Mesto dežurnog","Reaguj na prekid kontakta","U zasebnoj vežbi osoba unutra više ne odgovara. Ti dežuraš spolja.",["Aktiviraj plan spasavanja i ostani napolju.","Uđi sam da proveriš.","Čekaj sledeće zakazano javljanje."],"Odmah uzbuni službe, bez izlaganja još jedne osobe."]
  ],
  [
    ["Zadatak može da se završi daljinski. Šta ima prednost?",["Izbegni ulazak.","Uđi nakratko.","Uđi sa kolegom."],"Prvo ukloni potrebu za ulaskom."],
    ["Zahtev ne navodi razlog za ulazak. Šta dalje?",["Ispitaj alternative spolja.","Odobri ako je posuda velika.","Odobri za kratku smenu."],"Izbor metode prethodi dozvoli."],
    ["Koja dozvola je relevantna danas?",["Dozvola za ovaj zadatak i trenutne uslove","Bilo koja dozvola za istu zonu","Jučerašnja potpisana dozvola"],"Odobrenje ima granice."],
    ["Izolacija nije potvrđena. Šta sledi?",["Ulazak ostaje zabranjen.","Natpis zamenjuje proveru.","Kratka poseta je izuzeta."],"Pretpostavka nije potvrda."],
    ["Kako se procenjuje prihvatljivost atmosfere?",["Stručna procena i odgovarajuća aktuelna merenja","Vazduh koji izgleda normalno","Otvoren otvor"],"Opasna atmosfera može proći neopaženo."],
    ["Merač alarmira tokom odobrenog rada. Šta sada?",["Prekini rad i izađi po planu.","Prvo završi posao.","Zanemari ako se niko ne oseća loše."],"Reaguj na alarm, ne čekaj simptome."],
    ["Potrebna ventilacija je prekinuta. Šta omogućava nastavak?",["Obnovljene mere, nova procena i odobrenje","Samo proteklo vreme","Pretpostavka kolege"],"Prvo ponovo potvrdi uslove."],
    ["Zašto dežurni ostaje spolja?",["Da održava kontakt i pokrene dogovorenu reakciju","Da zameni osobu koja nedostaje","Da potpisuje prazne dozvole"],"Dežurni ima jasno definisanu ulogu."],
    ["Osoba se onesvestila unutra. Šta radi neobučeni kolega?",["Podigni uzbunu i ostani napolju.","Odmah uđi.","Čekaj bez obaveštavanja."],"Aktiviraj planirani odgovor za spasavanje."],
    ["Kada se priprema spasavanje?",["Pre odobrenja ulaska","Tek posle poziva u pomoć","Na kraju smene"],"Plan mora biti spreman pre nego što zatreba."]
  ]
]);
addField("gas-leak-response",3,"GAS / 04","https://www.gasnetworks.ie/gas-safety/do-you-smell-gas",
[
  "Gas Leak Response",
  "Gas services bay",
  "A detector reports a suspected gas release in Bay 04. Review the remote incident display, withdraw, account for people and hand over to responders. Do not investigate the source.",
  [
    ["Detector report","Recognize the warning","The remote display shows an alarm. No one has confirmed the source.",["Treat it as a potential release and withdraw.","Wait beside the detector for confirmation.","Dismiss the first signal."],"An unconfirmed source is not a reason to delay withdrawal."],
    ["Alarm point","Choose where to communicate","A colleague wants to use an ordinary phone inside the suspect area.",["Move to safety and report from there under the site plan.","Make a quick call there.","Switch nearby equipment off first."],"Do not operate ordinary electrical devices in a suspected gas cloud."],
    ["Access line","Keep people out","A delivery driver is about to enter Bay 04.",["Warn them from safety and divert traffic away.","Meet them inside the bay.","Let the delivery continue."],"Manage access from outside the suspect area."],
    ["Assembly route","Choose the safe assembly location","Control says the usual assembly route may be affected.",["Use the designated safe alternative under the site plan.","Use the usual route regardless.","Return to your workstation."],"A familiar route is not necessarily a safe one."],
    ["Roll call","Account for the shift","At safe assembly, a contractor is missing from the roll call.",["Report the name and last known location; do not re-enter.","Send a coworker to search.","Assume the contractor went home."],"Give responders reliable information rather than adding another exposure."],
    ["Entry boundary","Decide on re-entry","The alarm has stopped; no all-clear has been issued.",["Keep access closed until the authorized all-clear.","Reopen because it is quiet.","Ask a volunteer to check for smell."],"Silence does not establish that the area is safe."]
  ],
  [
    ["An unexplained gas alarm sounds. What is the first decision?",["Withdraw and follow the emergency plan.","Find the leaking joint.","Wait for a second detector."],"Respond without investigating the leak."],
    ["Nobody notices a smell after a detector warning. What does that prove?",["Nothing about safe re-entry.","The release has stopped.","The detector is faulty."],"Do not substitute smell for a competent assessment."],
    ["Where should an ordinary phone be used to report the incident?",["From a safe location outside the suspect area","Beside the alarm point in the affected bay","Beside the suspected source"],"Leave the suspect area before making the call."],
    ["Which action should a bystander avoid in the affected area?",["Operating electrical switches","Withdrawing from danger","Following the evacuation route"],"Avoid potential ignition sources."],
    ["The main exit leads toward the suspect bay. What is appropriate?",["Follow a designated safe alternative.","Cross quickly.","Stay to collect tools."],"Do not cross the hazard to reach an exit."],
    ["Who should investigate the source?",["Authorized, trained responders under the site plan","The first witness","The nearest driver"],"Witnesses withdraw and report."],
    ["What helps responders most?",["Location, observed warnings and people unaccounted for","A guessed cause stated as fact","Only the time of the next shift"],"Distinguish observations from assumptions."],
    ["A visitor has not reached assembly. What next?",["Tell incident control and remain in the safe area.","Go back for a quick search.","Mark them present."],"Use the accountability process."],
    ["Who can release the area for return?",["The designated authority after safety is confirmed","The first person who hears silence","Any shift member"],"Only the authorized all-clear ends the restriction."],
    ["A colleague left a bag behind. When may it be retrieved?",["After authorized re-entry","As soon as the alarm stops","During the roll call"],"Belongings do not override the exclusion."]
  ]
],
[
  "Reagovanje na curenje gasa",
  "Zona gasne instalacije",
  "Detektor prijavljuje moguće curenje u zoni 04. Pregledaj daljinski prikaz, povuci se, proveri prisustvo ljudi i predaj informacije službama. Ne istražuj izvor.",
  [
    ["Izveštaj detektora","Prepoznaj upozorenje","Daljinski prikaz signalizira alarm. Izvor nije potvrđen.",["Tretiraj alarm kao moguće curenje i udalji se.","Čekaj potvrdu kraj detektora.","Zanemari prvi signal."],"Nepotvrđen izvor nije razlog za odlaganje povlačenja."],
    ["Alarmno mesto","Odaberi odakle javljaš","Kolega želi da koristi običan telefon unutar sumnjive zone.",["Udalji se na bezbedno i javi odatle po planu lokacije.","Obavi kratak poziv tu.","Prvo isključi obližnje uređaje."],"Ne koristi obične električne uređaje u zoni mogućeg prisustva gasa."],
    ["Linija pristupa","Spreči pristup","Vozač dostave se sprema da uđe u zonu 04.",["Upozori ga sa bezbednog mesta i preusmeri saobraćaj.","Sačekaj ga unutar zone.","Dozvoli nastavak dostave."],"Pristup kontroliši izvan sumnjive zone."],
    ["Put do okupljanja","Izaberi bezbedno mesto okupljanja","Kontrola javlja da uobičajeni put do okupljanja može biti ugrožen.",["Koristi određenu bezbednu alternativu po planu.","Ipak koristi uobičajeni put.","Vrati se na radno mesto."],"Poznat put nije uvek bezbedan."],
    ["Prozivka","Proveri prisutne","Na bezbednom mestu okupljanja izvođač nedostaje na prozivci.",["Prijavi ime i poslednje poznato mesto; ne vraćaj se.","Pošalji kolegu da ga traži.","Pretpostavi da je otišao kući."],"Službama prenesi proverljive podatke bez novog izlaganja."],
    ["Granica pristupa","Odluči o povratku","Alarm je prestao; zvanično odobrenje nije dato.",["Zadrži zabranu pristupa do zvaničnog odobrenja.","Otvori zonu jer je tiho.","Pošalji dobrovoljca da proveri miris."],"Tišina ne potvrđuje da je zona bezbedna."]
  ],
  [
    ["Čuje se neobjašnjen alarm za gas. Koja je prva odluka?",["Povuci se i prati plan za vanredne situacije.","Pronađi spoj koji propušta.","Čekaj drugi detektor."],"Reaguj bez istraživanja curenja."],
    ["Niko ne oseća miris posle upozorenja. Šta to dokazuje?",["Ništa o bezbednosti povratka.","Curenje je prestalo.","Detektor je neispravan."],"Miris ne zamenjuje stručnu procenu."],
    ["Odakle se incident prijavljuje običnim telefonom?",["Sa bezbednog mesta izvan sumnjive zone","Kraj alarma u ugroženoj zoni","Kraj mogućeg izvora"],"Napusti sumnjivu zonu pre poziva."],
    ["Šta prolaznik treba da izbegne u ugroženoj zoni?",["Korišćenje električnih prekidača","Udaljavanje od opasnosti","Praćenje puta evakuacije"],"Izbegavaj moguće izvore paljenja."],
    ["Glavni izlaz vodi ka sumnjivoj zoni. Šta je primereno?",["Prati određenu bezbednu alternativu.","Brzo prođi.","Ostani da skupiš alat."],"Ne prolazi kroz opasnost da bi stigao do izlaza."],
    ["Ko treba da istražuje izvor?",["Ovlašćene i obučene službe prema planu","Prvi očevidac","Najbliži vozač"],"Očevici se povlače i prijavljuju."],
    ["Šta najviše pomaže službama?",["Lokacija, uočena upozorenja i osobe koje nedostaju","Pretpostavka predstavljena kao činjenica","Samo vreme sledeće smene"],"Razlikuj opažanja od pretpostavki."],
    ["Posetilac nije stigao na zborno mesto. Šta dalje?",["Obavesti nadležne i ostani na bezbednom.","Vrati se radi kratke potrage.","Označi da su prisutni."],"Prati postupak evidencije ljudi."],
    ["Ko može da odobri povratak?",["Nadležna osoba nakon potvrde bezbednosti","Prva osoba koja primeti tišinu","Bilo ko iz smene"],"Samo zvanično odobrenje ukida zabranu."],
    ["Kolega je ostavio torbu. Kada može po nju?",["Posle zvaničnog odobrenja povratka","Čim alarm prestane","Tokom prozivke"],"Lične stvari nisu razlog za kršenje zabrane."]
  ]
]);
function selectFieldLesson(){
  if(document.documentElement.dataset.product!=="North Works Field Training")return;
  const code=new URLSearchParams(location.search).get("Scenario") || "forklift-safety";
  const lesson=fieldCourses[code];
  if(!Object.hasOwn(fieldCourses,code)) throw new Error("Unknown North Works scenario");
  window.fieldLesson=lesson;
  document.querySelector(".head-detail").textContent="NORTH WORKS / "+lesson.ref;
  document.querySelector(".rail-top .code").textContent=lesson.ref;
  document.querySelector("#loading").style.backgroundImage="none";
}
