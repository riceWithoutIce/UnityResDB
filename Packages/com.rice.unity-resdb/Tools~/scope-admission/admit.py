"""Read-only Windows scope admission. No Unity, service, query, or consumer writes."""
import argparse
import collections
import ctypes
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import time
import tomllib
from datetime import datetime, timezone

LIMITS = dict(resources=128, source_bytes=1024**2, meta_bytes=64*1024,
              total_source_bytes=32*1024**2)
SUPPORTED = {'.mat': 'Material', '.anim': 'Animation'}
MAX_ENTRIES = 2_000_000
MAX_SECONDS = 600


def utc():
    return datetime.now(timezone.utc).isoformat()


def fingerprint(path):
    s = os.stat(path, follow_symlinks=False)
    # Windows provider layers can report zero inode/device through DirEntry and
    # real values through os.stat; retain stable content identity only.
    return dict(size=s.st_size, mtime_ns=s.st_mtime_ns,
                attributes=getattr(s, 'st_file_attributes', 0))


def no_reparse(path):
    path = Path(os.path.abspath(path))
    for p in reversed((path, *path.parents)):
        s = os.stat(p, follow_symlinks=False)
        if stat.S_ISLNK(s.st_mode) or getattr(s, 'st_file_attributes', 0) & 0x400:
            raise ValueError('reparse_path:' + str(p))
    return path


def shared_bytes(path, maximum):
    """CreateFile read-only, sharing READ|WRITE|DELETE; reject reparse ancestry."""
    from ctypes import wintypes
    no_reparse(path)
    k = ctypes.WinDLL('kernel32', use_last_error=True)
    k.CreateFileW.argtypes = [wintypes.LPCWSTR, wintypes.DWORD, wintypes.DWORD,
                             ctypes.c_void_p, wintypes.DWORD, wintypes.DWORD, wintypes.HANDLE]
    k.CreateFileW.restype = wintypes.HANDLE
    k.ReadFile.argtypes = [wintypes.HANDLE, ctypes.c_void_p, wintypes.DWORD,
                          ctypes.POINTER(wintypes.DWORD), ctypes.c_void_p]
    k.CloseHandle.argtypes = [wintypes.HANDLE]
    h = k.CreateFileW(str(path), 0x80000000, 7, None, 3, 0x200080, None)
    if h == ctypes.c_void_p(-1).value:
        raise ctypes.WinError(ctypes.get_last_error())
    primary = None
    try:
        buf = ctypes.create_string_buffer(maximum + 1)
        n = wintypes.DWORD()
        if not k.ReadFile(h, buf, maximum + 1, ctypes.byref(n), None):
            raise ctypes.WinError(ctypes.get_last_error())
        if n.value > maximum:
            raise ValueError('read_limit:' + str(path))
        no_reparse(path)
        return buf.raw[:n.value]
    except BaseException as e:
        primary = e
        raise
    finally:
        if not k.CloseHandle(h):
            e = ctypes.WinError(ctypes.get_last_error())
            if primary:
                primary.add_note('secondary_close_failure:' + repr(e))
            else:
                raise e


def stable_read(path, maximum=4*1024**2):
    before = fingerprint(path)
    if before['size'] > maximum:
        raise ValueError('stat_read_limit:' + str(path))
    raw = shared_bytes(path, maximum)
    after = fingerprint(path)
    if before != after or len(raw) != before['size']:
        raise ValueError('changed_during_read:' + str(path))
    return raw, dict(stat=after, sha256=hashlib.sha256(raw).hexdigest())


def strict_json(raw):
    def pairs(items):
        d = {}
        for k, v in items:
            if k in d:
                raise ValueError('duplicate_json_key:' + k)
            d[k] = v
        return d
    return json.loads(raw.decode('utf-8-sig'), object_pairs_hook=pairs)


def write(path, data):
    Path(path).write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def inventory(project, max_entries=MAX_ENTRIES, max_seconds=MAX_SECONDS):
    root = no_reparse(project / 'Assets')
    start = time.monotonic()
    result = dict(started=utc(), directory_walks=1, entries=0, directories=0,
                  errors=[], skipped_reparse=[], changed_directories=[],
                  limits=dict(entries=max_entries, seconds=max_seconds), supported=[])
    others, metas = collections.Counter(), {}
    stack = [root]
    while stack:
        directory = stack.pop()
        rel = directory.relative_to(project).as_posix()
        try:
            no_reparse(directory)
            before = fingerprint(directory)
            result['directories'] += 1
            with os.scandir(directory) as entries:
                for entry in entries:
                    result['entries'] += 1
                    if result['entries'] > max_entries or time.monotonic()-start > max_seconds:
                        raise TimeoutError('inventory_budget_exceeded')
                    p = Path(entry.path)
                    r = p.relative_to(project).as_posix()
                    try:
                        s = entry.stat(follow_symlinks=False)
                        if entry.is_symlink() or getattr(s, 'st_file_attributes', 0) & 0x400:
                            result['skipped_reparse'].append(r)
                        elif stat.S_ISDIR(s.st_mode):
                            stack.append(p)
                        elif stat.S_ISREG(s.st_mode):
                            ext = p.suffix.lower()
                            info = dict(size=s.st_size, mtime_ns=s.st_mtime_ns,
                                        attributes=getattr(s, 'st_file_attributes', 0))
                            if ext in SUPPORTED:
                                result['supported'].append(dict(path=r, type=SUPPORTED[ext], source=info))
                            elif ext == '.meta':
                                metas[r] = info
                            else:
                                others[ext or '<none>'] += 1
                    except OSError as e:
                        result['errors'].append(dict(path=r, error=repr(e)))
            if fingerprint(directory) != before:
                result['changed_directories'].append(rel)
        except TimeoutError:
            raise
        except (OSError, ValueError) as e:
            result['errors'].append(dict(path=rel, error=repr(e)))
    result['supported'].sort(key=lambda x: x['path'])
    aggregates = {}
    for row in result['supported']:
        row['meta'] = metas.get(row['path'] + '.meta')
        p = Path(row['path']).parent
        while p.as_posix() != '.':
            a = aggregates.setdefault(p.as_posix(), dict(count=0, source_bytes=0, meta_bytes=0,
                types={}, missing_meta=0, source_over_limit=0, meta_over_limit=0))
            a['count'] += 1
            a['source_bytes'] += row['source']['size']
            a['types'][row['type']] = a['types'].get(row['type'], 0) + 1
            a['source_over_limit'] += row['source']['size'] > LIMITS['source_bytes']
            if row['meta'] is None:
                a['missing_meta'] += 1
            else:
                a['meta_bytes'] += row['meta']['size']
                a['meta_over_limit'] += row['meta']['size'] > LIMITS['meta_bytes']
            p = p.parent
    result.update(ended=utc(), elapsed_seconds=round(time.monotonic()-start, 3),
                  directory_aggregates=aggregates, other_extensions=dict(others.most_common()),
                  meta_file_count=len(metas), total=aggregates.get('Assets', {}))
    return result


def installation(project, release):
    paths = ['ProjectSettings/ProjectVersion.txt', 'Packages/manifest.json',
        'Packages/packages-lock.json', 'ProjectSettings/UnityResDBSettings.json',
        'Library/ResDB/control/external-v1/project.json',
        'Library/ResDB/service/external-v1/execution-profile/active.json',
        'Library/ResDB/runtime/active-runtime.json', '.codex/config.toml',
        'Library/ResDB/service/external-v1/runtime/worker/index/active-generation.json']
    snap = dict(captured=utc(), files={}, missing=[], values={})
    for rel in paths:
        path = project / rel
        if not path.exists():
            snap['missing'].append(rel)
            continue
        raw, sig = stable_read(path)
        snap['files'][rel] = sig
        if rel == '.codex/config.toml':
            t = tomllib.loads(raw.decode('utf-8-sig'))
            server = t.get('mcp_servers', {}).get('unity_resdb')
            snap['values']['registration'] = dict(exists=server is not None,
                tools=server.get('enabled_tools', []) if server else [],
                managed_script=next((a for a in server.get('args', []) if a.endswith('Start-UnityResDBMcp.ps1')), None) if server else None)
        elif rel == 'Packages/manifest.json':
            snap['values']['package_reference'] = strict_json(raw).get('dependencies', {}).get('com.rice.unity-resdb')
        elif rel == 'Packages/packages-lock.json':
            snap['values']['package_lock_entry'] = strict_json(raw).get('dependencies', {}).get('com.rice.unity-resdb')
        elif rel.endswith('.json'):
            snap['values'][rel] = strict_json(raw)
        else:
            snap['values'][rel] = raw.decode('utf-8-sig')
    active = snap['values'].get(paths[-1])
    if active:
        generation = active.get('generation')
        if not re.fullmatch(r'[A-Za-z0-9_-]+', generation or ''):
            raise ValueError('unsafe_generation')
        rel = str(Path(paths[-1]).parent / 'generations' / generation / 'generation.json').replace('\\', '/')
        raw, sig = stable_read(project / rel)
        snap['files'][rel] = sig
        snap['values']['generation_manifest'] = strict_json(raw)
    runtime = snap['values'].get('Library/ResDB/runtime/active-runtime.json')
    if runtime:
        directory = Path(runtime['runtime_directory'])
        name = Path(runtime['manifest_file'])
        if directory.is_absolute() or '..' in directory.parts or name.name != str(name):
            raise ValueError('unsafe_runtime_manifest')
        rel = (Path('Library/ResDB/runtime') / directory / name).as_posix()
        raw, sig = stable_read(project / rel, 16*1024**2)
        if sig['sha256'] != runtime['manifest_sha256']:
            raise ValueError('runtime_manifest_hash_mismatch')
        snap['files'][rel] = sig
        data = strict_json(raw)
        snap['values']['runtime_manifest_summary'] = {k: v for k, v in data.items() if k != 'files'}
        snap['values']['runtime_manifest_summary']['file_count'] = len(data.get('files', []))
    candidate_raw, sig = stable_read(release / 'release.json', 16*1024**2)
    candidate = strict_json(candidate_raw)
    snap['candidate'] = dict(path=str(release), release=sig, release_id=candidate.get('release_id'),
                             package_version=candidate.get('package', {}).get('version'))
    package_ref = snap['values'].get('package_reference', '')
    if package_ref.startswith('file:'):
        package_path = Path(package_ref[5:])
        if not package_path.is_absolute():
            package_path = project / 'Packages' / package_path
        raw, sig = stable_read(package_path / 'package.json')
        snap['installed_package'] = dict(path=str(package_path), signature=sig,
                                        package=strict_json(raw))
        installed_release = package_path.parents[1] / 'release.json'
        if installed_release.exists():
            raw, sig = stable_read(installed_release, 16*1024**2)
            data = strict_json(raw)
            snap['installed_release'] = dict(path=str(installed_release), signature=sig, release_id=data.get('release_id'))
    snap['disk'] = {str(p):dict(zip(('total', 'used', 'free'), shutil.disk_usage(p))) for p in {project.anchor, release.anchor}}
    return snap


def verify_scope(project, inv, scope):
    scope_path = Path(scope)
    if scope_path.is_absolute() or '..' in scope_path.parts or scope_path.parts[0] != 'Assets':
        raise ValueError('unsafe_scope')
    no_reparse(project / scope)
    rows = [r for r in inv['supported'] if r['path'].startswith(scope.rstrip('/') + '/')]
    if not rows:
        raise ValueError('empty_scope')
    blockers = []
    for collection in ['errors', 'skipped_reparse', 'changed_directories']:
        for issue in inv[collection]:
            path = issue['path'] if isinstance(issue, dict) else issue
            if path == scope or path.startswith(scope + '/') or scope.startswith(path + '/'):
                blockers.append(dict(code=collection, path=path))
    agg = inv['directory_aggregates'][scope]
    if agg['count'] > LIMITS['resources'] or agg['source_bytes'] > LIMITS['total_source_bytes']:
        blockers.append(dict(code='scope_capacity'))
    manifest, guids = [], {}
    for r in rows:
        try:
            src, srcsig = stable_read(project / r['path'], LIMITS['source_bytes'])
            meta, metasig = stable_read(project / (r['path']+'.meta'), LIMITS['meta_bytes'])
            if srcsig['stat'] != r['source'] or metasig['stat'] != r['meta']:
                raise ValueError('changed_since_inventory')
            text = src.decode('utf-8-sig', errors='strict')
            mtext = meta.decode('utf-8-sig', errors='strict')
            found = re.findall(r'^guid:\s*([0-9a-f]{32})\s*$', mtext, re.MULTILINE)
            if len(found) != 1 or found[0] == '0'*32:
                raise ValueError('invalid_meta_guid')
            guid = found[0]
            if guid in guids:
                raise ValueError('duplicate_guid:' + guids[guid])
            guids[guid] = r['path']
            expected = ('21', 'Material') if r['type'] == 'Material' else ('74', 'AnimationClip')
            docs = re.findall(r'^--- !u!(\d+) &(-?\d+)(?: stripped)?\s*$', text, re.MULTILINE)
            shallow = bool(text.startswith('%YAML 1.1\n') or text.startswith('%YAML 1.1\r\n')) and bool(docs) and docs[0][0] == expected[0] and bool(re.search(r'^'+expected[1]+r':\s*$', text, re.MULTILINE))
            if not shallow:
                raise ValueError('shallow_yaml_identity_mismatch')
            manifest.append(dict(path=r['path'], type=r['type'], guid=guid, source=srcsig, meta=metasig,
                                 shallow_yaml=dict(first_class=docs[0][0], documents=len(docs), root=expected[1])))
        except (OSError, ValueError, UnicodeError) as e:
            blockers.append(dict(path=r['path'], code=repr(e)))
    return dict(captured=utc(), scope=scope, aggregate=agg, blockers=blockers, manifest=manifest,
                shallow_only=True, semantic_parser_acceptance=False)


def closure(project, snap, selection):
    failures = []
    records = {}
    for rel, expected in snap['files'].items():
        try:
            _, actual = stable_read(project / rel, 16*1024**2)
            records[rel] = actual
            if actual != expected:
                failures.append(rel)
        except (OSError, ValueError) as e:
            failures.append(dict(path=rel, error=repr(e)))
    for rel in snap['missing']:
        if (project / rel).exists():
            failures.append(dict(path=rel, error='previously_absent_now_exists'))
    # Small selected-scope metadata walk checks collection closure; never repeats Assets walk.
    checked = inventory_scope_set(project, selection['scope'])
    expected_set = sorted(r['path'] for r in selection['manifest'])
    if checked != expected_set:
        failures.append(dict(code='selected_collection_changed', actual=checked))
    for row in selection['manifest']:
        for key, rel in [('source', row['path']), ('meta', row['path']+'.meta')]:
            try:
                _, sig = stable_read(project/rel, LIMITS['source_bytes'] if key=='source' else LIMITS['meta_bytes'])
                records[rel] = sig
                if sig != row[key]:
                    failures.append(dict(code='selected_content_changed', path=rel))
            except (OSError, ValueError) as e:
                failures.append(dict(path=rel, error=repr(e)))
    return dict(captured=utc(), passed=not failures, failures=failures, records=records)


def inventory_scope_set(project, scope):
    rows, stack, entries = [], [no_reparse(project/scope)], 0
    start = time.monotonic()
    while stack:
        p = no_reparse(stack.pop())
        with os.scandir(p) as it:
            for e in it:
                entries += 1
                if entries > MAX_ENTRIES or time.monotonic()-start > MAX_SECONDS:
                    raise TimeoutError('scope_closure_budget')
                s = e.stat(follow_symlinks=False)
                if e.is_symlink() or getattr(s, 'st_file_attributes', 0) & 0x400:
                    raise ValueError('scope_reparse:' + e.path)
                if stat.S_ISDIR(s.st_mode):
                    stack.append(Path(e.path))
                elif stat.S_ISREG(s.st_mode) and Path(e.name).suffix.lower() in SUPPORTED:
                    rows.append(Path(e.path).relative_to(project).as_posix())
    return sorted(rows)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--project', required=True, type=Path)
    ap.add_argument('--release', required=True, type=Path)
    ap.add_argument('--output', required=True, type=Path)
    ap.add_argument('--scope')
    ap.add_argument('--inventory-only', action='store_true')
    a = ap.parse_args()
    project, release = no_reparse(a.project), no_reparse(a.release)
    repo = Path(__file__).resolve().parents[4]
    output = Path(os.path.abspath(a.output))
    if output.is_relative_to(project) or not output.is_relative_to(repo/'.codex-artifacts'):
        raise ValueError('output_must_be_repository_artifact_outside_consumer')
    no_reparse(output.parent)
    output.mkdir(exist_ok=True)
    no_reparse(output)
    if a.inventory_only:
        if (output/'inventory.json').exists():
            raise ValueError('inventory_already_exists')
        snap = installation(project, release)
        write(output/'installation.json', snap)
        inv = inventory(project)
        write(output/'inventory.json', inv)
        print(json.dumps(dict(total=inv['total'], entries=inv['entries'], errors=len(inv['errors']), skipped=len(inv['skipped_reparse']), elapsed=inv['elapsed_seconds'])))
        return
    if not a.scope:
        raise ValueError('scope_required')
    inv = strict_json((output/'inventory.json').read_bytes())
    snap = strict_json((output/'installation.json').read_bytes())
    selection = verify_scope(project, inv, a.scope)
    write(output/'selected-manifest.json', selection)
    close = closure(project, snap, selection)
    write(output/'closure.json', close)
    result = dict(schema='resdb-scope-capacity-admission-v1', captured=utc(), limits=LIMITS,
                  static_selected_pass=not selection['blockers'] and close['passed'],
                  installation_upgrade_required=True, semantic_parsing_not_run=True,
                  live_admission_not_run=True, status='WARNING',
                  read_footprint=dict(whole_assets_metadata_walks=1, selected_scope_closure_walks=1,
                    selected_resources=len(selection['manifest']),
                    selected_content_reads_per_file=2, dynamic_read_share=7,
                    no_consumer_write_api=True, no_process_launch_api=True))
    write(output/'result.json', result)
    print(json.dumps(result))


if __name__ == '__main__':
    main()
