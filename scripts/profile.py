"""Install and play Dungeon Master in its own Triforge profile on macOS."""
from pathlib import Path
import argparse, hashlib, json, os, shutil, subprocess, sys, tempfile, zipfile

BASE = Path(__file__).resolve().parents[1]
TF = Path.home() / 'Library/Application Support/Triforge'
ENGINE = Path('/Applications/Triforge.app/Contents/Resources/Triforge/Triforge')
PROFILE = TF / 'Profiles/dungeon-master-1-3'
ID = 'ValboisDungeon'
VERSION = '1.3.0'
PACKAGE = 'Dungeon-Master-' + VERSION + '.tfmod'
NAME = 'Dungeon Master'
FILES = {'Content/medal.png', 'Content/light.png', 'Content/shadow.png', 'Content/campaign.json', 'Content/equilibre.json',
         'Content/creatures.png', 'Content/surface.png', 'Content/phantom.png',
         *('Content/'+name+'.map' for name in 'woods kakariko desert swamp lake eastern falls mountain castle'.split()), 'Content/recettes.json', 'Content/valbois.map', 'Content/rift.map',
         'ValboisDungeon.dll', 'ValboisDungeon.pdb', 'package/banner.png', 'package/icon.png'}

def require(ok, msg):
    if not ok:
        raise RuntimeError(msg)

def write_json(file, data):
    file.write_text(json.dumps(data, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')

def digest(content):
    return hashlib.sha256(content).hexdigest()

def verify(archive):
    require(archive.is_file(), f'Package missing. Place {PACKAGE} in the dist folder.')
    with zipfile.ZipFile(archive) as package:
        require(sorted(package.namelist()) == sorted(FILES|{'mod.json'}), 'Unexpected package contents.')
        manifest = json.loads(package.read('mod.json'))
        require((manifest['id'],manifest['name'],manifest['version'],manifest['entry']) ==
                (ID,NAME,VERSION,ID+'.dll'), 'Unexpected mod identity or version.')
        require(manifest['api'] == '14.41' and manifest['built']['optimized'], 'This package requires a different Triforge API.')
        require(set(manifest['files']) == FILES and not manifest['screenshots'] and
                not manifest['dependencies'], 'This package requires additional files.')
        for f in FILES:
            data = package.read(f)
            require(digest(data) == manifest['files'][f], 'Changed file in package '+f)
            for token in (b'/Users/', b'/Volumes/', b'\\Users\\', b'.triforge/runs/', b'LauncherData/roms/'):
                require(token not in data, 'Local path found in '+f)
    return manifest

def assets(rom=None):
    require(ENGINE.is_file(), 'Install Triforge in Applications. Tested with Triforge 1.11.0.')
    choices=[]
    for file in (TF/'LauncherData/roms').glob('*/rom.json'):
        if rom and file.parent.name != rom:
            continue
        data=json.loads(file.read_bytes())
        if data.get('edited') is not False or data.get('label') != 'USA':
            continue
        path=file.parent/'zelda3_assets.dat'
        if all(f.is_file() and f.stat().st_size>0 for f in [path,path.with_suffix('.tables')]):
            choices.append((data.get('added',''),path))
    require(choices, 'In the Triforge launcher, add your own unmodified USA copy of A Link to the Past, then open Dungeon Master again.')
    return max(choices)[1]

def args(folder,source):
    return [str(ENGINE),'--profile',str(folder),'--assets',str(source)]

def check(folder):
    require(not folder.is_symlink() and folder.is_dir() and (folder/'.dungeon-master').is_file(),
            f'Missing or unrelated profile. No changes made in {folder}.')
    require((folder/'.dungeon-master').read_text().strip()==ID, 'Unrecognized profile marker.')
    info=json.loads((folder/'profile.json').read_bytes())
    require(info.get('rom'), 'No game selected in this profile.')
    source=assets(info.get('rom'))
    mods=folder/'Mods'
    require(not mods.is_symlink() and not (mods/ID).is_symlink(), 'The mod folder is a symbolic link.')
    require(not (folder/'saves').is_symlink(),'The save folder is a symbolic link.')
    other=[p.name for p in mods.iterdir() if not p.name.startswith('.') and p.name not in {ID,PACKAGE}
           and (p.is_dir() or p.suffix.lower() in {'.tfmod','.dll'})]
    require(not other, 'Another mod was found in the Dungeon Master profile. Check the Mods folder.')
    installed=json.loads((mods/ID/'mod.json').read_bytes())
    require((installed.get('id'),installed.get('version'),installed.get('entry'))==
            (ID, VERSION, ID+'.dll'), 'Unexpected installed mod or entry point.')
    if (mods/PACKAGE).is_file():
        manifest=verify(mods/PACKAGE)
    else:
        manifest=installed
    require(manifest['id']==ID and manifest['version']==VERSION and manifest['files']==installed['files']
            and set(manifest['files'])==FILES, 'Unexpected version in this profile.')
    bundled=BASE/'dist'/PACKAGE
    if bundled.is_file():
        require(verify(bundled)['files'] == manifest['files'], 'The installed files differ from the bundled package.')
    for path,sha in manifest['files'].items():
        file=mods/ID/path
        require(not file.is_symlink() and not file.parent.is_symlink(), 'A mod file is a symbolic link.')
        require(digest(file.read_bytes())==sha, 'Installed file changed. Check '+path)
    return source

def install():
    if PROFILE.exists() or PROFILE.is_symlink():
        return check(PROFILE)
    package=BASE/'dist'/PACKAGE
    if not package.is_file():
        package=BASE/'.triforge/Packages'/f'{ID}-{VERSION}.tfmod'
    verify(package)
    source=assets()
    PROFILE.parent.mkdir(parents=True,exist_ok=True)
    # Le lanceur ignore les dossiers cachés. Une installation interrompue ne remplace aucun profil.
    staging=Path(tempfile.mkdtemp(prefix='.dungeon-master-',dir=PROFILE.parent))
    (staging/'.dungeon-master').write_text(ID+'\n')
    write_json(staging/'profile.json',{'name':'Dungeon Master 1.3','rom':source.parent.name,
              'notes':'Dungeon Master · 9 for Hyrule · Y for the Magic Mirror · 0 for the war table · H for help · English / français.'})
    conf=json.loads((BASE/'scripts/settings.json').read_bytes())
    conf['controls']['inBackground']=False
    conf['audio'].update(enabled=True, music=False)
    write_json(staging/'settings.json',conf)
    (staging/'Mods').mkdir()
    shutil.copyfile(package,staging/'Mods'/PACKAGE)
    subprocess.run(args(staging,source)+['--install-mods'],cwd=staging,check=True)
    check(staging)
    require(not PROFILE.exists() and not PROFILE.is_symlink(),'Profile folder already exists.')
    staging.rename(PROFILE)
    return check(PROFILE)

def smoke(source):
    # Un paquet .app signé doit rester en lecture seule.
    root=(Path.home()/'Library/Caches/local.valbois.dungeonmaster' if BASE.name=='Resources'
          else BASE/'.triforge/runs')
    root.mkdir(exist_ok=True,parents=True)
    scratch=Path(tempfile.mkdtemp(prefix='installation-',dir=root))
    pf=scratch/'profile'
    shutil.copytree(PROFILE/'Mods'/ID,pf/'Mods'/ID)
    shutil.copyfile(PROFILE/'settings.json',pf/'settings.json')
    (scratch/'raw').mkdir()
    subprocess.run(args(pf,source)+['--DM_DIRECT=1','--DM_LOG=1','--TF_FAST=1','--TF_NOAUDIO=1',
        '--TF_NOTOASTS=1','--TF_MOUSE=208:923,653;215-219:923,653:L;222:640,360;450:832,264;700-708:832,264:L',
        '--TF_SHOT=-1,112;209;260;555;1220;1550;2270;3600,'+str(scratch/'raw')],cwd=scratch,check=True,timeout=65)
    state=json.loads((pf/'saves/mods'/ID/'file1.json').read_bytes())['colonie']
    require(state['Deposited']==30 and state['Gold']==150 and state['Well']==300 and
        '0 substitutions' in (pf/'Mods/mods.log').read_text(),'Profile test failed.')
    (scratch/'resume').mkdir()
    subprocess.run(args(pf,source)+['--DM_DIRECT=1','--DM_LOG=1','--TF_FAST=1','--TF_NOAUDIO=1',
        '--TF_NOTOASTS=1','--TF_SHOT=-1,115;243;601,'+str(scratch/'resume')],
        cwd=scratch,check=True,timeout=45)
    again=json.loads((pf/'saves/mods'/ID/'file1.json').read_bytes())['colonie']
    require(again['Time']>state['Time'] and again['Gold']==150 and again['Deposited']==30 and
            again['Transit']==again['Loose']==0 and len(again['People'])==4 and
            'reprise ·' in (pf/'Mods/mods.log').read_text(),'Could not resume the test profile.')
    print('Smoke test passed in a temporary copy. 30 rupees deposited and retained after relaunch.')

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    group=parser.add_mutually_exclusive_group()
    group.add_argument('--install',action='store_true',help='Set up the profile without playing.')
    group.add_argument('--check',action='store_true',help='Check the profile without changing it.')
    group.add_argument('--smoke',action='store_true',help='Test a temporary copy of the installed mod.')
    opts=parser.parse_args()
    source=check(PROFILE) if opts.check or opts.smoke else install()
    print('Dungeon Master · verified profile', PROFILE,flush=True)
    if opts.smoke:
        smoke(source)
    elif not opts.install and not opts.check:
        os.chdir(PROFILE)
        os.execv(str(ENGINE),args(PROFILE,source)+['--DM_DIRECT=1'])

if __name__=='__main__':
    try:
        main()
    except (ValueError,KeyError,RuntimeError,OSError,subprocess.SubprocessError,zipfile.BadZipFile) as e:
        print('Dungeon Master —',e,file=sys.stderr)
        sys.exit(1)
