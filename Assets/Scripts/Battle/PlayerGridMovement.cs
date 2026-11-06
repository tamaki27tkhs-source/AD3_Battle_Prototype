using System;
using UnityEngine;

namespace AD3.Battle
{
    /// <summary>
    /// WASD入力を、プレイヤーユニットのグリッド上での1セル移動に変換する。
    /// 移動先がグリッド外かどうかの判定はBattleUnitに任せる。
    /// </summary>
    [RequireComponent(typeof(BattleUnit))]
    public sealed class PlayerGridMovement : MonoBehaviour
    {
        [SerializeField, Min(0.01f)]
        private float moveInterval = 0.30f;

        private BattleUnit playerUnit;
        private bool isMovementInputEnabled;
        private float nextMoveTime;
        private float moveIntervalOverride = -1f;
        private float moveIntervalMultiplier = 1f;
        private GridCoordinate facingDirection = new GridCoordinate(1, 0);
        private bool hasFacingDirection;

        /// <summary>
        /// グリッド移動の入力を受け付ける状態かを取得する。
        /// </summary>
        public bool IsMovementInputEnabled => isMovementInputEnabled;

        /// <summary>
        /// 検証用にInspectorから調整できる、プレイヤーの1セル移動ごとの最短時間を取得する。
        /// 将来は機動力に基づく値へ置き換えることを想定している。
        /// </summary>
        public float MoveInterval => moveInterval;

        /// <summary>
        /// 現在のプレイヤーの向きを取得する。
        /// </summary>
        public GridCoordinate FacingDirection => facingDirection;

        /// <summary>
        /// 初期設定または通常移動によって向きが確定済みかを取得する。
        /// </summary>
        public bool HasFacingDirection => hasFacingDirection;

        /// <summary>移動成功の通知先が、接触直前のセルを参照するために使用する。</summary>
        public GridCoordinate LastMoveOrigin { get; private set; }

        /// <summary>
        /// プレイヤーが有効なグリッド移動を完了した直後に通知する。
        /// ACTION中の接触判定など、移動成功を契機とする処理を接続するために使用する。
        /// </summary>
        public event Action Moved;

        /// <summary>
        /// グリッド移動の入力受付を有効または無効にする。
        /// コマンド処理の仕様に応じて、移動可能なタイミングを外部から制御するために使用する。
        /// </summary>
        public void SetMovementInputEnabled(bool isEnabled)
        {
            isMovementInputEnabled = isEnabled;

            if (!isEnabled)
            {
                nextMoveTime = 0f;
            }
        }

        /// <summary>
        /// ACTIONなどが一時的に使用する移動間隔を設定する。
        /// 正式な機動力計算を導入するまでの検証用の差し替え口として使用する。
        /// </summary>
        public void SetMoveIntervalOverride(float interval)
        {
            moveIntervalOverride = interval;
        }

        /// <summary>
        /// 一時的な移動間隔を解除し、通常状態の移動間隔へ戻す。
        /// </summary>
        public void ClearMoveIntervalOverride()
        {
            moveIntervalOverride = -1f;
        }

        /// <summary>
        /// ACTION中の移動間隔へ一時的な倍率を設定する。
        /// 第5段階ではテンポアップのように、既存のデネブ移動間隔と併用する効果に使用する。
        /// </summary>
        public void SetMoveIntervalMultiplier(float multiplier)
        {
            moveIntervalMultiplier = Mathf.Max(0.01f, multiplier);
        }

        /// <summary>
        /// まだ通常移動していない場合だけ、敵の位置を基準に初期方向を設定する。
        /// 列が異なる場合は左右を優先し、同じ列の場合は上下を向く。
        /// </summary>
        public void SetInitialFacingTowards(GridCoordinate targetPosition)
        {
            if (hasFacingDirection)
            {
                return;
            }

            var currentPosition = playerUnit.GridPosition;
            if (targetPosition.Column != currentPosition.Column)
            {
                SetFacingDirection(new GridCoordinate(targetPosition.Column > currentPosition.Column ? 1 : -1, 0));
                hasFacingDirection = true;
                return;
            }

            if (targetPosition.Row != currentPosition.Row)
            {
                SetFacingDirection(new GridCoordinate(0, targetPosition.Row > currentPosition.Row ? 1 : -1));
                hasFacingDirection = true;
            }
        }

        private void Awake()
        {
            playerUnit = GetComponent<BattleUnit>();
        }

        private void Update()
        {
            if (!isMovementInputEnabled)
            {
                return;
            }

            if (Time.time < nextMoveTime)
            {
                return;
            }

            if (Input.GetKey(KeyCode.W))
            {
                TryMove(0, 1);
            }
            else if (Input.GetKey(KeyCode.S))
            {
                TryMove(0, -1);
            }
            else if (Input.GetKey(KeyCode.A))
            {
                TryMove(-1, 0);
            }
            else if (Input.GetKey(KeyCode.D))
            {
                TryMove(1, 0);
            }
        }

        private void TryMove(int columnOffset, int rowOffset)
        {
            var origin = playerUnit.GridPosition;
            if (playerUnit.TryMoveTo(origin.Offset(columnOffset, rowOffset)))
            {
                LastMoveOrigin = origin;
                SetFacingDirection(new GridCoordinate(columnOffset, rowOffset));
                hasFacingDirection = true;
                nextMoveTime = Time.time + GetCurrentMoveInterval();
                Moved?.Invoke();
            }
        }

        private float GetCurrentMoveInterval()
        {
            var baseInterval = moveIntervalOverride > 0f ? moveIntervalOverride : moveInterval;
            return baseInterval * moveIntervalMultiplier;
        }

        private void SetFacingDirection(GridCoordinate direction)
        {
            facingDirection = direction;
            transform.rotation = Quaternion.Euler(0f, 0f, GetFacingAngle(direction));
        }

        private static float GetFacingAngle(GridCoordinate direction)
        {
            if (direction.Column > 0)
            {
                return 0f;
            }

            if (direction.Column < 0)
            {
                return 180f;
            }

            return direction.Row > 0 ? 90f : -90f;
        }
    }
}
