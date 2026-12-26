(() => {
  "use strict";
  const byId = id => document.getElementById(id);
  const scene = byId("scene");
  const image = scene.querySelector("img");
  const start = byId("start");
  const notice = byId("notice");
  const cursor = byId("cursor");
  const track = action => window.trackChallenge?.(action);
  const width = 1536, height = 1024;

  // Marker centers and hit areas use the original warehouse illustration's coordinates.
  const hazards = [
    [374, 196, "M318 135 L388 147 442 198 416 265 305 234 Z"],
    [1298, 359, "M1247 168 H1407 V460 H1199 V342 H1218 V294 H1247 Z"],
    [314, 807, "M135 680 H243 L288 755 400 770 539 810 514 905 290 886 171 837 176 790 124 769 Z"],
    [1309, 542, "M1175 545 L1214 540 1231 511 1408 486 1435 559 1244 604 1177 579 Z"],
    [1283, 738, "M1076 936 L1052 803 1145 768 1153 718 1330 706 1356 652 1466 633 1492 576 1536 563 1536 656 1416 717 1409 748 1325 766 1307 818 1183 850 1179 935 Z"],
  ].map(([x, y, path]) => ({ x, y, path: new Path2D(path) }));
  const hitTest = document.createElement("canvas").getContext("2d");
  hitTest.lineJoin = "round";
  const found = new Set();
  let phase = "ready", deadline, interval, feedbackTimeout;
  let aimX, aimY, copy;
  const score = () => found.size + " / " + hazards.length;
  const position = (node, x, y) => {
    node.style.left = (100 * x / width) + "%";
    node.style.top = (100 * y / height) + "%";
  };
  function render() {
    const done = phase === "done";
    document.body.dataset.phase = phase;
    scene.disabled = phase !== "playing";
    byId("intro").hidden = start.hidden = phase !== "ready";
    byId("results").hidden = !done;
    byId("headline").textContent = done ? (found.size === hazards.length ? copy.win : copy.end) : copy.title;
    byId("score").textContent = score();
    const markers = byId("markers"), answers = byId("answers"), meter = byId("meter");
    markers.replaceChildren();
    answers.replaceChildren();
    meter.replaceChildren();
    const order = [...found, ...hazards.filter(item => !found.has(item))];
    order.forEach((item, index) => {
      const hit = found.has(item);
      const segment = document.createElement("span");
      if (hit) segment.className = "hit";
      meter.append(segment);
      if (!hit && !done) return;
      const marker = document.createElement("span");
      const row = document.createElement("li");
      const number = document.createElement("b");
      marker.className = row.className = hit ? "hit" : "miss";
      marker.textContent = number.textContent = index + 1;
      position(marker, item.x, item.y);
      markers.append(marker);
      row.append(number, copy.risks[hazards.indexOf(item)]);
      if (!hit) {
        const missed = document.createElement("small");
        missed.textContent = copy.missed;
        row.append(missed);
      }
      answers.append(row);
    });
  }

  function translate() {
    copy = hazardCopy[document.documentElement.lang] || hazardCopy.en;
    document.title = copy.title + " | VR Academy";
    document.querySelector('meta[name="description"]').content = copy.intro;
    for (const id of ["found", "intro", "team"]) byId(id).textContent = copy[id];
    byId("location").textContent = copy.place;
    for (const id of ["start", "share", "retry"]) byId(id).querySelector("span").textContent = copy[id];
    for (const [id, label] of [["copy", copy.copy], ["download", copy.card]]) {
      byId(id).title = label;
      byId(id).setAttribute("aria-label", label);
    }
    scene.setAttribute("aria-description", copy.keys);
    byId("manual").setAttribute("aria-label", copy.copy);
    notice.textContent = image.complete && !image.naturalWidth ? copy.error : "";
    render();
  }
  document.querySelector("[data-language-select]").addEventListener("change", translate);
  translate();
  function ready() {
    start.disabled = !image.naturalWidth;
    notice.textContent = start.disabled ? copy.error : "";
  }
  image.addEventListener("load", ready);
  image.addEventListener("error", ready);
  if (image.complete) ready();

  function tick() {
    if (phase !== "playing") return;
    const seconds = Math.max(0, Math.ceil((deadline - performance.now()) / 1000));
    byId("time").textContent = seconds === 60 ? "01:00" : "00:" + String(seconds).padStart(2, "0");
    document.querySelector(".clock").classList.toggle("urgent", seconds > 0 && seconds <= 10);
    if (seconds && found.size !== hazards.length) return;
    clearInterval(interval);
    clearTimeout(feedbackTimeout);
    cursor.hidden = true;
    notice.textContent = "";
    phase = "done";
    render();
    track("finish");
    byId("share").focus({ preventScroll: true });
  }
  function play() {
    if (phase === "playing" || start.disabled) return;
    found.clear();
    phase = "playing";
    aimX = width / 2;
    aimY = height / 2;
    byId("manual").hidden = true;
    notice.textContent = "";
    render();
    scene.focus({ preventScroll: true });
    document.querySelector(".heading").scrollIntoView({ block: "nearest", behavior: "instant" });
    deadline = performance.now() + 60000;
    tick();
    interval = setInterval(tick, 150);
    track("start");
  }
  start.addEventListener("click", play);
  byId("retry").addEventListener("click", play);
  document.addEventListener("visibilitychange", tick);
  window.addEventListener("pageshow", tick);

  function choose(x, y) {
    tick();
    if (phase !== "playing") return;
    const target = hazards.find(({path}) => hitTest.isPointInPath(path, x, y) || hitTest.isPointInStroke(path, x, y));
    if (found.has(target)) return;
    clearTimeout(feedbackTimeout);
    notice.textContent = "";
    if (target) {
      found.add(target);
      render();
    } else {
      deadline -= 3000;
      const miss = document.createElement("span");
      miss.className = "miss";
      miss.textContent = "−3";
      position(miss, x, y);
      byId("markers").append(miss);
      feedbackTimeout = setTimeout(() => miss.remove(), 650);
    }
    tick();
  }
  scene.addEventListener("click", event => {
    const bounds = scene.getBoundingClientRect();
    hitTest.lineWidth = Math.min(68, 16 * width / bounds.width);
    if (event.detail === 0) return choose(aimX, aimY);
    cursor.hidden = true;
    choose((event.clientX - bounds.left) * width / bounds.width, (event.clientY - bounds.top) * height / bounds.height);
  });
  scene.addEventListener("keydown", event => {
    if (!["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown"].includes(event.key)) return;
    event.preventDefault();
    aimX = Math.max(0, Math.min(width, aimX + (event.key === "ArrowRight" ? 36 : event.key === "ArrowLeft" ? -36 : 0)));
    aimY = Math.max(0, Math.min(height, aimY + (event.key === "ArrowDown" ? 36 : event.key === "ArrowUp" ? -36 : 0)));
    position(cursor, aimX, aimY);
    cursor.hidden = false;
  });

  const shareUrl = "https://vracademy.io/challenge/?utm_source=peer&utm_medium=referral&utm_campaign=warehouse_challenge";
  const shareText = () => "VR Academy | " + copy.place + " · " + copy.found + ": " + score() + ". " + copy.invite;
  async function copyResult() {
    const value = shareText() + " " + shareUrl;
    try {
      await navigator.clipboard.writeText(value);
      notice.textContent = copy.copied;
      track("copy");
    } catch {
      const manual = byId("manual");
      manual.value = value;
      manual.hidden = false;
      manual.select();
    }
  }
  byId("copy").addEventListener("click", copyResult);
  byId("share").addEventListener("click", async () => {
    if (navigator.share) {
      try {
        await navigator.share({ title: document.title, text: shareText(), url: shareUrl });
        track("share");
        return;
      } catch (error) {
        if (error.name === "AbortError") return;
      }
    }
    await copyResult();
  });
  byId("download").addEventListener("click", () => {
    const canvas = document.createElement("canvas");
    canvas.width = 1200;
    canvas.height = 630;
    const ctx = canvas.getContext("2d");
    ctx.fillStyle = "#132b32";
    ctx.fillRect(0, 0, 1200, 630);
    // Local file previews cannot export an image-backed canvas in all browsers.
    const withImage = location.protocol !== "file:";
    if (withImage) ctx.drawImage(image, 425, 125, 550, 800, 767, 0, 433, 630);
    const center = withImage ? 384 : 600;
    ctx.textAlign = "center";
    function line(text, size, y, color = "#ffffff") {
      ctx.fillStyle = color;
      ctx.font = "bold " + size + "px Arial, sans-serif";
      ctx.fillText(text, center, y, 685);
    }
    ctx.direction = "ltr";
    line("VR Academy", 40, 84);
    line(score(), 146, 290, "#71e6cd");
    ctx.direction = document.documentElement.dir;
    line(copy.place + " · " + copy.found, 36, 370);
    line(copy.invite, 31, 465);
    ctx.direction = "ltr";
    line("vracademy.io/challenge", 32, 560, "#71e6cd");
    const link = document.createElement("a");
    link.download = "VR-Academy-Challenge.png";
    link.href = canvas.toDataURL("image/png");
    link.click();
    track("download");
  });
})();
