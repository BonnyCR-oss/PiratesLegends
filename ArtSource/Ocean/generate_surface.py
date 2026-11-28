"""Deterministic seamless spectral wave slopes + foam variation, no runtime FFT."""
from pathlib import Path
import numpy as np
from PIL import Image

root=Path(__file__).resolve().parents[2]
n=512
rng=np.random.default_rng(13271)
freq=np.fft.fftfreq(n)*n
kx,kz=np.meshgrid(freq,freq)
k=np.sqrt(kx*kx+kz*kz)
# Filter real white noise so the spectrum retains Hermitian symmetry.
# Angular spread keeps a wind direction without two intersecting sine grids.
direction=((kx*.89+kz*.45)/(k+1e-8))**2
envelope=np.exp(-(k/60)**2)*(1-np.exp(-(k/3.0)**4))
envelope*=np.sqrt(.28+.72*direction)/(np.maximum(k,1)**1.65)
spectrum=np.fft.fft2(rng.normal(size=(n,n)))*envelope
h=np.fft.ifft2(spectrum).real
dx=np.fft.ifft2(spectrum*(1j*kx)).real
dz=np.fft.ifft2(spectrum*(1j*kz)).real
scale=np.sqrt(np.mean(dx*dx+dz*dz))
dx,dz=dx/scale*.38,dz/scale*.38
foam=np.clip(.5+h/(h.std()*5),0,1)
rgb=np.stack([np.clip(.5+dx*.5,0,1),np.clip(.5+dz*.5,0,1),foam],axis=-1)
out=root/'Assets/_PirateLegends/Art/Environment/Archipelago/Textures/T_OceanSurface.png'
Image.fromarray(np.round(rgb*255).astype(np.uint8)).save(out)
print(f'{out}: {n}x{n}, periodic slope channels RG / foam variation B')
