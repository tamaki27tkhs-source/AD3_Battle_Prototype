using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// デネブ変身中にターンをまたいで保持する状態と、検証用の調整値を管理する。
    /// 他のアドバンスへ拡張するための共通管理ではなく、今回のデネブ専用の状態に限定する。
    /// </summary>
    public sealed class DenebAdvanceState : MonoBehaviour
    {
        [SerializeField, Min(0.01f)]
        private float transformedMoveIntervalMultiplier = 0.8f;

        [SerializeField, Min(1)]
        private int dashDistance = 3;

        [SerializeField, Min(1)]
        private int maxDashCharges = 3;

        [SerializeField, Min(0.01f)]
        private float dashRechargeTime = 2.0f;

        private bool isTransformed;
        private int currentDashCharges;
        private float nextDashRechargeTime;

        /// <summary>
        /// 現在デネブへ変身しているかを取得する。
        /// </summary>
        public bool IsTransformed => isTransformed;

        /// <summary>
        /// 変身中に通常移動の基礎間隔へ掛ける倍率を取得する。
        /// </summary>
        public float TransformedMoveIntervalMultiplier => transformedMoveIntervalMultiplier;

        /// <summary>
        /// 1回の突進で試行する最大セル数を取得する。
        /// </summary>
        public int DashDistance => dashDistance;

        /// <summary>
        /// 現在保持している突進ストック数を取得する。
        /// </summary>
        public int CurrentDashCharges => currentDashCharges;

        /// <summary>
        /// 突進ストックの最大値を取得する。
        /// </summary>
        public int MaxDashCharges => maxDashCharges;

        /// <summary>
        /// 突進を使用できるストックが残っているかを取得する。
        /// </summary>
        public bool IsDashAvailable => isTransformed && currentDashCharges > 0;

        /// <summary>
        /// 変身中に突進ストックを回復しているかを取得する。
        /// </summary>
        public bool IsDashRecharging => isTransformed && currentDashCharges < maxDashCharges;

        /// <summary>
        /// デネブ変身を開始し、検証用の突進ストックを最大まで補充する。
        /// </summary>
        public void Transform()
        {
            isTransformed = true;
            currentDashCharges = maxDashCharges;
            nextDashRechargeTime = 0f;
        }

        /// <summary>
        /// 突進を1回使用するためにストックを消費する。
        /// ストックが残っている限り、前回使用からの待機時間を設けずに続けて使用できる。
        /// </summary>
        public bool TryConsumeDashCharge()
        {
            if (!IsDashAvailable)
            {
                return false;
            }

            currentDashCharges--;

            if (nextDashRechargeTime <= 0f)
            {
                nextDashRechargeTime = Time.time + dashRechargeTime;
            }

            return true;
        }

        private void Update()
        {
            if (!isTransformed)
            {
                return;
            }

            currentDashCharges = Mathf.Clamp(currentDashCharges, 0, maxDashCharges);

            if (currentDashCharges >= maxDashCharges)
            {
                // 最大時は不要な回復タイマーを保持しない。
                nextDashRechargeTime = 0f;
                return;
            }

            if (nextDashRechargeTime <= 0f)
            {
                nextDashRechargeTime = Time.time + dashRechargeTime;
                return;
            }

            if (Time.time < nextDashRechargeTime)
            {
                return;
            }

            currentDashCharges++;
            nextDashRechargeTime = currentDashCharges < maxDashCharges
                ? Time.time + dashRechargeTime
                : 0f;
        }
    }
}
