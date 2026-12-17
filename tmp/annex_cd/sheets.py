from pathlib import Path
from PIL import Image
for lang in ['ar','en']:
 files=list(Path('tmp/annex_cd').glob(lang+'-*.png'));s=Image.new('RGB',(1800,1700),'#ddd')
 for i,f in enumerate(files):
  im=Image.open(f);im.thumbnail((600,850));s.paste(im,((i%3)*600,(i//3)*850))
 s.save('tmp/annex_cd/sheet-'+lang+'.png')
