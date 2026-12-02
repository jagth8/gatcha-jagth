# 報酬の像 (Statua Nagród) — Unity 用ガチャシステム

プレイヤーがトークンを使って報酬プールから抽選する「像」を作る、再利用可能な Unity 用ガチャシステムです。
ポケモンマスターズ EX のようなモンスター収集ゲーム向けですが、重み付き抽選・天井・バナー・交換ポイントが必要なゲームなら何にでも使えます。

> **状態:** 一人で作成しユニットテスト済みですが、まだ複数プロジェクトでの実戦検証は十分ではありません。
> Studio ウィンドウ、検証ツール、**プレイヤー用ウィンドウ**(像・素材・交換・インベントリ)は **ポーランド語・英語・日本語** に対応しています。
> Unity のメニュー項目名(*Tools → Statua Nagród → …*)だけはポーランド語のままです。不具合は Issue でお知らせください。
>
> [English README](README.md) · [Claude / AI と一緒に改造する](docs/AI_PROMPTS.md) · 遊べるデモ: [monster-game-demo](https://github.com/jagth8/monster-game-demo)

## 主な機能

- **報酬プール**: 整数の重み(確率 = 重み ÷ 合計)。1回の抽選で乱数を1つだけ消費するため、同じシードなら ×10 抽選は単発10回と同じ結果です。
- **天井**: N回レア報酬が出なければ確定。オプションで**ソフト天井**(確率が徐々に上昇)。
- **確率アップレベル**と**数量倍率**(×10 イベントなど)。
- **バナー**: ピックアップ報酬、50/50 保証、バナーごとの専用プール、抽選で貯まる**バナーポイント**と**交換所**。
- **シーズン**: シーズンごとに別のプール。
- **モンスター素材**: モンスターのドロップを像に入れると、入れた素材の組み合わせからプールが計算されます。
- **独自のグラフィック**: 報酬・素材・バナー・像・シーズン・プールに画像を設定可能(Studio の「Grafiki」タブ)。
- **複数の像と複数の通貨**: 像ごとにプール・バナー・価格・通貨を設定できます。
- **インベントリ(ポケット)**と**特別アイテム**(金の鍵など)、自分のサーバーから取得する**イベントキー**(https の JSON)。
- **シード付きシミュレーターと正確な確率計算機**(ゲーム本体と同じエンジン)、リンクマップ、プロジェクト検証。
- **セーブ/ロード**(チェックサム付き JSON とバックアップ)、抽選イベント、演出。
- ロジックは純粋な C#(`Runtime` に UnityEngine の UI/Input 依存なし)で、EditMode テストあり。

## 必要環境

- Unity 6000.x(Unity 6.3 LTS より新しい API は使用しません)
- **Input System** パッケージ(*Active Input Handling* を「Input System Package (New)」に)
- **Unity UI**(uGUI)。TextMesh Pro は不要です。

## インストール

1. このリポジトリの `Assets/StatuaNagrod/` フォルダと `Assets/StatuaNagrod.meta` を、自分のプロジェクトの `Assets` フォルダへコピーします(`Demo` サブフォルダは任意)。`.meta` ファイルは GUID を保持するので必ず一緒にコピーしてください。
2. コンパイル完了後、**Tools → Statua Nagród → Przenoszenie → Sprawdź zgodność projektu**(互換性チェック)を実行します。
3. 任意: **Window → General → Test Runner → EditMode → Run All**。

## クイックスタート

1. **Tools → Statua Nagród → Utwórz przykładowe dane**: サンプルの報酬・プール・像・バナーを作成します。
2. **Tools → Statua Nagród → Utwórz scenę demo**: 遊べるデモシーンを作成します(像に近づいて `E` キー)。
3. **Tools → Statua Nagród → Studio (nowe okno)**: エディタウィンドウ。*Start* タブからバナー追加、像の編集、グラフィック、プレビューができます。
4. **Tools → Statua Nagród → Utwórz scenę podglądu statuy**: ゲーム世界なしの最小プレビューシーン。

自分のシーンで使うには、`PlayerStateHolder` を置き、像に `StatueInteractable` を付けて `StatueDefinition` を割り当てます。

## プレイヤーウィンドウの言語

```csharp
using StatuaNagrod;

RuntimeTexts.Current = TextLanguage.Japanese;   // English / Polish も選べます
RuntimeTexts.Add("Moja waluta", "My currency", "私の通貨");   // 任意: 独自の名前
```

ウィンドウは次に開いたときに翻訳し直されます。翻訳表は `Runtime/Logic/RuntimeTextTable.cs` です(ポーランド語の文をキーにしています)。
アセットに入力した名前(報酬名・像の名前)は入力したまま表示されます。日本語表示には日本語グリフを含むフォントが必要です。Windows では Unity の既定フォントが OS のフォントにフォールバックしますが、四角(□)になる場合は CJK フォントを割り当ててください。

## ゲームへの組み込み

抽選は static イベントで通知されます。`OnPullStarted` で報酬を自分のインベントリにコピーします。

```csharp
using StatuaNagrod;
using StatuaNagrod.Gameplay;
using UnityEngine;

public class MyInventoryBridge : MonoBehaviour
{
    private void OnEnable()  { StatueEvents.OnPullStarted += OnPull; }
    private void OnDisable() { StatueEvents.OnPullStarted -= OnPull; }

    private void OnPull(PullStartedInfo info)
    {
        foreach (PullOutcome outcome in info.Outcomes)
            MyInventory.Add(outcome.RewardId, outcome.Amount);   // 自分のクラス
    }
}
```

詳細(セーブ、イベント、演出、バナー、グラフィック、移植チェックリスト)は [`Assets/StatuaNagrod/PRZENOSZENIE.md`](Assets/StatuaNagrod/PRZENOSZENIE.md)(ポーランド語)を参照してください。

## Claude などの AI と一緒に改造する

[`CLAUDE.md`](CLAUDE.md) にアーキテクチャとルール、[`docs/AI_PROMPTS.md`](docs/AI_PROMPTS.md) にすぐ使えるプロンプトがあります。
Unity プロジェクトのフォルダを Claude Code(または他の AI コーディングツール)で開き、プロンプトを貼って変更したい内容を伝えてください。

## ライセンス

[MIT](LICENSE) — 商用・非商用ゲームで自由に使えます。
