"""same.py <library> ...: times bass and mental out of each native library, one after the other. The same sums everywhere (Same.cs, music.rs)."""
import ctypes, os, re, sys, time

N = 940_800
kept = {}
for path in sys.argv[1:]:
    lib = ctypes.CDLL(os.path.abspath(path))
    if hasattr(lib, "fg_music_layer"):
        work = {"bass": lambda d: lib.fg_music_layer(2, d, N), "mental": lambda d: lib.fg_music_layer(5, d, N)}
    else:  # Burst names its functions by a hash; the bass is the one that begins with silence
        names = [m.decode() for m in dict.fromkeys(re.findall(rb"(?<![\w.])[0-9a-f]{32}(?![\w])", open(path, "rb").read()))]
        work = {}
        for name in names:
            d = (ctypes.c_float * N)()
            f = getattr(lib, name, None)
            if f is None:
                continue
            f(d, N)
            work["bass" if abs(d[5000 - 5000 % 14700 + 3600 - 45]) < 1e-3 else "mental"] = lambda d, f=f: f(d, N)
    out = []
    for name in ("bass", "mental"):
        d, times = (ctypes.c_float * N)(), []
        for _ in range(8):
            t = time.perf_counter()
            work[name](d)
            times.append((time.perf_counter() - t) * 1000)
        times = sorted(times[1:])
        first = kept.setdefault(name, d)
        far = max(abs(a - b) for a, b in zip(first, d))
        out.append(f"{name} {times[3]:6.1f} ms (furthest sample {far:.6f})")
    print(f"{os.path.relpath(path)[-32:]:33}", "   ".join(out))
