namespace GameFramework
{
    /// <summary>
    /// 框架模块基类。所有管理器（Manager）都继承此类型，由游戏入口统一驱动。
    /// </summary>
    public abstract class GameFrameworkModule
    {
        /// <summary>
        /// 模块优先级，数值越小越先更新。
        /// </summary>
        public virtual int Priority
        {
            get { return 0; }
        }

        /// <summary>
        /// 每帧更新。elapseSeconds 为游戏逻辑时长，realElapseSeconds 为真实时长。
        /// </summary>
        public abstract void Update(float elapseSeconds, float realElapseSeconds);

        /// <summary>
        /// 关闭模块并释放资源。
        /// </summary>
        public abstract void Shutdown();
    }
}
