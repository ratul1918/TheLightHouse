"""Sample voices: performed takes + real groans, damaged by water and room."""
from kit import *
g=np.random.default_rng(7)
def crush(x,amt=2.5): return np.tanh(x/np.abs(x).max()*amt)*np.abs(x).max()
def low(x,k): return speed(x,k)                       # bigger throat
def fold(x,rate=27,depth=.6):                          # false vocal folds: rough uneven rattle
    n=len(x); j=np.cumsum(rate*(1+.25*np.interp(np.arange(n),np.linspace(0,n,max(4,n//2400)),g.standard_normal(max(4,n//2400))))/R)
    return x*(1-depth*(.5+.5*np.sin(2*np.pi*j))**2)
def add(*parts):
    n=max(int(a*R)+len(x) for a,x,_ in parts); o=np.zeros(n)
    for a,x,v in parts: i=int(a*R); o[i:i+len(x)]+=v*x/np.abs(x).max()
    return o
def trim(x,db=-42):
    e=np.sqrt(np.convolve(x**2,np.ones(960)/960,'same')); i=np.where(e>e.max()*10**(db/20))[0]; return x[max(0,i[0]-480):i[-1]+4800]
import glob
Z=load('groans/darsycho__zombie-moans_0.ogg')
WET=load('src/sfx_100_v2/sfx100v2_loop_water_01.ogg')
def zed(i):                                            # split the real groan recording into its takes
    e=np.sqrt(np.convolve(Z**2,np.ones(4800)/4800,'same')); on=e>e.max()*.06; d=np.diff(np.r_[0,on.astype(int),0]); s=np.where(d==1)[0]; t=np.where(d==-1)[0]
    T=[(a,b) for a,b in zip(s,t) if b-a>R*.35]; 
    if i is None: return [(round(a/R,2),round((b-a)/R,2)) for a,b in T]
    a,b=T[i%len(T)]; return Z[max(0,a-1500):b+2500]
if __name__=='__main__': print(zed(None))
