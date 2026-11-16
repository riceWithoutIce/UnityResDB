// Standalone test host. It loads actual packaged internals; it is never a product command.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;

internal static class RuntimeIntegrationHost
{
    const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    const string NS = "RiceWithoutIce.UnityResDB.Editor.";
    static Assembly product;
    static Type journalType, recoveryType;
    static object journal, recovery, store;
    static IDisposable serviceLease;
    static string session, launch, root, epoch;
    static long pid, startMs, startTicks;
    static FileStream held;

    static Type T(string name) { return product.GetType(name, true); }
    static object Call(Type type, object owner, string name, params object[] args)
    {
        var methods = type.GetMethods(F).Where(m => m.Name == name && m.GetParameters().Length == args.Length).ToArray();
        var method = methods.Single(m => m.GetParameters().Select((p, i) => args[i] == null || p.ParameterType.IsInstanceOfType(args[i])).All(x => x));
        return method.Invoke(owner, args);
    }
    static object J(string name, params object[] args) { return Call(journalType, journal, name, args); }
    static object R(string name, params object[] args) { return Call(recoveryType, recovery, name, args); }
    static IDictionary<string, object> Producer() { return (IDictionary<string, object>)J("ReadProducer"); }
    static IDictionary<string, object> Window() { return (IDictionary<string, object>)J("ReadMutationWindow", Producer()); }
    static string S(IDictionary<string, object> value, string key) { return (string)value[key]; }
    static object New(Type type, params object[] args) { return Activator.CreateInstance(type, F, null, args, CultureInfo.InvariantCulture); }
    static Dictionary<string, object> Dict(string key, object value) { return new Dictionary<string, object> { { key, value } }; }
    static byte[] Bytes(IDictionary<string, object> value) { return (byte[])J("Bytes", value); }
    static void Reply(IDictionary<string, object> value) { Console.WriteLine("RESULT\t" + Convert.ToBase64String(Bytes(value))); Console.Out.Flush(); }
    static object Snapshot(CancellationToken token)
    {
        var snap = Call(store.GetType(), store, "CaptureSnapshot", token);
        return snap.GetType().GetProperties(F).Where(p => p.GetIndexParameters().Length == 0 && p.GetMethod != null && p.GetMethod.IsPublic)
            .ToDictionary(p => p.Name, p => p.GetValue(snap, null));
    }
    static string Signature(MemberInfo m)
    {
        var mb = (MethodBase)m;
        var result = m is MethodInfo ? ((MethodInfo)m).ReturnType.FullName : "constructor";
        return result + " " + m.DeclaringType.FullName + "." + m.Name + "(" +
            string.Join(",", mb.GetParameters().Select(p => p.ParameterType.FullName).ToArray()) + ")";
    }
    static object Signatures(bool editor)
    {
        var found = new List<string>();
        Action<Type, string, Type[]> require = (t, n, types) => {
            MethodBase m = n == ".ctor" ? (MethodBase)t.GetConstructor(F, null, types, null) : t.GetMethod(n, F, null, types, null);
            if (m == null) throw new MissingMethodException(t.FullName, n);
            var expected = n == "Append" ? typeof(long) : n == "Enqueue" ? typeof(void) :
                n == "EditorStep" || n == "ServiceStep" ? typeof(bool) :
                n == "CaptureSnapshot" ? T("Rice.UnityResDB.ProjectService.FormalBaseObservationSnapshot") : typeof(string);
            if (m is MethodInfo && ((MethodInfo)m).ReturnType != expected) throw new InvalidDataException("signature_return_type:" + n);
            found.Add(Signature(m));
        };
        require(journalType, ".ctor", new[] { typeof(string), typeof(string), typeof(string), typeof(string) });
        require(journalType, "OpenMutationWindow", new[] { typeof(string), typeof(string), typeof(string), typeof(string), typeof(string), typeof(TimeSpan) });
        require(journalType, "Append", new[] { typeof(string), typeof(string[]), typeof(string[]), typeof(string[]), typeof(string[]), typeof(Func<string, string>) });
        require(recoveryType, "ServiceStep", new[] { typeof(string), typeof(long), typeof(long), typeof(bool), typeof(Func<string, string, bool>) });
        require(recoveryType, "EditorStep", new[] { typeof(string), typeof(long), typeof(long), typeof(Func<IDictionary<string, object>, IDictionary<string, object>>) });
        if (editor)
        {
            require(T(NS + "UnityResDBExternalControlStore"), ".ctor", new[] { typeof(string), typeof(string) });
            require(T(NS + "UnityResDBProjectWindow"), "Enqueue", new[] { T(NS + "UnityResDBExternalCommandKind"), typeof(long) });
            require(T(NS + "UnityResDBFormalObservationCapture"), "RequestRecovery", new[] { T(NS + "UnityResDBExternalControlPaths"), T(NS + "UnityResDBExternalProjectConfiguration"), typeof(string) });
            require(T(NS + "UnityResDBMutationWindowAdapter"), "MutateMaterialFloat", new[] { typeof(string), typeof(string), typeof(string), typeof(string), typeof(string), typeof(string), typeof(float), typeof(float), typeof(string) });
        }
        else
        {
            require(store.GetType(), ".ctor", new[] { T("Rice.UnityResDB.ProjectService.ProjectServicePaths"), typeof(string), typeof(string), typeof(string) });
            require(store.GetType(), "CaptureSnapshot", new[] { typeof(CancellationToken) });
        }
        return found.Cast<object>().ToArray();
    }

    static object Execute(string[] a, bool editor)
    {
        switch (a[0])
        {
            case "signatures": return Signatures(editor);
            case "start":
                var p = (IDictionary<string, object>)J("StartProducer", session, pid, startMs);
                epoch = S(p, "producer_epoch"); return p;
            case "heartbeat": J("Heartbeat", epoch, a.Length > 1 ? a[1] : "observing", null); return Producer();
            case "producer": return Producer();
            case "snapshot": return Snapshot(CancellationToken.None);
            case "snapshot-cancel": using (var c = new CancellationTokenSource()) { c.Cancel(); return Snapshot(c.Token); }
            case "arm":
                J("OpenMutationWindow", epoch, session, a[1], a[2], "Material", TimeSpan.FromMilliseconds(int.Parse(a[3], CultureInfo.InvariantCulture)));
                return Window();
            case "window": return Window();
            case "admission": return J("ReadMutationAdmission", Producer());
            case "validate":
                var prod = Producer(); var win = Window(); var adm = J("ReadMutationAdmission", prod);
                J("RequireMutationAdmission", prod, win, adm, a[1], a[2], true); return true;
            case "append":
                return J("Append", epoch, new[] { a[1] }, new string[0], new string[0], new string[0], new Func<string, string>(_ => a[2]));
            case "enqueue": return R("Enqueue", epoch);
            case "service-step":
                return R("ServiceStep", launch, pid, startTicks, true, new Func<string, string, bool>((e, q) => {
                    var s = (IDictionary<string, object>)Snapshot(CancellationToken.None);
                    return (bool)s["Online"] && (string)s["ProducerEpoch"] == e && (string)s["QueueEpoch"] == q;
                }));
            case "editor-step":
                return R("EditorStep", session, pid, startMs, new Func<IDictionary<string, object>, IDictionary<string, object>>(_ => {
                    var next = (IDictionary<string, object>)J("StartProducer", session, pid, startMs);
                    epoch = S(next, "producer_epoch"); return next;
                }));
            case "result": return R("ObserveResult");
            case "queue-lock": using ((IDisposable)J("Lock")) { return true; }
            case "service-lease-free": using (var lease = new FileStream(Path.Combine(root, "service", "external-v1", "service.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { return true; }
            case "hold-lock": held = (FileStream)J("Lock"); return true;
            case "hold-producer":
                held = new FileStream(Path.Combine(root, "control", "formal-base-observation-v1", "producer.json"), FileMode.Open, FileAccess.Read,
                    a[1] == "replace" ? FileShare.Read | FileShare.Delete : FileShare.Read); return true;
            case "release":
                string old = null;
                if (held != null) { if (held.Length > 0) { held.Position = 0; using (var reader = new StreamReader(held, Encoding.UTF8, true, 1024, true)) old = reader.ReadToEnd(); } held.Dispose(); held = null; }
                return old;
            case "tamper-window":
                var w = Window(); w[a[1]] = a[2]; J("Save", J("MutationWindowPath", Producer()), w, true); return true;
            case "tamper-result":
                var r = (IDictionary<string, object>)R("ObserveResult"); r[a[1]] = a[2];
                J("Save", recoveryType.GetProperty("AckPath", F).GetValue(recovery, null), r, true); return true;
            case "fail": throw new InvalidOperationException("integration_injected_failure");
            default: throw new ArgumentException("unknown test command");
        }
    }

    public static int Main(string[] args)
    {
        bool editor = args[0] == "editor";
        try
        {
            var assemblyPath = Path.GetFullPath(args[1]);
            AppDomain.CurrentDomain.AssemblyResolve += (sender, ev) => {
                var file = new AssemblyName(ev.Name).Name + ".dll";
                foreach (var dir in new[] { Path.GetDirectoryName(assemblyPath), args[6], Path.Combine(args[6], "UnityEngine") })
                { var path = Path.Combine(dir, file); if (File.Exists(path)) return Assembly.LoadFrom(path); }
                return null;
            };
            product = Assembly.LoadFrom(assemblyPath); journalType = T(NS + "UnityResDBFormalObservationJournal");
            recoveryType = T(NS + "UnityResDBFormalObservationRecovery");
            root = Path.Combine(args[2], "Library", "ResDB");
            journal = New(journalType, root, args[3], args[4], args[5]);
            recovery = New(recoveryType, journal, null, null, 0L);
            session = Guid.NewGuid().ToString("D"); launch = Guid.NewGuid().ToString("D");
            using (var self = Process.GetCurrentProcess()) { pid = self.Id; startTicks = self.StartTime.ToUniversalTime().Ticks; startMs = new DateTimeOffset(self.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds(); }
            if (!editor)
            {
                var paths = Call(T("Rice.UnityResDB.ProjectService.ProjectServicePaths"), null, "Production", args[2]);
                var stateRoot = (string)paths.GetType().GetProperty("PocRoot", F).GetValue(paths, null);
                var lease = Call(T("Rice.UnityResDB.ProjectService.ProjectServiceLease"), null, "Acquire", paths, stateRoot, args[3], args[4], DateTimeOffset.UtcNow);
                serviceLease = (IDisposable)lease;
                var descriptor = lease.GetType().GetProperty("Descriptor", F).GetValue(lease, null);
                launch = (string)descriptor.GetType().GetProperty("LaunchId", F).GetValue(descriptor, null);
                store = New(T("Rice.UnityResDB.ProjectService.FormalBaseObservationStore"), paths, args[3], args[4], args[5]);
            }
            Reply(new Dictionary<string, object> { { "ready", true }, { "pid", pid }, { "start_unix_ms", startMs }, { "start_utc_ticks", startTicks }, { "runtime", Environment.Version.ToString() }, { "mono", Type.GetType("Mono.Runtime") != null }, { "assembly", product.FullName }, { "assembly_path", product.Location } });
            string line;
            while ((line = Console.ReadLine()) != null)
            {
                if (line == "exit") return 0;
                if (line == "cancel") return 12;
                try { Reply(Dict("value", Execute(line.Split('\t'), editor))); }
                catch (Exception ex)
                {
                    while (ex is TargetInvocationException && ex.InnerException != null) ex = ex.InnerException;
                    Reply(new Dictionary<string, object> { { "error", ex.GetType().FullName }, { "message", ex.Message }, { "detail", ex.ToString() } });
                    if (line == "fail") return 11;
                }
            }
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 10; }
        finally { if (held != null) { held.Dispose(); held = null; } if (serviceLease != null) serviceLease.Dispose(); }
    }
}
