# AIエージェント向け作業指示

- Codex・Claude・Grokなど、すべてのAIエージェントに共通する作業ルール。150行以内を維持する。
- 対象はUnity 6000.2.8f1。設計の詳細は [Docs/Architecture.md](Docs/Architecture.md) を先に読む。

## 作業の流れ

1. タスク管理ツール（例：Linear）の本文・受け入れ条件・コメントを確認する。不明仕様は推測せず質問する。
2. 作業ツリーを確認し、既存の変更を保護する。最新mainから `feature/<KEY>-<番号>-<英語の短い説明>` を作成する。
   KEYはタスク管理ツールのチームキー。例：`feature/<KEY>-12-...`。
3. タスク範囲内で実装し、アセットはテキスト形式で保存する。Assets配下の追加・移動には対応する `.meta` を含める。
4. 差分・受け入れ条件・依存ルールを自己チェックし、下記の検証を行う。
5. コミット・push後、main宛てPRを作成する。
6. レビュアーによるレビューを受ける。最終判断とマージはレビュアー（リポジトリの管理者）が行う。


## 要件から計画への進め方

- 要件聞き取りと実装計画書（いずれもLite版には含まれない）を使う。Lite版はテンプレートを前提とせず、要件と実装計画を任意のMarkdown文書にまとめる。
- 曖昧な点は推測せず、まとめて質問して回答を反映する。未決定事項の保留範囲も確認してから計画書を確定する。
- 計画書は制作者（レビュアーが兼ねてもよい）が対象版・範囲を承認した後にタスク分割へ進める。
- 承認済み計画書はTaskBreakdown.mdに沿って分割し、TaskTemplate.mdの形でタスクを書く（いずれもLite版には含まれない）。Lite版は1つのFeatureまたは明確な変更ごとに分け、受け入れ条件・変更範囲・依存タスク・検証方法をタスク管理ツールの本文に書く。

## 配置・依存ルール

- C#を書くときは [Docs/CodingGuidelines.md](Docs/CodingGuidelines.md) のコーディング方針を守る。
- `Assets/_Project/Runtime/` の `Bootstrap/` は起動・接続、`Features/<機能名>/` は機能、`Shared/` は実際に共有する型・イベント・インターフェースを置く。
- `Assets/_Project/Editor/` はEditor拡張、`Tests/EditMode/` はルール、`Tests/PlayMode/` はUnity上の動作を検証する。
- 接続の参照確認だけならEditMode、フレーム・Update・物理・コルーチンが必要ならPlayMode。線引きと別実行の方法は[Architecture.md](Docs/Architecture.md)を参照する。
- 依存は **Bootstrap → Features → Shared** の一方向。BootstrapからSharedへの参照も許可する。
- Feature同士の直接参照は禁止。Shared上の契約を使い、Bootstrapで接続する。
- 機能内はMonoBehaviour → 純C#のルールの向き。ルールではUnityEngine / UnityEditorを使わない。
- 機能を足したら `Assets/_Project/Runtime/Features/<機能名>/README.md` を付ける（役割・使い方・依存を短く書く）。
- ScriptableObjectは共有設定を担当する。詳細・配置例・asmdefの制約はArchitecture.mdを参照する。

## 検証・コミット・PR

- PR前にプロジェクトのUnity Editorを閉じ、`powershell -NoProfile -ExecutionPolicy Bypass -File Tools/verify.ps1` でコンパイルとEditMode・PlayModeテストを確認する。PlayModeはBuild Settingsの有効なシーンを60フレーム再生し、Error・Exception・Assertがないことも確かめる。
- テスト未追加・0件を成功扱いしない。実行できない検証は理由とともにPRへ記載する。
- Unityの指定は `-UnityPath '<Unity.exeのパス>'` または環境変数 `UNITY_EDITOR_PATH`。終了コードは0=成功、1=テスト失敗・0件、2=実行エラー。ログ・XMLは `Artifacts/Verification/` に出力する。
- 差分に範囲外の変更・生成物・機密情報が含まれていないか確認する。作業中に作った一時的な生成スクリプトや使い捨てのファイルは、コミットに残さない。
- コミットは目的ごとにまとめ、メッセージに変更内容とタスク番号を含める。例：`docs: clarify shared agent rules (<KEY>-<番号>)`。
- PRタイトルは `<KEY>-<番号>: 変更内容`。本文には変更概要、`Fixes <KEY>-<番号>`、検証結果・未実施事項を記載する。
- レビュー時は[ReviewChecklist.md](Docs/ReviewChecklist.md)を読み、確認した証拠と判定を記録する。PR本文は[PRテンプレート](.github/pull_request_template.md)の形式を使う。

## ランナー経由の作業

- ランナー（タスク管理ツールから作業を自動でエージェントに渡す仕組み）から渡された作業では、git操作・PR作成・`verify.ps1` の実行をしない。これらはランナーが行う。
- 制作者から手で依頼された作業は、これまでどおり自分でブランチ作成・verify・PR作成を行う。

## 禁止事項

- mainへの直接push、AIによるマージ。
- force pushと履歴の書き換え（`git push --force`、`git reset --hard`での共有履歴の巻き戻し、rebase済み履歴の再push、`git filter-repo`など）。
- 資格情報（トークン・SSH鍵・環境変数・認証ファイルなど）の読み取り・表示・外部への送信。
- プロジェクトのフォルダの外にあるファイルの削除・変更。
- ログ・PR本文・コメントへの個人情報（ユーザー名、メールアドレス、ローカルの絶対パスなど）の出力。必要な場合は伏せる。
- 無関係なファイルや、指定外の `.unity` / `.prefab` の変更。
- ProjectSettings・Packagesの不要な変更、依頼のない依存パッケージの追加。
- `Library/`・`Temp/`・`Logs/`などの生成物、認証情報のコミット。
- ユーザーや他エージェントの変更の無断破棄・上書き。
