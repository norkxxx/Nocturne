"""Measure registered, front-lit studio renders against the supplied 1536 by 1024 drawing.
Usage: python Tests/reflectance.py path/to/Bias.png path/to/Drape.png
Requires ImageMagick 7 and NumPy. No warps, colour matching, exposure or object masks.
"""
from pathlib import Path
import numpy as np,sys,subprocess
root=Path(__file__).resolve().parents[1]
windows={'Visor':(385,72,456,89),'Shoulder':(534,183,580,219),'Chest':(376,183,454,222),
         'Buckles':(348,216,494,252),'Pockets':(366,248,462,295),'Magazines':(348,304,495,389),
         'Sleeve':(552,295,593,336),'Knee':(936,619,997,671),'Pack':(973,238,1049,335),
         'BackElbow':(896,287,941,333),'FrontKnee':(488,615,547,652),
         'NearCup':(571,308,651,390),'FarCup':(255,313,327,386),
         'RearCupL':(850,316,934,391),'RearCupR':(1151,306,1229,390),
         'RearKneeR':(1082,620,1144,671)}
def read(path):
 data=subprocess.check_output(['magick',str(path),'-resize','1536x1024!','-colorspace','gray','-depth','8','gray:-'])
 return np.frombuffer(data,'u1').reshape(1024,1536).astype(float)
def stats(a):
 return np.percentile(a,[10,50,90])
if __name__=='__main__':
 assert len(sys.argv)==3
 images=[read(i) for i in [root/'Art/Reference/NOCTURNE.png',*sys.argv[1:]]]
 print("Rectangles in sketch px, X1 Y1 X2 Y2 (upper bounds excluded). Intensity percentiles P10 P50 P90 (0..255).")
 print("Zone, bounds, sketch P10/P50/P90, Bias P10/P50/P90, Drape P10/P50/P90, Bias MAE, Drape MAE")
 for k,(x,y,r,b) in windows.items():
  g=[a[y:b,x:r] for a in images]
  print(f"{k:11} {x} {y} {r} {b}  "+'   '.join('/'.join('%3d'%round(v) for v in stats(a)) for a in g)+'   '+'  '.join('%5.2f'%np.mean(abs(a-g[0])) for a in g[1:]))
