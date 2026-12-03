import ctypes
quartz = ctypes.CDLL('/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics')
quartz.CGMainDisplayID.restype = ctypes.c_uint32
quartz.CGDisplayIsAsleep.argtypes = [ctypes.c_uint32]
quartz.CGDisplayIsAsleep.restype = ctypes.c_uint32
print(quartz.CGDisplayIsAsleep(quartz.CGMainDisplayID()))
