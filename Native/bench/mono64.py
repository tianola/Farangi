"""Runs a .NET program on the 64-bit Mono of a built Unity player: mono64.py <player folder> <program.dll> [arguments].
The mono.exe that comes with the editor is 32-bit and gives other times."""
import ctypes, os, sys

player, program, *rest = sys.argv[1:]
player, program = os.path.abspath(player), os.path.abspath(program)
edge = os.path.join(player, "MonoBleedingEdge")
managed = next(os.path.join(player, d, "Managed") for d in os.listdir(player) if d.endswith("_Data"))
os.chdir(os.path.dirname(program))
mono = ctypes.CDLL(os.path.join(edge, "EmbedRuntime", "mono-2.0-bdwgc.dll"))
text, thing = ctypes.c_char_p, ctypes.c_void_p
mono.mono_set_dirs.argtypes = [text, text]
mono.mono_set_assemblies_path.argtypes = [text]
mono.mono_jit_init_version.argtypes, mono.mono_jit_init_version.restype = [text, text], thing
mono.mono_domain_assembly_open.argtypes, mono.mono_domain_assembly_open.restype = [thing, text], thing
mono.mono_jit_exec.argtypes = [thing, thing, ctypes.c_int, ctypes.POINTER(text)]
mono.mono_jit_cleanup.argtypes = [thing]
mono.mono_set_dirs(managed.encode(), os.path.join(edge, "etc").encode())
mono.mono_set_assemblies_path((managed + ";" + os.path.dirname(program)).encode())
domain = mono.mono_jit_init_version(b"bench", b"v4.0.30319")
assembly = mono.mono_domain_assembly_open(domain, program.encode())
if not assembly:
    sys.exit("could not open " + program)
args = (text * (len(rest) + 1))(program.encode(), *[a.encode() for a in rest])
sys.exit(mono.mono_jit_exec(domain, assembly, len(args), args))
