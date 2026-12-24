// The grip page's own Core (Tools/grip_viewer/index.html) for the fitter.
//   node core6.js grid  <tris.f32> <out.f32> x0 y0 z0 nx ny nz vox [workers]   signed millimetres on a grid, z fastest
//   node core6.js points <jobs.json>      [{tris,points,out}] -> signed millimetres for every point
const fs = require('fs'), path = require('path'), os = require('os'), { Worker, isMainThread, workerData, parentPort } = require('worker_threads');
try { os.setPriority(19); } catch (e) {}
const page = fs.readFileSync(path.join(__dirname, '../../Tools/grip_viewer/index.html'), 'utf8'), Core = new Function(page.match(/\/\* <core>[\s\S]*?\/\* <\/core> \*\//)[0] + ';return Core')();
const f32 = f => { const b = fs.readFileSync(f); return new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.length)); };
if (!isMainThread) {
  const { tris, lo, n, vox, buf, next } = workerData, M = new Core.Metal(f32(tris)), out = new Float32Array(buf), turn = new Int32Array(next);
  for (let i; (i = Atomics.add(turn, 0, 1)) < n[0];) for (let j = 0; j < n[1]; j++) for (let k = 0; k < n[2]; k++) {
    const x = lo[0] + i * vox, y = lo[1] + j * vox, z = lo[2] + k * vox, d = M.distance(x, y, z) * 1000; out[(i * n[1] + j) * n[2] + k] = d < 25 && M.inside(x, y, z) ? -d : d;
  }
  parentPort.postMessage(1);
} else if (process.argv[2] === 'grid') {
  const a = process.argv, lo = a.slice(5, 8).map(Number), n = a.slice(8, 11).map(Number), vox = +a[11], buf = new SharedArrayBuffer(n[0] * n[1] * n[2] * 4), next = new SharedArrayBuffer(4); let left = +(a[12] || 4);
  for (let w = left; w > 0; w--) new Worker(__filename, { workerData: { tris: a[3], lo, n, vox, buf, next } }).on('message', () => { if (!--left) fs.writeFileSync(a[4], Buffer.from(buf)); });
} else if (process.argv[2] === 'points') {
  const metal = new Map();
  for (const j of JSON.parse(fs.readFileSync(process.argv[3]))) { if (!metal.has(j.tris)) metal.set(j.tris, new Core.Metal(f32(j.tris))); const P = f32(j.points); fs.writeFileSync(j.out, Buffer.from(metal.get(j.tris).measure(P, new Int8Array(P.length / 3)).buffer)); }
}
