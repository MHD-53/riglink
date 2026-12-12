// نوع العرض لكل حساس: gauge دائرة، bar شريط، num رقم، big رقم كبير
const SECTIONS = [
    {
        title: 'GPU', group: 'gpu', sensors: [
            ['temperature', 'Temperature', 'gauge'], ['usage', 'Usage', 'gauge'],
            ['power', 'Power', 'bar'], ['vramUsed', 'VRAM', 'bar'],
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
            ['fps', 'FPS', 'big'], ['low', '1% Low', 'big']]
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
        fps: { fps: d.fps, low: d.fps1Low }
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

function tileGauge(label, s) {
    const dash = (percent(s) * 2.64).toFixed(1); // المحيط = 2π × 42 ≈ 264
    return `
    <div class="tile gauge ${level(s)}">
      <svg viewBox="0 0 100 100">
        <circle class="track" cx="50" cy="50" r="42"/>
        <circle class="arc" cx="50" cy="50" r="42"
                transform="rotate(-90 50 50)" stroke-dasharray="${dash} 264"/>
        <text x="50" y="50" class="gv">${fmt(s.value, s.unit)}<tspan class="gu">${unitText(s)}</tspan></text>
      </svg>
      <div class="label">${label}</div>
    </div>`;
}

function tileBar(label, s) {
    let text = fmt(s.value, s.unit);
    if (s.value !== null && s.unit === 'MB') text += ' / ' + s.max.toFixed(0);
    return `
    <div class="tile bar-tile ${level(s)}">
      <div class="row">
        <span class="label">${label}</span>
        <span class="val">${text}<span class="unit">${unitText(s)}</span></span>
      </div>
      <div class="bar"><div class="fill" style="width:${percent(s).toFixed(1)}%"></div></div>
    </div>`;
}

function tileNum(label, s, extra) {
    return `
    <div class="tile num ${extra || ''}">
      <div class="label">${label}</div>
      <div class="val">${fmt(s.value, s.unit)}<span class="unit">${unitText(s)}</span></div>
    </div>`;
}

const TILES = {
    gauge: tileGauge,
    bar: tileBar,
    num: function (l, s) { return tileNum(l, s, ''); },
    big: function (l, s) { return tileNum(l, s, 'big'); }
};

function render(d) {
    const status = document.getElementById('status');
    status.className = 'status ' + (d.connected ? 'online' : 'offline');
    status.textContent = d.connected ? 'Connected' : 'Disconnected: ' + d.error;
    if (!d.connected) return;

    const groups = buildGroups(d);
    let html = '';
    for (const sec of SECTIONS) {
        const g = groups[sec.group];
        let tiles = '';
        for (const [key, label, type] of sec.sensors) {
            const s = g ? g[key] : null;
            if (!s) continue; // حساس مفقود: لا بطاقة
            tiles += TILES[type](label, s);
        }
        if (tiles) {
            html += `<section class="sec-${sec.group}"><h2>${sec.title}</h2><div class="tiles">${tiles}</div></section>`;
        }
    }
    document.getElementById('app').innerHTML = html;
}

async function load() {
    const res = await fetch('/api/snapshot');
    render(await res.json());
}
load();