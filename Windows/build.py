"""Build the Windows x64 app with Python 3 and the installed .NET Framework compiler.
Missing WebView2 SDK DLLs are restored from official NuGet and checked against pinned hashes.
This builds and tests only; it never starts streaming or publishes anything.
"""
from pathlib import Path
import hashlib,io,os,subprocess,urllib.request,zipfile
root=Path(__file__).resolve().parent
expected={'Microsoft.Web.WebView2.Core.dll': 'acdd517b951829f763d1255f32df1e6a936cb8623a7ebff6b8b24172dede6bd6', 'Microsoft.Web.WebView2.WinForms.dll': 'c66437f80886aecf074804b61af4cc10ad90a95310c8e0a717f31ea377c26b03', 'WebView2Loader.dll': 'd3fce90bdeecb08596e377dea6a316354dd8949e32ff09b89d51be00c14e21b6'}
version='1.0.4314.35'
members={'Microsoft.Web.WebView2.Core.dll':'lib/net462/Microsoft.Web.WebView2.Core.dll',
 'Microsoft.Web.WebView2.WinForms.dll':'lib/net462/Microsoft.Web.WebView2.WinForms.dll',
 'WebView2Loader.dll':'runtimes/win-x64/native/WebView2Loader.dll'}
def valid(name):
 p=root/name
 return p.is_file() and hashlib.sha256(p.read_bytes()).hexdigest()==expected[name]
if not all(valid(n) for n in expected):
 url=f'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/{version}/microsoft.web.webview2.{version}.nupkg'
 print('Restoring the pinned Microsoft WebView2 SDK from official NuGet...')
 with urllib.request.urlopen(url,timeout=60) as response: content=response.read()
 with zipfile.ZipFile(io.BytesIO(content)) as archive:
  verified={name:archive.read(member) for name,member in members.items()}
  for name,data in verified.items():
   if hashlib.sha256(data).hexdigest()!=expected[name]:raise RuntimeError('SDK checksum mismatch: '+name)
  for name,data in verified.items():(root/name).write_bytes(data)
csc=Path(os.environ.get('WINDIR',r'C:\Windows'))/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if not csc.is_file():raise RuntimeError('The Windows x64 .NET Framework compiler is missing: '+str(csc))
exe=root/'StarFMNotifier.exe'
args=[str(csc),'/nologo','/target:winexe','/platform:x64','/win32icon:'+str(root/'StarFM.ico'),'/out:'+str(exe),
 '/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Web.Extensions.dll','/r:System.Net.Http.dll',
 '/r:'+str(root/'Microsoft.Web.WebView2.Core.dll'),'/r:'+str(root/'Microsoft.Web.WebView2.WinForms.dll'),str(root/'StarFMNotifier.cs')]
subprocess.run(args,cwd=root,check=True)
(root/'Data').mkdir(exist_ok=True)
subprocess.run([str(exe),'--self-test'],cwd=root,check=True)
print((root/'self-test.txt').read_text())
print('Built:',exe)
