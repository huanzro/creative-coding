"""Rebuild the self-contained lab; ML runtime/model still require network."""
from pathlib import Path
import base64
import html
import json

p = Path(__file__).resolve().parent
scene = (p / 'chapter2.html').read_text(encoding='utf-8-sig')
for name in ['style.css', 'chapter1.css']:
    scene = scene.replace(f'<link rel="stylesheet" href="{name}">',
                          '<style>' + (p / name).read_text(encoding='utf-8-sig') + '</style>')
scene = scene.replace('<script src="chapter-worlds.js"></script>',
                      '<script>' + (p / 'chapter-worlds.js').read_text(encoding='utf-8-sig') + '</script>')
uri = 'data:image/png;base64,' + base64.b64encode(
    (p / 'assets/backgrounds/panorama/recognition-world.png').read_bytes()).decode()
script = (p / 'scrolling-forest.js').read_text(encoding='utf-8-sig').replace(
    "img.src='assets/backgrounds/panorama/'+file;", 'img.src=' + json.dumps(uri) + ';')
scene = scene.replace('<script src="scrolling-forest.js"></script>', '<script>' + script + '</script>')
(p / 'chapter2-offline.html').write_text(scene, encoding='utf-8')
lab = (p / 'gesture-lab.html').read_text(encoding='utf-8-sig')
for name in ['gesture-core.js', 'physical-core.js', 'physical-bridge.js', 'gesture-input.js']:
    lab = lab.replace(f'<script src="{name}"></script>',
                      '<script>' + (p / name).read_text(encoding='utf-8-sig') + '</script>')
lab = lab.replace('src="chapter2-offline.html"', 'srcdoc="' + html.escape(scene, quote=True) + '"')
(p / 'gesture-lab-standalone.html').write_text(lab, encoding='utf-8')
print('Gesture lab rebuilt with physical feedback preview and serial adapter.')
