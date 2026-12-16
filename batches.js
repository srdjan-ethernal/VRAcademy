const batchStrings = {
  sr: ["Nova kampanja","Naziv kampanje","Pregled dodela","Pokreni kampanju","Aktivna","Završena","Trošak","Nove dodele","Postojeće dodele","Važeći sertifikat do roka","Bez naloga","Email obaveštenja i podsetnici","SMTP nije podešen","Nema kampanja","Napredak","Spremno za uvoz","Preskočeno","Email već postoji","Broj zaposlenog već postoji","Nepoznato radno mesto","Neispravni podaci","Proverite CSV ili XLSX fajl (do 2 MB i 1.000 redova).","Uvezi ispravne redove","Kreiraj pozivnice","Bez email adrese","Podaci su promenjeni. Ponovite pregled.","Postojeći rokovi ostaju nepromenjeni.","Izabrano","Svi","Kodovi su vidljivi samo sada. Dostavite ih pojedinačno."],
  en: ["New campaign","Campaign name","Review assignments","Launch campaign","Active","Completed","Cost","New assignments","Existing assignments","Certified through deadline","No account","Email notifications and reminders","SMTP is not configured","No campaigns","Progress","Ready to import","Skipped","Duplicate email","Duplicate employee number","Unknown job role","Invalid data","Check the CSV or XLSX file (up to 2 MB and 1,000 rows).","Import valid rows","Create invitations","No email address","Data changed. Review again.","Existing deadlines stay unchanged.","Selected","All","Codes are visible only now. Share each one privately."],
  de: ["Neue Kampagne","Kampagnenname","Zuweisungen prüfen","Kampagne starten","Aktiv","Abgeschlossen","Kosten","Neue Zuweisungen","Bestehende Zuweisungen","Bis zur Frist zertifiziert","Ohne Konto","E-Mail-Benachrichtigungen und Erinnerungen","SMTP nicht eingerichtet","Keine Kampagnen","Fortschritt","Importbereit","Übersprungen","E-Mail bereits vorhanden","Personalnummer bereits vorhanden","Unbekanntes Tätigkeitsprofil","Ungültige Daten","CSV oder XLSX prüfen (max. 2 MB und 1.000 Zeilen).","Gültige Zeilen importieren","Einladungen erstellen","Keine E-Mail","Daten geändert. Erneut prüfen.","Bestehende Fristen bleiben unverändert.","Ausgewählt","Alle","Codes nur jetzt sichtbar. Einzeln vertraulich weitergeben."],
  es: ["Nueva campaña","Nombre de campaña","Revisar asignaciones","Iniciar campaña","Activa","Completada","Coste","Asignaciones nuevas","Asignaciones existentes","Certificado hasta la fecha límite","Sin cuenta","Avisos y recordatorios por correo","SMTP sin configurar","Sin campañas","Progreso","Listo para importar","Omitido","Correo duplicado","Número de empleado duplicado","Puesto desconocido","Datos incorrectos","Revisa el CSV o XLSX (máx. 2 MB y 1.000 filas).","Importar filas válidas","Crear invitaciones","Sin correo","Los datos cambiaron. Revisa de nuevo.","Se conservan los plazos existentes.","Selección","Todos","Los códigos solo se muestran ahora. Entrégalos en privado."],
  fr: ["Nouvelle campagne","Nom de campagne","Vérifier les attributions","Lancer la campagne","Active","Terminée","Coût","Nouvelles attributions","Attributions existantes","Certifié jusqu’à l’échéance","Sans compte","Notifications et rappels par e-mail","SMTP non configuré","Aucune campagne","Progression","Prêt à importer","Ignoré","E-mail en double","Matricule en double","Poste inconnu","Données invalides","Vérifiez le CSV ou XLSX (2 Mo et 1 000 lignes maximum).","Importer les lignes valides","Créer des invitations","Sans e-mail","Données modifiées. Vérifiez à nouveau.","Les échéances existantes ne changent pas.","Sélection","Tous","Codes visibles une seule fois. Transmettez-les individuellement."],
  pt: ["Nova campanha","Nome da campanha","Revisar atribuições","Iniciar campanha","Ativa","Concluída","Custo","Novas atribuições","Atribuições existentes","Certificado até o prazo","Sem conta","Notificações e lembretes por e-mail","SMTP não configurado","Nenhuma campanha","Progresso","Pronto para importar","Ignorado","E-mail duplicado","Matrícula duplicada","Cargo desconhecido","Dados inválidos","Verifique o CSV ou XLSX (até 2 MB e 1.000 linhas).","Importar linhas válidas","Criar convites","Sem e-mail","Dados alterados. Revise novamente.","Os prazos atuais não mudam.","Selecionados","Todos","Códigos visíveis apenas agora. Entregue-os em particular."],
  ar: ["حملة جديدة","اسم الحملة","مراجعة التكليفات","بدء الحملة","نشطة","مكتملة","التكلفة","تكليفات جديدة","تكليفات حالية","الشهادة سارية حتى الموعد","بلا حساب","إشعارات وتذكيرات بالبريد","لم يتم إعداد SMTP","لا توجد حملات","التقدم","جاهز للاستيراد","تم تخطيه","بريد مكرر","رقم موظف مكرر","وظيفة غير معروفة","بيانات غير صالحة","تحقق من ملف CSV أو XLSX (حتى 2 ميغابايت و1000 صف).","استيراد الصفوف الصحيحة","إنشاء دعوات","بدون بريد","تغيرت البيانات. راجع مرة أخرى.","تظل المواعيد الحالية كما هي.","المحدد","الكل","الرموز مرئية الآن فقط. أرسل كل رمز على حدة بشكل خاص."],
  zh: ["新建培训计划","计划名称","检查分配","启动计划","进行中","已完成","费用","新分配","已有分配","证书有效至截止日","无账户","邮件通知与提醒","未配置 SMTP","暂无培训计划","进度","可导入","已跳过","邮箱重复","工号重复","未知岗位","数据无效","请检查 CSV 或 XLSX 文件（最多 2 MB 和 1000 行）。","导入有效行","创建邀请","无邮箱","数据已更改，请重新检查。","已有截止日期不变。","已选","全部","邀请码仅显示一次，请分别私下发送。"],
  ja: ["新しいキャンペーン","キャンペーン名","割り当てを確認","開始","進行中","完了","費用","新規割り当て","既存の割り当て","期限まで有効な認定","アカウントなし","メール通知とリマインダー","SMTP 未設定","キャンペーンなし","進捗","取込可能","対象外","メールの重複","社員番号の重複","不明な職種","データ不正","CSV または XLSX を確認してください（2 MB、1000行まで）。","有効な行を取り込む","招待を作成","メールなし","データ変更。再確認してください。","既存の期限は変わりません。","選択中","すべて","コードの表示は今回限りです。個別にお知らせください。"],
  hi: ["नया अभियान","अभियान का नाम","आवंटन की समीक्षा","अभियान शुरू करें","सक्रिय","पूर्ण","लागत","नए आवंटन","मौजूदा आवंटन","समय सीमा तक प्रमाणित","खाता नहीं","ईमेल सूचनाएँ और अनुस्मारक","SMTP सेट नहीं है","कोई अभियान नहीं","प्रगति","आयात के लिए तैयार","छोड़े गए","ईमेल पहले से है","कर्मचारी संख्या पहले से है","अज्ञात कार्य भूमिका","अमान्य डेटा","CSV या XLSX जाँचें (2 MB और 1,000 पंक्तियाँ तक)।","मान्य पंक्तियाँ आयात करें","निमंत्रण बनाएँ","ईमेल नहीं","डेटा बदल गया है। फिर जाँचें।","मौजूदा समय सीमाएँ नहीं बदलेंगी।","चयनित","सभी","कोड केवल अभी दिखेंगे। प्रत्येक को निजी तौर पर भेजें।"],
};

function batchLabels(lang) {
  const [create, title, review, launch, active, done, cost, newItems, reused, covered, noAccount, notify, noMail, empty, progress, importOK, skip, duplicateEmail, number, role, invalid, format, confirm, invites, access, changed, existing, select, all, codes] = batchStrings[lang];
  return {create, title, review, launch, active, done, cost, newItems, reused, covered, noAccount, notify, noMail, empty, progress, importOK, skip, duplicateEmail, number, role, invalid, format, confirm, invites, access, changed, existing, select, all, codes};
}

function batchDialog(title, language) {
  const dialog = document.createElement("dialog");
  dialog.className = "history-dialog batch-dialog";
  dialog.setAttribute("aria-labelledby","batch-title");
  dialog.innerHTML = `<header><h2 id="batch-title"></h2>
    <button class="button secondary" data-close aria-label="${translations[language].history.close}">&times;</button></header>
    <div data-body></div><p role="alert"></p>`;
  dialog.querySelector("h2").textContent = title;
  dialog.querySelector("[data-close]").onclick = () => dialog.close();
  dialog.onclose = () => dialog.remove();
  document.body.append(dialog);
  dialog.showModal();
  const busy = value => {
    dialog.querySelector("[data-close]").disabled = value;
    dialog.oncancel = value ? event => event.preventDefault() : null;
  };
  return {dialog, body:dialog.querySelector("[data-body]"), error:dialog.querySelector("[role=alert]"),busy};
}

function setupWorkerImport(input) {
  const open = document.querySelector("[data-import-open]");
  const endpoint = apiBaseUrl+"/api/workers/import";
  const available = () => {
    if (getAccessToken() && platformDataLoadedFromApi) return true;
    setWorkerMessage(translations[currentLanguage].platform.addWorkerLoginRequired, "error");
    return false;
  };
  open.onclick = () => { if (available()) input.click(); };
  document.querySelector("[data-template]").onclick = async () => {
    if (!available()) return;
    try {
      const response = await fetch(endpoint+"/template",{headers:{Authorization:"Bearer "+getAccessToken()}});
      if (!response.ok) throw new Error();
      const link = document.createElement("a");
      link.href = URL.createObjectURL(await response.blob());
      link.download = "VR-Academy-Workers.xlsx";
      link.click();
      setTimeout(()=>URL.revokeObjectURL(link.href),1000);
    } catch { setWorkerMessage(translations[currentLanguage].platform.apiFallback,"error"); }
  };
  input.onchange = async () => {
    const file = input.files[0];
    input.value = "";
    if (!file || !available()) return;
    const language = currentLanguage, copy = translations[language], p = copy.platform, t = batchLabels(language);
    const {dialog,body,error,busy} = batchDialog(copy.bulk.import,language);
    const token = getAccessToken();
    const e = escapeAttribute;
    const upload = async preview => {
      const form = new FormData();
      form.set("file",file);
      if (preview) form.set("preview",preview);
      const res = await fetch(endpoint+(preview?"":"/preview"),{method:"POST",headers:{Authorization:"Bearer "+token},body:form});
      if (res.status === 409) throw new Error(t.changed);
      if (!res.ok) throw new Error(res.status===400 || res.status===413 ? t.format : p.apiFallback);
      return res.json();
    };
    body.textContent = copy.overview.loading;
    let data;
    try {
      if (file.size > 2097152) throw new Error(t.format);
      data = await upload();
    } catch (err) {
      body.textContent = "";
      error.textContent = err.message || t.format;
      return;
    }
    if (!dialog.open || token !== getAccessToken()) return;
    const valid = data.rows.filter(r=>!r.error);
    const skipped = data.rows.filter(r=>r.error);
    body.innerHTML = `<div class="batch-summary"><strong>${t.importOK}: ${valid.length}</strong>
      <span>${t.skip}: ${skipped.length}</span></div>
      <div class="batch-scroll"><table><thead><tr><th>#</th><th>${p.recordWorker}</th><th>${p.workerEmployeeNumber}</th>
      <th>${p.workerDepartment}</th><th>${copy.competencies.roles}</th><th>${p.enrollmentStatus}</th></tr></thead>
      <tbody>${data.rows.map(r=>`<tr><td>${r.number}</td><td>${e(getWorkerName(r))}<small>${e(r.email)||t.access}</small></td>
      <td>${e(r.employeeNumber)}</td><td>${e(r.department)}<small>${e(r.location)}</small></td><td>${e(r.jobRole)}</td>
      <td class="${r.error?"batch-bad":"batch-ok"}">${r.error==="email"?p.workerEmail+": "+t.invalid:r.error?t[r.error]:t.importOK}</td></tr>`).join("")}</tbody></table></div>
      <footer><span data-rejected></span><button class="button primary" data-commit-import ${valid.length?"":"disabled"}>${t.confirm} (${valid.length})</button></footer>`;
    const rejected = document.createElement("button");
    if (skipped.length) {
      rejected.className = "history-link";
      rejected.textContent = t.skip+" · CSV ("+skipped.length+")";
      const columns = ["firstName","lastName","email","employeeNumber","department","jobRole","location"];
      rejected.onclick = () => downloadCsv("VR-Academy-skipped.csv",[columns,...skipped.map(r=>
        columns.map(k=>/^[\s]*[=+@-]/.test(r[k])?"'"+r[k]:r[k]))]);
      body.querySelector("[data-rejected]").append(rejected);
    }
    body.querySelector("[data-commit-import]").onclick = async event => {
      event.target.disabled = true;
      busy(true);
      try {
        const imported = await upload(data.preview);
        const success = p.importWorkersSuccess.replace("{count}",imported.count);
        setWorkerMessage(success,"success");
        const people = valid.filter(r=>r.email);
        body.innerHTML = `<p class="batch-ok">${success}</p><div class="batch-tools">
          <a class="button secondary compact" href="platform-campaigns.html">${copy.bulk.campaigns}</a>
          ${people.length?`<button class="button primary compact" data-invite-import>${t.invites} (${people.length})</button>`:""}
          </div><div data-codes></div>`;
        if (skipped.length) body.querySelector(".batch-tools").append(rejected);
        loadPlatformData(currentLanguage);
        const invite = body.querySelector("[data-invite-import]");
        if (invite) invite.onclick = async () => {
          invite.disabled = true;
          busy(true);
          const codes = body.querySelector("[data-codes]");
          codes.textContent = t.codes;
          try {
            for (const [index,row] of people.entries()) {
              if (token !== getAccessToken() || !dialog.open) break;
              invite.textContent = `${t.invites} ${index+1}/${people.length}`;
              const result = await apiRequest("/api/invitations",{auth:true,method:"POST",body:{
                firstName:row.firstName,lastName:row.lastName,email:row.email,employeeNumber:row.employeeNumber,department:row.department
              }});
              const entry = document.createElement("p");
              entry.textContent = row.email+" · "+(result.ok ? p.inviteSuccess.replace("{url}",result.data.invitationUrl)
                .replace("{password}",result.data.temporaryPassword) : result.error);
              codes.append(entry);
            }
          } finally { busy(false); }
        };
      } catch (err) { error.textContent = err.message || t.invalid; }
      finally { busy(false); }
    };
  };
}

window.addEventListener("storage",event=>{
  if (!event.key || event.key === authStorageKey) location.reload();
});
window.addEventListener("pageshow",event=>{ if (event.persisted) location.reload(); });

let campaignSequence = 0;

async function loadCampaigns(language, focusId) {
  const sequence = ++campaignSequence;
  const root = document.querySelector("[data-campaigns]");
  const message = document.querySelector("[data-campaigns-message]");
  const copy = translations[language], p = copy.platform, t = batchLabels(language);
  const e = escapeAttribute;
  const date = value => formatShortDate(value, language);
  const price = item => new Intl.NumberFormat(language,{style:"currency",currency:item.currency}).format(item.costCents/100);
  document.title = copy.bulk.campaigns+" | VR Academy";
  document.querySelector(".batch-dialog")?.close();
  root.hidden = true;
  message.textContent = copy.overview.loading;
  const [profile, result, catalog] = await Promise.all([
    apiRequest("/api/auth/me",{auth:true}), apiRequest("/api/campaigns",{auth:true}), apiRequest("/api/courses")
  ]);
  if (sequence !== campaignSequence) return;
  if (profile.status === 401 || result.status === 401) {
    clearAuth();
    location.replace("login.html");
    return;
  }
  if (profile.ok && !isCompanyPlatformRole(normalizeUserRole(profile.data.role))) {
    location.replace(getDefaultPageForRole(normalizeUserRole(profile.data.role)));
    return;
  }
  if (!profile.ok || !result.ok || !catalog.ok) { message.textContent = p.apiFallback; return; }
  setPlatformSession(p.liveSession.replace("{name}",getWorkerName(profile.data)).replace("{company}",profile.data.companyName),true);
  const {workers,items,checkedAt,mailEnabled} = result.data;
  const courses = catalog.data.filter(c => c.isAvailable);
  const courseTitle = id => overviewCourseTitle(catalog.data.find(c=>c.id===id),language);
  const staff = new Map(workers.map(w=>[w.id,w]));
  const workerName = id => getWorkerName(staff.get(id));
  const passed = entry => entry.status === "Passed";
  const complete = items.filter(c=>c.entries.length && c.entries.every(passed)).length;
  const status = item => item.entries.length && item.entries.every(passed) ? t.done :
    Date.parse(item.dueAt)<Date.parse(checkedAt) ? copy.passport.expired : t.active;
  const stats = rows => `<dl class="batch-stats">${rows.map(([label,value])=>`<div><dt>${label}</dt><dd>${e(String(value))}</dd></div>`).join("")}</dl>`;
  const campaignRow = item => {
    const n = item.entries.filter(passed).length, total = item.entries.length;
    const overdue = Date.parse(item.dueAt)<Date.parse(checkedAt) && n<total;
    return `<article class="batch-row">
      <div><h2>${e(item.name)}</h2><small>${p.enrollmentDueAt}: ${date(item.dueAt)} · ${p.navWorkers}: ${new Set(item.entries.map(r=>r.workerId)).size} · ${p.assignCourses}: ${new Set(item.entries.map(r=>r.courseId)).size}</small></div>
      <div class="batch-progress"><strong>${t.progress}: ${n} / ${total}</strong><progress value="${n}" max="${total||1}"></progress></div>
      <div><strong>${price(item)}</strong><small class="${overdue?"batch-bad":"batch-ok"}">${status(item)}</small></div>
      <button class="button secondary compact" data-detail="${item.id}">${p.navOverview}</button></article>`;
  };
  root.innerHTML = `<div class="batch-banner"><strong>${copy.bulk.campaigns}: ${items.length} · ${t.done}: ${complete}</strong>
    <button type="button" class="button primary compact" data-new-campaign>${t.create}</button></div>
    ${items.map(campaignRow).join("") || `<p>${t.empty}</p>`}`;
  message.textContent = "";
  root.hidden = false;
  root.querySelector("[data-new-campaign]").onclick = create;
  for (const button of root.querySelectorAll("[data-detail]"))
    button.onclick = () => detail(items.find(c=>c.id === button.dataset.detail));
  const focus = items.find(c=>c.id===focusId);
  if (focus) detail(focus);

  function detail(item) {
    const {body} = batchDialog(item.name,language);
    const rows = item.entries.slice().sort((a,b)=>workerName(a.workerId).localeCompare(workerName(b.workerId),language));
    const columns = [p.recordWorker,p.workerEmployeeNumber,p.recordCourse,p.enrollmentStatus,p.recordDate,t.cost];
    const lines = rows.map(r=>[workerName(r.workerId),staff.get(r.workerId)?.employeeNumber || "-",courseTitle(r.courseId),
      getEnrollmentStatusLabel(r.status,language),r.completedAt?date(r.completedAt):"-",r.newAssignment?t.newItems:t.reused]);
    body.innerHTML = stats([[t.progress,`${rows.filter(passed).length} / ${rows.length}`],[p.enrollmentDueAt,date(item.dueAt)],
      [t.cost,price(item)]])+`<div class="batch-banner"><span>${item.notify?t.notify+" · "+copy.reminders.time:""}</span>
      <button class="history-link" data-export>CSV</button></div><div class="batch-scroll"><table>
      <thead><tr>${columns.map(x=>`<th>${x}</th>`).join("")}</tr></thead><tbody>
      ${lines.map((line,i)=>`<tr><td><a href="passport.html#${rows[i].workerId}">${e(line[0])}</a></td>
        ${line.slice(1).map(x=>`<td>${e(x)}</td>`).join("")}</tr>`).join("")}</tbody></table></div>`;
    body.querySelector("[data-export]").onclick = () => downloadCsv("VR-Academy-"+item.id+".csv",[columns,...lines]
      .map(row=>row.map(value=>/^[\s]*[=+\-@]/.test(value)?"'"+value:value)));
  }

  function create() {
    const {body,error,busy,dialog} = batchDialog(t.create,language);
    const filter = (key,title) => {
      const values = [...new Set(workers.map(w=>w[key]).filter(s=>s && s!=="-"))].sort();
      return `<label>${title}<select name="${key}"><option value="">${t.all}</option>
        ${values.map(x=>`<option>${e(x)}</option>`).join("")}</select></label>`;
    };
    const day = value => {
      const d = new Date(value);
      return new Date(+d-d.getTimezoneOffset()*60000).toISOString().slice(0,10);
    };
    const now = Date.parse(checkedAt);
    body.innerHTML = `<form class="batch-form">
      <div class="batch-head"><label>${t.title}<input name="title" required maxlength="120"></label>
        <label>${p.assignDueAt}<input type="date" name="deadline" min="${day(now)}" max="${day(now+365*86400000)}" required value="${day(now+30*86400000)}"></label></div>
      <div class="batch-filters"><label>${p.workerSearch}<input type="search" name="query"></label>
        ${filter("department",p.workerDepartment)}${filter("jobRole",copy.competencies.roles)}${filter("location",copy.practical.location)}</div>
      <div class="batch-columns"><fieldset><legend>${p.navWorkers}</legend>
        <label class="batch-choice"><input type="checkbox" data-all>${t.all} <span data-selected></span></label>
        <div data-staff></div></fieldset>
        <fieldset><legend>${p.assignCourses}</legend>
        ${courses.map(c=>`<label class="batch-choice"><input type="checkbox" value="${c.id}" name="course">${e(courseTitle(c.id))}</label>`).join("")}
        </fieldset></div>
      <label class="batch-choice"><input type="checkbox" name="notify" ${mailEnabled?"":"disabled"}>
        ${t.notify} · ${mailEnabled?copy.reminders.time:t.noMail}</label>
      <footer><button type="submit" class="button primary">${t.review}</button></footer></form>
      <section data-preview hidden></section>`;
    const form = body.querySelector("form"), fields = form.elements;
    const target = body.querySelector("[data-preview]");
    const selected = new Set();
    const every = form.querySelector("[data-all]");
    const count = form.querySelector("[data-selected]");
    const submit = form.querySelector("[type=submit]");
    let visible;
    const update = () => {
      every.checked = visible.length>0 && visible.every(w=>selected.has(w.id));
      every.indeterminate = !every.checked && visible.some(w=>selected.has(w.id));
      every.disabled = !visible.length;
      count.textContent = `· ${t.select}: ${selected.size}`;
      submit.disabled = !selected.size || !form.querySelector("[name=course]:checked");
    };
    function renderPeople() {
      const container = form.querySelector("[data-staff]");
      visible = workers.filter(w => ["department","location","jobRole"].every(k=>!fields[k].value || fields[k].value===w[k]) &&
        (getWorkerName(w)+" "+w.employeeNumber).toLocaleLowerCase(language).includes(fields.query.value.trim().toLocaleLowerCase(language)));
      container.innerHTML = visible.map(w=>`<label class="batch-choice"><input type="checkbox" data-person="${w.id}" ${selected.has(w.id)?"checked":""}>
        <span>${e(getWorkerName(w))}<small>${e([w.employeeNumber,departmentOf(w),w.jobRole,w.location].filter(Boolean).join(" · "))}</small>
        ${w.hasAccount?"":`<small class="batch-bad">${t.noAccount}</small>`}</span></label>`).join("") || `<p>${p.emptyWorkers}</p>`;
      update();
    }
    form.oninput = event => {
      const field = event.target;
      if (field===every) {
        for (const w of visible) every.checked?selected.add(w.id):selected.delete(w.id);
        renderPeople();
      } else if (field.dataset.person) {
        field.checked?selected.add(field.dataset.person):selected.delete(field.dataset.person);
        update();
      } else if (field.closest(".batch-filters")) renderPeople();
      else update();
    };
    renderPeople();
    form.onsubmit = async event => {
      event.preventDefault();
      const data = new FormData(form);
      const request = {name:data.get("title").trim(),dueAt:new Date(data.get("deadline")+"T23:59:59").toISOString(),
        workerIds:[...selected],courseIds:data.getAll("course"),notify:data.has("notify")};
      if (!request.name || selected.size>1000 || selected.size*request.courseIds.length>5000) {
        error.textContent = `${t.invalid} (${p.navWorkers} ≤ 1000, ${p.enrollmentsTitle} ≤ 5000)`;
        return;
      }
      error.textContent = "";
      submit.disabled = true;
      const preview = await apiRequest("/api/campaigns/preview",{method:"POST",auth:true,body:request});
      submit.disabled = false;
      if (!dialog.open) return;
      if (!preview.ok) { error.textContent = preview.status===400?t.invalid:p.apiFallback; return; }
      const plan = preview.data, rows = plan.items;
      const totals = kind => rows.filter(r=>r.kind===kind).length;
      const labels = {New:t.newItems,Existing:t.reused,Covered:t.covered};
      const missing = new Set(rows.filter(r=>r.kind!=="Covered" && !staff.get(r.workerId).hasAccount).map(r=>r.workerId));
      target.innerHTML = `<h3>${e(request.name)} · ${date(request.dueAt)}</h3>`+
        stats([[t.newItems,totals("New")],[t.reused,totals("Existing")],[t.skip,totals("Covered")],[t.cost,price(plan)]])+
        `${missing.size?`<p class="batch-bad">${t.noAccount}: ${missing.size}</p>`:""}
        ${totals("Existing")?`<p>${t.existing}</p>`:""}
        <div class="batch-scroll"><table><thead><tr><th>${p.recordWorker}</th><th>${p.recordCourse}</th><th>${p.enrollmentStatus}</th></tr></thead>
        <tbody>${rows.map(r=>`<tr><td>${e(workerName(r.workerId))}<small>${e(staff.get(r.workerId).employeeNumber)}</small>
          ${missing.has(r.workerId)?`<small class="batch-bad">${t.noAccount}</small>`:""}</td>
          <td>${e(courseTitle(r.courseId))}</td><td>${labels[r.kind]}${r.kind==="Existing" && r.existingDueAt?`<small>${date(r.existingDueAt)}</small>`:""}</td></tr>`).join("")}
        </tbody></table></div><footer><button class="button secondary" data-back>${p.paginationPrevious}</button>
        <button class="button primary" data-launch ${totals("Covered")===rows.length?"disabled":""}>${t.launch} · ${price(plan)}</button></footer>`;
      form.hidden = true;
      target.hidden = false;
      dialog.scrollTop = 0;
      const back = target.querySelector("[data-back]");
      const launch = target.querySelector("[data-launch]");
      back.onclick = () => {target.hidden=true;form.hidden=false;error.textContent="";};
      launch.onclick = async () => {
        busy(true);
        launch.disabled = back.disabled = true;
        const response = await apiRequest("/api/campaigns",{method:"POST",auth:true,
          body:{...request,id:plan.id,preview:plan.preview}});
        busy(false);
        if (!response.ok) {
          error.textContent = response.status===409?t.changed:p.apiFallback;
          back.disabled=false;
          return;
        }
        dialog.close();
        await loadCampaigns(language,response.data.id);
      };
    };
  }
}
