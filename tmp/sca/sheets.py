from pathlib import Path
from PIL import Image
for lang in ['ar','en']:
 files=list(Path('tmp/sca').glob(lang+'-*.png'));sheet=Image.new('RGB',(1600,2264),'#dddddd')
 for i,f in enumerate(files):
  im=Image.open(f);im.thumbnail((800,1132));sheet.paste(im,((i%2)*800,(i//2)*1132))
 sheet.save('tmp/sca/sheet-'+lang+'.png')
