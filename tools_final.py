"""Shorter all-floor check on the final code, with peak memory."""
import ctypes, ctypes.wintypes as wt, sys
import tools_sim as S

class PMC(ctypes.Structure):
    _fields_ = [('cb', wt.DWORD), ('PageFaultCount', wt.DWORD), ('PeakWorkingSetSize', ctypes.c_size_t), ('WorkingSetSize', ctypes.c_size_t),
                ('QuotaPeakPagedPoolUsage', ctypes.c_size_t), ('QuotaPagedPoolUsage', ctypes.c_size_t), ('QuotaPeakNonPagedPoolUsage', ctypes.c_size_t),
                ('QuotaNonPagedPoolUsage', ctypes.c_size_t), ('PagefileUsage', ctypes.c_size_t), ('PeakPagefileUsage', ctypes.c_size_t)]

def mem():
    p = PMC(); p.cb = ctypes.sizeof(p)
    k = ctypes.windll.kernel32; k.GetCurrentProcess.restype = wt.HANDLE
    ctypes.windll.psapi.GetProcessMemoryInfo.argtypes = [wt.HANDLE, ctypes.POINTER(PMC), wt.DWORD]
    ctypes.windll.psapi.GetProcessMemoryInfo(k.GetCurrentProcess(), ctypes.byref(p), p.cb)
    return p.WorkingSetSize / 1e6, p.PeakWorkingSetSize / 1e6

for classes, seed in ((['ghost', 'pyro'], 11), (['medic', 'tank'], 12)):
    u, d, g, _ = S.run(seed, classes, range(1, 11), 450)
    print(classes, 'update %.2f ms draw %.2f ms' % (u, d), 'mem now/peak MB: %.0f / %.0f' % mem(), flush=True)
print('FINAL OK')
