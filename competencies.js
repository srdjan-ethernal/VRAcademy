const competencyStrings = {
  sr: ["Matrica kompetencija","Ispunjenost zahteva","Radno mesto","Novo radno mesto","Rasporedi zaposlene","Bez radnog mesta","Rok (dana)","Sačuvaj","Obriši","Izmeni","Obrisati radno mesto?","Sve","Ispunili sve zahteve","Ispunjeni zahtevi","Nedostaje obuka","Rok prošao","Čeka praktičnu proveru","Ističe za 30 dana","Obavezne obuke","Potvrdi dodelu","Radno mesto već postoji.","Potrebna procena","Izabrano","Položeni digitalni testovi za aktuelne zahteve","Po odeljenju","Proverite podatke.","Obnova","Podaci su promenjeni. Osvežite stranicu.","Ukupno","Pregled dodela","Bez lokacije","Bez odeljenja"],
  en: ["Competency matrix","Training compliance","Job role","New job role","Assign job role","No job role","Due in days","Save","Delete","Edit","Delete job role?","All","Fully trained","Requirements met","Training missing","Overdue","Awaiting practical review","Expiring in 30 days","Required training","Confirm assignments","Job role already exists.","Assessment required","Selected","Digital passes for current requirements","By department","Check your entries.","Renewal","Data has changed. Refresh the page.","Total","Review assignments","No location","No department"],
  de: ["Kompetenzmatrix","Schulungsstand","Tätigkeitsprofil","Neues Profil","Profil zuweisen","Ohne Profil","Frist in Tagen","Speichern","Löschen","Bearbeiten","Profil löschen?","Alle","Vollständig geschult","Anforderungen erfüllt","Schulung fehlt","Überfällig","Praxisprüfung ausstehend","Läuft in 30 Tagen ab","Pflichtschulungen","Zuweisungen bestätigen","Profil bereits vorhanden.","Prüfung erforderlich","Ausgewählt","Bestandene digitale Tests für aktuelle Anforderungen","Nach Abteilung","Eingaben prüfen.","Verlängerung","Daten geändert. Seite aktualisieren.","Gesamt","Zuweisungen prüfen","Ohne Standort","Ohne Abteilung"],
  es: ["Matriz de competencias","Cumplimiento de formación","Puesto","Nuevo puesto","Asignar puesto","Sin puesto","Plazo en días","Guardar","Eliminar","Editar","¿Eliminar puesto?","Todos","Formación completa","Requisitos cumplidos","Falta formación","Fuera de plazo","Pendiente de evaluación práctica","Caduca en 30 días","Formación obligatoria","Confirmar asignaciones","El puesto ya existe.","Evaluación requerida","Selección","Pruebas digitales superadas para requisitos actuales","Por departamento","Revisa los datos.","Renovación","Los datos han cambiado. Actualiza la página.","Total","Revisar asignaciones","Sin ubicación","Sin departamento"],
  fr: ["Matrice des compétences","Conformité des formations","Poste","Nouveau poste","Attribuer un poste","Sans poste","Délai en jours","Enregistrer","Supprimer","Modifier","Supprimer ce poste ?","Tous","Formation complète","Exigences satisfaites","Formation manquante","En retard","Évaluation pratique attendue","Expire sous 30 jours","Formations obligatoires","Confirmer les attributions","Ce poste existe déjà.","Évaluation requise","Sélection","Tests numériques réussis pour les exigences actuelles","Par service","Vérifiez les données.","Renouvellement","Données modifiées. Actualisez la page.","Total","Vérifier les attributions","Sans site","Sans service"],
  pt: ["Matriz de competências","Conformidade dos treinamentos","Cargo","Novo cargo","Atribuir cargo","Sem cargo","Prazo em dias","Salvar","Excluir","Editar","Excluir cargo?","Todos","Treinamento completo","Requisitos atendidos","Falta treinamento","Em atraso","Aguardando avaliação prática","Expira em 30 dias","Treinamentos obrigatórios","Confirmar atribuições","O cargo já existe.","Avaliação necessária","Selecionados","Testes digitais aprovados para requisitos atuais","Por departamento","Verifique os dados.","Renovação","Os dados mudaram. Atualize a página.","Total","Revisar atribuições","Sem local","Sem departamento"],
  ar: ["مصفوفة الكفاءات","الامتثال للتدريب","الوظيفة","وظيفة جديدة","تعيين وظيفة","بلا وظيفة","المهلة بالأيام","حفظ","حذف","تعديل","حذف الوظيفة؟","الكل","مكتملو التدريب","المتطلبات المستوفاة","تدريب ناقص","متأخر","بانتظار تقييم عملي","تنتهي خلال 30 يومًا","التدريب الإلزامي","تأكيد التكليفات","الوظيفة موجودة بالفعل.","التقييم مطلوب","المحدد","الاختبارات الرقمية المجتازة للمتطلبات الحالية","حسب القسم","تحقق من البيانات.","تجديد","تغيرت البيانات. حدّث الصفحة.","الإجمالي","مراجعة التكليفات","بلا موقع","بلا قسم"],
  zh: ["能力矩阵","培训合规情况","岗位","新建岗位","分配岗位","未分配岗位","期限（天）","保存","删除","编辑","删除岗位？","全部","培训全部完成","已满足要求","缺少培训","已逾期","待实操评估","30天内到期","必修培训","确认分配","岗位已存在。","需要评估","已选","当前要求的在线测试通过次数","按部门","请检查输入。","续期","数据已更改，请刷新。","合计","检查分配","无地点","无部门"],
  ja: ["スキルマップ","研修要件の達成状況","職種","新規職種","職種を割り当てる","職種なし","期限（日数）","保存","削除","編集","職種を削除しますか？","すべて","全要件達成者","達成済み要件","未割り当て","期限超過","実技評価待ち","30日以内に失効","必須研修","割り当てを確定","職種は登録済みです。","評価が必要","選択中","現行要件のデジタル試験合格数","部署別","入力内容を確認してください。","更新","データが変更されました。再読み込みしてください。","合計","割り当て内容の確認","場所なし","部署なし"],
  hi: ["दक्षता मैट्रिक्स","प्रशिक्षण अनुपालन","कार्य भूमिका","नई भूमिका","भूमिका सौंपें","कोई भूमिका नहीं","समय सीमा (दिन)","सहेजें","हटाएँ","संपादित करें","भूमिका हटाएँ?","सभी","प्रशिक्षण पूरा","पूरी हुई आवश्यकताएँ","प्रशिक्षण की कमी","समय सीमा पार","व्यावहारिक जाँच लंबित","30 दिन में समाप्त","अनिवार्य प्रशिक्षण","आवंटन की पुष्टि करें","भूमिका पहले से मौजूद है।","मूल्यांकन आवश्यक","चयनित","वर्तमान आवश्यकताओं के लिए उत्तीर्ण डिजिटल परीक्षाएँ","विभाग के अनुसार","विवरण जाँचें।","नवीनीकरण","डेटा बदल गया है। पेज रीफ़्रेश करें।","कुल","आवंटन की समीक्षा","स्थान नहीं","विभाग नहीं"],
};

function skillLabels(language) {
  const [matrix, dashboard, role, newRole, setRole, noRole, days, save, remove, edit, deleteQuestion, all, ready, compliance, missing, late, checks, dueSoon, requirements, confirm, duplicate, required, selected, trend, byDept, invalid, renewal, conflict, total, view, noLocation, noDept] = competencyStrings[language];
  return {matrix, dashboard, role, newRole, setRole, noRole, days, save, remove, edit, deleteQuestion, all, ready, compliance, missing, late, checks, dueSoon, requirements, confirm, duplicate, required, selected, trend, byDept, invalid, renewal, conflict, total, view, noLocation, noDept};
}

let skillRequest = 0;

async function loadCompetencies(language, filters) {
  const requestId = ++skillRequest;
  const root = document.querySelector("[data-skills]");
  filters ??= {tab:root.dataset.view, ...Object.fromEntries(Array.from(root.querySelectorAll("[data-filter]"),
    s => [s.dataset.filter,s.value]))};
  const message = document.querySelector("[data-skills-message]");
  const copy = translations[language], p = copy.platform, t = skillLabels(language);
  const filterTitle = {sr:"Filteri",en:"Filters",es:"Filtros",fr:"Filtres",pt:"Filtros",de:"Filter",
    ar:"عوامل التصفية",zh:"筛选",ja:"絞り込み",hi:"फ़िल्टर"}[language];
  document.title = `${copy.competencies.title} | VR Academy`;
  document.querySelector(".skills-dialog")?.close();
  root.hidden = true;
  message.textContent = copy.overview.loading;
  const [auth, catalog, result] = await Promise.all([
    apiRequest("/api/auth/me", {auth:true}), apiRequest("/api/courses"), apiRequest("/api/competencies", {auth:true})
  ]);
  if (requestId !== skillRequest) return;
  if (auth.status === 401 || result.status === 401) {
    clearAuth();
    location.replace("login.html");
    return;
  }
  const role = normalizeUserRole(auth.data?.role);
  if (auth.ok && !isCompanyPlatformRole(role)) {
    location.replace(getDefaultPageForRole(role));
    return;
  }
  if (!auth.ok || !catalog.ok || !result.ok) {
    message.textContent = p.apiFallback;
    return;
  }
  setPlatformSession(p.liveSession.replace("{name}", getWorkerName(auth.data)).replace("{company}",auth.data.companyName), true);
  const {roles, workers, priceCents, currency, checkedAt} = result.data;
  const courses = catalog.data.filter(c => c.isAvailable);
  const roleMap = new Map(roles.map(r => [r.id,r]));
  const e = value => escapeAttribute(String(value ?? ""));
  const name = id => overviewCourseTitle(courses.find(c => c.id === id), language);
  const money = count => new Intl.NumberFormat(language, {style:"currency",currency}).format(count * priceCents / 100);
  const labels = {
    Worker:p.recordWorker, Role:t.role, NoRole:t.noRole, Department:p.workerDepartment, Location:copy.practical.location,
    Ready:t.compliance, Valid:copy.passport.valid, Expiring:copy.passport.soon, Expired:copy.passport.expired,
    Revoked:copy.passport.revoked, Missing:t.missing, Practical:copy.practical.title, Required:t.required,
    Pending:copy.practical.pending, Retry:copy.practical.retry, Passed:copy.practical.passed, Due:p.enrollmentDueAt,
    Overdue:t.late, Until:p.recordValid, Renewal:t.renewal
  };
  for (const key of ["Enrolled","Failed","InProgress"]) labels[key] = getEnrollmentStatusLabel(key,language);
  for (const c of courses) labels[c.id] = name(c.id);
  const roleName = w => roleMap.get(w.roleId)?.name || t.noRole;
  const date = value => formatShortDate(value,language);
  const percent = (count,total) => total ? new Intl.NumberFormat(language,{style:"percent", maximumFractionDigits:1}).format(count/total) : "–";
  const options = values => values.map(([key,text]) => `<option value="${e(key)}">${e(text)}</option>`).join("");
  const filter = (key, label, values) => `<label>${label}<select data-filter="${key}">${options([["",t.all],...values])}</select></label>`;
  const unique = (key,other) => [...new Set(workers.map(w => w[key]))].sort().map(v => [v || "-", v && v!=="-" ? v : other]);
  const rolesList = roles.map(r => [r.id,r.name]);
  const roleOptions = options([["",t.noRole],...rolesList]);
  const tabNames = {matrix:t.matrix, dashboard:t.dashboard, roles:copy.competencies.roles};
  const statuses = {
    ready:[t.ready, w => w.cells.length && w.cells.every(c => c.ready)],
    missing:[t.missing, w => w.cells.some(c => c.canAssign)],
    overdue:[t.late, w => w.cells.some(c => c.overdue)],
    soon:[t.dueSoon, w => w.cells.some(c => c.expiring)],
    practical:[t.checks, w => w.cells.some(c => c.practical && !c.ready)],
    failed:[labels.Failed, w => w.cells.some(c => c.digital === "Failed" || c.practical === "Retry")]
  };
  let active = filters.tab || (roles.length ? "matrix" : "roles");
  const chosen = new Set();
  let visible = [];
  message.textContent = "";
  root.innerHTML = `<div class="skills-bar">
    <div class="skills-tabs">${Object.entries(tabNames).map(([tab,title]) => `<button data-tab="${tab}">${title}</button>`).join("")}</div>
    <select class="skills-switch" aria-label="${copy.competencies.title}">${options(Object.entries(tabNames))}</select>
    <button class="button primary compact" data-new>${t.newRole}</button>
    <button class="button secondary compact" data-toggle aria-expanded="false" aria-controls="skill-filters">${filterTitle}</button>
  </div>
  <div class="skills-filters" id="skill-filters">
    <label>${p.workerSearch}<input type="search" data-filter="query"></label>
    ${filter("role",t.role,[["-",t.noRole],...rolesList])}
    ${filter("department",p.workerDepartment,unique("department",t.noDept))}
    ${filter("location",copy.practical.location,unique("location",t.noLocation))}
    ${filter("status",p.enrollmentStatus,Object.entries(statuses).map(([key,[title]]) => [key,title]))}
  </div>
  <div data-results></div>`;
  root.hidden = false;
  const results = root.querySelector("[data-results]");
  const controls = root.querySelectorAll("[data-filter]");
  const state = () => Object.fromEntries([["tab",active], ...Array.from(controls, s => [s.dataset.filter,s.value])]);
  for (const control of controls) {
    control.value = filters[control.dataset.filter] || "";
    if (control.selectedIndex === -1) control.value = "";
    control.oninput = () => { chosen.clear(); draw(); };
  }
  const switcher = root.querySelector(".skills-switch");
  const toggle = root.querySelector("[data-toggle]");
  toggle.onclick = () => toggle.setAttribute("aria-expanded",String(root.classList.toggle("filters-open")));
  function changeView(tab) {
    active = tab;
    message.textContent = "";
    chosen.clear();
    draw();
  }
  switcher.onchange = () => changeView(switcher.value);
  for (const button of root.querySelectorAll("[data-tab]")) button.onclick = () => changeView(button.dataset.tab);
  root.querySelector("[data-new]").onclick = () => editRole();

  function dashboard() {
    const assigned = visible.filter(w => w.roleId);
    const cells = assigned.flatMap(w => w.cells);
    const ratio = rows => percent(rows.filter(c => c.ready).length,rows.length);
    const metric = (title,value,style="") => `<div class="${style}"><dt>${title}</dt><dd>${value}</dd></div>`;
    const departments = new Map();
    for (const w of assigned) {
      const key = departmentOf(w) || t.noDept;
      if (!departments.has(key)) departments.set(key,[]);
      departments.get(key).push(...w.cells);
    }
    const bar = (title,value,max,text) => `<div class="skill-bar-row"><span>${e(title)}</span><progress max="${max || 1}" value="${value}"></progress><b>${text}</b></div>`;
    const months = Array.from({length:6}, (_,i) => {
      const d = new Date(checkedAt);
      d.setUTCDate(1);
      d.setUTCMonth(d.getUTCMonth()+i-5);
      return {month:d.toISOString().slice(0,7), title:new Intl.DateTimeFormat(language,{month:"short",year:"numeric",timeZone:"UTC"}).format(d)};
    });
    const passes = assigned.flatMap(w => w.passes);
    const counts = months.map(m => passes.filter(v => v.startsWith(m.month)).length);
    return `<dl class="skill-metrics">
      ${metric(t.compliance,ratio(cells),"good")}
      ${metric(t.ready,`${assigned.filter(statuses.ready[1]).length} / ${assigned.length}`)}
      ${metric(t.noRole,visible.length-assigned.length)}
      ${metric(t.missing,cells.filter(c => c.canAssign).length)}
      ${metric(t.late,cells.filter(c=>c.overdue).length,"bad")}
      ${metric(t.checks,cells.filter(c=>c.practical && !c.ready).length)}
      ${metric(t.dueSoon,cells.filter(c=>c.expiring).length)}
    </dl>
    <div class="skill-charts"><section><h2>${t.byDept}</h2>
      ${[...departments].map(([dept,list]) => bar(dept,list.filter(c=>c.ready).length,list.length,ratio(list))).join("") || t.noRole}
    </section><section><h2>${t.trend}</h2>
      ${months.map((m,i) => bar(m.title,counts[i],Math.max(...counts),counts[i])).join("")}
    </section></div>`;
  }

  function cell(c) {
    if (!c) return `<td class="na">–</td>`;
    const color = c.digital === "Failed" || c.overdue || c.digital === "Expired" || c.practical === "Retry" ? "problem" :
      c.expiring || (!c.ready && c.digital === "Valid") ? "warning" : c.ready ? "done" : "open";
    return `<td class="${color}"><b>${labels[c.expiring ? "Expiring" : c.digital]}</b>
      ${c.validUntil && c.digital === "Valid" ? `<small>${labels.Until}: ${date(c.validUntil)}</small>` : ""}
      ${c.practical ? `<small>${labels.Practical}: ${labels[c.practical]}</small>` : ""}
      ${c.renewal ? `<small>${t.renewal}: ${labels[c.renewal]}</small>` : ""}
      ${!c.ready ? `<small>${c.overdue ? t.late : labels.Due}: ${date(c.dueAt)}</small>` : ""}</td>`;
  }

  function draw() {
    const f = state();
    switcher.value = active;
    root.dataset.view = active;
    const count = [...controls].filter(s => s.value).length;
    toggle.textContent = count ? filterTitle+" ("+count+")" : filterTitle;
    for (const b of root.querySelectorAll("[data-tab]")) b.setAttribute("aria-pressed",String(b.dataset.tab === active));
    root.querySelector(".skills-filters").hidden = active === "roles";
    if (active === "roles") {
      results.innerHTML = `<section class="skills-roles"><h2>${copy.competencies.roles} · ${roles.length}</h2>${roles.map(r => {
        const count = workers.filter(w => w.roleId === r.id).length;
        return `<article><div><h3>${e(r.name)}</h3><small>${p.navWorkers}: ${count}</small></div>
          <div>${r.requirements.map(rule=>`<div>${e(name(rule.courseId))} · ${t.days}: ${rule.days}${rule.practical ? " · "+labels.Practical:""}</div>`).join("")}</div>
          <div class="skills-commands"><button class="button secondary compact" data-edit="${r.id}">${t.edit}</button>
          ${!count ? `<button class="button secondary compact" data-remove="${r.id}">${t.remove}</button>`:""}
          <button class="button primary compact" data-place="${r.id}" ${workers.length?"":"disabled"}>${t.setRole}</button></div></article>`;
      }).join("")}</section>`;
      for (const btn of results.querySelectorAll("[data-edit]")) btn.onclick = () => editRole(roleMap.get(btn.dataset.edit));
      for (const btn of results.querySelectorAll("[data-remove]")) btn.onclick = () => removeRole(roleMap.get(btn.dataset.remove));
      for (const btn of results.querySelectorAll("[data-place]")) btn.onclick = () => place([],btn.dataset.place);
      return;
    }
    visible = workers.filter(w =>
      (!f.role || (w.roleId || "-") === f.role) && (!f.department || (w.department || "-") === f.department) &&
      (!f.location || (w.location || "-") === f.location) && (!f.status || statuses[f.status][1](w)) &&
      getWorkerName(w).toLocaleLowerCase(language).includes(f.query.trim().toLocaleLowerCase(language)));
    if (active === "dashboard") {
      results.innerHTML = dashboard();
      return;
    }
    const columns = courses.filter(c => visible.some(w => w.cells.some(cell => cell.courseId === c.id)));
    results.innerHTML = `<div class="skills-bar">
      <div class="skills-commands"><strong>${p.navWorkers}: ${visible.length}</strong>
      <button class="button secondary compact" data-position>${t.setRole}</button>
      <button class="button primary compact" data-review></button></div>
      <div class="skills-commands"><button class="history-link" data-excel>Excel</button>
      <button class="history-link" data-pdf>${copy.passport.print}</button></div></div>
      <div class="skills-table"><table><thead><tr><th><label><input type="checkbox" data-all>${p.recordWorker}</label></th>
        ${columns.map(c=>`<th>${e(name(c.id))}</th>`).join("")}</tr></thead>
      <tbody>${visible.map(w => `<tr><th><div><input type="checkbox" aria-label="${e(getWorkerName(w))}" data-worker="${w.id}">
        <div><a href="passport.html#${w.id}">${e(getWorkerName(w))}</a><small>${e(roleName(w))}</small>
        <small>${e([departmentOf(w),w.location].filter(Boolean).join(" · "))}</small></div></div></th>
        ${columns.map(c=>cell(w.cells.find(x=>x.courseId===c.id))).join("")}</tr>`).join("")}</tbody></table></div>
      ${visible.length?"":`<p>${p.emptyWorkers}</p>`}`;
    const all = results.querySelector("[data-all]");
    const position = results.querySelector("[data-position]");
    const review = results.querySelector("[data-review]");
    const selected = () => visible.filter(w => chosen.has(w.id));
    const suggestions = () => (chosen.size ? selected() : visible).flatMap(w =>
      w.cells.filter(c => c.canAssign).map(c => ({w,c})));
    function sync() {
      all.checked = chosen.size > 0 && chosen.size === visible.length;
      all.indeterminate = chosen.size > 0 && chosen.size < visible.length;
      position.disabled = !chosen.size;
      position.textContent = t.setRole + (chosen.size ? ` (${chosen.size})` : "");
      const count = suggestions().length;
      review.textContent = `${t.view} (${count})`;
      review.disabled = !count;
    }
    const boxes = results.querySelectorAll("[data-worker]");
    all.onchange = () => {
      chosen.clear();
      for (const box of boxes) {
        box.checked = all.checked;
        if (box.checked) chosen.add(box.dataset.worker);
      }
      sync();
    };
    for (const box of boxes) box.onchange = () => {
      if (box.checked) chosen.add(box.dataset.worker);
      else chosen.delete(box.dataset.worker);
      sync();
    };
    position.onclick = () => place(selected());
    review.onclick = () => reviewAssignments(suggestions());
    results.querySelector("[data-pdf]").onclick = () => window.print();
    const excel = results.querySelector("[data-excel]");
    excel.disabled = !visible.length;
    excel.onclick = async () => {
      excel.disabled = true;
      try {
        const response = await fetch(apiBaseUrl+"/api/competencies/export", {
          method:"POST",headers:{Authorization:"Bearer "+getAccessToken(),"Content-Type":"application/json"},
          body:JSON.stringify({workerIds:visible.map(w=>w.id),labels})
        });
        if (!response.ok) throw new Error();
        const link = document.createElement("a");
        link.href = URL.createObjectURL(await response.blob());
        link.download = "VR-Academy.xlsx";
        link.click();
        setTimeout(()=>URL.revokeObjectURL(link.href),1000);
      } catch { message.textContent = p.apiFallback; }
      finally { excel.disabled = false; }
    };
    sync();
  }

  function modal(title, fields, submitLabel, prepare) {
    const dialog = document.createElement("dialog");
    dialog.className = "history-dialog skills-dialog";
    dialog.setAttribute("aria-labelledby","skills-modal-title");
    dialog.innerHTML = `<header><h2 id="skills-modal-title">${title}</h2>
      <button class="button secondary" data-close type="button" aria-label="${copy.history.close}">&times;</button></header>
      <form>${fields}<p role="alert"></p><button type="submit" class="button primary">${submitLabel}</button></form>`;
    document.body.append(dialog);
    const form = dialog.querySelector("form");
    const submit = form.querySelector("[type=submit]");
    const close = dialog.querySelector("[data-close]");
    close.onclick = () => dialog.close();
    dialog.onclose = () => dialog.remove();
    form.onsubmit = async event => {
      event.preventDefault();
      const alert = form.querySelector("[role=alert]");
      const request = prepare(new FormData(form));
      if (typeof request === "string") { alert.textContent = request; return; }
      submit.disabled = close.disabled = true;
      dialog.oncancel = event => event.preventDefault();
      const response = await apiRequest(request.path,{method:request.method || "POST",auth:true,body:request.body});
      if (!dialog.open) return;
      dialog.oncancel = null;
      submit.disabled = close.disabled = false;
      if (!response.ok) {
        alert.textContent = response.code === "duplicate" ? t.duplicate :
          response.status === 409 ? t.conflict : response.status === 400 ? t.invalid : p.apiFallback;
        return;
      }
      dialog.close();
      await loadCompetencies(language,request.next || state());
      if (response.data?.count) message.textContent = p.assignTrainingSuccess.replace("{count}",response.data.count);
    };
    dialog.showModal();
    return form;
  }

  function editRole(role) {
    const form = modal(role ? t.edit : t.newRole,
      `<label>${t.role}<input name="roleName" value="${e(role?.name)}" required maxlength="100"></label>
      <strong>${t.requirements}</strong>
      <div class="skill-rules">${courses.map(c => {
        const rule = role?.requirements.find(r => r.courseId === c.id);
        return `<div><label><input type="checkbox" value="${c.id}" name="course" ${rule?"checked":""}>${e(name(c.id))}</label>
          <div class="skill-rule" ${rule?"":"hidden"}><label>${t.days}<input type="number" name="days-${c.id}" value="${rule?.days || 30}" min="1" max="365" required></label>
          <label><input type="checkbox" name="check-${c.id}" ${rule?.practical?"checked":""}>${labels.Practical}</label></div></div>`;
      }).join("")}</div>`, t.save, data => {
        const requirements = data.getAll("course").map(courseId=>({courseId,
          days:Number(data.get("days-"+courseId)),practical:data.has("check-"+courseId)}));
        if (!requirements.length) return p.assignCourseRequired;
        return {path:"/api/job-roles",body:{id:role?.id,revision:role?.revision,name:data.get("roleName"),requirements},next:{tab:"roles"}};
      });
    for (const checkbox of form.querySelectorAll("[name=course]")) {
      const rule = checkbox.closest("label").nextElementSibling;
      checkbox.onchange = () => {
        rule.hidden = !checkbox.checked;
        for (const field of rule.querySelectorAll("input")) field.disabled = !checkbox.checked;
      };
      checkbox.onchange();
    }
  }

  function removeRole(role) {
    modal(t.deleteQuestion,`<strong>${e(role.name)}</strong>`,t.remove,()=>({
      method:"DELETE",path:`/api/job-roles/${role.id}?revision=${role.revision}`,next:{tab:"roles"}
    }));
  }

  function place(group, roleId) {
    const picker = !group.length;
    const list = picker ? workers : group;
    const single = group.length === 1 ? group[0] : null;
    const form = modal(t.setRole,`<label>${t.role}<select name="role">${roleOptions}</select></label>
      <label>${labels.Location}<input name="site" maxlength="100" value="${e(single?.location)}"></label>
      <div class="skill-people">${list.map(w=>`<label><input type="checkbox" name="person" value="${w.id}" ${picker?"":"checked"}>
        <span>${e(getWorkerName(w))}<small>${e([roleName(w),departmentOf(w),w.location].filter(Boolean).join(" · "))}</small></span></label>`).join("")}</div>`,
      t.save,data => {
        const selected = new Set(data.getAll("person"));
        if (!selected.size) return t.invalid;
        const roleId = data.get("role") || null;
        return {path:"/api/worker-positions",method:"PUT",body:{roleId,
          location:single ? data.get("site") : data.get("site").trim() || null,
          workers:list.filter(w=>selected.has(w.id)).map(w=>({workerId:w.id,revision:w.revision}))},
          next:{tab:"matrix",role:roleId || "-"}};
      });
    if (!single && !roleId) {
      form.elements.role.insertAdjacentHTML("afterbegin",'<option disabled value="choose"></option>');
      form.elements.role.value = "choose";
      form.elements.role.required = true;
      form.elements.role.onchange = () => form.elements.role.setCustomValidity("");
      form.elements.role.setCustomValidity(t.invalid);
    } else form.elements.role.value = roleId || single?.roleId || "";
  }

  function reviewAssignments(items) {
    const day = value => {
      const d = new Date(value);
      return new Date(+d-d.getTimezoneOffset()*60000).toISOString().slice(0,10);
    };
    const min = day(Date.now());
    const max = day(Date.now()+365*86400000);
    const form = modal(t.view,`<div class="skill-assignments">${items.map(({w,c},i) =>
      `<div><label><input type="checkbox" name="select" value="${i}" checked><span>${e(getWorkerName(w))}<small>${e(name(c.courseId))}</small></span></label>
       <label>${labels.Due}<input type="date" min="${min}" max="${max}" name="due-${i}" required value="${day(c.dueAt)<min?min:day(c.dueAt)}"></label></div>`
    ).join("")}</div><strong data-sum></strong>`, t.confirm,data=>{
      const selection = data.getAll("select").map(i=>{
        const {w,c} = items[i];
        return {workerId:w.id,courseId:c.courseId,dueAt:new Date(data.get("due-"+i)+"T23:59:59").toISOString()};
      });
      if (!selection.length || selection.length > 500) return t.invalid;
      return {path:"/api/competencies/assign",body:{items:selection,totalCents:selection.length*priceCents,currency}};
    });
    const update = () => {
      const count = form.querySelectorAll("[name=select]:checked").length;
      form.querySelector("[data-sum]").textContent = `${t.total}: ${count} × ${money(1)} = ${money(count)}` + (count > 500 ? " (max. 500)" : "");
      form.querySelector("[type=submit]").disabled = !count || count>500;
    };
    for (const checkbox of form.querySelectorAll("[name=select]")) checkbox.onchange = () => {
      form.elements["due-"+checkbox.value].disabled = !checkbox.checked;
      update();
    };
    update();
  }

  draw();
}

window.addEventListener("storage", event => {
  if (!event.key || event.key === authStorageKey) location.reload();
});
window.addEventListener("pageshow", event => { if (event.persisted) location.reload(); });
