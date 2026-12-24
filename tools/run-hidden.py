"""Runs a Windows program on its own invisible desktop, so that its windows never appear or take the focus.

Usage: python tools/run-hidden.py [--timeout SECONDS] program [arguments...]
The output of the program is passed through and its exit code is returned.
"""
import ctypes as c
import msvcrt
import subprocess
import sys
import tempfile
from ctypes import wintypes as w


class StartupInfo(c.Structure):
    _fields_ = [("cb", w.DWORD), ("reserved", w.LPWSTR), ("desktop", w.LPWSTR), ("title", w.LPWSTR)] + [
        (n, w.DWORD) for n in ("x", "y", "xsize", "ysize", "xchars", "ychars", "fill", "flags")] + [
        ("show", w.WORD), ("reserved2", w.WORD), ("reserved3", c.c_void_p), ("stdin", w.HANDLE), ("stdout", w.HANDLE), ("stderr", w.HANDLE)]


class ProcessInfo(c.Structure):
    _fields_ = [("process", w.HANDLE), ("thread", w.HANDLE), ("pid", w.DWORD), ("tid", w.DWORD)]


def main() -> int:
    args, timeout = sys.argv[1:], 300
    if args[:1] == ["--timeout"]:
        timeout, args = int(args[1]), args[2:]
    if not args:
        print(__doc__)
        return 2
    user, kernel = c.WinDLL("user32", use_last_error=True), c.WinDLL("kernel32", use_last_error=True)
    user.CreateDesktopW.restype = w.HANDLE
    user.CreateDesktopW.argtypes = [w.LPCWSTR, c.c_void_p, c.c_void_p, w.DWORD, w.DWORD, c.c_void_p]
    kernel.CreateProcessW.argtypes = [w.LPCWSTR, w.LPWSTR, c.c_void_p, c.c_void_p, w.BOOL, w.DWORD, c.c_void_p, w.LPCWSTR, c.c_void_p, c.c_void_p]
    kernel.WaitForSingleObject.argtypes = [w.HANDLE, w.DWORD]
    kernel.GetExitCodeProcess.argtypes = [w.HANDLE, c.POINTER(w.DWORD)]
    kernel.TerminateProcess.argtypes = [w.HANDLE, w.UINT]
    name = "space4x-checks"
    if not user.CreateDesktopW(name, None, None, 0, 0x10000000, None):  # GENERIC_ALL
        raise c.WinError(c.get_last_error())
    with tempfile.TemporaryFile() as out:
        handle = msvcrt.get_osfhandle(out.fileno())
        kernel.SetHandleInformation(w.HANDLE(handle), 1, 1)  # inheritable
        start, info = StartupInfo(), ProcessInfo()
        start.cb, start.desktop, start.flags = c.sizeof(start), name, 0x100  # STARTF_USESTDHANDLES
        start.stdout = start.stderr = handle
        flags = 0x08000000 | 0x00004000  # CREATE_NO_WINDOW | BELOW_NORMAL_PRIORITY_CLASS
        if not kernel.CreateProcessW(None, c.create_unicode_buffer(subprocess.list2cmdline(args)), None, None, True, flags, None, None, c.byref(start), c.byref(info)):
            raise c.WinError(c.get_last_error())
        code = w.DWORD(124)
        if kernel.WaitForSingleObject(info.process, timeout * 1000) == 0:
            kernel.GetExitCodeProcess(info.process, c.byref(code))
        else:
            subprocess.run(["taskkill", "/T", "/F", "/PID", str(info.pid)], capture_output=True)  # only the program started here
            print(f"stopped after {timeout} s")
        out.seek(0)
        sys.stdout.buffer.write(out.read())
        sys.stdout.flush()
    return code.value


if __name__ == "__main__":
    sys.exit(main())
