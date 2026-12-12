/* Station: map label, objective, observation cue, decision, three actions, two corrections, outcome. */
const heightsContent = {
  en: {
    stations: [
      ["Work order","Split the inspection","Find the work order beside the mezzanine stairs.","Two asset numbers need checking. One can be read from the floor; the other faces the inside of the platform.",
        ["Record the visible number from the ground. Plan access only for the second.","Go straight up and record both numbers together.","Choose a harness before considering ground access."],
        ["The first number does not require exposure to a fall.","Personal protection is not the first choice when the exposure can be avoided."],
        "First number recorded from ground level. The second needs a planned visit to the guarded platform."],
      ["Barrier post","Protect the aisle below","Locate the belt socket below the work area.","The work boundary is open. A pedestrian route runs beneath the inspection. The site rescue arrangements are not yet confirmed.",
        ["Hold access, agree the exclusion area and confirm the rescue arrangements with the supervisor.","Ask pedestrians to look up while the inspection is taking place.","Let one person climb while the rest of the crew sets up."],
        ["A warning does not keep people clear of falling objects.","Set up the controls before anyone is exposed."],
        "The aisle is diverted and the barrier is in place. The supervisor confirms the site rescue plan and the designated crew."],
      ["Harness rack","Inspect the equipment","Inspect the hanging webbing sample at the rack.","The training harness has visibly frayed webbing. Its inspection label is still in date.",
        ["Tag it out, remove it from use and report the defect.","Use it for this short inspection because the label is current.","Cover the frayed area and return it to the rack."],
        ["A current label does not make damaged equipment fit for use.","Covering damage hides the defect; it is not an approved repair."],
        "The sample is tagged out of service. A harness is not a substitute for a protected work platform."],
      ["Swing gate","Check the platform entrance","Inspect the gate at the top of the access stair from the safe observation position.","The gate is held open and does not close in the pre-use check. The edge protection is incomplete.",
        ["Keep the platform out of use and report the fault. Wait for repair and release.","Use the platform but keep everyone away from the opening.","Ask a colleague to stand in the gap during the job."],
        ["Staying clear is not a replacement for a working guard.","A person standing at an opening is not edge protection."],
        "Simulated time advance: maintenance repaired the gate, a competent person checked it, and the supervisor released the platform. The gate is now closed."],
      ["Loose wrench","Secure the work area","Locate the inspection wrench on the platform deck.","From the protected side you can see a loose wrench beside the toe board. A closed tool carrier is within reach.",
        ["Put the wrench in the carrier before continuing the inspection.","Leave it there because the toe board will catch it.","Move it nearer the edge so it can be handed down."],
        ["A toe board does not secure a loose tool.","Moving a loose tool toward an edge increases the dropped-object risk."],
        "Wrench stowed. The second asset number is recorded from inside the protected work area."],
      ["Site radio","Respond to a changed condition","Locate the radio at the station.","During the return, a drill call reports a suspended worker in the adjacent bay. You are not a member of the rescue team.",
        ["Stop work, raise the site alarm and activate the agreed rescue plan.","Leave the protected platform to attempt a rescue alone.","Finish the inspection report before notifying the supervisor."],
        ["Do not improvise a rescue or expose another person to a fall.","A rescue call takes priority over the work order."],
        "The designated team acknowledges the alarm. The bay stays isolated. Your practical inspection is complete."]
    ],
    exam: [
      ["A tag can be read clearly from the floor. Where should this part of the inspection be done?",["From ground level.","From the mezzanine for consistency.","From a ladder to shorten the route."],"Avoid unnecessary work at height."],
      ["A maintenance job has one ground-level task and one elevated task. Which plan is best?",["Complete the ground task below and assess safe access for the other.","Do both tasks at height to save a second briefing.","Select fall-arrest equipment before reviewing the task."],"Separate the work that can be done from the ground."],
      ["A pedestrian enters the exclusion area below an elevated job. What should the team do?",["Pause overhead work and restore control of the area.","Continue while someone calls to the pedestrian.","Move the tools closer to the platform edge."],"Keep people out of the area exposed to falling objects."],
      ["A loose tool is on the deck inside a toe board. What still needs to happen?",["Secure or stow the tool.","Nothing; toe boards secure individual tools.","Open the access gate to pass the tool down."],"Edge protection does not remove the need to manage tools."],
      ["Webbing is frayed but the inspection date is current. What is the right disposition?",["Remove the equipment from use and report it.","Share it only with an experienced worker.","Use it until its next inspection date."],"Visible damage requires action even with a current label."],
      ["An item of fall-protection equipment has an unreadable ID and its history cannot be confirmed. What now?",["Set it aside for competent verification before use.","Use it if it looks clean.","Write a new ID and use it immediately."],"Do not rely on equipment whose suitability cannot be verified."],
      ["The entrance gate fails its pre-use check. When can the platform return to service?",["After the defect is corrected, checked and the platform released.","As soon as a warning sign is displayed.","When someone volunteers to guard the opening."],"A reported defect is not a repaired and verified control."],
      ["Someone proposes bypassing a guardrail because the crew has harnesses. Which response fits?",["Keep collective protection in place and reassess the task.","Bypass it for a short job.","Bypass it if the crew signs the work order."],"Personal equipment does not justify removing collective protection."],
      ["The crew cannot describe how help would reach a suspended worker. When should work start?",["After suitable rescue arrangements are confirmed.","Once the first worker reaches the platform.","Whenever a mobile phone is available."],"Rescue arrangements belong in the plan before exposure."],
      ["During a drill you hear a fall alarm. You are not trained for rescue. What is your role?",["Raise the alarm, follow the site plan and keep others clear.","Attempt an improvised rescue immediately.","Continue work until you receive a written report."],"Follow the agreed plan and use the designated responders."]
    ]
  },
  sr: {
    stations: [
      ["Radni nalog","Podeli pregled na dva dela","Pronađi radni nalog pored stepeništa platforme.","Treba proveriti dve oznake opreme. Jedna se čita sa poda, a druga je okrenuta ka unutrašnjosti platforme.",
        ["Zabeleži vidljivu oznaku sa poda. Planiraj pristup samo za drugu.","Odmah se popni i očitaj obe oznake.","Izaberi pojas pre nego što razmotriš pristup sa zemlje."],
        ["Prva oznaka ne zahteva izlaganje riziku od pada.","Lična zaštita nije prvi izbor ako izlaganje može da se izbegne."],
        "Prva oznaka je zabeležena sa poda. Za drugu je potreban planirani pristup ograđenoj platformi."],
      ["Stub barijere","Obezbedi prolaz ispod platforme","Pronađi prihvat trake ispod radne zone.","Zona rada nije zatvorena. Ispod prolaze pešaci, a dogovor za spasavanje još nije potvrđen.",
        ["Zaustavi pristup, dogovori zatvaranje zone i potvrdi plan spasavanja sa nadzornikom.","Zamoli pešake da gledaju gore dok traje pregled.","Pošalji jednog radnika gore dok ostali postavljaju barijeru."],
        ["Upozorenje ne drži ljude van zone pada predmeta.","Mere zaštite se uspostavljaju pre izlaganja opasnosti."],
        "Pešaci su preusmereni i traka je razvučena. Nadzornik je potvrdio plan spasavanja i zaduženu ekipu."],
      ["Stalak s pojasevima","Pregledaj opremu","Pregledaj traku pojasa na stalku.","Na pokaznom pojasu vide se iskrzana vlakna, iako rok na oznaci pregleda nije istekao.",
        ["Označi pojas kao neispravan, izdvoji ga i prijavi oštećenje.","Upotrebi ga nakratko jer oznaka još važi.","Prekrij oštećenje i vrati pojas na stalak."],
        ["Važeća oznaka ne čini oštećeni pojas ispravnim.","Prekrivanje oštećenja nije odobrena popravka."],
        "Pojas je označen i povučen iz upotrebe. Pojas ne zamenjuje zaštićenu radnu platformu."],
      ["Ulazna kapija","Proveri ulaz na platformu","Sa bezbednog mesta posmatraj kapiju na vrhu stepenica.","Kapija je zadržana u otvorenom položaju i ne zatvara se pri proveri. Zaštita ivice nije potpuna.",
        ["Zabrani upotrebu, prijavi kvar i sačekaj popravku, proveru i odobrenje.","Nastavi rad, ali reci svima da izbegavaju otvor.","Postavi kolegu da stoji u otvoru dok traje posao."],
        ["Izbegavanje otvora ne zamenjuje ispravnu zaštitu.","Osoba na otvoru ne zamenjuje ogradu."],
        "Vreme u simulaciji je pomereno: održavanje je popravilo kapiju, stručno lice ju je proverilo, a nadzornik odobrio pristup. Kapija je zatvorena."],
      ["Slobodan ključ","Obezbedi alat","Pronađi ključ pored ivice platforme.","Sa zaštićene strane vidiš neobezbeđen ključ pored ivične lajsne. Kutija za alat je nadohvat ruke.",
        ["Odloži ključ u kutiju pre nastavka pregleda.","Ostavi ključ jer će ga lajsna zadržati.","Pomeri ga bliže ivici da bi ga dodao kolegi ispod."],
        ["Lajsna ne obezbeđuje slobodno ostavljen alat.","Pomeranje prema ivici povećava opasnost od pada predmeta."],
        "Ključ je odložen. Druga oznaka opreme je zabeležena sa zaštićene strane."],
      ["Radio-stanica","Reaguj kada se uslovi promene","Pronađi radio-stanicu na platformi.","Pri povratku stiže poziv sa vežbe: radnik visi u susednoj zoni. Nisi deo spasilačke ekipe.",
        ["Zaustavi rad, podigni uzbunu i aktiviraj dogovoreni plan spasavanja.","Napusti zaštićenu platformu i pokušaj samostalno spasavanje.","Prvo završi izveštaj, pa obavesti nadzornika."],
        ["Ne improvizuj spasavanje i ne izlaži drugu osobu padu.","Poziv za spasavanje ima prednost nad radnim nalogom."],
        "Zadužena ekipa je potvrdila prijem poziva. Zona ostaje zatvorena. Praktični deo je završen."]
    ],
    exam: [
      ["Oznaka se jasno čita sa poda. Odakle treba obaviti taj deo pregleda?",["Sa poda.","Sa platforme radi doslednosti.","Sa merdevina radi kraćeg puta."],"Izbegni nepotreban rad na visini."],
      ["Posao ima jedan zadatak na tlu i jedan na visini. Kako ga planiraš?",["Završi prvi na tlu, a za drugi proceni bezbedan pristup.","Obavi oba na visini da uštediš vreme.","Izaberi opremu za zaustavljanje pada pre analize zadatka."],"Odvoji ono što može da se uradi sa zemlje."],
      ["Pešak je ušao u zatvorenu zonu ispod radova. Šta uraditi?",["Pauzirati rad iznad i ponovo obezbediti zonu.","Nastaviti dok neko doziva pešaka.","Pomeriti alat bliže ivici."],"Ljudi ne treba da budu u zoni pada predmeta."],
      ["Alat leži na platformi iza ivične lajsne. Šta još treba uraditi?",["Obezbediti ili odložiti alat.","Ništa, lajsna drži pojedinačne alate.","Otvoriti kapiju i dodati alat dole."],"Zaštita ivice ne zamenjuje obezbeđivanje alata."],
      ["Traka pojasa je iskrzana, ali rok pregleda važi. Šta radiš?",["Povlačim pojas iz upotrebe i prijavljujem oštećenje.","Dajem ga samo iskusnom kolegi.","Koristim ga do narednog pregleda."],"Vidljivo oštećenje zahteva postupanje bez obzira na rok."],
      ["Oznaka opreme za zaštitu od pada je nečitljiva, a istorija nepoznata. Šta radiš?",["Izdvajam je do stručne provere.","Koristim je ako izgleda čisto.","Upisujem novu oznaku i koristim je odmah."],"Ne oslanjaj se na opremu čija ispravnost ne može da se potvrdi."],
      ["Kapija nije prošla proveru. Kada se platforma vraća u upotrebu?",["Posle popravke, provere i odobrenja.","Čim se istakne upozorenje.","Kada neko pristane da čuva otvor."],"Prijavljen kvar nije isto što i popravljena i proverena zaštita."],
      ["Ekipa bi uklonila ogradu jer ima pojaseve. Kako reaguješ?",["Zadržavam kolektivnu zaštitu i tražim novu procenu zadatka.","Uklanjam ogradu za kratak posao.","Uklanjam ogradu ako ekipa potpiše nalog."],"Lična oprema ne opravdava uklanjanje kolektivne zaštite."],
      ["Ekipa ne zna kako bi pomoć stigla do radnika koji visi. Kada početi?",["Kada se potvrdi odgovarajući plan spasavanja.","Kada prvi radnik stigne na platformu.","Čim neko ponese telefon."],"Spasavanje se planira pre izlaganja opasnosti."],
      ["Tokom vežbe čuješ alarm za pad. Nisi obučen za spasavanje. Šta radiš?",["Dižem uzbunu, pratim plan i držim ostale van zone.","Odmah pokušavam improvizovano spasavanje.","Čekam pisani izveštaj i nastavljam rad."],"Prati dogovoreni plan i prepusti spasavanje zaduženoj ekipi."]
    ]
  }
};
