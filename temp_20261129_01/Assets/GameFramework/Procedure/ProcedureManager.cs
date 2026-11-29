using System;
using System.Collections.Generic;

namespace GameFramework.Procedure
{
    public sealed class ProcedureChangedEventArgs : EventArgs
    {
        public ProcedureChangedEventArgs(ProcedureBase previous, ProcedureBase current)
        {
            Previous = previous;
            Current = current;
        }

        public ProcedureBase Previous { get; private set; }

        public ProcedureBase Current { get; private set; }
    }

    /// <summary>
    /// 流程管理器：按类型切换流程，并通过 ProcedureChanged 通知外部。
    /// </summary>
    public sealed class ProcedureManager : GameFrameworkModule
    {
        private readonly Dictionary<Type, ProcedureBase> _procedures = new Dictionary<Type, ProcedureBase>();

        public event EventHandler<ProcedureChangedEventArgs> ProcedureChanged;

        public ProcedureBase Current { get; private set; }

        public void AddProcedure(ProcedureBase procedure)
        {
            if (procedure == null)
            {
                throw new GameFrameworkException("Procedure is invalid.");
            }

            Type type = procedure.GetType();
            if (_procedures.ContainsKey(type))
            {
                throw new GameFrameworkException(string.Format("Procedure '{0}' already exists.", type.FullName));
            }

            procedure.Manager = this;
            _procedures.Add(type, procedure);
        }

        public ProcedureBase GetProcedure(Type type)
        {
            if (type == null)
            {
                throw new GameFrameworkException("Procedure type is invalid.");
            }

            ProcedureBase procedure;
            return _procedures.TryGetValue(type, out procedure) ? procedure : null;
        }

        public void ChangeProcedure<T>(object data = null) where T : ProcedureBase
        {
            ChangeProcedure(typeof(T), data);
        }

        public void ChangeProcedure(Type type, object data = null)
        {
            ProcedureBase next = GetProcedure(type);
            if (next == null)
            {
                throw new GameFrameworkException(string.Format("Procedure '{0}' is not registered.", type.FullName));
            }

            ProcedureBase previous = Current;
            if (previous != null)
            {
                previous.OnLeave();
            }

            Current = next;
            Current.OnEnter(data);

            EventHandler<ProcedureChangedEventArgs> handler = ProcedureChanged;
            if (handler != null)
            {
                handler(this, new ProcedureChangedEventArgs(previous, Current));
            }
        }

        public override void Update(float elapseSeconds, float realElapseSeconds)
        {
            if (Current != null)
            {
                Current.OnUpdate(elapseSeconds, realElapseSeconds);
            }
        }

        public override void Shutdown()
        {
            if (Current != null)
            {
                Current.OnLeave();
                Current = null;
            }

            _procedures.Clear();
        }
    }
}
