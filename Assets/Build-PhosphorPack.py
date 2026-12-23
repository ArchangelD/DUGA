"""Rebuild the embedded Phosphor v2.1.1 pack from the upstream @phosphor-icons/core npm package directory."""
from pathlib import Path
import sys, re, json, struct, gzip, xml.etree.ElementTree as ET
src=Path(sys.argv[1]); out=Path(__file__).parent
info=json.loads((src/'package.json').read_text('utf-8'));assert info['version']=='2.1.1',info
source=(src/'dist'/'index.mjs').read_text('utf-8')
category=dict(re.findall(r'i\.([A-Z]+) = "([^"]+)"',source.split('const n = [')[0].split('), a =')[0]))
blocks=re.findall(r'(?ms)^  \{\n(.*?)^  \},?$',source)
assert len(blocks)==1512
styles=['thin','light','regular','bold','fill','duotone']
def vs(text):
    value=text.encode('utf-8'); n=len(value); prefix=bytearray()
    while n>=128:prefix.append((n&127)|128);n>>=7
    prefix.append(n);return prefix+value
raw=bytearray(b'PHOS'+struct.pack('<ii',1,len(blocks)))
license=(src/'LICENSE').read_text('utf-8');raw+=vs(license);raw+=vs(info['version'])
seen=set(); paths=0
for block in blocks:
    name=re.search(r'^    name: "([^"]+)"',block,re.M).group(1); assert name not in seen;seen.add(name)
    alias=re.search(r'alias: \{ name: "([^"]+)"',block)
    tag=json.loads(re.search(r'tags: (\[.*?\])',block,re.S).group(1));tag=[t for t in tag if not t.startswith('*')]
    cats=re.findall(r'e\.([A-Z]+)',re.search(r'categories: \[(.*?)\]',block,re.S).group(1))
    category_strings=[category.get(c,c.lower()) for c in cats]
    for value in (name,alias.group(1) if alias else '', '|'.join(tag),'|'.join(category_strings), '|'.join(c.lower() for c in cats)):raw+=vs(value)
    for style in styles:
        f=src/'assets'/style/(name+('' if style=='regular' else '-'+style)+'.svg')
        root=ET.parse(f).getroot();assert root.get('viewBox')=='0 0 256 256';assert root.get('fill')=='currentColor'
        children=list(root); assert 0<len(children)<256;raw.append(len(children))
        for child in children:
            assert child.tag=='{http://www.w3.org/2000/svg}path' and set(child.attrib)<= {'d','opacity','fill-rule'}, f
            opacity=float(child.attrib.get('opacity','1')); assert opacity in (1,.2)
            raw.append(round(opacity*255));raw.append(0 if child.attrib.get('fill-rule')=='evenodd' else 1);raw+=vs(child.attrib['d']);paths+=1
assert len(seen)==1512
pack=gzip.compress(raw,compresslevel=9,mtime=0); (out/'Phosphor.pack.gz').write_bytes(pack); (out/'Phosphor-LICENSE.txt').write_text(license,encoding='utf-8',newline='\n')
print(f'icons={len(seen)} styles={len(styles)} layers={paths} raw={len(raw)} gzip={len(pack)}')