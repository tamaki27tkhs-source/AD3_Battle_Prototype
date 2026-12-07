# AD³ — Battle Prototype

**星 × 冒険 × 成長 × 出会い**

AD³（エーディー）は、ターン制の戦略性とリアルタイム操作を組み合わせた2DファンタジーJRPGです。

現在はUnityを使用し、本編開発に先立って独自の戦闘システムを検証するためのプロトタイプを個人で開発しています。

| 項目 | 内容 |
| --- | --- |
| Unity Editor | 6000.4.3f1（[ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)） |
| 使用言語 | C# |
| バージョン管理 | Git / GitHub |
| 開発形態 | 個人開発・生成AI活用（担当範囲は[Roles and Responsibilities](#roles-and-responsibilities)を参照） |
| 開発状況 | Phase 8および天使固有能力・Final Damageの追加検証まで完了。戦闘プロトタイプを継続開発中 |

## About AD³

星座・恒星・生命・魂を題材に、仲間との出会い、冒険、成長を描くファンタジーRPGです。「ADVANCE」という存在とその能力を活用し、戦略を考える楽しさとキャラクターを操作する楽しさの両立を目指しています。

本リポジトリは、戦闘システムの設計・実装・検証を目的としています。世界観・ストーリーの詳細は[GameDesign.md](Docs/GameDesign.md)を参照してください。

## Battle System

5×5グリッド上で、ターン制の行動計画とリアルタイム操作を組み合わせます。現在はミカエルとラファエルの2人パーティで、生存メンバー全員の行動を事前に計画し、確認後に編成順で実行します。

```text
Planning（味方全員の行動を計画）
    ↓
Review（計画を確認・必要ならやり直す）
    ↓
Execution（編成順に実行）
    ↓
Enemy Turn（敵行動中の回避・条件に応じた反撃）
    ↓
Next Player Turn（次のPlanningへ）
```

行動計画中はグリッド移動できません。Player ACTIONや敵側のリアルタイム行動中に、現在グリッド上にいる味方を操作します。ACTIONを行うメンバーが交代すると、直前のメンバーの座標を引き継ぎます。

### Commands

| コマンド | 現在の内容 | 実装状態 |
| --- | --- | --- |
| ADVANCE | デネブへの変身と突進、ベガによるテンポアップなど、キャラクター固有の戦い方を選択 | 上記能力のプロトタイプ実装済み |
| ACTION | 制限時間内に移動し、敵へ新しく接触することで攻撃 | 実装済み |
| GUARD | 実行者のDefenseを次のEnemy Turn終了まで2倍にする | 実装済み |
| ITEM | コマンド枠と行動進行の確認用処理 | アイテム選択・使用効果は未実装 |

### Characters

| キャラクター | 戦闘上の特徴 | 実装状態 |
| --- | --- | --- |
| ミカエル / Michael | デネブ変身による高速移動と突進。天使固有能力で接触ダメージに1.5倍の補正を適用 | 実装・実プレイ確認済み |
| ラファエル / Raphael | ベガ／テンポアップによる盤外支援。ミカエルより高いMobilityと、敵ターン後の条件付き自動回復 | 実装・実プレイ確認済み |
| ガブリエル / Gabriel | わし座の眷属型ADVANCEでワシを使役する構想 | キャラクター・能力とも未実装。具体的な能力は未確定 |

天使固有能力はADVANCEとは別の特性です。ラファエルの回復は、本人が戦闘可能な場合、敵ターンから味方ターンへの移行時に、HP50%以下の生存中の味方全員を最大HPの10%分回復します。

詳細なルールと仮数値は[BattleSystem.md](Docs/BattleSystem.md)を参照してください。

## Implemented Features

- **グリッド・操作：** セル単位の移動、盤外への移動制限、向きの表示、PlayerとEnemyの独立した移動タイミング。
- **ターン・パーティ：** Planning → Review → Execution、全員の行動終了後の敵ターン移行、ACTION交代と座標引継ぎ。
- **リアルタイム戦闘：** 接触攻撃と再接触判定、敵の逃走・追跡AI、Player／Enemy共通のACTION制限時間。
- **ADVANCE：** デネブ変身・突進ストック、テンポアップ支援と残り行動数管理、両能力の併用。
- **Enemy ADVANCE：** シーサーペントの連射水砲、各弾の再照準と固定予告、予告を見て行う回避。
- **範囲表示：** 突進経路の水色表示、水砲予告の赤色表示、重複セルの斜め分割表示。
- **戦闘状態：** HP・KO・出撃者選択・勝敗判定、HP／Attack／Defense／Mobility、共通ダメージ計算、GUARD、天使固有能力。
- **確認用UI：** 計画・実行状態、選択情報パネル、HP・KO・GUARD、ACTION残り時間、突進ストックの表示。

グラフィック・UI・演出・数値バランスはプロトタイプ段階です。敵行動はInspectorで水砲／Enemy ACTIONを切り替える検証用構成であり、自動使い分けAIは未実装です。

## Technical Highlights

### 1. Turn-Based Planning and Real-Time Control

行動計画を[PlannedAction](Assets/Scripts/Battle/Party/PlannedAction.cs)として保持し、計画時点では効果を発生させず、Executionで実行します。[PartyTurnController](Assets/Scripts/Battle/Turn/PartyTurnController.cs)がパーティ全体の進行を、[CommandController](Assets/Scripts/Battle/Command/CommandController.cs)が個々のコマンド実行を管理します。

移動入力は行動側から有効・無効を切り替えます。これにより、計画時の戦術的判断と実行時の操作を分け、敵ターン中にも回避やデネブ突進による反撃ができる構成にしています。

### 2. Supercover-Based Attack Areas

水砲の初期実装は照準を8方向へ丸めていたため、位置関係によってはPlayerのいるセルを正確に狙えませんでした。[WaterCannonController](Assets/Scripts/Battle/Command/WaterCannonController.cs)では、EnemyとPlayerのセル中心を結ぶ方向に、直線が通過・接触するセルを列挙するSupercover方式へ変更しました。

これにより、射程内の任意のPlayer位置へ向けて攻撃範囲を計算できます。Enemy自身のセルを除き、射程またはグリッド端まで列挙します。角に触れるセルも含むため、斜めでは範囲が広がることがあります。

各弾の予告開始時に経路を一度だけ保存し、赤色予告と発射時の命中判定で同じセル列を使用します。予告中にPlayerが移動しても、その弾は追尾せず、表示と実際の判定がずれないようにしています。

### 3. Combat Built on Shared Rules

[DamageResolver](Assets/Scripts/Battle/DamageResolver.cs)に基本ダメージ計算をまとめ、通常接触と[デネブ突進](Assets/Scripts/Battle/Command/DenebDashController.cs)の経路上の接触は同じContact Damage処理を利用します。突進専用ダメージを設けず、1回の突進で同じEnemyへの接触ダメージは最大1回としています。

GUARDは実効Defense、突進は移動経路、接触はダメージの発生条件として扱います。既存ルールを組み合わせることで、防御しながら敵ターン中に突進で反撃する戦術が成立しました。ただし敵本体への接触で味方もダメージを受け得るため、HPを踏まえた判断が必要です。

個別能力のための専用例外を必要以上に増やさず、基本処理の組み合わせを重視しています。完成版向けの汎用Ability Frameworkではなく、現在の検証に必要な構成です。

## Development Process

完成版を一度に作るのではなく、面白さを判断できる最小単位を実装・検証する「Prototype First」で進めています。

```text
アイデア・仕様検討
        ↓
実装範囲の明確化
        ↓
プロトタイプ実装
        ↓
Unityでの動作確認・プレイテスト
        ↓
問題分析・改善
        ↓
仕様書更新・Gitによる管理
```

開発当初は、生成AIへの指示が曖昧で、意図しない実装や変更が発生することがありました。そのため、工程の細分化、正式仕様書の整備、実装対象・対象外と役割分担の明確化、各段階での設計・コード・動作確認、問題の記録と優先順位付けを行いました。

こうした進め方へ改めることで、意図しない実装や手戻りを抑え、問題が発生した際に原因を特定しやすくなりました。改善効果の削減率や作業時間は計測していません。

### Roles and Responsibilities

| 担当 | 主な役割 |
| --- | --- |
| Developer（本人） | ゲームデザイン、仕様決定、設計・コード確認、Unityでの動作検証、問題分析、改善方針の決定 |
| ChatGPT | アイデア整理、設計支援、仕様整理、実装指示の作成支援 |
| Codex | C#実装、Unityプロジェクト編集、バグ修正、テスト支援 |

ゲーム仕様の最終決定と実装内容の採用判断は、開発者本人が行います。生成AIを実装に活用しており、すべてのコードを本人が直接記述しているわけではありません。開発ルールは[AGENTS.md](AGENTS.md)に記載しています。

## Getting Started

### Requirements

- Unity Hub
- Unity Editor **6000.4.3f1**（プロジェクト記録バージョン）
- Git

### Run in Unity

1. リポジトリを取得します。

   ```sh
   git clone https://github.com/tamaki27tkhs-source/AD3_Battle_Prototype.git
   ```

2. Unity HubのProjects画面から **Add → Add project from disk** を選び、取得した`AD3_Battle_Prototype`フォルダを追加します。`Assets`だけではなく、`Assets`・`Packages`・`ProjectSettings`があるルートフォルダを選択してください。
3. Unity Editor 6000.4.3f1で開き、パッケージの取得・Asset Import・スクリプトのコンパイルが完了するまで待ちます。
4. Projectウィンドウから[Assets/Scenes/SampleScene.unity](Assets/Scenes/SampleScene.unity)を開きます。
5. Editor上部のPlayボタンでPlay Modeに入り、Gameビューを操作します。グリッド・ユニット・戦闘管理オブジェクトは[BattlePrototypeBootstrap](Assets/Scripts/Battle/BattlePrototypeBootstrap.cs)が実行時に生成するため、手動配置は不要です。
6. ラファエル、ミカエルの順に行動を計画し、Reviewで「実行開始」を選びます。例えばラファエルの「ADVANCE → こと座 → ベガ → テンポアップ」でミカエルを対象にし、ミカエルの「ADVANCE → はくちょう座 → デネブ → 変身」を選ぶと、支援と変身後ACTIONを試せます。

初期設定の敵行動は水砲です。Enemy ACTIONを試す場合は、Play Mode中のHierarchyで`Battle Prototype`を選び、`EnemyTurnController`の`Prototype Action`を`Action`へ変更してください。次のEnemy Turn開始時に選択が反映されます。

ACTIONは制限時間で自動終了します。再試行はPlay Modeを停止してから再度開始してください。Unity Hubへの追加方法は[Unity公式ドキュメント](https://docs.unity.com/en-us/hub/project-manage#add-an-existing-project-from-disk)も参照できます。

### Controls

| 操作 | 入力・条件 |
| --- | --- |
| コマンド・能力・対象の選択 | Gameビュー内のUIボタンをクリック |
| 選択項目の効果確認 | 項目へマウスを合わせる。またはPlanning中にTab／Shift+Tab／方向キーでフォーカスを移動 |
| 計画の確認・やり直し | Reviewの「実行開始」／「やり直す」ボタン |
| グリッド移動 | W：上、S：下、A：左、D：右。長押しで移動間隔ごとに継続移動。Player ACTION／Enemy ACTION／水砲中のみ |
| デネブ突進 | Enter（Return）。変身中のミカエルがグリッド上で操作可能かつストックがある場合。現在の向きへ最大3セル |
| ITEMの確認用処理を完了 | 実行中の「コマンド処理を終了」ボタン。アイテム効果は発生しない |
| KO後の交代 | 「次の出撃者を選択」で生存メンバーをクリック |

現在グリッド上の味方はHP欄の「▶」で確認できます。入力が反応しない場合はGameビューをクリックしてフォーカスを戻してください。Planning・Review中はWASD移動できません。

## Development Status

| 段階 | 主な内容 | 状態 |
| --- | --- | --- |
| Phase 1 | 5×5グリッド、配置、WASD移動 | 完了 |
| Phase 2 | Player／Enemyの基本ターン進行 | 完了 |
| Phase 3 | コマンド選択・状態管理・処理委譲 | 完了 |
| Phase 4 | ACTION追跡・接触、独立移動、デネブ変身・突進 | 完了 |
| Phase 5 | 2人パーティ、行動計画、ACTION交代、盤外支援、選択情報パネル | 完了 |
| Phase 6A | Enemy ACTION、追跡、行動通知、範囲表示 | 完了 |
| Phase 6B | Enemy ADVANCE「水砲」、赤色予告、連射、回避 | 完了 |
| Phase 7A / 7B | HP・KO・勝敗、ACTIONタイマー、Supercover、敵ターン中の突進・相互ダメージ | 完了 |
| Phase 8 | 基本ステータス、AttackScaling、Mobility、GUARD、突進のContact Damage化 | 完了 |
| Phase 8後の追加検証 | ミカエル／ラファエルの天使固有能力、Final Damageの計算順・整数化 | 完了 |

「完了」は各プロトタイプの実装と開発者によるUnity実プレイ確認の完了を表し、完成版仕様や数値バランスの確定を意味しません。詳細は[DevelopmentRoadmap.md](Docs/DevelopmentRoadmap.md)を参照してください。

### Future Development

現行Docsで今後の課題・構想として扱っているものには、次があります。いずれも未実装または未確定であり、次Phaseでの実装を約束するものではありません。

- 3人パーティへの拡張と、ガブリエルの眷属型ADVANCEの具体化。
- TACTICSによるAI行動方針、敵行動・攻撃パターンの多様化。
- ITEMの選択・使用効果、THINKによる戦況確認。
- 戦闘UI・範囲表示の視認性改善、正式グラフィック・演出・数値バランスの検討。

次Phaseの番号・内容・着手順は未確定です。

## Documentation

| Document | 内容 |
| --- | --- |
| [Docs/GameDesign.md](Docs/GameDesign.md) | ゲームデザイン・世界観・基本設定 |
| [Docs/BattleSystem.md](Docs/BattleSystem.md) | 戦闘システムの仕様 |
| [Docs/DevelopmentRoadmap.md](Docs/DevelopmentRoadmap.md) | 開発段階・検証結果・今後の課題 |
| [Docs/Changelog.md](Docs/Changelog.md) | 実装・仕様の変更履歴 |
| [AGENTS.md](AGENTS.md) | AIを活用した開発ルール |

## Project Status

AD³は継続開発中の個人制作ゲームです。現在は戦闘システムのプロトタイプ検証を行っており、本編・完成版のゲーム体験は未完成です。
