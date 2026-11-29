namespace GameFramework.Procedure
{
    /// <summary>
    /// 流程基类。适合承载“选朝向 → 选打理时间 → 4 周周历 → 收成”这类引导流程。
    /// </summary>
    public abstract class ProcedureBase
    {
        public ProcedureManager Manager { get; internal set; }

        public abstract string Name { get; }

        public virtual void OnEnter(object data)
        {
        }

        public virtual void OnLeave()
        {
        }

        public virtual void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
        }
    }
}
