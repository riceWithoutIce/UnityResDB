"""Independent fixed-input oracle; actual packaged scanner/worker/publisher/query via external host."""
import argparse
import hashlib
import json
import pathlib
import queue
import sqlite3
import subprocess
import threading
import time
import uuid

SCOPE = "Assets/Refresh"


def sha(data):
    return hashlib.sha256(data).hexdigest()


def save(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def spec(path, guid, target):
    # Same authored source/expected semantics as TASK300; never derived from product output.
    material = path.endswith(".mat")
    owner, field, cls, anchor, file_id = (("Material", "m_Shader", 21, 2100000, 4800000)
        if material else ("AnimationClip", "m_Reference", 74, 7400000, 1))
    text = (f"%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!{cls} &{anchor}\n"
            f"{owner}:\n  m_Name: Generated\n  {field}: {{fileID: {file_id}, guid: {target*32}, type: 3}}\n"
            "  m_Null: {fileID: 0}\n" +
            ("  m_SavedProperties:\n    m_Floats:\n    - _Value: Infinity\n" if material else
             "  m_FloatCurves:\n  - curve:\n      m_Curve:\n      - time: 0\n        value: Infinity\n"
             "        inSlope: -Infinity\n        outSlope: 1\n    attribute: localPosition.x\n    path: Bone\n"))
    identity = dict(resource_guid=guid*32, logical_path=path, source_hash=sha(text.encode()),
        strategy_version=("material" if material else "animation")+"-base-v1", base_schema_version="resdb-base-facts-v1",
        enrichment_schema_version="resdb-enrichment-facts-v1", resource_type="Material" if material else "Animation")
    document = dict(document_index=0, class_id=str(cls), anchor=str(anchor), stripped=False)
    provenance = dict(resource_guid=guid*32, ordinal=0, source_path=path, source_document=document)
    fact = provenance | dict(target_guid=target*32, relation="MaterialShader" if material else "SerializedReference",
        target_state="unresolved", provider="unity_yaml_v1", field_path=f"{owner}.{field}", source_line="6",
        source_column=str(text.splitlines()[5].index(target*32)+1), target_file_id=str(file_id), serialized_type=3)
    diagnostic = provenance | dict(code="null_reference", relation="serialized_reference",field_path=owner+".m_Null",
        line="7", column=str(text.splitlines()[6].index("0}")+1),raw_guid=None,raw_file_id="0",raw_serialized_type=None)
    deferred = dict(resource_guid=guid*32,ordinal=0,field_path=f"document[0]/object[{cls}:{anchor}]/{owner}"+
        (".m_SavedProperties.m_Floats" if material else ".m_FloatCurves[0].curve.m_Curve"))
    return dict(identity=identity, facts=[fact],diagnostics=[diagnostic],deferred_fields=[deferred],text=text,
                meta=f"fileFormatVersion: 2\nguid: {guid*32}\nNativeFormatImporter:\n  externalObjects: {{}}\n")


def hash_strings(values, domain):
    return sha((domain+"\n"+"\n".join(values)).encode())


class Host:
    def __init__(self, command, output):
        self.events, self.output = [], output
        self.err = (output/"host.stderr.log").open("w", encoding="utf-8")
        self.process = subprocess.Popen(command,stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=self.err,
                                        text=True,encoding="utf-8",bufsize=1)
        self.lines=queue.Queue()
        self.reader=threading.Thread(target=self.read,daemon=True)
        self.reader.start()
    def read(self):
        try:
            for line in self.process.stdout: self.lines.put(line)
        finally: self.lines.put(None)
    def receive(self):
        line=self.lines.get(timeout=20)
        assert line is not None, "host exited before response"
        return json.loads(line.lstrip("\ufeff"))
    def call(self,op,error=None,**args):
        command=dict(op=op,**args)
        self.process.stdin.write(json.dumps(command)+"\n"); self.process.stdin.flush()
        response=self.receive(); self.events.append(dict(command=command,response=response))
        save(self.output/"host.responses.json",self.events)
        if error:
            assert response.get("code")==error or response.get("error","").endswith(error),response
            return response
        assert "error" not in response,response
        return response["value"]
    def close(self):
        forced=False
        try:
            if self.process.poll() is None:
                self.process.stdin.write("exit\n");self.process.stdin.flush();self.process.wait(timeout=5)
        finally:
            if self.process.poll() is None: self.process.kill();self.process.wait(timeout=5);forced=True
            self.process.stdin.close();self.reader.join(timeout=2);self.process.stdout.close();self.err.close()
            save(self.output/"host.exit.json",dict(pid=self.process.pid,exit_code=self.process.returncode,forced=forced,reader_closed=not self.reader.is_alive()))
        assert self.process.returncode==0 and not forced and not self.reader.is_alive()


def main():
    parser=argparse.ArgumentParser()
    for name in ("output","dotnet","host","service","sidecar"): parser.add_argument("--"+name,required=True)
    args=parser.parse_args();output=pathlib.Path(args.output);project=output/"p"
    for name in (SCOPE+"/skip","Assets/Outside","Packages","ProjectSettings"): (project/name).mkdir(parents=True,exist_ok=True)
    project_id,instance,config=str(uuid.uuid4()),"1"*64,"3"*64
    specs=[spec(SCOPE+"/a.mat","a","b"),spec(SCOPE+"/b.anim","b","d")]
    host=None;workers=[];immutable={};checks=[];jobs=[];db_checks=[];active_worker=None
    def write(s):
        p=project/s["identity"]["logical_path"];p.parent.mkdir(parents=True,exist_ok=True)
        p.write_text(s["text"],encoding="utf-8",newline="\n");pathlib.Path(str(p)+".meta").write_text(s["meta"],encoding="utf-8",newline="\n")
    for s in specs:write(s)
    write(spec(SCOPE+"/skip/ignored.mat","f","a"))
    write(spec("Assets/Outside/out.mat","e","a"))
    (project/SCOPE/"other.txt").write_text("outside supported types\n",encoding="utf-8")
    (project/SCOPE/"other.txt.meta").write_text("fileFormatVersion: 2\nguid: "+"9"*32+"\n",encoding="utf-8")
    def preserve():
        for path,digest in immutable.items(): assert sha(pathlib.Path(path).read_bytes())==digest, path
    try:
        host=Host([args.dotnet,args.host,args.service,str(project),project_id,instance,config],output)
        ready=host.receive();assert ready["ready"] and ready["pid"]==host.process.pid
        save(output/"host.identity.json",ready);publication=pathlib.Path(ready["publication"]);active=publication/"active-generation.json"
        def query(op,**kwargs):
            response=host.call(op,**kwargs);assert response["ok"] and response["error"] is None,response
            return response["result"]
        def context(generation):
            return dict(mode="BaseOnly",publication_state="published",generation=generation,project_id=project_id,instance_id=instance,config_hash=config)
        def check_page(page,ctx,coverage,operation,items,guid=None,query_text=None,limit=200,in_base=None,has_more=False):
            expected=dict(schema="resdb-resource-base-page-v1",**ctx,coverage=coverage,operation=operation,view="stored_base_facts",
                query=query_text,resource_type=None,guid=guid,limit=limit,items=items,returned_count=len(items),has_more=has_more,
                next_cursor=page["next_cursor"] if has_more else None,target_in_base=in_base,watermark_state="not_observed")
            assert page==expected,(page,expected)
        def expected(request):
            resources=[]
            for s in sorted(specs,key=lambda s:s["identity"]["resource_guid"]):
                resources.append({k:v for k,v in s.items() if k not in ("text","meta")} | {"identity":s["identity"] | dict(build_epoch=request["FormalBase"]["BuildEpoch"])})
            lines=["|".join(r["identity"][k] for k in ("resource_guid","logical_path","source_hash","build_epoch","strategy_version","base_schema_version","enrichment_schema_version","resource_type")) for r in resources]
            coverage=dict(resource_types=["Material","Animation"],roots=[SCOPE],exclusions=[SCOPE+"/skip"],
                roots_hash=hash_strings([SCOPE],"formal-roots-v1"),exclusions_hash=hash_strings([SCOPE+"/skip"],"formal-exclusions-v1"),
                expected_hash=hash_strings(lines,"formal-expected-v1"),expected_count=len(resources),complete_count=len(resources),excluded_other_type_count=1,watermark_state="not_observed")
            return resources,coverage
        def verify(request,label):
            resources,coverage=expected(request);generation=request["Generation"];ctx=context(generation)
            status=query("status");assert status==dict(schema="resdb-resource-base-status-v1",**ctx,available=True,reason="base_available",supported_resource_types=["Material","Animation"],coverage=coverage,watermark_state="not_observed"),(label,status)
            complete=[]
            for r in resources:
                actual=query("get",guid=r["identity"]["resource_guid"])
                want=dict(schema="resdb-resource-base-query-v1",**ctx,coverage=coverage,**r,status="Complete",reason="base_complete",descriptor_identity=r["identity"],enrichment_job_created=False)
                assert actual==want,(label,"full_resource",actual,want);complete.append(want)
                outgoing=query("page",operation="base_dependencies",guid=r["identity"]["resource_guid"],limit=200)
                check_page(outgoing,ctx,coverage,"base_dependencies",[dict(identity=r["identity"],fact=f) for f in r["facts"]],guid=r["identity"]["resource_guid"],in_base=True)
            ordered=sorted(resources,key=lambda r:(r["identity"]["logical_path"],r["identity"]["resource_guid"]))
            cursor=None;found=[];pages=[]
            while True:
                page=query("page",operation="search_base",query=SCOPE,limit=1,cursor=cursor);pages.append(page)
                assert page["generation"]==generation and page["coverage"]==coverage and page["returned_count"]==len(page["items"])
                found+=page["items"];cursor=page["next_cursor"]
                if not page["has_more"]: assert cursor is None;break
                assert cursor is not None and len(pages)<10
            assert found==[dict(identity=r["identity"],fact=None) for r in ordered]
            for i,page in enumerate(pages):
                items=[dict(identity=r["identity"],fact=None) for r in ordered[i:i+1]]
                check_page(page,ctx,coverage,"search_base",items,query_text=SCOPE,limit=1,has_more=i<len(pages)-1)
            for target in ("a"*32,"b"*32,"d"*32):
                incoming=query("page",operation="base_references",guid=target,limit=200)
                want=[dict(identity=r["identity"],fact=f) for r in resources for f in r["facts"] if f["target_guid"]==target]
                check_page(incoming,ctx,coverage,"base_references",want,guid=target,in_base=target in [r["identity"]["resource_guid"] for r in resources])
            db=publication/"generations"/generation/"resdb.sqlite"
            with sqlite3.connect(db.as_uri()+"?mode=ro",uri=True) as conn:
                assert conn.execute("PRAGMA user_version").fetchone()[0]==5
                tables=[]
                for table, in conn.execute("SELECT name FROM sqlite_master WHERE type='table' AND name LIKE 'formal_base_%'"):
                    columns=[r[1] for r in conn.execute('PRAGMA table_info("'+table+'")')]
                    if "resource_guid" in columns:
                        guids=[r[0] for r in conn.execute('SELECT resource_guid FROM "'+table+'" ORDER BY resource_guid')]
                        assert guids==sorted(r["identity"]["resource_guid"] for r in resources),(label,table,guids)
                        tables.append(table)
                assert len(tables)==5,tables
                assets=conn.execute("SELECT guid,source_path,meta_sha256 FROM assets ORDER BY guid").fetchall()
                assert assets==[(r["identity"]["resource_guid"],r["identity"]["logical_path"],sha(next(s for s in specs if s["identity"]["resource_guid"]==r["identity"]["resource_guid"])["meta"].encode())) for r in resources]
            db_checks.append(dict(label=label,generation=generation,tables=tables,sha256=sha(db.read_bytes())))
            for p in db.parent.iterdir():
                if p.is_file():immutable[str(p)]=sha(p.read_bytes())
            preserve();save(output/(label+".oracle.json"),dict(request=request,resources=resources,coverage=coverage));save(output/(label+".queries.json"),dict(status=status,resources=complete,pages=pages))
            checks.append(label);return complete,pages
        def build(label,failure=None,drift=False,cancel=False):
            nonlocal active_worker
            job="j"+str(len(jobs)+1);before=active.read_bytes() if active.exists() else None
            prepare=host.call("prepare",job=job,generation=str(uuid.uuid4()),epoch=str(uuid.uuid4()))
            request,worker=prepare["request"],prepare["worker"]
            save(output/(label+".manifest-request.json"),prepare)
            records=[json.loads(line) for line in pathlib.Path(prepare["manifest"]["RecordsPath"]).read_text(encoding="utf-8-sig").splitlines()]
            assert {r["logical_path"] for r in records}=={s["identity"]["logical_path"] for s in specs}|{SCOPE+"/other.txt"}
            for s in specs:
                record=next(r for r in records if r["logical_path"]==s["identity"]["logical_path"])
                assert record["guid"]==s["identity"]["resource_guid"] and record["state"]=="indexed"
                physical=project/s["identity"]["logical_path"]
                assert record["source_fingerprint"]["length"]==physical.stat().st_size
                assert record["meta_fingerprint"]["length"]==len(s["meta"].encode())
            if drift:(project/specs[0]["identity"]["logical_path"]).write_text(specs[0]["text"]+"# drift after manifest\n",encoding="utf-8",newline="\n")
            if cancel:pathlib.Path(worker["CancelPath"]).write_text("cancel\n",encoding="utf-8")
            out=(output/(label+".worker.stdout.log")).open("w",encoding="utf-8");err=(output/(label+".worker.stderr.log")).open("w",encoding="utf-8")
            command=[args.sidecar,"worker","--project-root",str(project),"--mode","poc","--run-id","b","--request",worker["RequestPath"]]
            active_worker=subprocess.Popen(command,cwd=project,stdout=out,stderr=err)
            identity=dict(pid=active_worker.pid,command=command,started_unix_ns=time.time_ns())
            try: active_worker.wait(timeout=90)
            except subprocess.TimeoutExpired:
                active_worker.kill();active_worker.wait(timeout=5);raise
            finally:out.close();err.close()
            identity.update(exit_code=active_worker.returncode,exited=True);workers.append(identity);save(output/"workers.json",workers);active_worker=None
            result=json.loads(pathlib.Path(worker["ResultPath"]).read_text(encoding="utf-8-sig"))
            status=json.loads(pathlib.Path(worker["StatusPath"]).read_text(encoding="utf-8-sig"))
            assert status["process_id"]==identity["pid"] and status["launch_id"]==request["WorkerLaunchId"]
            assert status["process_start_utc_ticks"]>621355968000000000 and status["job_id"]==request["JobId"]
            identity.update(product_process_start_utc_ticks=status["process_start_utc_ticks"],worker_status=status)
            save(output/"workers.json",workers)
            jobs.append(dict(label=label,request=request,result=result));save(output/"jobs.json",jobs)
            assert result["schema"]=="resdb-index-worker-result-v5",result
            if failure:
                assert not result["published"] and result["failure_code"]==failure,(label,result)
                assert result["state"]==("cancelled" if cancel else "failed")
                assert before is not None and active.read_bytes()==before,label+" active changed"
                checks.append(label)
            else:
                assert result["published"] and result["state"]=="published" and result["generation"]==request["Generation"],result
                _,coverage=expected(request)
                assert result["formal_base"]["coverage"]==coverage
            assert host.call("locks-free") is True;preserve()
            return request

        first=build("first-full");first_resources,first_pages=verify(first,"first-full")
        assert host.call("open-reader")==first["Generation"]
        old=host.call("old-get",guid="a"*32)
        specs[0]=spec(SCOPE+"/a.mat","a","d");write(specs[0])
        second=build("replacement-full");verify(second,"replacement-full")
        assert host.call("old-get",guid="a"*32)==old
        host.call("close-reader")
        stale=host.call("page",operation="search_base",query=SCOPE,limit=1,cursor=first_pages[0]["next_cursor"])
        assert not stale["ok"] and stale["error"]["code"]=="generation_changed",stale
        checks.append("old-reader-and-stale-cursor")
        path=project/specs[0]["identity"]["logical_path"]
        path.write_text("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  broken: [\n",encoding="utf-8",newline="\n")
        build("bad-yaml",failure="formal_base_provider_invalid");write(specs[0])
        build("cancel",failure="cancelled",cancel=True)
        build("manifest-drift",failure="manifest_source_drift",drift=True);write(specs[0])
        path.write_text(specs[0]["text"]+"#"+"x"*1048576,encoding="utf-8",newline="\n")
        build("input-budget",failure="formal_base_input_limit");write(specs[0])
        duplicate=spec(SCOPE+"/duplicate.mat","a","d");write(duplicate)
        before=active.read_bytes()
        host.call("prepare",job="duplicate",generation=str(uuid.uuid4()),epoch=str(uuid.uuid4()),error="manifest_duplicate_guid")
        assert active.read_bytes()==before;checks.append("duplicate-guid")
        # Remove only this runner's authored temporary malformed fixture, retaining input history in responses.
        duplicate_path=project/duplicate["identity"]["logical_path"];duplicate_path.unlink();pathlib.Path(str(duplicate_path)+".meta").unlink()
        host.call("hold-pointer")
        # The worker performs the complete build; real denied-delete sharing rejects atomic pointer replacement.
        failed=build("publication-sharing",failure="index_worker_unhandled")
        fault=jobs[-1]["result"]["failure_message"]
        assert "IOException" in fault and "CommitBaseActivePointer" in fault,fault
        host.call("release-pointer")
        verify(second,"after-failures")
        # Move authored input and its meta outside configured scope, then publish one-resource and empty baselines.
        for index in range(2):
            s=specs.pop(0);source=project/s["identity"]["logical_path"];destination=project/"Assets/Outside"/source.name
            source.rename(destination);pathlib.Path(str(source)+".meta").rename(pathlib.Path(str(destination)+".meta"))
            request=build("out-of-scope" if index==0 else "empty-full");verify(request,"out-of-scope" if index==0 else "empty-full")
        save(output/"result.json",dict(status="PASS",checks=checks,actual_packaged_workers=len(workers),database_checks=db_checks,
            immutable_files=immutable,evidence_class="generated_inputs_actual_packaged_ordinary_worker_query_codec",
            unity_editor=False,native_callbacks=False,freshness=False,performance=False,zt=False))
    except BaseException as error:
        save(output/"result.json",dict(status="FAIL",error=repr(error),checks=checks,workers=workers));raise
    finally:
        cleanup=[]
        if active_worker is not None and active_worker.poll() is None:
            active_worker.kill();active_worker.wait(timeout=5);cleanup.append("forced owned active worker exit")
        if host is not None:
            try:host.close()
            except BaseException as error:cleanup.append(repr(error))
        save(output/"cleanup.json",dict(all_workers_exited=all(w["exited"] for w in workers),host_exited=host is None or host.process.poll() is not None,errors=cleanup))
        if cleanup:raise RuntimeError(cleanup)


if __name__=="__main__":main()
