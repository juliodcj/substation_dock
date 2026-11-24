"""Monta design/dock.html: junta temas.css e o bundle.css do Grafite (manual) ao dock.src.html."""
from pathlib import Path
aqui = Path(__file__).parent
temas = (aqui / 'temas.css').read_text(encoding='utf-8')
bundle = (aqui / '../../manual/design-system/project/components/bundle.css').read_text(encoding='utf-8')
bundle += '\n.g-cab-acao:disabled{opacity:.6}\n'
src = (aqui / 'dock.src.html').read_text(encoding='utf-8')
(aqui / 'dock.html').write_text(src.replace('/*THEMES*/', temas).replace('/*BUNDLE*/', bundle), encoding='utf-8', newline='\n')
print('dock.html montado')
