import os
for x in('gerador.dll','prova.exe','prova12.exe'):
    if os.path.exists(x): os.remove(x) # apaga a velha: se nao compilar, nao sobra nada para enganar
# transforma ger.hlsl em texto dentro da peca (pedacos de ate 8 mil letras) e compila
import subprocess,glob,os,sys
t=open('ger.hlsl',encoding='utf-8').read(); p=[t[i:i+8000] for i in range(0,len(t),8000)]
open('ger_hlsl.h','w',encoding='utf-8').write('static const char* ger_hlsl[] = {\n'+',\n'.join('R"HLSL('+x+')HLSL"' for x in p)+'};\n')
v=[x for r in (r'C:\Program Files (x86)',r'C:\Program Files') for x in glob.glob(r+r'\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat')]
if not v: sys.exit('sem Build Tools')
open('montar.cmd','w').write(f'@call "{v[0]}" >nul\n@cl /nologo /std:c++17 /O2 /EHsc /MT /LD /W3 /utf-8 peca.cpp /Fe:gerador.dll /link /NOLOGO /MAP\n@cl /nologo /std:c++17 /O2 /EHsc /MT /utf-8 prova.cpp /Fe:prova.exe /link /NOLOGO\n@cl /nologo /std:c++17 /O2 /EHsc /MT /utf-8 prova12.cpp /Fe:prova12.exe /link /NOLOGO\n')
r=subprocess.run(['cmd','/c',os.path.abspath('montar.cmd')],capture_output=True,text=True,errors='replace'); print(r.stdout[-3000:],r.stderr[-800:]); print(os.path.exists('gerador.dll'))
