p = 'Assets/FreeRoam/ArtistView.cs'; s = open(p, encoding='utf-8').read()
def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a); s = s.replace(a, b)
rep('float wb = reloadFull ? 0f : Mathf.Clamp01(Ramp(u, 54f, 66f) - Ramp(u, 81f, 89f));', 'float wb = reloadFull ? 0f : Mathf.Clamp01(Ramp(u, 54f, 66f) - Ramp(u, 76.5f, 87f));   /* the hand lets go at the rear (range footage, IA drill "pull, observe, release") and goes straight back to the handguard */')
rep('float pull = reloadFull ? 0f : Ramp(u, 68f, 74f) - Ramp(u, 76f, 82f);   // charging handle back and forward', 'float pull = reloadFull ? 0f : Ramp(u, 68f, 74f) - Ramp(u, 76f, 77.5f), handPull = reloadFull ? 0f : Ramp(u, 68f, 74f);   // charging handle back, then released: it snaps forward on its spring while the hand (handPull) stays where it let go')
rep('snap = Pulse(u, 79f, 2f)', 'snap = Pulse(u, 77.5f, 1.5f)')
rep('SarChargeHandH = chargeRestH + new Vector3(0f, 0f, -ChargePull * sarS * pull);', 'SarChargeHandH = chargeRestH + new Vector3(0f, 0f, -ChargePull * sarS * handPull);')
rep('tgt += wb * ((chargeRestH + new Vector3(0f, 0f, -ChargePull * sarS * pull) + vBolt) - lwIdleH);', 'tgt += wb * ((chargeRestH + new Vector3(0f, 0f, -ChargePull * sarS * handPull) + vBolt) - lwIdleH);')
open(p, 'w', encoding='utf-8').write(s)
p = 'Assets/FreeRoam/OwnHands.cs'; s = open(p, encoding='utf-8').read()
rep('MidC = new Vector3(-0.15f, 0f, 0f)', 'MidC = new Vector3(-0.09f, 0f, 0f)   /* was -0.15: with the hold under the scope (2026-11-15) the hand stays close to the left side of the rifle, as in the footage */')
open(p, 'w', encoding='utf-8').write(s)
print('patched')
