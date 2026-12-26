(() => {
  "use strict";

  const id = "G-H0FD4MKEYC";
  const storageKey = "vracademy.analytics.v1";
  const screens = { "/": "Home", "/index.html": "Home", "/pricing.html": "Pricing", "/certificates.html": "Certificates" };
  screens["/challenge/"] = screens["/challenge/index.html"] = "Safety Challenge";
  const copy = {
    en: ["Analytics cookies", "May we use Google Analytics to measure visits to our public pages and clicks on demos and contact links?", "Allow", "Decline"],
    sr: ["Analitički kolačići", "Da li dozvoljavate da pomoću Google Analytics merimo posete javnim stranicama i klikove na demo snimke i kontakt?", "Dozvoli", "Odbij"],
    de: ["Analyse-Cookies", "Dürfen wir mit Google Analytics Besuche auf unseren öffentlichen Seiten und Klicks auf Demo- und Kontaktlinks messen?", "Erlauben", "Ablehnen"],
    es: ["Cookies de análisis", "¿Podemos usar Google Analytics para medir visitas a páginas públicas y clics en enlaces de demostración y contacto?", "Permitir", "Rechazar"],
    fr: ["Cookies de mesure d’audience", "Acceptez-vous que Google Analytics mesure les visites sur nos pages publiques et les clics sur les liens de démo et de contact ?", "Accepter", "Refuser"],
    pt: ["Cookies de análise", "Podemos usar o Google Analytics para medir visitas às páginas públicas e cliques em links de demonstração e contato?", "Permitir", "Recusar"],
    ar: ["ملفات تعريف الارتباط للتحليلات", "هل تسمح لنا باستخدام Google Analytics لقياس زيارات الصفحات العامة والنقرات على روابط العروض والتواصل؟", "السماح", "الرفض"],
    zh: ["分析 Cookie", "是否允许使用 Google Analytics 统计公共页面访问量以及演示和联系链接的点击量？", "允许", "拒绝"],
    ja: ["アクセス解析用 Cookie", "Google Analytics で公開ページの訪問数と、デモやお問い合わせリンクのクリック数を計測してもよろしいですか？", "許可する", "拒否する"],
    hi: ["विश्लेषण कुकी", "क्या हम सार्वजनिक पेजों पर विज़िट और डेमो व संपर्क लिंक पर क्लिक मापने के लिए Google Analytics का उपयोग कर सकते हैं?", "अनुमति दें", "अस्वीकार करें"],
  };

  window.initMarketingAnalytics = () => {
    if (location.protocol !== "https:" || !["vracademy.io", "www.vracademy.io"].includes(location.hostname) ||
        !Object.hasOwn(screens, location.pathname) || document.querySelector(".analytics-consent")) return;
    const footer = document.querySelector(".site-footer");
    if (!footer) return;

    let loaded = false;
    let choice;
    const readChoice = () => {
      try { return localStorage.getItem(storageKey); } catch { return choice; }
    };
    const panel = document.createElement("section");
    panel.className = "analytics-consent";
    const message = document.createElement("p");
    const button = () => Object.assign(document.createElement("button"), { type: "button" });
    const allow = button(), decline = button(), settings = button();
    settings.className = "analytics-settings";
    panel.append(message, allow, decline);
    footer.append(settings);
    document.body.append(panel);
    const translate = () => {
      const [title, body, yes, no] = copy[document.documentElement.lang] || copy.en;
      settings.textContent = title;
      panel.setAttribute("aria-label", title);
      message.textContent = body;
      allow.textContent = yes;
      decline.textContent = no;
    };
    translate();
    new MutationObserver(translate).observe(document.documentElement, { attributes: true, attributeFilter: ["lang"] });

    const startTag = () => {
      if (loaded) return;
      loaded = true;
      window.dataLayer = window.dataLayer || [];
      window.gtag = function () { window.dataLayer.push(arguments); };
      window.gtag("consent", "default", { analytics_storage: "denied", ad_storage: "denied", ad_user_data: "denied", ad_personalization: "denied" });
      window.gtag("consent", "update", { analytics_storage: "granted" });
      window.gtag("js", new Date());

      // Preserve campaign attribution without passing arbitrary query strings or private referrer paths.
      const campaign = {};
      const query = new URLSearchParams(location.search);
      for (const [key, field] of Object.entries({ source: "source", medium: "medium", campaign: "name", term: "term", content: "content" })) {
        const value = query.get("utm_" + key);
        if (value && /^[a-z0-9 _-]{1,80}$/i.test(value)) campaign["campaign_" + field] = value;
      }
      const referrer = document.referrer && new URL(document.referrer).origin;
      window.gtag("config", id, {
        ...campaign, page_location: location.origin + location.pathname,
        page_referrer: referrer || "", page_title: "VR Academy | " + screens[location.pathname],
        allow_google_signals: false, allow_ad_personalization_signals: false, cookie_domain: "vracademy.io",
      });
      const tag = document.createElement("script");
      tag.async = true;
      tag.referrerPolicy = "no-referrer";
      tag.src = "https://www.googletagmanager.com/gtag/js?id=" + id;
      document.head.append(tag);
    };
    const apply = value => {
      choice = value;
      window["ga-disable-" + id] = value !== "allow";
      panel.hidden = value === "allow" || value === "decline";
      if (value === "allow") startTag();
      else if (loaded) {
        window.gtag("consent", "update", { analytics_storage: "denied" });
        for (const name of ["_ga", "_ga_" + id.slice(2)]) {
          document.cookie = name + "=; Max-Age=0; Path=/; Domain=vracademy.io; Secure";
        }
        // Discard the running third-party tag as well as disabling future loads.
        location.reload();
      }
    };
    const choose = value => {
      try { localStorage.setItem(storageKey, value); } catch { /* This visit only. */ }
      apply(value);
      settings.focus({ preventScroll: true });
    };
    allow.onclick = () => choose("allow");
    decline.onclick = () => choose("decline");
    settings.onclick = () => { panel.hidden = false; decline.focus(); };
    window.addEventListener("storage", event => { if (!event.key || event.key === storageKey) apply(readChoice()); });
    window.addEventListener("pageshow", event => { if (event.persisted) apply(readChoice()); });
    document.addEventListener("click", event => {
      if (choice !== "allow") return;
      const link = event.target.closest?.("a");
      const name = link?.matches("[data-challenge-link]") ? "challenge_click" :
        link?.matches("[data-challenge-demo]") ? "challenge_demo_click" :
        link?.matches(".scenario-demo-link") ? "demo_click" :
        link?.protocol === "mailto:" ? "contact_click" : null;
      if (name) window.gtag("event", name, { send_to: id });
    });
    if (screens[location.pathname] === "Safety Challenge") {
      window.trackChallenge = action => {
        if (choice === "allow" && ["start", "finish", "share", "copy", "download"].includes(action)) {
          window.gtag("event", "challenge_" + action, { send_to: id });
        }
      };
    }
    apply(readChoice());
  };
})();
