using System;
using System.Collections.Generic;

namespace GameFramework.Event
{
    /// <summary>
    /// 事件管理器。事件按 Id 分发，Fire 的事件会在下一次 Update 中派发。
    /// </summary>
    public interface IEventManager
    {
        int HandlerCount { get; }

        void Subscribe(int id, EventHandler<GameFrameworkEventArgs> handler);

        void Unsubscribe(int id, EventHandler<GameFrameworkEventArgs> handler);

        /// <summary>入队，一帧内合并派发。</summary>
        void Fire(object sender, GameFrameworkEventArgs e);

        /// <summary>立即派发。</summary>
        void FireNow(object sender, GameFrameworkEventArgs e);

        void Update(float elapseSeconds, float realElapseSeconds);

        void Shutdown();
    }

    public sealed class EventManager : GameFrameworkModule, IEventManager
    {
        private readonly Dictionary<int, List<EventHandler<GameFrameworkEventArgs>>> _handlers =
            new Dictionary<int, List<EventHandler<GameFrameworkEventArgs>>>();

        private readonly Queue<KeyValuePair<object, GameFrameworkEventArgs>> _pending =
            new Queue<KeyValuePair<object, GameFrameworkEventArgs>>();

        public int HandlerCount
        {
            get
            {
                int count = 0;
                foreach (KeyValuePair<int, List<EventHandler<GameFrameworkEventArgs>>> pair in _handlers)
                {
                    count += pair.Value.Count;
                }

                return count;
            }
        }

        public void Subscribe(int id, EventHandler<GameFrameworkEventArgs> handler)
        {
            if (handler == null)
            {
                throw new GameFrameworkException("Event handler is invalid.");
            }

            List<EventHandler<GameFrameworkEventArgs>> handlers;
            if (!_handlers.TryGetValue(id, out handlers))
            {
                handlers = new List<EventHandler<GameFrameworkEventArgs>>();
                _handlers.Add(id, handlers);
            }

            handlers.Add(handler);
        }

        public void Unsubscribe(int id, EventHandler<GameFrameworkEventArgs> handler)
        {
            if (handler == null)
            {
                throw new GameFrameworkException("Event handler is invalid.");
            }

            List<EventHandler<GameFrameworkEventArgs>> handlers;
            if (_handlers.TryGetValue(id, out handlers))
            {
                handlers.Remove(handler);
            }
        }

        public void Fire(object sender, GameFrameworkEventArgs e)
        {
            if (e == null)
            {
                throw new GameFrameworkException("Event arguments is invalid.");
            }

            _pending.Enqueue(new KeyValuePair<object, GameFrameworkEventArgs>(sender, e));
        }

        public void FireNow(object sender, GameFrameworkEventArgs e)
        {
            if (e == null)
            {
                throw new GameFrameworkException("Event arguments is invalid.");
            }

            List<EventHandler<GameFrameworkEventArgs>> handlers;
            if (!_handlers.TryGetValue(e.Id, out handlers))
            {
                return;
            }

            // 拷贝一份，避免派发过程中增删订阅导致异常。
            EventHandler<GameFrameworkEventArgs>[] snapshot = handlers.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                snapshot[i](sender, e);
            }
        }

        public override void Update(float elapseSeconds, float realElapseSeconds)
        {
            while (_pending.Count > 0)
            {
                KeyValuePair<object, GameFrameworkEventArgs> item = _pending.Dequeue();
                FireNow(item.Key, item.Value);
            }
        }

        public override void Shutdown()
        {
            _handlers.Clear();
            _pending.Clear();
        }
    }
}
