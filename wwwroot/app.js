// نوع العرض لكل حساس: gauge دائرة، bar شريط، num رقم، big رقم كبير
const SECTIONS = [
    {
        title: 'GPU', group: 'gpu', sensors: [
            ['temperature', 'Temperature', 'gauge'], ['usage', 'Usage', 'gauge'],
            ['power', 'Power', 'bar'], ['vramUsed', 'VRAM', 'bar'], ['fanSpeed', 'Fan Speed', 'bar'],
            ['coreClock', 'Core Clock', 'num'], ['memoryClock', 'Memory Clock', 'num']]
    },
    {
        title: 'CPU', group: 'cpu', sensors: [
            ['temperature', 'Temperature', 'gauge'], ['usage', 'Usage', 'gauge'],
            ['power', 'Power', 'bar'], ['clock', 'Clock', 'num']]
    },
    {
        title: 'RAM', group: 'ram', sensors: [
            ['used', 'Used', 'bar'], ['available', 'Available', 'num']]
    },
    {
        title: 'FPS', group: 'fps', sensors: [
            ['fps', 'Current', 'big'], ['low', '1% Low', 'big']]
    }
];

function buildGroups(d) {
    const ram = d.ramUsed;
    let available = null;
    if (ram && ram.value !== null) {
        available = { value: ram.max - ram.value, unit: ram.unit, max: ram.max };
    }
    return {
        gpu: d.gpu,
        cpu: d.cpu,
        ram: { used: ram, available: available },
        fps: {
            fps: d.fps,
            low: d.fps1Low && d.fps1Low.value !== null ? d.fps1Low : null
        }
    };
}

function fmt(v, unit) {
    if (v === null || v === undefined) return '—';
    return v.toFixed(unit === 'W' ? 1 : 0);
}

function unitText(s) {
    if (s.value === null) return '';
    return s.unit === 'C' ? '°C' : s.unit;
}

function percent(s) {
    if (s.value === null || !s.max) return 0;
    return Math.min(100, Math.max(0, s.value / s.max * 100));
}

// لون المؤشر: الحرارة فقط تتغير ألوانها
function level(s) {
    if (s.unit !== 'C' || s.value === null) return 'lvl-accent';
    if (s.value < 60) return 'lvl-ok';
    if (s.value < 80) return 'lvl-warn';
    return 'lvl-hot';
}

// ---------- 1) الهيكل: يُبنى مرة واحدة، والقيم فارغة ----------
function tileGauge(id, label) {
    return `
    <div class="tile gauge" data-id="${id}">
      <svg viewBox="0 0 100 100">
        <circle class="track" cx="50" cy="50" r="42"/>
        <circle class="arc" cx="50" cy="50" r="42" transform="rotate(-90 50 50)"/>
        <text x="50" y="50" class="gv"><tspan class="v"></tspan><tspan class="gu"></tspan></text>
      </svg>
      <div class="label">${label}</div>
    </div>`;
}

function tileBar(id, label) {
    return `
    <div class="tile bar-tile" data-id="${id}">
      <div class="row">
        <span class="label">${label}</span>
        <span class="val"><span class="v"></span><span class="unit"></span></span>
      </div>
      <div class="bar"><div class="fill"></div></div>
    </div>`;
}

function tileNum(id, label, extra) {
    return `
    <div class="tile num ${extra}" data-id="${id}">
      <div class="label">${label}</div>
      <div class="val"><span class="v"></span><span class="unit"></span></div>
    </div>`;
}

const TILES = {
    gauge: tileGauge,
    bar: tileBar,
    num: function (id, l) { return tileNum(id, l, ''); },
    big: function (id, l) { return tileNum(id, l, 'big'); }
};

// قائمة الحساسات المتاحة الآن
function collect(d) {
    const groups = buildGroups(d);
    const list = [];
    for (const sec of SECTIONS) {
        const g = groups[sec.group];
        for (const [key, label, type] of sec.sensors) {
            const s = g ? g[key] : null;
            if (s) list.push({ id: sec.group + '.' + key, label: label, type: type, sec: sec, s: s });
        }
    }
    return list;
}

function buildStructure(list) {
    let html = '';
    for (const sec of SECTIONS) {
        let tiles = '';
        for (const it of list) {
            if (it.sec === sec) tiles += TILES[it.type](it.id, it.label);
        }
        if (!tiles) tiles = '<div class="label empty">No sensors enabled</div>';
        html += `<section class="sec-${sec.group}"><h2>${sec.title}</h2><div class="tiles">${tiles}</div></section>`;
    }
    document.getElementById('app').innerHTML = html;
}

// ---------- 2) التحديث: يغيّر القيم فقط ----------
function updateTile(it) {
    const el = document.querySelector('[data-id="' + it.id + '"]');
    const s = it.s;

    let text = fmt(s.value, s.unit);
    if (it.type === 'bar' && s.value !== null && s.unit === 'MB') {
        text += ' / ' + s.max.toFixed(0);
    }
    el.querySelector('.v').textContent = text;
    (el.querySelector('.unit') || el.querySelector('.gu')).textContent = unitText(s);

    el.classList.remove('lvl-ok', 'lvl-warn', 'lvl-hot', 'lvl-accent');
    el.classList.add(level(s));

    const arc = el.querySelector('.arc');
    if (arc) arc.style.strokeDasharray = (percent(s) * 2.64).toFixed(1) + ' 264';
    const fill = el.querySelector('.fill');
    if (fill) fill.style.width = percent(s).toFixed(1) + '%';
}

let signature = null;   // بصمة الحساسات المتاحة: إن تغيّرت نعيد بناء الهيكل
let pendingSig = null;
let pendingCount = 0;

function showData(d) {
    const list = collect(d);
    const sig = list.map(function (it) { return it.id; }).join(',');

    if (sig !== signature) {
        pendingCount = sig === pendingSig ? pendingCount + 1 : 1;
        pendingSig = sig;
        if (signature !== null && pendingCount < 3) return; // ننتظر حتى يثبت التغيير
        buildStructure(list);
        signature = sig;
    }
    pendingSig = null;
    list.forEach(updateTile);
}

// ---------- 3) حالة الاتصال ----------
const ERRORS = {
    afterburner_not_running: 'MSI Afterburner is not running',
    afterburner_stale: 'MSI Afterburner stopped updating',
    invalid_data: 'MSI Afterburner returned unreadable data'
};
let lastOk = null;

function pad(n) { return (n < 10 ? '0' : '') + n; }
function timeText(t) {
    return pad(t.getHours()) + ':' + pad(t.getMinutes()) + ':' + pad(t.getSeconds());
}

function setStatus(online, text) {
    const st = document.getElementById('status');
    st.className = 'status ' + (online ? 'online' : 'offline');
    st.textContent = text;
    document.getElementById('app').classList.toggle('stale', !online);
    document.getElementById('updated').textContent =
        lastOk ? 'Last update ' + timeText(lastOk) + ' · every ' + (intervalMs / 1000) + 's' : '';
}
// ---------- 4) الاستطلاع الدوري (polling) ----------
let intervalMs = 1000;

async function loadConfig() {
    try {
        const res = await fetch('/api/config');
        const cfg = await res.json();
        if (cfg.refreshIntervalMs) intervalMs = cfg.refreshIntervalMs;
    } catch (e) { /* نبقي القيمة الافتراضية */ }

    // أولوية أعلى: الرابط، مثل /?interval=3000
    const q = parseInt(new URLSearchParams(window.location.search).get('interval'), 10);
    if (q >= 500 && q <= 60000) intervalMs = q;
}

function fetchSnapshot() {
    const request = fetch('/api/snapshot').then(function (res) {
        if (!res.ok) throw new Error('HTTP ' + res.status);
        return res.json();
    });
    const timeout = new Promise(function (_, reject) {
        setTimeout(function () { reject(new Error('timeout')); }, 3000);
    });
    return Promise.race([request, timeout]);
}

let badReads = 0;

async function poll() {
    let delay = intervalMs;
    try {
        const d = await fetchSnapshot();
        badReads = d.error === 'invalid_data' ? badReads + 1 : 0;

        if (d.connected) {
            lastOk = new Date();
            showData(d);
            setStatus(true, 'Connected');
        } else if (badReads === 0 || badReads >= 3) {
            setStatus(false, ERRORS[d.error] || 'PC disconnected');
            delay = Math.max(intervalMs, 2000);
        }
    } catch (e) {
        setStatus(false, 'Dashboard server unreachable');
        delay = Math.max(intervalMs, 2000);
    }
    setTimeout(poll, delay);
}
loadConfig().then(poll);
setInterval(loadConfig, 5000);   //إعادة تحميل الإعدادات 

document.querySelector('.logo').addEventListener('click', function () {
  const el = document.documentElement;
  const request = el.requestFullscreen || el.webkitRequestFullscreen;
  const leave = document.exitFullscreen || document.webkitExitFullscreen;
  const isFull = document.fullscreenElement || document.webkitFullscreenElement;
  if (isFull) leave.call(document);
  else if (request) request.call(el);
});