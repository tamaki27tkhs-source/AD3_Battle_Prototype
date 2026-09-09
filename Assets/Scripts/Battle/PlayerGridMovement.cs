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
        private BattleUnit playerUnit;

        private void Awake()
        {
            playerUnit = GetComponent<BattleUnit>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.W))
            {
                TryMove(0, 1);
            }
            else if (Input.GetKeyDown(KeyCode.S))
            {
                TryMove(0, -1);
            }
            else if (Input.GetKeyDown(KeyCode.A))
            {
                TryMove(-1, 0);
            }
            else if (Input.GetKeyDown(KeyCode.D))
            {
                TryMove(1, 0);
            }
        }

        private void TryMove(int columnOffset, int rowOffset)
        {
            playerUnit.TryMoveTo(playerUnit.GridPosition.Offset(columnOffset, rowOffset));
        }
    }
}
