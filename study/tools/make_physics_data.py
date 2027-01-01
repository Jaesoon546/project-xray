"""감쇠계수와 스펙트럼 CSV를 만든 코드입니다. 실습에는 필요 없습니다.
저장소 맨 위에서 실행: pip install xraylib spekpy numpy, python tools/make_physics_data.py"""
import numpy as np, xraylib as x, spekpy as sp, csv
E=np.arange(10,141)
soft='Tissue, Soft (ICRP)'; fat='Adipose Tissue (ICRP)'; ha='Ca10(PO4)6(OH)2'; w='H2O'
f=lambda c:[x.CS_Total_CP(c,float(e)) for e in E]
A=[f(soft),f(fat),f(ha),f(w)]
with open('data/attenuation.csv','w',newline='') as o:
    k=csv.writer(o);k.writerow('energy_keV,soft_cm2_g,fat_cm2_g,bone_cm2_g,water_cm2_g'.split(','))
    for i,e in enumerate(E):k.writerow([e]+[f'{a[i]:.6f}' for a in A])
def spec(kv,filt):
    s=sp.Spek(kvp=kv,th=12,dk=1.0); s.filter('Al',2.5)
    for m,t in filt:s.filter(m,t)
    k,p=s.get_spectrum(); return np.interp(E,k,p,left=0,right=0)
L=spec(70,[]);H=spec(140,[('Cu',2.0)])
L/=L.sum();H/=H.sum()
with open('data/spectra.csv','w',newline='') as o:
    k=csv.writer(o);k.writerow(['energy_keV','low','high'])
    for i,e in enumerate(E):k.writerow([e,f'{L[i]:.8f}',f'{H[i]:.8f}'])
for e in(40,70):print(e,[round(a[e-10],4) for a in A])
print((E*L).sum(),(E*H).sum())
