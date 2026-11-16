using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.McpAutomation
{
    [InitializeOnLoad]
    internal sealed class UnityAutomationHost : IAutomationHost
    {
        private static readonly int EditorThread;
        private static readonly SynchronizationContext EditorContext;
        private static readonly string Domain = Guid.NewGuid().ToString("D");
        private static readonly Stopwatch Lifetime=Stopwatch.StartNew();
        static UnityAutomationHost()
        {
            EditorThread=Thread.CurrentThread.ManagedThreadId;
            EditorContext=SynchronizationContext.Current;
        }
        public long UtcMilliseconds => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        public long MonotonicMilliseconds => Lifetime.ElapsedMilliseconds;
        public void RequireEditorContext()
        {
            if(EditorContext==null || Thread.CurrentThread.ManagedThreadId!=EditorThread || !ReferenceEquals(SynchronizationContext.Current,EditorContext))
                throw new InvalidOperationException("editor_context_required");
        }
        public EditorIdentity Identity()
        {
            RequireEditorContext();
            using(var process=Process.GetCurrentProcess()) return new EditorIdentity {
                Root=Path.GetFullPath(Path.Combine(Application.dataPath,"..")),Version=Application.unityVersion,Domain=Domain,
                ProcessId=process.Id,ProcessStart=new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds(),
                Busy=EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode};
        }
        public AssetView ReadAsset(string path,string sampleProperty)
        {
            RequireEditorContext();
            var asset=AssetDatabase.LoadMainAssetAtPath(path);
            if(asset==null) return null;
            string guid;long fileId;
            if(!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset,out guid,out fileId)) return null;
            if(AssetDatabase.GUIDToAssetPath(guid)!=path) return null;
            var view=new AssetView {Guid=guid,FileId=fileId,Dirty=EditorUtility.IsDirty(asset)};
            var material=asset as Material;
            var animation=asset as AnimationClip;
            if(material!=null)
            {
                view.Kind="Material";
                view.HasSampleProperty=sampleProperty!=null && material.HasProperty(sampleProperty);
                if(view.HasSampleProperty) view.SampleValue=material.GetFloat(sampleProperty);
            }
            else if(animation!=null)
            {
                view.Kind="Animation";
                var events=AnimationUtility.GetAnimationEvents(animation);
                if(events.Length>1) view.Events=new EventView[2];
                else view.Events=events.Select(e=>new EventView {Time=e.time,Function=e.functionName,StringParameter=e.stringParameter,
                    FloatParameter=e.floatParameter,IntParameter=e.intParameter,MessageOptions=(int)e.messageOptions,
                    ReferenceGuid=e.objectReferenceParameter==null?null:AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(e.objectReferenceParameter))}).ToArray();
            }
            else if(asset is Texture2D) view.Kind="Texture";
            else view.Kind="Unsupported";
            return view;
        }
        public bool CatalogContains(string path)
        {
            RequireEditorContext();
            return AssetDatabase.LoadMainAssetAtPath(path)!=null || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path));
        }
        public bool CopyMaterial(string source,string destination)
        {
            RequireEditorContext();
            return AssetDatabase.CopyAsset(source,destination);
        }
    }
}
