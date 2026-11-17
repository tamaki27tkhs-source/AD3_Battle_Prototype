using System;
using System.Collections.Generic;
using AD3.Battle.Party;
using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// シーサーペントの水砲フェーズを管理し、一定時間、再照準と予告付きの射撃を繰り返す。
    /// 各弾の攻撃経路は予告開始時に一度だけ計算し、その弾の発射までは味方を追尾しない。
    /// </summary>
    [RequireComponent(typeof(BattleUnit))]
    public sealed class WaterCannonController : MonoBehaviour
    {
        // いずれもプロトタイプの検証値であり、正式なバランス値ではない。
        [SerializeField, Min(0.01f)]
        private float attackDuration = 5.0f;

        [SerializeField, Min(0.01f)]
        private float warningDuration = 1.0f;

        [SerializeField, Min(0f)]
        private float shotInterval = 0.3f;

        [SerializeField, Min(1)]
        private int attackRange = 5;

        [SerializeField, Min(0)] private int basePower = 30;
        private BattleResultController battleResult;

        private static readonly GridCoordinate[] SameCellFallbackDirections =
        {
            new GridCoordinate(1, 0), new GridCoordinate(1, 1),
            new GridCoordinate(0, 1), new GridCoordinate(-1, 1),
            new GridCoordinate(-1, 0), new GridCoordinate(-1, -1),
            new GridCoordinate(0, -1), new GridCoordinate(1, -1)
        };

        private readonly List<GridCoordinate> attackPath = new List<GridCoordinate>();
        private readonly DenebDashController dash = new DenebDashController();
        private BattleUnit enemyUnit;
        private PartyMember targetMember;
        private DamagePower contactPower;
        private Action onCompleted;
        private bool isAttackActive;
        private bool isWarningActive;
        private float attackEndTime;
        private float fireTime;
        private float nextShotTime;

        /// <summary>
        /// 水砲の発射元となるEnemyユニットを設定する。
        /// </summary>
        public void Initialize(BattleUnit enemy)
        {
            enemyUnit = enemy;
        }

        public void SetBattleResultController(BattleResultController result)
        {
            battleResult = result;
        }

        /// <summary>
        /// 水砲フェーズを開始し、弾間の待機中も含めて逃走操作を受け付ける。
        /// 予定行動は作成せず、テンポアップ残り行動数の消費も行わない。
        /// </summary>
        public void Execute(PartyMember target, DamagePower bodyContactPower, Action completed)
        {
            if (isAttackActive || target.BattleUnit.Health.IsKnockedOut
                || (battleResult != null && (battleResult.IsBattleOver || battleResult.IsSelectingReplacement)))
            {
                return;
            }

            targetMember = target;
            contactPower = bodyContactPower;
            onCompleted = completed;
            // 既存のデネブ移動間隔とテンポアップ倍率を、そのまま回避操作にも適用する。
            targetMember.GridMovement.SetMoveIntervalMultiplier(targetMember.TempoUpMoveIntervalMultiplier);
            targetMember.GridMovement.Moved += HandlePlayerMoved;
            targetMember.GridMovement.SetMovementInputEnabled(true);
            isAttackActive = true;
            attackEndTime = Time.time + attackDuration;
            nextShotTime = 0f;
            dash.Begin(target, enemyUnit, contactPower, battleResult, HandleDashStep);
            BeginShot();
        }

        // 前弾の方向は引き継がず、この時点の味方位置から次弾の固定経路を作る。
        private void BeginShot()
        {
            CalculateWaterCannonPath(enemyUnit.GridPosition, targetMember.BattleUnit.GridPosition);
            enemyUnit.Grid.ShowAttackRange(attackPath, true);
            fireTime = Time.time + warningDuration;
            isWarningActive = true;
            Debug.Log("シーサーペントの水砲：赤色予告を開始しました。");
        }

        // セル中心を結ぶ方向へ、射程または盤端まで通過セルを列挙する。発射元セルは追加しない。
        private void CalculateWaterCannonPath(GridCoordinate origin, GridCoordinate target)
        {
            attackPath.Clear();
            var deltaColumn = target.Column - origin.Column;
            var deltaRow = target.Row - origin.Row;
            if (deltaColumn == 0 && deltaRow == 0)
            {
                // 同一セルでは方向が定まらないため、従来のランダム方向を維持する。
                var direction = SameCellFallbackDirections[UnityEngine.Random.Range(0, SameCellFallbackDirections.Length)];
                deltaColumn = direction.Column;
                deltaRow = direction.Row;
            }

            var stepColumn = Math.Sign(deltaColumn);
            var stepRow = Math.Sign(deltaRow);
            var columnDistance = Math.Abs(deltaColumn);
            var rowDistance = Math.Abs(deltaRow);
            var position = origin;
            long nextColumnBoundary = 1;
            long nextRowBoundary = 1;
            while (true)
            {
                // 中心から境界までの距離を半セル単位で比較し、角の一致も整数で判定する。
                var columnCrossing = nextColumnBoundary * rowDistance;
                var rowCrossing = nextRowBoundary * columnDistance;
                if (columnCrossing == rowCrossing)
                {
                    // 角に触れる両脇のセルも含め、斜めを1セル幅に絞らない。
                    TryAddAttackCell(origin, position.Offset(stepColumn, 0));
                    TryAddAttackCell(origin, position.Offset(0, stepRow));
                }

                if (columnCrossing <= rowCrossing)
                {
                    position = position.Offset(stepColumn, 0);
                    nextColumnBoundary += 2;
                }
                if (rowCrossing <= columnCrossing)
                {
                    position = position.Offset(0, stepRow);
                    nextRowBoundary += 2;
                }

                if (!TryAddAttackCell(origin, position)) break;
            }
        }

        private bool TryAddAttackCell(GridCoordinate origin, GridCoordinate position)
        {
            // 従来同様、水平・垂直・斜めの1歩は同じ距離。列挙セル数では射程を制限しない。
            var distance = Math.Max(Math.Abs(position.Column - origin.Column), Math.Abs(position.Row - origin.Row));
            if (distance > attackRange || !enemyUnit.Grid.Contains(position)) return false;

            attackPath.Add(position);
            return true;
        }

        private void HandlePlayerMoved()
        {
            if (!isAttackActive || Time.time >= attackEndTime) return;
            if (ApplyBodyContact(targetMember.GridMovement.LastMoveOrigin))
                battleResult?.ResolveAfterDamage();
        }

        private void HandleDashStep(GridCoordinate moveOrigin)
        {
            ApplyBodyContact(moveOrigin);
        }

        private bool ApplyBodyContact(GridCoordinate moveOrigin)
        {
            var playerUnit = targetMember.BattleUnit;
            if (!playerUnit.GridPosition.Equals(enemyUnit.GridPosition) || moveOrigin.Equals(enemyUnit.GridPosition))
                return false;

            DamageResolver.ApplyContactDamage(enemyUnit, playerUnit, contactPower);
            // 通常移動として通知し直さず、戻れなければその場に留める。
            playerUnit.TryMoveTo(moveOrigin);
            Debug.Log("Enemy HIT! 敵本体に接触しました。");
            return true;
        }

        private void Update()
        {
            if (!isAttackActive)
            {
                return;
            }

            // 全体の終了を優先し、期限に達した弾は予告途中でも発射せず解除する仮仕様。
            if (Time.time >= attackEndTime)
            {
                FinishAttack();
                return;
            }

            dash.UpdateInput();
            // 突進でKOや勝敗が成立した場合、予告中の水砲も発射しない。
            if (!isAttackActive) return;

            if (isWarningActive)
            {
                if (Time.time >= fireTime)
                {
                    Fire();
                }

                return;
            }

            if (Time.time >= nextShotTime)
            {
                BeginShot();
            }
        }

        private void LateUpdate()
        {
            dash.UpdatePreview();
        }

        private void Fire()
        {
            // 予告時に保存したセル列で一度だけ判定し、発動直前の位置に追尾して再計算しない。
            var didHit = attackPath.Contains(targetMember.BattleUnit.GridPosition);
            isWarningActive = false;
            fireTime = 0f;
            nextShotTime = Time.time + shotInterval;
            enemyUnit.Grid.ClearAttackRange(true);
            attackPath.Clear();
            Debug.Log(didHit ? "Enemy HIT! 水砲が命中しました。" : "水砲を回避しました。");
            if (didHit)
            {
                // 水砲の威力はADVANCE固有で、シーサーペントのAttackには依存しない。
                DamageResolver.ApplyDamage(enemyUnit, targetMember.BattleUnit, new DamagePower(basePower, 0f));
                // KO・勝敗による中断は、通常の水砲完了通知より先に扱う。
                battleResult?.ResolveAfterDamage();
            }
        }

        // 各弾の発射では通知せず、フェーズ全体が終わる時だけ敵ターンへ完了を返す。
        private void FinishAttack()
        {
            var completed = onCompleted;
            StopAttack();
            completed?.Invoke();
        }

        /// <summary>KOや勝敗では通常完了を返さず、予告・入力・全射撃タイマーを解除する。</summary>
        public void StopAttack()
        {
            isAttackActive = false;
            isWarningActive = false;
            attackEndTime = 0f;
            fireTime = 0f;
            nextShotTime = 0f;
            onCompleted = null;
            ReleaseMovementAndRange();
        }

        private void ReleaseMovementAndRange()
        {
            dash.Stop();
            if (targetMember != null && targetMember.GridMovement != null)
            {
                targetMember.GridMovement.Moved -= HandlePlayerMoved;
                targetMember.GridMovement.SetMovementInputEnabled(false);
                targetMember.GridMovement.SetMoveIntervalMultiplier(1f);
            }

            if (enemyUnit != null && enemyUnit.Grid != null)
            {
                enemyUnit.Grid.ClearAttackRange(true);
            }

            attackPath.Clear();
            targetMember = null;
        }

        private void OnDisable()
        {
            if (!isAttackActive)
            {
                return;
            }

            // シーン終了などで中断された場合は、入力や予告を残さず、次ターンへは進めない。
            StopAttack();
        }

        // 水砲中は既存の右側表示領域を使い、回避するメンバーと操作だけを示す。
        private void OnGUI()
        {
            if (!isAttackActive)
            {
                return;
            }

            var left = Screen.width - 232f;
            var deneb = targetMember.DenebState;
            var showDash = deneb != null && deneb.IsTransformed;
            GUI.Box(new Rect(left, 12f, 220f, showDash ? 158f : 142f), "Enemy ADVANCE：水砲");
            GUI.Label(new Rect(left + 12f, 36f, 196f, 18f), "海蛇座 / アルファルド");
            GUI.Label(new Rect(left + 12f, 60f, 196f, 18f),
                isWarningActive ? "状態：赤色予告中" : "状態：次弾待機中");
            GUI.Label(new Rect(left + 12f, 84f, 196f, 18f), $"操作：{targetMember.DisplayName}");
            GUI.Label(new Rect(left + 12f, 108f, 196f, 30f), "WASDで赤い範囲から逃げる");
            if (showDash)
                GUI.Label(new Rect(left + 12f, 134f, 196f, 18f), CommandController.GetDashStatusText(deneb));
        }
    }
}
