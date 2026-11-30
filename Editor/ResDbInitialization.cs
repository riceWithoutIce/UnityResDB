using System;

namespace RiceWithoutIce.ResDb
{
    internal enum ResDbInitializationState { Pending, Initializing, Ready, Failed, Stopped }

    /// <summary>One owner and one initialization per Editor domain. Kept separate from Unity events for isolated lifecycle tests.</summary>
    internal sealed class ResDbInitialization
    {
        private readonly Action standalone;
        private readonly Action attach;
        private readonly Action detach;
        private readonly Action<string> shutdown;
        private Action host;
        public string Owner { get; private set; }
        public string Error { get; private set; }
        public ResDbInitializationState State { get; private set; }

        public ResDbInitialization(Action standalone, Action attach, Action detach, Action<string> shutdown)
        {
            this.standalone = standalone ?? throw new ArgumentNullException(nameof(standalone));
            this.attach = attach ?? throw new ArgumentNullException(nameof(attach));
            this.detach = detach ?? throw new ArgumentNullException(nameof(detach));
            this.shutdown = shutdown ?? throw new ArgumentNullException(nameof(shutdown));
        }

        public void RegisterHost(string owner, Action initialize)
        {
            if (string.IsNullOrWhiteSpace(owner) || owner == "ResDB.Standalone") throw new ArgumentException("A distinct host owner is required.");
            if (initialize == null) throw new ArgumentNullException(nameof(initialize));
            if (Owner == owner && host == initialize) return;
            if (State != ResDbInitializationState.Pending || host != null)
                throw new InvalidOperationException("ResDB already has an initialization owner; implicit switching is not allowed.");
            Owner = owner;
            host = initialize;
        }

        public bool Initialize()
        {
            if (State != ResDbInitializationState.Pending) return State == ResDbInitializationState.Ready;
            Owner = Owner ?? "ResDB.Standalone";
            State = ResDbInitializationState.Initializing;
            try
            {
                (host ?? standalone)();
                attach();
                State = ResDbInitializationState.Ready;
                return true;
            }
            catch (Exception exception)
            {
                Error = exception.Message;
                try { detach(); shutdown(Owner); }
                catch (Exception cleanup) { Error += " Cleanup failed: " + cleanup.Message; }
                State = ResDbInitializationState.Failed;
                return false;
            }
        }

        public void Stop()
        {
            if (State == ResDbInitializationState.Stopped) return;
            try { detach(); }
            finally
            {
                try { if (State == ResDbInitializationState.Ready) shutdown(Owner); }
                finally { State = ResDbInitializationState.Stopped; }
            }
        }
    }
}
