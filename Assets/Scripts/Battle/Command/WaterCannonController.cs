using System;
using System.Collections.Generic;
using AD3.Battle.Party;
using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// シーサーペントの水砲に限定し、照準固定・赤色予告・発動時の確認用HITを管理する。
    /// 攻撃経路は使用決定時に一度だけ計算し、予告中は味方を追尾しない。
    /// </summary>
    [RequireComponent(typeof(BattleUnit))]
    public sealed class WaterCannonController : MonoBehaviour
    {
        // どちらもプロトタイプの検証値であり、正式なバランス値ではない。
        [SerializeField, Min(0.01f)]
        private float warningDuration = 1.0f;

        [SerializeField, Min(1)]
        private int attackRange = 5;

        private static readonly GridCoordinate[] AimDirections =
        {
            new GridCoordinate(1, 0), new GridCoordinate(1, 1),
            new GridCoordinate(0, 1), new GridCoordinate(-1, 1),
            new GridCoordinate(-1, 0), new GridCoordinate(-1, -1),
            new GridCoordinate(0, -1), new GridCoordinate(1, -1)
        };

        private readonly List<GridCoordinate> attackPath = new List<GridCoordinate>();
        private BattleUnit enemyUnit;
        private PartyMember targetMember;
        private Action onCompleted;
        private bool isWarningActive;
        private float fireTime;

        /// <summary>
        /// 水砲の発射元となるEnemyユニットを設定する。
        /// </summary>
        public void Initialize(BattleUnit enemy)
        {
            enemyUnit = enemy;
        }

        /// <summary>
        /// 現在の味方位置から照準を固定し、予告中の逃走操作を受け付ける。
        /// 予定行動は作成せず、テンポアップ残り行動数の消費も行わない。
        /// </summary>
        public void Execute(PartyMember target, Action completed)
        {
            if (isWarningActive)
            {
                return;
            }

            targetMember = target;
            onCompleted = completed;
            var origin = enemyUnit.GridPosition;
            var direction = GetAimDirection(origin, targetMember.BattleUnit.GridPosition);
            CalculateWaterCannonPath(origin, direction);
            enemyUnit.Grid.ShowAttackRange(attackPath, true);

            // 既存のデネブ移動間隔とテンポアップ倍率を、そのまま回避操作にも適用する。
            targetMember.GridMovement.SetMoveIntervalMultiplier(targetMember.TempoUpMoveIntervalMultiplier);
            targetMember.GridMovement.SetMovementInputEnabled(true);
            fireTime = Time.time + warningDuration;
            isWarningActive = true;
            Debug.Log("シーサーペントの水砲：赤色予告を開始しました。");
        }

        private static GridCoordinate GetAimDirection(GridCoordinate origin, GridCoordinate target)
        {
            var columnDifference = target.Column - origin.Column;
            var rowDifference = target.Row - origin.Row;
            if (columnDifference == 0 && rowDifference == 0)
            {
                // 同一セルでは狙う方向がないため、開発者指定の仮仕様として8方向から選ぶ。
                return AimDirections[UnityEngine.Random.Range(0, AimDirections.Length)];
            }

            var angle = Mathf.Atan2(rowDifference, columnDifference);
            var index = Mathf.RoundToInt(angle / (Mathf.PI / 4f));
            return AimDirections[(index + AimDirections.Length) % AimDirections.Length];
        }

        // 発射元セルを含めず、グリッド端までの固定セル列を予告表示と発動判定で共用する。
        private void CalculateWaterCannonPath(GridCoordinate origin, GridCoordinate direction)
        {
            attackPath.Clear();
            var position = origin;
            for (var step = 0; step < attackRange; step++)
            {
                position = position.Offset(direction.Column, direction.Row);
                if (!enemyUnit.Grid.Contains(position))
                {
                    break;
                }

                attackPath.Add(position);
            }
        }

        private void Update()
        {
            if (isWarningActive && Time.time >= fireTime)
            {
                Fire();
            }
        }

        private void Fire()
        {
            // 予告時に保存したセル列で一度だけ判定し、発動直前の位置に追尾して再計算しない。
            var didHit = attackPath.Contains(targetMember.BattleUnit.GridPosition);
            isWarningActive = false;
            fireTime = 0f;
            ReleaseMovementAndRange();
            var completed = onCompleted;
            onCompleted = null;
            Debug.Log(didHit ? "Enemy HIT! 水砲が命中しました。" : "水砲を回避しました。");
            completed?.Invoke();
        }

        private void ReleaseMovementAndRange()
        {
            if (targetMember != null && targetMember.GridMovement != null)
            {
                targetMember.GridMovement.SetMovementInputEnabled(false);
                targetMember.GridMovement.SetMoveIntervalMultiplier(1f);
            }

            if (enemyUnit != null && enemyUnit.Grid != null)
            {
                enemyUnit.Grid.ClearAttackRange();
            }

            attackPath.Clear();
            targetMember = null;
        }

        private void OnDisable()
        {
            if (!isWarningActive)
            {
                return;
            }

            // シーン終了などで中断された場合は、入力や予告を残さず、次ターンへは進めない。
            isWarningActive = false;
            fireTime = 0f;
            onCompleted = null;
            ReleaseMovementAndRange();
        }

        // 水砲中は既存の右側表示領域を使い、回避するメンバーと操作だけを示す。
        private void OnGUI()
        {
            if (!isWarningActive)
            {
                return;
            }

            var left = Screen.width - 232f;
            GUI.Box(new Rect(left, 12f, 220f, 142f), "Enemy ADVANCE：水砲");
            GUI.Label(new Rect(left + 12f, 36f, 196f, 18f), "海蛇座 / アルファルド");
            GUI.Label(new Rect(left + 12f, 60f, 196f, 18f), "状態：赤色予告中");
            GUI.Label(new Rect(left + 12f, 84f, 196f, 18f), $"操作：{targetMember.DisplayName}");
            GUI.Label(new Rect(left + 12f, 108f, 196f, 30f), "WASDで赤い範囲から逃げる");
        }
    }
}
