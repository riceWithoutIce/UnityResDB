using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

namespace RiceWithoutIce.UnityResDB.McpAutomation
{
    // Names/signatures are compiled constants, never caller-supplied member selectors.
    internal sealed class FixedCoreQueryHost : IAutomationQueryHost
    {
        private const string CoreName="RiceWithoutIce.UnityResDB.Editor";
        private const string Prefix="RiceWithoutIce.UnityResDB.Editor.";
        private const BindingFlags Instance=BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly;
        private const BindingFlags Static=BindingFlags.Public|BindingFlags.Static|BindingFlags.DeclaredOnly;
        private readonly Lazy<Seam> seam;
        internal FixedCoreQueryHost() {seam=new Lazy<Seam>(()=>new Seam(FindCore()));}
        // Offline signature qualification passes a contract fixture assembly here.
        internal FixedCoreQueryHost(Assembly assembly) {seam=new Lazy<Seam>(()=>new Seam(assembly));}
        internal void QualifySignaturesOnly() {var qualified=seam.Value;}
        private static Assembly FindCore()
        {
            var matches=AppDomain.CurrentDomain.GetAssemblies().Where(a=>a.GetName().Name==CoreName).Take(2).ToArray();
            if(matches.Length!=1)throw new InvalidOperationException("fixed_core_assembly_missing_or_ambiguous");
            return matches[0];
        }
        private sealed class Seam
        {
            internal readonly ConstructorInfo Store;
            internal readonly MethodInfo Read,Matches,Start,Page;
            internal readonly PropertyInfo Project,InstanceId,Unity,ConfigHash,Record,Formal;
            internal Seam(Assembly assembly)
            {
                if(assembly==null)throw new InvalidOperationException("fixed_core_assembly_missing");
                var store=assembly.GetType(Prefix+"UnityResDBExternalControlStore",true,false);
                var config=assembly.GetType(Prefix+"UnityResDBExternalProjectConfiguration",true,false);
                var runner=assembly.GetType(Prefix+"UnityResDBFormalBaseQueryRunner",true,false);
                var transport=assembly.GetType(Prefix+"IUnityResDBExternalQueryTransport",true,false);
                Store=store.GetConstructor(Instance,null,new[]{typeof(string),typeof(string)},null);
                if(Store==null||store.GetConstructors(Instance).Length!=1)throw new InvalidOperationException("fixed_store_constructor_signature");
                Read=Method(store,"TryReadConfiguration",typeof(bool),Instance,config.MakeByRefType(),typeof(string).MakeByRefType());
                if(Read.GetParameters().Any(p=>!p.IsOut))throw new InvalidOperationException("fixed_configuration_out_signature");
                Matches=Method(config,"MatchesProject",typeof(bool),Instance,typeof(string),typeof(string));
                Project=Property(config,"ProjectId",typeof(string));InstanceId=Property(config,"InstanceId",typeof(string));Unity=Property(config,"UnityVersion",typeof(string));
                ConfigHash=Property(config,"ConfigurationHash",typeof(string));Record=Property(config,"RecordSha256",typeof(string));Formal=Property(config,"IsFormalBinding",typeof(bool));
                Start=Method(runner,"Start",typeof(Task<string>),Static,typeof(string),config,typeof(string),typeof(bool),typeof(CancellationToken),transport);
                Page=Method(runner,"StartPage",typeof(Task<string>),Static,typeof(string),config,typeof(string),typeof(string),typeof(string),typeof(string),typeof(int),typeof(string),typeof(bool),typeof(CancellationToken),transport,typeof(string));
            }
        }
        private static MethodInfo Method(Type type,string name,Type result,BindingFlags flags,params Type[] parameters)
        {
            var methods=type.GetMethods(flags).Where(m=>m.Name==name).Take(2).ToArray();
            if(methods.Length!=1||methods[0].IsGenericMethod||methods[0].ReturnType!=result||!methods[0].GetParameters().Select(p=>p.ParameterType).SequenceEqual(parameters))throw new InvalidOperationException("fixed_method_signature:"+name);
            return methods[0];
        }
        private static PropertyInfo Property(Type type,string name,Type result)
        {
            var property=type.GetProperty(name,Instance);
            if(property==null||property.PropertyType!=result||property.GetIndexParameters().Length!=0||property.GetGetMethod()==null||property.GetSetMethod(true)!=null)throw new InvalidOperationException("fixed_getter_signature:"+name);
            return property;
        }
        private static object Invoke(MethodBase method,object instance,object[] parameters)
        {
            try
            {
                var constructor=method as ConstructorInfo;
                return constructor!=null?constructor.Invoke(parameters):((MethodInfo)method).Invoke(instance,parameters);
            }
            catch(TargetInvocationException e)
            {
                if(e.InnerException!=null)ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }
        private static object Get(PropertyInfo property,object instance) => Invoke(property.GetGetMethod(),instance,new object[0]);
        public QueryBinding ReadBinding(string root,string actualUnityVersion)
        {
            var s=seam.Value;
            var store=Invoke(s.Store,null,new object[]{root,null});
            var values=new object[]{null,null};
            if(!(bool)Invoke(s.Read,store,values)||values[0]==null)throw new InvalidDataException("configuration_missing_or_invalid:"+(values[1] as string));
            var config=values[0];
            if(!(bool)Get(s.Formal,config)||!(bool)Invoke(s.Matches,config,new object[]{root,actualUnityVersion}))throw new InvalidDataException("configuration_not_formal_or_wrong_project");
            return new QueryBinding {Root=root,UnityVersion=(string)Get(s.Unity,config),ProjectId=(string)Get(s.Project,config),InstanceId=(string)Get(s.InstanceId,config),ConfigHash=(string)Get(s.ConfigHash,config),RecordSha256=(string)Get(s.Record,config),NativeConfiguration=config};
        }
        public Task<string> Start(string root,QueryBinding binding,QueryArguments q,CancellationToken token)
        {
            var s=seam.Value;
            if(binding==null||binding.NativeConfiguration==null)throw new InvalidDataException("fixed_configuration_handle_missing");
            if(q.Operation=="status"||q.Operation=="get_base")
                return (Task<string>)Invoke(s.Start,null,new object[]{root,binding.NativeConfiguration,q.Guid,q.RequireFresh,token,null});
            return (Task<string>)Invoke(s.Page,null,new object[]{root,binding.NativeConfiguration,q.Operation,q.Query,q.ResourceType,q.Guid,q.Limit,q.Cursor,q.RequireFresh,token,null,q.ExpectedGeneration});
        }
    }
}
