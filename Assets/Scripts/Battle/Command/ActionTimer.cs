using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// 陣営や移動性能に依存しないACTION時間。ゲージも同じ残り時間を参照する。
    /// </summary>
    public sealed class ActionTimer
    {
        public float Duration { get; private set; }
        public float RemainingTime { get; private set; }
        public float NormalizedRemaining => Duration > 0f ? RemainingTime / Duration : 0f;
        public bool IsRunning { get; private set; }

        public void Start(float duration)
        {
            Duration = Mathf.Max(0.01f, duration);
            RemainingTime = Duration;
            IsRunning = true;
        }

        /// <summary>期限到達を一度だけ返し、所有者に通常のコマンド完了を委ねる。</summary>
        public bool Tick(float deltaTime)
        {
            if (!IsRunning) return false;
            RemainingTime = Mathf.Max(0f, RemainingTime - Mathf.Max(0f, deltaTime));
            if (RemainingTime > 0f) return false;
            IsRunning = false;
            return true;
        }

        public void Stop()
        {
            IsRunning = false;
            RemainingTime = 0f;
        }
    }
}
