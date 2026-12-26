from pathlib import Path
eyes=Path('site/frames.json').read_text()
Path('site/gunk.js').write_text(Path('tools/gunk.src.js').read_text(encoding='utf-8').replace('/*EYES*/{}',eyes),encoding='utf-8',newline='\n')
