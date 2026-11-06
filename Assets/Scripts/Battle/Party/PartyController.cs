using System;
using System.Collections.Generic;
using UnityEngine;

namespace AD3.Battle.Party
{
    /// <summary>
    /// 第5段階のパーティ構成、編成順、グリッド上のメンバーを管理する。
    /// 行動順の決定はPartyTurnControllerに任せ、ACTION実行時の交代だけを担当する。
    /// </summary>
    public sealed class PartyController : MonoBehaviour
    {
        private readonly List<PartyMember> members = new List<PartyMember>();

        /// <summary>
        /// 編成順に並ぶパーティメンバーを取得する。
        /// </summary>
        public IReadOnlyList<PartyMember> Members => members;

        /// <summary>
        /// 現在グリッド上に表示され、ACTIONを実行するメンバーを取得する。
        /// </summary>
        public PartyMember ActiveGridMember { get; private set; }

        /// <summary>
        /// Bootstrapで指定したメンバー順と初期グリッドメンバーを設定する。
        /// </summary>
        public void Initialize(IReadOnlyList<PartyMember> partyMembers, PartyMember initialGridMember)
        {
            if (partyMembers == null || partyMembers.Count == 0)
            {
                throw new ArgumentException("パーティには少なくとも1人のメンバーが必要です。", nameof(partyMembers));
            }

            if (initialGridMember == null)
            {
                throw new ArgumentNullException(nameof(initialGridMember));
            }

            members.Clear();
            for (var index = 0; index < partyMembers.Count; index++)
            {
                var member = partyMembers[index];
                if (member == null)
                {
                    throw new ArgumentException("パーティメンバーにnullは設定できません。", nameof(partyMembers));
                }

                members.Add(member);
                member.SetGridPresence(member == initialGridMember);
            }

            if (!members.Contains(initialGridMember))
            {
                throw new ArgumentException("初期グリッドメンバーはパーティに含める必要があります。", nameof(initialGridMember));
            }

            ActiveGridMember = initialGridMember;
        }

        /// <summary>
        /// ACTIONを実行するメンバーをグリッド上へ配置する。
        /// 別メンバーがいる場合は、その時点の座標を引き継いで交代する。
        /// </summary>
        public void PrepareMemberForAction(PartyMember member)
        {
            if (member == null)
            {
                throw new ArgumentNullException(nameof(member));
            }

            if (!members.Contains(member))
            {
                throw new ArgumentException("パーティに含まれないメンバーはACTIONを実行できません。", nameof(member));
            }

            if (member.BattleUnit.Health.IsKnockedOut)
            {
                return;
            }

            if (ActiveGridMember == member)
            {
                member.SetGridPresence(true);
                return;
            }

            var grid = ActiveGridMember.BattleUnit.Grid;
            var position = ActiveGridMember.BattleUnit.GridPosition;

            ActiveGridMember.SetGridPresence(false);
            member.BattleUnit.PlaceOnGrid(grid, position);
            member.SetGridPresence(true);
            ActiveGridMember = member;
        }
    }
}
