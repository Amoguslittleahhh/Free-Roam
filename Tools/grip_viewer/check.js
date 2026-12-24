// Compares the page's kinematics with the fits, and its touch map with a slow exact one.
//   python Tools/grip_viewer/export.py --ref ref.json && node Tools/grip_viewer/check.js ref.json
const fs = require('fs'), path = require('path'), here = f => path.join(__dirname, f);
const page = fs.readFileSync(here('index.html'), 'utf8'), Core = new Function(page.match(/\/\* <core>[\s\S]*?\/\* <\/core> \*\//)[0] + ';return Core')();
const data = JSON.parse(fs.readFileSync(here('grips.json'))), ref = JSON.parse(fs.readFileSync(process.argv[2])), hand = {}; for (const s of 'LR') hand[s] = new Core.Hand(data[0].hands[s]);

let worst = [0], n = 0;
for (const g of data.slice(1)) for (const [k, pose] of Object.entries(g.poses)) {
  const h = hand[k.slice(-1)], P = h.points(pose), v = ref[k]; n++;
  for (let i = 0; i < h.count; i++) { const e = Math.hypot(P[i * 3] - v[i * 3], P[i * 3 + 1] - v[i * 3 + 1], P[i * 3 + 2] - v[i * 3 + 2]) * 1000; if (e > worst[0]) worst = [e, k]; }
}
console.log(`kinematics: ${n} poses, worst point ${worst[0].toFixed(5)} mm (${worst[1]})`);

// which way plus goes on each hand
for (const s of 'LR') { const h = hand[s], z = () => ({ p: [0, 0, 0], q: [0, 0, 0, 1], ang: Array(15).fill(0), sp: [0, 0, 0, 0], cmc: [0, 0] }), tip = (f, p) => h.chain(p, f).pop(), dot = (a, b, c) => a.reduce((t, v, i) => t + (v - b[i]) * c[i], 0) * 1000, a = z(), b = z(), c = z(); a.sp[1] = 10; b.cmc[0] = 10; c.ang[6] = 10; console.log(s, 'tip toward the little finger, mm: spread +10', dot(tip(2, a), tip(2, z()), h.little).toFixed(1), ' thumb +10', dot(tip(0, b), tip(0, z()), h.little).toFixed(1)); }

// winding number of every skin point, the exact answer to "inside?"
const wind = (x, y, z, T) => { let w = 0; for (let o = 0; o < T.length; o += 9) { const a = [T[o] - x, T[o + 1] - y, T[o + 2] - z], b = [T[o + 3] - x, T[o + 4] - y, T[o + 5] - z], c = [T[o + 6] - x, T[o + 7] - y, T[o + 8] - z], la = Math.hypot(...a), lb = Math.hypot(...b), lc = Math.hypot(...c), d = (p, q) => p[0] * q[0] + p[1] * q[1] + p[2] * q[2]; w += Math.atan2(a[0] * (b[1] * c[2] - b[2] * c[1]) + a[1] * (b[2] * c[0] - b[0] * c[2]) + a[2] * (b[0] * c[1] - b[1] * c[0]), la * lb * lc + d(a, b) * lc + d(b, c) * la + d(c, a) * lb); } return w / (2 * Math.PI); };
for (const g of data.slice(1)) {
  const t0 = performance.now(), M = new Core.Metal(Core.soup(g.mesh)), built = performance.now() - t0; let ms = 0, wrong = 0, far = 0, all = 0, say = [];
  for (const hold of g.holds) for (const s of 'LR') {
    const k = hold[s]; if (!k || (say.some(x => x.startsWith(k + ' ')))) continue; const metal = hold.mesh ? new Core.Metal(Core.soup(hold.mesh)) : hold.only ? (() => { const T = Core.soup(g.mesh), out = []; let i = 0; for (const [n, c] of g.mesh.parts) for (let j = 0; j < c; j++, i++) if (n === hold.only) out.push(...T.slice(i * 9, i * 9 + 9)); return new Core.Metal(Float32Array.from(out)); })() : M;
    const h = hand[s], P = h.points(g.poses[k]), t = performance.now(), mm = metal.measure(P, h.part); ms = Math.max(ms, performance.now() - t);
    for (let i = 0; i < h.total; i++) { if (h.part[i] === -2) continue; all++; if ((wind(P[i * 3], P[i * 3 + 1], P[i * 3 + 2], metal.T) > .5) !== (mm[i] < 0)) { wrong++; if (Math.abs(mm[i]) > 1.5) far++; } }
    const r = Core.report(mm, h.part); say.push(`${k} deepest ${Math.max(...r.map(f => f.deep)).toFixed(1)}  ` + r.map((f, i) => 'TIMRLP'[i] + (f.deep > 1.5 ? '-' + f.deep.toFixed(1) : f.near.toFixed(1))).join(' '));
  }
  console.log(`${g.name}: built in ${built.toFixed(0)} ms, ${M.n} triangles; touch map at most ${ms.toFixed(0)} ms; inside/outside differs from the exact answer at ${wrong} of ${all} points, ${far} of them further than 1.5 mm from a surface`); if (process.argv.includes('-v')) console.log('   ' + say.join('\n   '));
}
