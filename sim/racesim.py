# 12종족 밸런스 시뮬 (2026-12-08). sim/botsim.py(봇 판단 이식)를 바탕으로 종족 능력·유성·연구원·강화를 넣음.
# 6인 판, 종족은 매 판 무작위 6개(겹치지 않음). 모두 같은 "보통" 봇 실력. 승률/생존시간을 종족별로 집계.
# ROBOT 은 게임 수치가 아니라 "예보를 보고 파는 타이밍 이득"을 평균으로 바꾼 가정값. 이동/탈것/거래/말빨은 빠짐.
# 실행: python3 racesim.py [판 수] [바꿀값=숫자 ...]   예) python3 racesim.py 3000 JELLY=0.85
import math, random, sys
from multiprocessing import Pool

A = dict(  # 종족 능력 수치 (Unity Data.cs Abil 과 같은 이름)
    ROCK=0.04, GHOST_SPD=1.2, GHOST_BAG=0.75, CACTUS=0.5, FLAME_RUN=1.15, FLAME_O2=1, FLUFF=1,
    SHELL_SHOP=0.8, SHELL_PR=0.5, ROBOT=0.1, OWL_NODE=2, OWL_FIND=0.8, JELLY=0.9,
    PLANET_R=80, FLUFF_REROLL=0.5, FLAME_BURN=0.2, FLAME_RUN_ON=0, PLANET_BEND=0.5, PLANET_PULL=0.5, STAR_ENH=0.05, STAR_PITY=0.05, STAR_GACHA=1,
)
RACES = ["rock", "jelly", "robot", "shroom", "shell", "fluff", "star", "cactus", "flame", "planet", "owl", "ghost"]
KO = dict(rock="바위", jelly="젤리", robot="기계", shroom="버섯", shell="소라", fluff="솜털", star="별", cactus="선인장", flame="불꽃", planet="행성", owl="부엉이", ghost="유령")

DT = 0.2; DUR = 40 * 60
O2V, O2W, O2C, O2RUN = 0.45, 1.5, 30.0, 1.0; VILLR = 52
ORES = {"cu": 50, "ag": 110, "au": 240, "sap": 360, "eme": 480, "dia": 750, "rare": 900, "stone": 20, "met": 300}
SLOTW = {"cu": 44, "ag": 26, "au": 14, "sap": 8, "eme": 5, "dia": 3}
SITES = [(0, -30), (17, -24), (30, 4), (-30, 4), (0, 30)]
DOORS = [(x * (1 - 9 / math.hypot(x, z)), z * (1 - 9 / math.hypot(x, z))) for x, z in SITES]
BASES = [(33, 26), (-33, 26), (-33, -22), (33, -16), (18, 40), (-18, 40)]
SPOTS0 = [(math.cos(a) * r, math.sin(a) * r, k) for k, a, r in [("wreck", .4, 110), ("ice", 1.5, 150), ("ruin", 2.6, 120), ("geyser", 3.6, 95), ("vein", 4.6, 140)]]
LV = 1
Grace = 120; FireCh = .85; GachaCh = .6; Rich = 3000; SellR = .93; Nap = (.3, 1); MeteorCh = .55
ENH_CH = [0.9, 0.7, 0.5, 0.3, 0.15]; ENH_COST = [500, 800, 1200, 1800, 2500]; PITY = 0.05


def wpick(w):
    t = random.random() * sum(w.values())
    for k, v in w.items():
        t -= v
        if t <= 0: return k
    return k


def iswaste(x, z): return math.hypot(x, z) > VILLR + 6


class AI:
    def __init__(s, st, tx=0, tz=0, room=None, spot=None):
        s.s = st; s.tx = tx; s.tz = tz; s.room = room; s.wait = 0; s.spot = spot; s.run = False


class P:
    def __init__(s, i, race):
        s.i = i; s.race = race; s.site = BASES[i]; s.x, s.z = BASES[i]; s.o2 = 100; s.coins = 500; s.bag = {}
        s.cap = round(32 * (A["GHOST_BAG"] if race == "ghost" else 1)); s.charges = 5; s.chAcc = 0; s.ai = None; s.nap = 0
        s.missiles = 0; s.big = 0; s.last = -99; s.hp = 200; s.dead = False; s.deadAt = None; s.stun = 0; s.scanner = False
        s.gachas = 0; s.respts = 0; s.enh = [0] * 6; s.fail = [0] * 6; s.shield = False; s.earn = 0; s.met = 0

    def bc(s): return sum(s.bag.values())
    def stock(s): return s.missiles + s.big
    def disc(s): return A["SHELL_SHOP"] if s.race == "shell" else 1
    def mcost(s): return round(1500 * s.disc() / 10) * 10
    def bcost(s): return round(5000 * s.disc() / 10) * 10
    def income(s):  # 연구원(채굴·상인 등 뭉뚱그려) + 강화(삽/드릴/슬롯) 수입 배수
        return 1 + min(0.5, 0.015 * s.respts) + 0.03 * (s.enh[0] + s.enh[1] + s.enh[2])
    def spd(s, run):
        k = 9 * (A["GHOST_SPD"] if s.race == "ghost" else 1)
        if run: k *= 1.65 * (A["FLAME_RUN"] if s.race == "flame" and A["FLAME_RUN_ON"] else 1)
        if s.race == "fluff" and iswaste(s.x, s.z): k *= A["FLUFF"]
        return k


class Game:
    def __init__(g, races):
        g.ps = [P(i, r) for i, r in enumerate(races)]
        g.T = 0.0; g.spotcd = [0.0] * 5
        g.market = {k: {"price": v, "pr": 0.0, "trend": 0.0} for k, v in ORES.items()}
        g.meteorAt = random.uniform(30, 60); g.fall = None; g.chunks = []

    def alive(g, p): return [q for q in g.ps if not q.dead and q is not p]
    def good(g, p, k):
        m = g.market[k]; r = m["price"] / ORES[k]
        return r >= SellR

    def dxz(g, p, x, z): return math.hypot(p.x - x, p.z - z)
    def o2rate(g, p, x, z):
        r = O2W if iswaste(x, z) else O2V
        return r * (A["CACTUS"] if p.race == "cactus" else 1)
    def o2home(g, p): return g.dxz(p, *p.site) / p.spd(False) * g.o2rate(p, p.x, p.z) + 10
    def o2trip(g, p, x, z):
        d = g.dxz(p, x, z) + math.hypot(x - p.site[0], z - p.site[1])
        return d / p.spd(False) * g.o2rate(p, x, z) + 12

    def bagval(g, p): return sum(n * g.market[k]["price"] for k, n in p.bag.items())

    def think(g, p):
        bc = p.bc(); full = bc >= p.cap
        if p.o2 < g.o2home(p) + 8 or (p.o2 < 45 and g.dxz(p, *p.site) < 25): return AI("home", *p.site)
        anyg = any(n > 0 and g.good(p, k) for k, n in p.bag.items())
        if full or (bc >= p.cap * .7 and anyg) or (g.bagval(p) > 2500 and anyg): return AI("sell", *DOORS[1], room=1)
        coolOk = g.T - p.last > 20 and g.alive(p)
        if p.stock() > 0 and coolOk and g.T >= Grace and random.random() < FireCh: return AI("launch", *DOORS[3], room=3)
        if p.stock() == 0 and p.coins >= p.mcost() + 100 and g.alive(p) and g.T >= Grace and random.random() < FireCh: return AI("sell", *DOORS[1], room=1)
        if not p.scanner and p.race != "shroom" and p.coins >= round(400 * p.disc()) + 500: return AI("sell", *DOORS[1], room=1)
        gmax = 3 + int(g.T / 120) + (3 if p.race == "star" and A["STAR_GACHA"] else 0)
        if p.coins >= 700 and (p.gachas < gmax or (sum(p.enh) < 12 and p.coins >= 1500)) and random.random() < GachaCh: return AI("gacha", *DOORS[2], room=2)
        if p.charges >= 2: return AI("mine", *DOORS[0], room=0)  # 부엉이는 황무지 광석을 더 자주 찾으러 감
        best = None; bd = 1e9
        for i, (x, z, k) in enumerate(SPOTS0):
            if g.spotcd[i] > 0 or p.o2 < g.o2trip(p, x, z): continue
            d = g.dxz(p, x, z)
            if d < bd: bd = d; best = i
        if best is not None and random.random() < .55: return AI("explore", SPOTS0[best][0], SPOTS0[best][1], spot=best)
        rng = 72 if p.race == "owl" else 45
        a = math.atan2(p.z, p.x) + random.uniform(-.5, .5); r = VILLR + 12 + random.uniform(0, rng - 45)
        nx, nz = math.cos(a) * r, math.sin(a) * r
        if g.dxz(p, nx, nz) < rng and p.o2 > g.o2trip(p, nx, nz): return AI("node", nx, nz)
        return AI("mine", *DOORS[0], room=0)

    def walk(g, p, tx, tz, reach, run=False):
        d = g.dxz(p, tx, tz)
        if d <= reach: return True
        st = min(d, p.spd(run) * DT); p.x += (tx - p.x) / d * st; p.z += (tz - p.z) / d * st; return False

    def add(g, p, k, n): n = max(0, min(n, p.cap - p.bc())); p.bag[k] = p.bag.get(k, 0) + n; return n

    def sell(g, p, k, n):
        m = g.market[k]
        bonus = A["ROBOT"] if p.race == "robot" else 0  # 기계족: 오를 때 기다리고 내릴 때 파는 타이밍 이득을 평균값으로
        got = round(n * m["price"] * (1 + bonus)); p.bag[k] -= n; p.coins += got; p.earn += got
        m["pr"] += n * .025 * (A["SHELL_PR"] if p.race == "shell" else 1)

    def shop(g, p):
        if g.alive(p) and g.T >= Grace * .6:
            for _ in range(2):
                if p.stock() >= 2: break
                if p.coins >= p.bcost() + 300 and random.random() < .6: p.coins -= p.bcost(); p.big += 1
                elif p.coins >= p.mcost() + 100: p.coins -= p.mcost(); p.missiles += 1
                else: break
        if not p.scanner and p.race != "shroom" and p.coins >= round(400 * p.disc()) + 300: p.coins -= round(400 * p.disc()); p.scanner = True
        sc = round(3000 * p.disc())
        if not p.shield and p.coins >= sc + 1500 and p.hp < 140: p.coins -= sc; p.shield = True

    def dmg(g): return 10 * (3 if g.T >= 1500 else 2 if g.T >= 900 else 1)

    def fire(g, p):
        opp = g.alive(p)
        if not opp: return
        if p.big: p.big -= 1; d = g.dmg() * 3
        else: p.missiles -= 1; d = g.dmg()
        # 보통 봇: 절반은 아무나, 절반은 체력 낮은 상대(마무리)
        t = min(opp, key=lambda q: q.hp) if random.random() < .5 else random.choice(opp)
        p.last = g.T
        if t.shield: d = d // 2; t.shield = False
        arm = t.enh[4]
        if arm: d = max(1, round(d * (1 - 0.04 * arm)))
        if p.race == "flame": d += round(A["FLAME_BURN"] * d)  # 불꽃: 불붙은 미사일
        if t.race == "jelly": d = max(1, round(d * A["JELLY"]))
        t.hp -= d
        if t.hp <= 0: t.dead = True; t.deadAt = g.T

    # ---------- 유성 ----------
    def start_meteor(g):
        a = random.uniform(0, 2 * math.pi); d = random.uniform(75, 165)
        tx, tz = math.cos(a) * d, math.sin(a) * d
        best = None; bd = A["PLANET_R"]
        for p in g.ps:
            if p.dead or p.race != "planet": continue
            dd = math.hypot(p.x - tx, p.z - tz)
            if dd < bd: bd = dd; best = p
        if best:
            tx += (best.x - tx) * A["PLANET_BEND"]; tz += (best.z - tz) * A["PLANET_BEND"]
            r = math.hypot(tx, tz)
            if r < VILLR + 15: tx *= (VILLR + 15) / r; tz *= (VILLR + 15) / r
        g.fall = (tx, tz, g.T + 6)
        for p in g.ps:  # 버섯족: 떨어지기 시작할 때 착지점을 알고 출발
            if p.race == "shroom" and not p.dead and p.stun <= 0 and p.bc() < p.cap and p.o2 > g.o2trip(p, tx, tz):
                p.ai = AI("meteor", tx + random.uniform(-4, 4), tz + random.uniform(-4, 4)); p.ai.run = True

    def land_meteor(g):
        tx, tz, _ = g.fall; g.fall = None
        g.chunks = [[tx, tz, 4] for _ in range(3)] + [[tx, tz, 1] for _ in range(7)]
        for p in g.ps:
            if p.dead or p.stun > 0 or (p.ai and p.ai.s == "meteor"): continue
            ch = MeteorCh + (0.2 if p.race in ("ghost", "planet", "shroom") else 0)
            if p.bc() >= p.cap or p.o2 < g.o2trip(p, tx, tz) or random.random() > ch: continue
            err = 0 if p.scanner else 10  # 스캐너 없으면 대충 기억 → 조금 헤맴
            p.ai = AI("meteor", tx + random.uniform(-err, err), tz + random.uniform(-err, err)); p.ai.run = True

    def update(g, p):
        if p.stun > 0: return
        if p.ai is None:
            if p.nap > 0: p.nap -= DT; return
            p.ai = g.think(p); p.nap = random.uniform(*Nap)
        ai = p.ai
        if ai.s != "home" and p.o2 < g.o2home(p) + 4: ai = p.ai = AI("home", *p.site)
        run = ai.run or (p.race == "flame" and g.dxz(p, ai.tx, ai.tz) > 15)
        if run and p.o2 <= g.o2home(p) + 25: run = False
        p.running = run
        reach = 6 if ai.s == "home" else 3 if ai.s == "meteor" else 2.2
        if ai.s == "meteor":
            if not g.chunks and g.fall is None: p.ai = None; return
            if g.fall is not None:  # 아직 안 떨어짐: 착지점으로 가서 기다림
                g.walk(p, ai.tx, ai.tz, reach, run); return
        if not g.walk(p, ai.tx, ai.tz, reach, run): return
        ai.wait += DT
        if ai.s == "home":
            if p.o2 >= 95: p.ai = None
            return
        if ai.s == "meteor":
            # 덩이 하나씩 드릴로 캠 (운석 1개 0.8초). 행성족은 작은 덩이가 끌려와서 빨리 캠
            if not hasattr(ai, "ck"):
                if not g.chunks or p.bc() >= p.cap: p.ai = None; return
                g.chunks.sort(key=lambda c: -c[2]); ai.ck = g.chunks.pop(0); ai.cw = 0
            need = 0.8 * ai.ck[2] * (A["PLANET_PULL"] if p.race == "planet" and ai.ck[2] == 1 else 1)
            ai.cw += DT
            if ai.cw >= need:
                p.met += g.add(p, "met", ai.ck[2]); del ai.ck
            return
        if ai.s == "mine":
            if ai.wait < 1.3: return
            ai.wait = 0
            if p.charges > 0 and p.bc() < p.cap:
                p.charges -= 1; res = [wpick(SLOTW) for _ in range(3)]
                mx = max(res.count(k) for k in res); bk = max(res, key=res.count)
                if mx == 1 and p.race == "fluff" and random.random() < A["FLUFF_REROLL"]:  # 솜털: 꽝이면 가끔 한 번 더
                    res = [wpick(SLOTW) for _ in range(3)]; mx = max(res.count(k) for k in res); bk = max(res, key=res.count)
                mul = p.income()
                if mx == 3: g.add(p, bk, round(9 * mul))
                elif mx == 2: g.add(p, bk, max(2, round(2 * mul + (random.random() < (2 * mul) % 1))))
                else: g.add(p, "stone", 2)
                if p.race == "rock" and random.random() < A["ROCK"]: g.add(p, "rare", 1)
            if p.charges <= 0 or p.bc() >= p.cap * .8: p.ai = None
            return
        if ai.s == "node":
            if ai.wait < 2: return
            n = random.randint(2, 4) * (A["OWL_NODE"] if p.race == "owl" else 1)
            g.add(p, wpick({"cu": 40, "ag": 30, "au": 20, "sap": 10}), n); p.ai = None; return
        if ai.wait < 1.5: return
        if ai.s == "sell":
            nf = p.bc() >= p.cap * .95
            for k in list(p.bag):
                if p.bag[k] > 0 and (g.good(p, k) or nf or k == "stone"): g.sell(p, k, p.bag[k])
            g.shop(p)
        elif ai.s == "launch":
            if p.stock() > 0 and g.T - p.last <= 20: ai.wait = 1.4; return
            if p.stock() > 0: g.fire(p)
        elif ai.s == "gacha":
            gmax = 3 + int(g.T / 120) + (3 if p.race == "star" and A["STAR_GACHA"] else 0)
            for _ in range(3 if p.coins > Rich else 1):
                if p.gachas >= gmax or p.coins < 400: break
                p.coins -= 400; p.gachas += 1
                w = [55, 33, 12] if p.race == "star" else [70, 25, 5]
                p.respts += [1, 2, 4][random.choices([0, 1, 2], w)[0]]
            if random.random() < .55:
                i = min(range(6), key=lambda j: p.enh[j]); lv = p.enh[i]
                if lv < 5 and p.coins >= ENH_COST[lv] + 600:
                    p.coins -= ENH_COST[lv]
                    star = p.race == "star"
                    ch = min(1, ENH_CH[lv] + (PITY + (A["STAR_PITY"] if star else 0)) * p.fail[i] + (A["STAR_ENH"] if star else 0))
                    if random.random() < ch:
                        p.enh[i] = min(5, lv + (2 if random.random() < .05 else 1)); p.fail[i] = 0
                    else: p.fail[i] += 1
        elif ai.s == "explore":
            i = ai.spot
            if g.spotcd[i] <= 0:
                g.spotcd[i] = 40; k = SPOTS0[i][2]
                if k == "wreck":
                    c = random.randint(15, 35) * 10; p.coins += c; p.earn += c
                elif k == "ice": g.add(p, "sap", random.randint(1, 3)); g.add(p, "ag", random.randint(1, 2))
                elif k == "ruin":
                    if random.random() < .5: g.add(p, "rare", 1)
                    g.add(p, "au", random.randint(1, 2))
                elif k == "geyser": g.add(p, "ag", random.randint(1, 3))
                else: g.add(p, "au", random.randint(2, 4)); g.add(p, "eme", random.randint(0, 2))
        p.ai = None

    def run(g):
        step = 0
        while g.T < DUR and len([q for q in g.ps if not q.dead]) > 1:
            g.T += DT; step += 1
            for i in range(5): g.spotcd[i] = max(0, g.spotcd[i] - DT)
            if step % 5 == 0:
                for k, e in g.market.items():
                    e["pr"] *= .986 ** 1; e["price"] += (max(ORES[k] * .25, ORES[k] * (1 - e["pr"])) - e["price"]) * .15
            if g.fall is None and g.T >= g.meteorAt: g.meteorAt = g.T + random.uniform(85, 125); g.start_meteor()
            if g.fall is not None and g.T >= g.fall[2]: g.land_meteor()
            for p in g.ps:
                if p.dead: continue
                p.stun = max(0, p.stun - DT)
                if p.charges < 5:
                    p.chAcc += DT
                    if p.chAcc >= 4: p.chAcc = 0; p.charges += 1
                p.running = False
                g.update(p)
                if g.dxz(p, *p.site) < 8: p.o2 = min(100, p.o2 + O2C * DT)
                else:
                    dr = g.o2rate(p, p.x, p.z)
                    if p.running: dr += O2RUN * (A["FLAME_O2"] if p.race == "flame" else 1) * (A["CACTUS"] if p.race == "cactus" else 1)
                    p.o2 = max(0, p.o2 - dr * DT)
                    if p.o2 <= 0 and p.stun <= 0: p.x, p.z = p.site; p.stun = 15; p.ai = None; p.o2 = 100
        alive = [q for q in g.ps if not q.dead]
        if len(alive) == 1: win = alive[0]
        else: win = max(alive, key=lambda q: (q.hp, q.coins))  # 시간 끝(드묾): 체력 높은 쪽
        return [(p.race, p is win, p.deadAt if p.dead else g.T, p.earn, p.met) for p in g.ps], g.T


def one(seed):
    random.seed(seed)
    races = random.sample(RACES, 6)
    return Game(races).run()


if __name__ == "__main__":
    N = int(sys.argv[1]) if len(sys.argv) > 1 else 2000
    for kv in sys.argv[2:]:
        k, v = kv.split("="); A[k] = float(v)
    with Pool() as pool: res = pool.map(one, range(N), chunksize=20)
    st = {r: [0, 0, 0.0, 0, 0] for r in RACES}; lens = []
    for rows, T in res:
        lens.append(T)
        for race, w, surv, earn, met in rows:
            s = st[race]; s[0] += 1; s[1] += w; s[2] += surv / T; s[3] += earn; s[4] += met
    print(f"{N}판, 평균 판 길이 {sum(lens)/len(lens)/60:.1f}분 (기대 승률 16.7%)")
    for r in sorted(RACES, key=lambda r: -st[r][1] / max(1, st[r][0])):
        s = st[r]; n = max(1, s[0])
        print(f" {KO[r]:4s} 승률 {100*s[1]/n:5.1f}%  생존비율 {s[2]/n:.2f}  판당 번 코인 {s[3]/n:7.0f}  운석 {s[4]/n:5.1f}")
