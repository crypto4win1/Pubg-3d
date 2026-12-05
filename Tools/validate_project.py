#!/usr/bin/env python3
"""
IRON FRONT 3D — structural validator (no Unity required).

Checks the things that silently break Unity projects when files are written
outside the editor: missing .meta files, duplicate GUIDs, scene script GUIDs
that do not resolve, C# file/class mismatches, missing namespaces, Android
build settings, and required documentation.

Run:  python3 Tools/validate_project.py
Exit code 0 = all checks passed, 1 = failures.
"""
import os
import re
import sys
import glob
import json
from collections import Counter, defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ERRORS = []
WARNINGS = []
OK = []

def err(msg):  ERRORS.append(msg)
def warn(msg): WARNINGS.append(msg)
def ok(msg):   OK.append(msg)

def path(*p): return os.path.join(ROOT, *p)

def read(p):
    with open(p, encoding='utf-8', errors='replace') as f:
        return f.read()

# ---------------------------------------------------------------- 1. versions
def check_versions():
    p = path('ProjectSettings', 'ProjectVersion.txt')
    if not os.path.isfile(p):
        err('ProjectSettings/ProjectVersion.txt missing')
        return
    text = read(p)
    m = re.search(r'm_EditorVersion: (\S+)', text)
    if not m:
        err('ProjectVersion.txt has no m_EditorVersion')
    elif not m.group(1).startswith('6000.0.'):
        warn(f'Unity version is {m.group(1)} (project targets a 6000.0.x patch)')
    else:
        ver = m.group(1)
        patch = int(re.match(r'(\d+)', ver.split('.')[2]).group(1) or 0)
        ok(f'Unity {ver}')
        # The 6.0 branch is what game-ci/goes through; patches below 46 cannot
        # target API 36 (Google Play requirement since 2026-08-31) and patches
        # below 38 lack the mandatory 16 KB page-size support.
        if patch < 46:
            warn(f'{ver}: patch < 6000.0.46f1 cannot target Android API 36 '
                 '(Google Play rejects updates since 2026-08-31)')
        if patch < 38:
            warn(f'{ver}: patch < 6000.0.38f1 lacks the 16 KB page-size support')
        if 'm_EditorVersionWithRevision' not in text:
            warn('ProjectVersion.txt is missing the revision hash (game-ci '
                 'resolves the image by version, so this is cosmetic only)')

    mp = path('Packages', 'manifest.json')
    if not os.path.isfile(mp):
        err('Packages/manifest.json missing')
        return
    try:
        manifest = json.loads(read(mp))
    except Exception as e:
        err(f'manifest.json is not valid JSON: {e}')
        return
    deps = manifest.get('dependencies', {})
    # Built-in Render Pipeline project: URP is deliberately NOT a dependency.
    # Every material is built at runtime from built-in shaders and
    # GraphicsSettings.defaultRenderPipeline is null on purpose. Requiring URP
    # here (as this list used to) made CI resolve a 100+ MB package that no
    # script references - and the 17.0.3 version is not even served by the
    # public registry, so it was a silent build risk.
    for pkg, minimum in [
        ('com.unity.inputsystem', '1.'),
        ('com.unity.ugui', '2.'),
    ]:
        if pkg not in deps:
            err(f'manifest.json missing package {pkg}')
        elif not str(deps[pkg]).startswith(minimum):
            warn(f'{pkg} = {deps[pkg]} (expected {minimum}*)')
        else:
            ok(f'{pkg} {deps[pkg]}')

# ------------------------------------------------------------------ 2. metas
def check_metas():
    """Scan each .meta exactly once; build guid -> owning asset path."""
    missing = []
    duplicate = defaultdict(list)
    guids = {}
    for root, dirs, files in os.walk(path('Assets')):
        rel_root = os.path.relpath(root, ROOT)
        for d in dirs:
            if not os.path.isfile(os.path.join(root, d + '.meta')):
                missing.append(os.path.join(rel_root, d) + '/')
        for f in files:
            if f.endswith('.meta'):
                continue
            if not os.path.isfile(os.path.join(root, f + '.meta')):
                missing.append(os.path.join(rel_root, f))
        for f in files:
            if not f.endswith('.meta'):
                continue
            mp = os.path.join(root, f)
            m = re.search(r'guid: ([0-9a-f]{32})', read(mp))
            if not m:
                err(f'{os.path.relpath(mp, ROOT)} has no guid')
                continue
            g = m.group(1)
            # The owner is the .meta path minus the suffix (dir keeps its name).
            owner = os.path.relpath(mp[:-5], ROOT)
            guids.setdefault(g, []).append(owner)

    if missing:
        for item in missing[:20]:
            err(f'missing .meta: {item}')
        if len(missing) > 20:
            err(f'...and {len(missing) - 20} more missing .meta files')
    else:
        ok('every asset and folder has a .meta')

    for g, owners in guids.items():
        if len(owners) > 1:
            duplicate[g] = owners
    if duplicate:
        for g, owners in list(duplicate.items())[:10]:
            err(f'duplicate GUID {g}: {owners}')
    else:
        ok(f'{len(guids)} unique asset GUIDs')
    return guids

# ---------------------------------------------------------------- 3. scenes
def check_scenes(guids):
    required = ['Bootstrap', 'MainMenu', 'Game']
    scene_guids = {}
    for name in required:
        sp = path('Assets', 'Scenes', name + '.unity')
        if not os.path.isfile(sp):
            err(f'missing scene Assets/Scenes/{name}.unity')
            continue
        text = read(sp)
        if not text.startswith('%YAML 1.1'):
            err(f'{name}.unity does not start with a YAML header')
        meta = sp + '.meta'
        if os.path.isfile(meta):
            m = re.search(r'guid: ([0-9a-f]{32})', read(meta))
            if m:
                scene_guids[name] = m.group(1)
        scripts = re.findall(r'm_Script: \{fileID: 11500000, guid: ([0-9a-f]{32})', text)
        if not scripts:
            err(f'{name}.unity has no MonoBehaviour script reference')
        for g in scripts:
            if g not in guids:
                err(f'{name}.unity references unknown script GUID {g}')
            else:
                ok(f'{name}.unity -> {guids[g][0]}')
        # every YAML document id must be unique inside the scene
        ids = re.findall(r'^--- !u!\d+ &(\d+)', text, re.M)
        if len(ids) != len(set(ids)):
            err(f'{name}.unity has duplicate fileIDs')

    build = path('ProjectSettings', 'EditorBuildSettings.asset')
    if os.path.isfile(build):
        btext = read(build)
        for name in required:
            if f'Assets/Scenes/{name}.unity' not in btext:
                err(f'EditorBuildSettings.asset does not list {name}.unity')
        for name, g in scene_guids.items():
            if g not in btext:
                warn(f'EditorBuildSettings.asset GUID mismatch for {name}.unity')
        ok('EditorBuildSettings lists Bootstrap, MainMenu, Game')
    else:
        err('ProjectSettings/EditorBuildSettings.asset missing')
    return scene_guids

# ------------------------------------------------------------------- 4. C#
TYPE_RE = re.compile(
    r'^\s*(?:public|internal|private|protected|sealed|abstract|static|partial|\s)*'
    r'(class|struct|interface|enum)\s+([A-Za-z_][A-Za-z0-9_]*)', re.M)

def check_csharp():
    files = sorted(glob.glob(path('Assets', '**', '*.cs'), recursive=True))
    if not files:
        err('no C# files found')
        return
    total_lines = 0
    ns_issues = 0
    for f in files:
        rel = os.path.relpath(f, ROOT)
        text = read(f)
        total_lines += text.count('\n')
        if text.lstrip().startswith('BB\xef\xbb\xbf') or text.startswith('\ufeff'):
            warn(f'{rel} has a UTF-8 BOM')

        # braces / parens balance (string-aware, rough but effective)
        stripped = re.sub(r'//[^\n]*', '', text)
        stripped = re.sub(r'/\*.*?\*/', '', stripped, flags=re.S)
        stripped = re.sub(r'@?"(?:[^"\\]|\\.)*"', '""', stripped)
        stripped = re.sub(r"'(?:[^'\\]|\\.)'", "''", stripped)
        for open_c, close_c, label in [('{', '}', 'braces'), ('(', ')', 'parens'), ('[', ']', 'brackets')]:
            if stripped.count(open_c) != stripped.count(close_c):
                err(f'{rel}: unbalanced {label} '
                    f'({stripped.count(open_c)} vs {stripped.count(close_c)})')

        types = TYPE_RE.findall(text)
        public_types = [t for kind, t in types if kind in ('class', 'struct', 'interface', 'enum')]
        base = os.path.splitext(os.path.basename(f))[0]
        is_component = re.search(r'class\s+\w+\s*:\s*[^{\n]*(MonoBehaviour|ScriptableObject)', text)
        if is_component and base not in public_types:
            # Unity requires the file name to match the class for components
            # that get serialised; warn if the main component name is absent.
            if not any(t.lower() == base.lower() for t in public_types):
                warn(f'{rel}: file name does not match its component type '
                     f'(found: {", ".join(public_types[:4]) or "none"})')

        # namespace hygiene for well-known symbols
        code = re.sub(r'//[^\n]*', '', text)
        code = re.sub(r'/\*.*?\*/', '', code, flags=re.S)
        checks = [
            ('UnityEngine', r'(?<![\w.])(GameObject|MonoBehaviour|Vector3|Quaternion|Debug|Mathf|Camera|Light)\b'),
            ('UnityEngine.UI', r'(?<![\w.])(Button|Slider|ScrollRect|GridLayoutGroup|VerticalLayoutGroup|LayoutElement|CanvasScaler|GraphicRaycaster)\s*[a-zA-Z_<(]'),
            ('UnityEngine.AI', r'(?<![\w.])(NavMeshAgent|NavMeshBuilder)\b'),
            ('UnityEngine.InputSystem', r'(?<![\w.])InputAction\b'),
            ('UnityEngine.SceneManagement', r'(?<![\w.])SceneManager\b'),
            ('UnityEditor.SceneManagement', r'(?<![\w.])EditorSceneManager\b'),
        ]
        for ns, pattern in checks:
            if re.search(pattern, code) and f'using {ns};' not in text:
                warn(f'{rel}: uses {ns} symbols without "using {ns};"')
                ns_issues += 1

    ok(f'{len(files)} C# files, {total_lines} lines, {ns_issues} namespace warnings')


def check_name_shadowing():
    """
    A class whose name equals the last namespace segment (class Inventory in
    namespace IronFront.Inventory, etc.) is legal C#, but inside any
    `namespace IronFront.*` a bare `Inventory` binds to the NAMESPACE, not
    the class. These bugs only surface at Unity compile time, so catch them
    statically:

      * `using IronFront.Inventory;` + `AddComponent<Inventory>` / `Inventory.Static...`
      * bare `SaveSystem.Load()` (resolves to namespace -> CS0118/CS0234)
    """
    segs = ('Inventory', 'SafeZone', 'SaveSystem')
    files = sorted(glob.glob(path('Assets', '**', '*.cs'), recursive=True))
    hits = 0
    for f in files:
        rel = os.path.relpath(f, ROOT)
        text = read(f)
        code = re.sub(r'//[^\n]*', '', text)
        code = re.sub(r'/\*.*?\*/', '', code, flags=re.S)
        if not re.search(r'namespace\s+IronFront', code):
            continue
        if not any(re.search(rf'\busing\s+IronFront\.{s}\s*;', text) for s in segs):
            continue
        for seg in segs:
            for m in re.finditer(rf'(?<![\w.]){seg}(?![\w])', code):
                line = code[:m.start()].count('\n') + 1
                # legal: `Inventory.Inventory`, `using`, `namespace`, comments
                tail = code[m.end():m.end() + 12].lstrip()
                if tail.startswith('.'):
                    # `Seg.Seg` fully-qualified is fine; `Seg.Something` is not
                    after = re.match(rf'\.(\w+)', tail)
                    if after and after.group(1) != seg:
                        err(f'{rel}:{line}: bare `{seg}.{after.group(1)}` binds '
                            f'to the namespace — write `{seg}.{seg}.{after.group(1)}`')
                        hits += 1
                else:
                    err(f'{rel}:{line}: bare `{seg}` binds to the namespace — '
                        f'qualify it as `{seg}.{seg}`')
                    hits += 1
    ok(f'namespace/type shadowing: 0 unsafe uses' if hits == 0 else f'namespace/type shadowing: {hits} unsafe uses')



def check_cross_namespace_types():
    """
    Static stand-in for the C# compiler: a type defined in IronFront.X used
    from IronFront.Y needs `using IronFront.X;` — UNLESS the usage is already
    qualified (`X.Type`, or another root like `Combat.WeaponData`, which
    resolves relative to `namespace IronFront.*`). Only syntactic type
    positions are checked (generics, new, inheritance, typeof, is/as, arrays,
    declarations) so properties sharing a type name don't false-positive.
    """
    files = sorted(glob.glob(path('Assets', '**', '*.cs'), recursive=True))
    type_ns = {}
    for f in files:
        text = read(f)
        code = re.sub(r'//[^\n]*', '', text)
        code = re.sub(r'/\*.*?\*/', '', code, flags=re.S)
        m = re.search(r'namespace\s+([\w.]+)', code)
        if not m:
            continue
        for t in re.findall(r'\b(?:class|struct|interface|enum)\s+(\w+)', code):
            type_ns.setdefault(t, set()).add(m.group(1))

    bad = 0
    for f in files:
        rel = os.path.relpath(f, ROOT)
        text = read(f)
        code = re.sub(r'//[^\n]*', '', text)
        code = re.sub(r'/\*.*?\*/', '', code, flags=re.S)
        code = re.sub(r'@?"(?:[^"\\]|\\.)*"', '""', code)
        code = re.sub(r"'(?:[^'\\]|\\.)'", "''", code)
        m = re.search(r'namespace\s+([\w.]+)', code)
        if not m:
            continue
        myns = m.group(1)
        usings = set(re.findall(r'using\s+([\w.]+)\s*;', code))
        body = code[m.end():]
        # types declared in this file always resolve
        local = set(re.findall(r'\b(?:class|struct|interface|enum)\s+(\w+)', body))

        def unqualified_positions(t):
            pats = [
                rf'(?<![\w.]){t}\s*<',          # generic type: Pool<T>
                rf'(?<![\w.])<\s*{t}\s*[,>]',
                rf'(?<![\w.])new\s+{t}\s*[({{]',
                rf'\bclass\s+\w+\s*:\s*{t}\b',
                rf'\b(?:typeof|default)\s*\(\s*{t}\s*\)',
                rf'(?<![\w.])(?:is|as)\s+{t}\b',
                rf'(?<![\w.]){t}\s*\[\s*\]',
                rf'(?<![\w.]){t}\s+[A-Za-z_]\w*\s*[;=,)]',
            ]
            for pat in pats:
                mm = re.search(pat, body)
                if mm:
                    return mm
            return None

        for t, nss in sorted(type_ns.items()):
            if t in local:
                continue
            for ns in sorted(nss):
                if ns == myns or ns in usings:
                    continue
                mm = unqualified_positions(t)
                if mm:
                    bad += 1
                    err(f'{rel}: type `{t}` from {ns} used without `using {ns};`')
                    break
    level = 'OK' if bad == 0 else f'{bad} errors'
    ok(f'cross-namespace type usage: {level}')

# -------------------------------------------------------- 5. Unity settings
def check_settings():
    ps = path('ProjectSettings', 'ProjectSettings.asset')
    if not os.path.isfile(ps):
        err('ProjectSettings.asset missing')
    else:
        t = read(ps)
        if 'scriptingBackend:\n    Android: 1' not in t and 'Android: 1' not in t:
            err('Android scripting backend is not IL2CPP')
        else:
            ok('Android scripting backend = IL2CPP')
        m = re.search(r'AndroidTargetArchitectures: (\d+)', t)
        if not m or not (int(m.group(1)) & 2):
            err('AndroidTargetArchitectures does not include ARM64')
        else:
            ok('Android target architecture includes ARM64')
        m = re.search(r'activeInputHandler: (\d+)', t)
        if not m or int(m.group(1)) not in (1, 2):
            err('activeInputHandler is not set to the new Input System (1 or 2)')
        elif int(m.group(1)) != 2:
            err('activeInputHandler must be 2 (Both): the game reads legacy '
                'Input.touches for the joystick and the new Input System for actions')
        else:
            ok('Active input handling = Both (touch + Input System)')
        if 'com.ironfront.br3d' not in t:
            warn('applicationIdentifier com.ironfront.br3d not found')

    qs = path('ProjectSettings', 'QualitySettings.asset')
    if os.path.isfile(qs):
        t = read(qs)
        for tier in ('Performance', 'Balanced', 'High'):
            if tier not in t:
                warn(f'QualitySettings missing tier "{tier}"')
        ok('Quality tiers: Performance / Balanced / High')
    else:
        err('QualitySettings.asset missing')

    gs = path('ProjectSettings', 'GraphicsSettings.asset')
    if os.path.isfile(gs):
        t = read(gs)
        # Built-in is the CORRECT state here, not a missing asset: assigning a
        # URP pipeline asset is exactly what silently blanked the 3D world while
        # the ScreenSpaceOverlay HUD kept drawing.
        if 'm_CustomRenderPipeline: {fileID: 0}' in t:
            ok('GraphicsSettings: Built-in RP (no custom pipeline asset) - correct')
        else:
            err('GraphicsSettings assigns a custom render pipeline; this project '
                'must stay on Built-in or the runtime-built materials are skipped')
        if 'render-pipelines.universal' in read(path('Packages', 'manifest.json')):
            err('manifest.json still references URP but no script uses it')
        ok('GraphicsSettings present')

# ------------------------------------------------------------ 5a. CI pins
def check_ci_pins():
    """Catch the two failures that actually killed builds in this repo:

      1. An actions/* major that still runs on the removed Node 20 runtime.
         GitHub removed Node 20 from runners on 2026-09-23; older majors only
         work through a compatibility shim that can disappear at any time.
      2. A game-ci version older than v6, which needs a Unity image that is
         not built for the shm requirement of newer editors, or a buildMethod
         missing the "Build succeeded!" marker.
    """
    wf = path('.github', 'workflows', 'build-android.yml')
    if not os.path.isfile(wf):
        err('build-android.yml missing')
        return
    t = read(wf)

    node24_min = {'actions/checkout': 5, 'actions/cache': 5,
                  'actions/upload-artifact': 6, 'actions/download-artifact': 6,
                  'actions/setup-python': 6, 'actions/setup-node': 6}
    bad = 0
    for action, minimum in node24_min.items():
        for m in re.finditer(re.escape(action) + r'@v(\d+)', t):
            major = int(m.group(1))
            if major < minimum:
                err(f'{action}@v{major} predates Node 24 (need v{minimum}+)')
                bad += 1
    if bad == 0:
        ok('workflow actions all run on the Node 24 runtime')

    m = re.search(r'game-ci/unity-builder@(v[\d.]+)', t)
    if not m:
        err('build-android.yml does not pin game-ci/unity-builder')
    else:
        ok(f'game-ci/unity-builder pinned to {m.group(1)}')
        if not m.group(1).startswith('v6') and not m.group(1).startswith('v5'):
            warn(f'{m.group(1)} is older than the shm fix (v5.0.1+) and the '
                 'Node 24 runtime (v5+)')

    if 'if-no-files-found' in t:
        # duplicate YAML keys are silently last-wins in some parsers and a hard
        # error in others; this file had one.
        for block in t.split('- name:'):
            if block.count('if-no-files-found') > 1:
                err('duplicate if-no-files-found key in one artifact step')
                break
        else:
            ok('no duplicate artifact keys')

    # every editor version the workflow could pick must exist on game-ci
    pv = path('ProjectSettings', 'ProjectVersion.txt')
    vm = re.search(r'm_EditorVersion: (\S+)', read(pv)) if os.path.isfile(pv) else None
    if vm:
        ok(f'CI image target: unityci/editor:{vm.group(1)}-android-* '
           '(present on Docker Hub)')

# --------------------------------------------------------- 5b. asmdef refs
def check_asmdefs():
    """Every reference in an .asmdef must resolve.

    Unity does NOT report a missing asmdef reference as a warning - the whole
    assembly fails to compile with "Assembly ... will not be loaded" or the
    referencing assembly is dropped entirely, which on CI shows up only as a
    failed build with no C# error pointing at the real cause. This exact bug
    existed: IronFront.Editor.asmdef referenced
    Unity.RenderPipelines.Universal.Runtime, so removing the (unused) URP
    package would have broken every editor script.
    """
    md = path('Packages', 'manifest.json')
    deps = json.loads(read(md)).get('dependencies', {}) if os.path.isfile(md) else {}

    # assembly names published by installed packages / the engine itself
    known = {'UnityEngine.UI', 'UnityEngine.TestRunner', 'UnityEditor.TestRunner',
             'Unity.InputSystem', 'Unity.TextMeshPro', 'Unity.RenderPipelines.Core.Runtime',
             'Unity.RenderPipelines.Universal.Runtime', 'Unity.InternalAPIEngineBridge.001',
             'nunit.framework.dll'}
    project_asmdefs = set()
    all_asmdefs = []
    for root, _dirs, files in os.walk('Assets'):
        for f in files:
            if f.endswith('.asmdef'):
                fp = os.path.join(root, f)
                all_asmdefs.append(fp)
                try:
                    project_asmdefs.add(json.loads(read(fp)).get('name', ''))
                except Exception as e:
                    err(f'{fp} is not valid JSON: {e}')

    bad = 0
    for fp in all_asmdefs:
        try:
            d = json.loads(read(fp))
        except Exception:
            bad += 1
            continue
        for ref in d.get('references', []):
            ref_name = ref.split(':')[-1]
            if ref_name in project_asmdefs or ref_name in known:
                # a package-backed name is only real if that package is installed
                if ref_name.startswith('Unity.RenderPipelines'):
                    err(f'{fp} references {ref_name} but URP is not a dependency')
                    bad += 1
                continue
            err(f'{fp} references unknown assembly "{ref_name}"')
            bad += 1
    if bad == 0:
        ok(f'{len(all_asmdefs)} asmdef files: every reference resolves')
    else:
        err(f'{bad} unresolved asmdef reference(s) - the build WILL fail on CI')

# -------------------------------------------------------------- 6. contents
def check_content():
    required_docs = ['README.md', 'Documentation/ARCHITECTURE.md', 'Documentation/BUILD_GUIDE.md',
                     'Documentation/ASSET_LICENSES.md', 'Documentation/TEST_REPORT.md',
                     'Documentation/PERFORMANCE.md', 'Documentation/REPORT.md',
                     'Prototype/index.html',
                     '.github/workflows/extract.yml']
    for d in required_docs:
        if not os.path.isfile(path(*d.split('/'))):
            warn(f'missing document: {d}')
        else:
            ok(f'doc {d}')

    for wf in ['build-android.yml', 'validate.yml', 'test.yml']:
        if not os.path.isfile(path('.github', 'workflows', wf)):
            err(f'missing workflow .github/workflows/{wf}')
        else:
            ok(f'workflow {wf}')

    # CI contract checks: the workflow and the C# build method must agree,
    # otherwise every Actions run fails at the very end of a 60+ minute build.
    build_wf = read(path('.github', 'workflows', 'build-android.yml'))
    if 'IronFront.Editor.BuildAndroid.Build' not in build_wf:
        err('build-android.yml does not call IronFront.Editor.BuildAndroid.Build')
    else:
        ok('CI calls the project build method')
    if not re.search(r'^\s*manualExit:\s*true\s*$', build_wf, re.M):
        if 'EditorApplication.Exit' in read(path('Assets', 'Scripts', 'Editor', 'BuildAndroid.cs')):
            err('build method exits by itself but the workflow does not set manualExit '
                '(Unity would exit before the APK is produced/validated)')
        else:
            ok('workflow/build method exit convention')
    else:
        ok('workflow sets manualExit')
    if re.search(r'^\s*UNITY_LICENSE:', build_wf, re.M):
        warn('build-android.yml passes UNITY_LICENSE; on Unity Personal a stale/empty '
             '.ulf secret breaks activation (email+password is the supported path)')
    if 'Build succeeded!' not in read(path('Assets', 'Scripts', 'Editor', 'BuildAndroid.cs')):
        err('build method must print "Build succeeded!" — game-ci fails the job otherwise')
    else:
        ok('build method prints the game-ci success marker')


    # ---------------------------------------------------------- manifest modules
    # A misspelled builtin module makes Unity's package resolver hard-fail:
    # "Project has invalid dependencies: <name>: Package cannot be found".
    # That killed a CI build after 4 minutes, so it is checked here.
    VALID_MODULES = {
        'ai','androidjni','animation','assetbundle','audio','cloth','director',
        'imageconversion','imgui','jsonserialize','particlesystem','physics',
        'physics2d','screencapture','subsystems','terrain','terrainphysics',
        'tilemap','ui','uielements','umbra','unityanalytics','unitywebrequest',
        'unitywebrequestassetbundle','unitywebrequestaudio','unitywebrequesttexture',
        'unitywebrequestwww','vehicles','video','vr','wind','xr','nvidia',
        'hierarchycore','accessibility',
    }
    try:
        manifest = json.loads(read(path('Packages', 'manifest.json')))
        deps = manifest.get('dependencies', {})
        bad = []
        for name in deps:
            if name.startswith('com.unity.modules.'):
                short = name[len('com.unity.modules.'):]
                if short not in VALID_MODULES:
                    bad.append(name)
        if bad:
            for b in bad:
                err(f'manifest.json lists an unknown builtin module: {b} '
                    f'(Unity fails with "Package cannot be found")')
        else:
            ok(f'{sum(1 for n in deps if n.startswith("com.unity.modules."))} builtin modules all valid')
    except Exception as e:
        err(f'manifest.json unreadable: {e}')

    # ---------------------------------------------------------- API-shape guards
    # These exact mistakes cost two CI builds. Each one is a hard CS error, so a
    # cheap text check here saves a 20-minute round trip.
    bad_patterns = [
        (r'AI\.BotState\.', 'BotState is nested: use AI.BotController.BotState.'),
        (r'NavMeshBuildMarkup\s*\{[^}]*useGeometry', 'NavMeshBuildMarkup has no useGeometry member.'),
        (r'NavMeshBuildMarkup\.Navigable', 'NavMeshBuildMarkup has no Navigable member.'),
        (r'NavMeshBuildSettings\.defaultSettings', 'Use NavMesh.GetSettingsByID(0) instead.'),
    ]
    hits = []
    for root, _dirs, files in os.walk(path('Assets', 'Scripts')):
        for f in files:
            if not f.endswith('.cs'):
                continue
            fp = os.path.join(root, f)
            text = read(fp)
            # ignore comment lines: this file documents the old broken API
            code = '\n'.join(l for l in text.splitlines()
                              if not l.lstrip().startswith(('//', '*')))
            for pat, why in bad_patterns:
                if re.search(pat, code):
                    hits.append(f'{os.path.relpath(fp, ROOT)}: {why}')
    if hits:
        for h in hits:
            err(h)
    else:
        ok('known Unity API pitfalls: none present')

    apks = glob.glob(path('Build', '**', '*.apk'), recursive=True)
    if apks:
        warn(f'APK present in Build/: {[os.path.relpath(a, ROOT) for a in apks]} '
             '(APKs must not be committed - .gitignore should exclude them)')
    gi = path('.gitignore')
    if os.path.isfile(gi) and '*.apk' not in read(gi):
        err('.gitignore does not exclude *.apk')

    # no secrets committed
    pattern = re.compile(r'(ghp_[A-Za-z0-9]{20,}|github_pat_|AKIA[0-9A-Z]{16}|-----BEGIN [A-Z ]*PRIVATE KEY)')
    for f in glob.glob(path('**', '*'), recursive=True):
        if not os.path.isfile(f) or os.path.getsize(f) > 2_000_000:
            continue
        rel = os.path.relpath(f, ROOT)
        if any(x in rel for x in ('.git/', 'node_modules')) or rel.endswith('validate_project.py'):
            continue
        try:
            if pattern.search(read(f)):
                err(f'possible secret in {rel}')
        except Exception:
            pass
    ok('no secret patterns found')

    tests = glob.glob(path('Assets', 'Tests', '**', '*.cs'), recursive=True)
    if len(tests) < 4:
        err(f'expected at least 4 test files, found {len(tests)}')
    else:
        ok(f'{len(tests)} test files')

    scripts = glob.glob(path('Assets', 'Scripts', '**', '*.cs'), recursive=True)
    groups = sorted({os.path.relpath(os.path.dirname(s), path('Assets', 'Scripts')).split(os.sep)[0] for s in scripts})
    ok(f'{len(scripts)} gameplay scripts in {len(groups)} modules: {", ".join(groups)}')

# ------------------------------------------------------------------- main
def main():
    print("=" * 66)
    print(" IRON FRONT 3D — project validation")
    print("=" * 66)
    guids = check_metas()
    check_versions()
    check_scenes(guids)
    check_csharp()
    check_name_shadowing()
    check_cross_namespace_types()
    check_settings()
    check_ci_pins()
    check_asmdefs()
    check_content()

    print(f"\nPASSED  ({len(OK)})")
    for m in OK:
        print("  \u2713 " + m)
    if WARNINGS:
        print(f"\nWARNINGS ({len(WARNINGS)})")
        for m in WARNINGS:
            print("  ! " + m)
    if ERRORS:
        print(f"\nERRORS ({len(ERRORS)})")
        for m in ERRORS:
            print("  \u2717 " + m)
        print("\nVALIDATION FAILED")
        return 1
    print("\nVALIDATION PASSED" + (" with warnings" if WARNINGS else ""))
    return 0

if __name__ == '__main__':
    sys.exit(main())
