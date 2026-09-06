using UnityEngine;

namespace AD3.Battle
{
    /// <summary>
    /// プレイヤーターンと敵ターンを交互に進行させる、戦闘の最小限のターン管理を担う。
    /// 攻撃や敵AIは持たず、各ターンの開始・終了だけを管理する。
    /// </summary>
    public sealed class BattleTurnController : MonoBehaviour
    {
        /// <summary>
        /// 現在進行中のターンを取得する。
        /// </summary>
        public BattleTurn CurrentTurn { get; private set; }

        private void Start()
        {
            BeginPlayerTurn();
        }

        /// <summary>
        /// 現在のターンを終了し、次に行動する陣営のターンを開始する。
        /// 現段階では敵AIを実装しないため、確認用の操作から敵ターンも終了できる。
        /// </summary>
        public void EndCurrentTurn()
        {
            if (CurrentTurn == BattleTurn.Player)
            {
                BeginEnemyTurn();
                return;
            }

            BeginPlayerTurn();
        }

        private void BeginPlayerTurn()
        {
            CurrentTurn = BattleTurn.Player;
            Debug.Log("プレイヤーターンを開始しました。");
        }

        private void BeginEnemyTurn()
        {
            CurrentTurn = BattleTurn.Enemy;
            Debug.Log("敵ターンを開始しました。");
        }

        /// <summary>
        /// ターンの切り替わりをUnity上で確認するための簡易UIを描画する。
        /// </summary>
        private void OnGUI()
        {
            var turnName = CurrentTurn == BattleTurn.Player ? "プレイヤーターン" : "敵ターン";

            GUI.Box(new Rect(16f, 16f, 220f, 78f), "ターン確認");
            GUI.Label(new Rect(30f, 42f, 190f, 24f), $"現在：{turnName}");

            if (GUI.Button(new Rect(30f, 66f, 190f, 22f), "ターン終了"))
            {
                EndCurrentTurn();
            }
        }
    }
}
