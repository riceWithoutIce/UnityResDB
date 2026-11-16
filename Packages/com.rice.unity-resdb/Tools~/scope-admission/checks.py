"""Small generated-only checks for the admission reader; no consumer access."""
import json
from pathlib import Path
import tempfile
import admit as a


def run():
    artifact = Path(__file__).resolve().parents[4] / '.codex-artifacts'
    results = []
    with tempfile.TemporaryDirectory(prefix='task309-check-', dir=artifact) as tmp:
        root = Path(tmp)
        scope = root/'Assets'/'Natural'
        scope.mkdir(parents=True)
        def asset(name, guid='1'*32):
            p = scope/name
            p.write_text('%YAML 1.1\n--- !u!21 &2100000\nMaterial:\n  m_Name: Test\n', encoding='utf8')
            Path(str(p)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid+'\n', encoding='utf8')
        asset('a.mat')
        inv = a.inventory(root)
        sel = a.verify_scope(root, inv, 'Assets/Natural')
        assert not sel['blockers'] and len(sel['manifest']) == 1
        assert a.closure(root, dict(files={},missing=[]), sel)['passed']
        results.append('valid_natural_scope_and_reopened_content')
        asset('b.mat')
        inv = a.inventory(root)
        assert any('duplicate_guid' in str(x) for x in a.verify_scope(root,inv,'Assets/Natural')['blockers'])
        results.append('duplicate_guid_refused')
        (scope/'b.mat.meta').unlink()
        inv = a.inventory(root)
        assert inv['total']['missing_meta']==1
        assert a.verify_scope(root,inv,'Assets/Natural')['blockers']
        results.append('missing_meta_refused')
        (scope/'b.mat').write_bytes(b'x'*(a.LIMITS['source_bytes']+1))
        inv = a.inventory(root)
        assert inv['total']['source_over_limit']==1
        assert a.verify_scope(root,inv,'Assets/Natural')['blockers']
        results.append('source_read_limit_refused')
        try:
            a.inventory(root,max_entries=1)
            raise AssertionError('entry limit did not stop')
        except TimeoutError:
            results.append('bounded_traversal_refused')
        try:
            a.verify_scope(root,inv,'../escape')
            raise AssertionError('escape did not stop')
        except ValueError:
            results.append('scope_escape_refused')
        try:
            a.strict_json(b'{"x":1,"x":2}')
            raise AssertionError('duplicate json did not stop')
        except ValueError:
            results.append('duplicate_json_refused')
        link = scope/'link'
        try:
            link.symlink_to(root/'Assets',target_is_directory=True)
        except OSError as e:
            results.append('reparse_check_not_executed:'+type(e).__name__)
        else:
            assert a.inventory(root)['skipped_reparse']
            try:
                a.no_reparse(link)
                raise AssertionError('reparse did not stop')
            except ValueError:
                results.append('reparse_skip_and_direct_read_refused')
            link.unlink()
    print(json.dumps(dict(passed=True,checks=results)))


if __name__ == '__main__':
    run()
