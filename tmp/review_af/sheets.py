from pathlib import Path
from PIL import Image,ImageDraw
for lang in ['ar','en']:
 fs=list(Path('tmp/review_af').glob(lang+'-*.png'))
 for b in range(0,len(fs),12):
  s=Image.new('RGB',(1600,1740),'#ddd')
  for j,f in enumerate(fs[b:b+12]):
   im=Image.open(f);im.thumbnail((400,560));x=(j%4)*400;y=(j//4)*580;s.paste(im,(x,y));ImageDraw.Draw(s).text((x+3,y+562),f.stem,fill='black')
  s.save(f'tmp/review_af/{lang}_sheet_{b//12}.png')
