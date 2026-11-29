using GameFramework.Procedure;

namespace GameSample.MicroGarden
{
    internal sealed class ProcedureChooseOrientation : ProcedureBase
    {
        private readonly MicroGardenGame _game;

        public ProcedureChooseOrientation(MicroGardenGame game)
        {
            _game = game;
        }

        public override string Name
        {
            get { return "选择阳台朝向"; }
        }
    }

    internal sealed class ProcedureChooseCareTime : ProcedureBase
    {
        private readonly MicroGardenGame _game;

        public ProcedureChooseCareTime(MicroGardenGame game)
        {
            _game = game;
        }

        public override string Name
        {
            get { return "选择打理时间"; }
        }
    }

    internal sealed class ProcedureWeeklyPlan : ProcedureBase
    {
        private readonly MicroGardenGame _game;

        public ProcedureWeeklyPlan(MicroGardenGame game)
        {
            _game = game;
        }

        public override string Name
        {
            get { return "4 周种植周历"; }
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            if (_game.Calendar != null && _game.Calendar.IsFinished)
            {
                _game.EnterHarvest();
            }
        }
    }

    internal sealed class ProcedureHarvest : ProcedureBase
    {
        private readonly MicroGardenGame _game;

        public ProcedureHarvest(MicroGardenGame game)
        {
            _game = game;
        }

        public override string Name
        {
            get { return "收成复盘"; }
        }
    }
}
