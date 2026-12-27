"""Uploads commits to GitHub without hogging the connection: git talks through a local tunnel that limits its speed.
Usage: python Tools/slow_push.py <commit> [<commit> ...]      (pushed in that order to master-build)
The line's ping decides the speed: it starts only when ping is good, speeds up while it stays good, backs off when it rises, and stops when it stays bad.
Nothing is sent while a game (GAMES) runs; the ceiling is 100 KB/s otherwise. Write a number (KB/s) into _work/push_speed.txt to override, 0 pauses.
Progress: _work/push_status.txt"""
# FAST=1 in the environment: as fast as the line goes (six files at once, no limit, no pause for games); only when the user asks for it
import socket, threading, subprocess, sys, time, os, ctypes, re
try: ctypes.windll.kernel32.SetPriorityClass(ctypes.windll.kernel32.GetCurrentProcess(), 0x40)
except Exception: pass
GAMES = ("robloxplayerbeta.exe",); GAMING, IDLE = 0, 100; NOWIN = 0x08000000
FAST = os.environ.get('FAST') == '1'; rate = 6000.0; sent = 0; tokens = 0.0; lock = threading.Lock()
GOOD, BAD = 150, 300; FLOOR = 6; ping_ms = 9999; bad_since = good_since = None; cap = 0
def playing():   # a game of GAMES with a real window (also a minimised one); Roblox closed to the tray keeps running with an empty window and does not count
    from ctypes import wintypes as w
    out = subprocess.run(['tasklist', '/fo', 'csv', '/nh'], capture_output=True, text=True, creationflags=NOWIN).stdout.lower(); pids = {int(l.split('","')[1]) for l in out.splitlines() if l.startswith(tuple('"' + g for g in GAMES))}
    if not pids: return False
    u = ctypes.windll.user32; hit = []
    def each(h, _):
        pid = w.DWORD(); u.GetWindowThreadProcessId(h, ctypes.byref(pid)); r = w.RECT(); u.GetWindowRect(h, ctypes.byref(r))
        if pid.value in pids and u.IsWindowVisible(h) and (u.IsIconic(h) or r.right - r.left > 100): hit.append(h)
        return True
    u.EnumWindows(ctypes.WINFUNCTYPE(w.BOOL, w.HWND, w.LPARAM)(each), 0); return bool(hit)
def measure():   # median of 3 small pings, 9999 when lost
    t = subprocess.run(['ping', '-n', '3', '-w', '2000', '1.1.1.1'], capture_output=True, text=True, creationflags=NOWIN).stdout; v = sorted(int(x) for x in re.findall(r'time[=<](\d+)ms', t)); v += [9999] * (3 - len(v)); return v[1]
def watch():
    global rate, ping_ms, bad_since, good_since, cap
    while True:
        try:
            v = open('_work/push_speed.txt').read().strip() if os.path.exists('_work/push_speed.txt') else ''
            cap = float(v) if v else GAMING if playing() else IDLE
            ping_ms = measure(); now = time.time(); k = rate / 1000
            if ping_ms <= GOOD: k = k * 1.25 + 1; bad_since = None; good_since = good_since or now
            else: k *= .5 if ping_ms > BAD else .8; good_since = None; bad_since = (bad_since or now) if ping_ms > BAD else None
            rate = min(max(k, FLOOR), cap) * 1000
        except Exception: rate = FLOOR * 1000
        time.sleep(6)
def line_ok(): return FAST or cap > 0 and good_since is not None and time.time() - good_since > 20
def line_bad(): return not FAST and (cap <= 0 or (bad_since is not None and time.time() - bad_since > 60))
def refill():
    global tokens; last = time.time()
    while True:
        time.sleep(.05); now = time.time()
        with lock: tokens = min(tokens + rate * (now - last), max(rate * .15, 0))
        last = now
def take(n):   # waits until n bytes may be sent
    global tokens, sent
    while True:
        with lock:
            if tokens >= n or (rate > 0 and tokens >= rate * .14): tokens -= n; sent += n; return
        time.sleep(.02)
def count(n):
    global sent
    with lock: sent += n
def pipe(a, b, limit):
    try:
        while True:
            d = a.recv(4096 if limit else 65536)
            if not d: break
            if limit and FAST: count(len(d))
            elif limit: take(len(d))
            b.sendall(d)
    except OSError: pass
    for s in (a, b):
        try: s.shutdown(socket.SHUT_RDWR)
        except OSError: pass
def client(c):
    try:
        h = b''
        while b'\r\n\r\n' not in h:
            d = c.recv(4096)
            if not d: return
            h += d
        m, target, _ = h.split(b'\r\n')[0].split(b' ', 2)
        if m != b'CONNECT': c.sendall(b'HTTP/1.1 405 no\r\n\r\n'); return
        host, port = target.decode().rsplit(':', 1); r = socket.create_connection((host, int(port)), 30); r.settimeout(None); FAST or r.setsockopt(socket.SOL_SOCKET, socket.SO_SNDBUF, 16384)
        c.sendall(b'HTTP/1.1 200 ok\r\n\r\n'); threading.Thread(target=pipe, args=(r, c, False), daemon=True).start(); pipe(c, r, True)
    except Exception: pass
    finally:
        try: c.close()
        except OSError: pass
srv = socket.socket(); srv.bind(('127.0.0.1', 0)); srv.listen(32); port = srv.getsockname()[1]   # this PC only
def serve():
    while True: threading.Thread(target=client, args=(srv.accept()[0],), daemon=True).start()
for f in (watch, refill, serve): threading.Thread(target=f, daemon=True).start()
def status(msg): open('_work/push_status.txt', 'w').write(f'{time.strftime("%H:%M:%S")} {msg} | sent {sent / 1e6:.1f} MB this run | limit {rate / 1000:.0f} KB/s | ping {ping_ms} ms\n')
for n, c in enumerate(sys.argv[1:], 1):
    ok = False
    attempt = 0
    while attempt < 60:
        while not line_ok(): status(f'stage {n}: waiting for a good line'); time.sleep(5)
        attempt += 1; stopped = False
        log = open('_work/push.log', 'w'); env = dict(os.environ, GIT_LFS_PROGRESS=os.path.abspath('_work/lfs_progress.txt'))
        p = subprocess.Popen(['git', '-c', f'http.proxy=http://127.0.0.1:{port}', '-c', f'lfs.concurrenttransfers={6 if FAST else 1}', '-c', 'lfs.activitytimeout=300', '-c', 'lfs.transfer.maxretries=20', 'push', 'origin', f'{c}:refs/heads/master-build'], stdout=log, stderr=log, env=env, creationflags=NOWIN)
        while p.poll() is None: status(f'stage {n}/{len(sys.argv) - 1} attempt {attempt}'); time.sleep(5); stopped = stopped or line_bad(); stopped and subprocess.run(['taskkill', '/f', '/t', '/pid', str(p.pid)], capture_output=True, creationflags=NOWIN)
        log.close(); t = open('_work/push.log', errors='ignore').read()
        if p.returncode == 0: ok = True; print('PUSHED stage', n, c, flush=True); break
        if stopped: attempt -= 1; print(time.strftime('%H:%M'), 'line went bad: stopped, waiting', flush=True); continue
        print('attempt', attempt, t.replace('\r', '\n').strip().split('\n')[-1][:200], flush=True)
        if any(k in t.lower() for k in ('quota', 'budget', 'rejected')): break
        time.sleep(30)
    if not ok: status('FAILED'); print('FAILED stage', n); sys.exit(1)
status('ALL DONE'); print('ALL DONE')
