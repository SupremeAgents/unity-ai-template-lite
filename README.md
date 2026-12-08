# Unity AI開発テンプレート Lite

[English](#unity-ai-development-template-lite)

**AIに実装を任せても壊れにくい、Unity 6の土台**です。CodexやClaudeなどのAIエージェントが守る作業ルール（AGENTS.md）とコーディング方針、asmdefによる依存の境界、ワンコマンドの検証（`verify.ps1`）を最初から備えています。タスクの自動実行やマージの仕組みは含みません。このREADMEだけで、プロジェクトを開いて最初の依頼を出すところまで進められます。

## できること

Unityのゲーム開発をAIと進めるための最小限の土台です。全AI共通の作業ルール、[コーディング方針](Docs/CodingGuidelines.md)、機能単位のフォルダ構成、依存関係を調べるEditModeテスト、ローカル検証スクリプト、AIレビューのチェックリストとPRテンプレートを収録しています。

タスク管理ツール（例：Linear）でタスクを確認し、ブランチで実装・自己チェック・PR作成を行い、レビュアーがレビューとマージを判断する流れを支援します。完成したゲームやゲーム要件を自動で確定する仕組みは含みません。要件・実装計画は制作者（レビュアーが兼ねてもよい）が承認し、Liteでは任意のMarkdown文書とタスク本文にまとめます。

## 動作環境

- Unity **6000.2.8f1**（Unity Hubからインストール）。
- Windows、Windows PowerShell **5.1以降**、Git。macOS / Linuxには対応していません（検証スクリプトがWindows PowerShellを前提にしているため）。
- Windowsのパスの長さ制限を避けるため、`C:\dev\MyGame`のような短いパスに置いてください。深い場所に置くと、Unityのパッケージ取得やLibrary生成で失敗することがあります。
- タスク管理ツール（例：Linear）と、利用するAI開発ツール。接続やアカウントの設定は各自で行います。
- 初回のパッケージ取得にはネットワーク接続が必要です。Unityを使う本番の検証（コンパイル、EditModeとPlayModeのテスト）はローカルの`verify.ps1`で行います。これに加えて、Unityを使わない軽いCI（gitleaksによる秘密情報の検出、.metaの漏れチェック、リンク切れチェック）が`.github/workflows/`に入っており、GitHub ActionsでPRとmainへのpushごとに動きます。検証にAIツール自体の起動は不要です。

## はじめ方

1. Lite版をクローンまたは展開し、Unity Hubでそのフォルダをプロジェクトとして追加します。Unity 6000.2.8f1で開いて初回インポートを待ちます。Libraryは各コピーで生成するため、初回起動・検証には時間がかかります。
2. AIにまず[AGENTS.md](AGENTS.md)と[Docs/Architecture.md](Docs/Architecture.md)を読ませます。Claude向けの[CLAUDE.md](CLAUDE.md)も同じ共通ルールへの入口です。タスク管理ツールのタスク本文・受け入れ条件・変更範囲を確認してから作業させてください。
3. 要件と実装計画をMarkdownで記録し、制作者が承認します。計画をFeatureまたは明確な変更ごとのタスクに分け、受け入れ条件・許可範囲・依存タスク・検証方法をタスク管理ツールに記載します。専用のテンプレートは必要ありません。
4. `feature/<KEY>-<番号>-<説明>`のブランチで実装し、Unity Editorを閉じます。PowerShellでリポジトリのルートに移動して検証します。

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\verify.ps1
   # 標準配置以外のUnityを使う場合
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\verify.ps1 -UnityPath '<Unity.exeのフルパス>'
   ```

   引数を省略すると、環境変数`UNITY_EDITOR_PATH`、Unity Hubの標準配置の順でUnityを探します。コンパイル、EditModeテスト、PlayModeテストを実行し、終了コードは0=成功、1=テスト失敗・実行0件、2=コンパイル・起動などの実行エラーです。ログ・XMLは`Artifacts/Verification/`へ出力し、Git管理しません。成功時も実行件数と失敗0件を確認してください。
5. PRには検証結果とレビュアーが確認する点を記載します。[レビューのチェックリスト](Docs/ReviewChecklist.md)を使い、[PRテンプレート](.github/pull_request_template.md)の形でレビューを依頼します。シーン・見た目・操作感はレビュアーが確認し、マージもレビュアーが判断します。

PlayModeでは、Build Settingsで有効なシーンを再生してエラーがないことも確かめます。フレーム経過やUnityのライフサイクルが必要な変更には、PlayModeテストを追加してください。FrameLifetimeTestsはその最小例です。

## 最初にやること

上の「はじめ方」の手順1・2・4を済ませたうえで、最初の依頼までを次の順で進めます。

1. 短いパスに置いてUnityで開き（手順1）、ConsoleにエラーがないことをUnityで確認します。
2. Unity Editorを閉じ、手順4のコマンドで`verify.ps1`を実行して、終了コード0、EditModeとPlayModeがそれぞれ1件以上成功、失敗0件であることを確認します。
3. AIにAGENTS.mdを読ませ（手順2）、最初の依頼を出します。依頼文の例：

   > AGENTS.mdとDocs/Architecture.mdを読んでください。`feature/<KEY>-1-<説明>`のブランチで「<作りたい機能>」を実装し、`verify.ps1`の結果を添えてPRを作ってください。マージはしないでください。

## フォルダ構成の要点

| パス | 役割 |
| --- | --- |
| `Assets/_Project/Runtime/Bootstrap/` | 起動と各機能の接続 |
| `Assets/_Project/Runtime/Features/<機能名>/` | 機能ごとのコード。純C#ルールはRules/内に置き、.asmrefで共通Rulesアセンブリへ所属 |
| `Assets/_Project/Runtime/Shared/Pure/` | Unityに依存しない共有契約・データ |
| `Assets/_Project/Runtime/Shared/`のPure以外 | Unity依存を許す共有設定など |
| `Assets/_Project/Runtime/Rules/` | 共通Rulesのasmdef。機能のC#コード自体は置かない |
| `Assets/_Project/Editor/` | Editor拡張 |
| `Assets/_Project/Tests/EditMode/`、`Tests/PlayMode/` | 純C#・参照接続の検証と、再生中の動作の検証 |
| `Assets/Settings/`、`Assets/Scenes/`、入力アセット | URP設定・土台のシーン・入力。完成ゲームのサンプルではない |
| `Docs/`、`Tools/verify.ps1` | 設計・コーディング方針・レビュー基準とローカル検証 |

依存は **Bootstrap → Features → Shared** の一方向です。Feature同士は直接参照せず、Sharedの契約をBootstrapで接続します。RulesはUnityEngine／UnityEditorを参照せず、共有型はShared/Pureから受け取ります。詳細はArchitecture.mdを参照してください。

## ライセンス

Lite版のテンプレートは[MIT License](LICENSE)です。利用・改変・再配布時はライセンス本文と著作権表示を保持してください。Unity本体や取得するパッケージにはそれぞれの利用条件が適用されます。Pro版のファイルはこのLite配布物に含まれません。

## Pro版

Pro版は準備中です。Liteの文書にある「Lite版には含まれない」項目がなくても、Liteのコンパイル・テスト・基本の開発フローは利用できます。

---

# Unity AI Development Template Lite

## What you can do

**A Unity 6 foundation that holds up when you let AI write the code.** It does not include automatic task execution or merging. It includes shared rules for AI agents, [coding guidelines](Docs/CodingGuidelines.md#coding-guidelines), a feature-based folder structure, EditMode dependency checks, a local verification script, an AI review checklist, and a pull request template.

It supports a workflow in which AI reads a task from your task management tool (for example, Linear), implements it on a branch, checks its work, and opens a PR for a reviewer, who decides whether to merge it. It does not include a finished game or a system that decides game requirements automatically. The creator, who may also be the reviewer, approves the requirements and implementation plan; in Lite, record them in your own Markdown documents and task descriptions.

## Requirements

- Unity **6000.2.8f1**, installed through Unity Hub.
- Windows, Windows PowerShell **5.1 or later**, and Git. macOS and Linux are not supported, because the verification script assumes Windows PowerShell.
- To avoid the Windows path length limit, keep the project in a short path such as `C:\dev\MyGame`. In a deeply nested folder, Unity package downloads or Library generation can fail.
- A task management tool (for example, Linear) and your chosen AI development tool. Configure their accounts and connections yourself.
- A network connection for the initial package download. The authoritative verification that uses Unity (compilation, EditMode tests, and PlayMode tests) is the local `verify.ps1`. A lightweight CI that does not use Unity (gitleaks secret scanning, a missing-.meta check, and a broken-link check) is included in `.github/workflows/` and runs on GitHub Actions for every PR and push to main. Running verification does not require starting an AI tool.

## Getting started

1. Clone or extract Lite and add the folder as a project in Unity Hub. Open it with Unity 6000.2.8f1 and wait for the initial import. Each copy generates its own Library, so the first launch and verification can take longer.
2. Ask your AI to read [AGENTS.md](AGENTS.md) and [Docs/Architecture.md](Docs/Architecture.md) first. [CLAUDE.md](CLAUDE.md) is also an entry point to the same shared rules for Claude. Have the AI check the task description, acceptance criteria, and allowed scope before starting.
3. Record the requirements and implementation plan in Markdown and obtain creator approval. Split the plan into one Feature or clearly defined change per task, then record acceptance criteria, allowed paths, dependencies, and verification steps in your task management tool. No special templates are required.
4. Implement on a `feature/<KEY>-<number>-<description>` branch, then close the Unity Editor. In PowerShell, move to the repository root and run verification.

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\verify.ps1
   # Use a Unity installation outside the standard location
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\verify.ps1 -UnityPath '<full path to Unity.exe>'
   ```

   Without the argument, the script checks `UNITY_EDITOR_PATH`, then the standard Unity Hub installation location. It compiles the project and runs EditMode and PlayMode tests. Exit codes are 0 for success, 1 for failed tests or zero executed tests, and 2 for execution errors such as compilation or startup failure. Logs and XML are written to `Artifacts/Verification/` and excluded from Git. Check the executed test count and zero failures even on success.
5. Include verification results and required reviewer checks in the PR. Use the [review checklist](Docs/ReviewChecklist.md) and [PR template](.github/pull_request_template.md) to request review. Reviewers check scenes, visuals, and game feel, and decide whether to merge.

The PlayMode run also plays the scenes enabled in Build Settings and checks that they log no errors. For changes requiring frame progression or Unity lifecycle behavior, add PlayMode tests. FrameLifetimeTests provides a minimal example.

## First steps

After steps 1, 2, and 4 of "Getting started" above, go through your first request in this order.

1. Place the project in a short path and open it in Unity (step 1), then check that the Console shows no errors.
2. Close the Unity Editor and run `verify.ps1` with the command in step 4. Confirm exit code 0, at least one passing test in both EditMode and PlayMode, and zero failures.
3. Have your AI read AGENTS.md (step 2) and send your first request. Example:

   > Read AGENTS.md and Docs/Architecture.md. Implement "<the feature you want>" on a `feature/<KEY>-1-<description>` branch and open a PR with the `verify.ps1` result. Do not merge it.

## Folder structure

| Path | Purpose |
| --- | --- |
| `Assets/_Project/Runtime/Bootstrap/` | Startup and feature composition |
| `Assets/_Project/Runtime/Features/<feature>/` | Feature code. Put pure C# rules under Rules/ and assign them to the common Rules assembly with an .asmref |
| `Assets/_Project/Runtime/Shared/Pure/` | Shared contracts and data without Unity dependencies |
| `Assets/_Project/Runtime/Shared/` outside Pure | Shared configuration and other types that may depend on Unity |
| `Assets/_Project/Runtime/Rules/` | The common Rules asmdef; no feature C# sources belong here |
| `Assets/_Project/Editor/` | Editor extensions |
| `Assets/_Project/Tests/EditMode/` and `Tests/PlayMode/` | Pure C# and reference wiring checks, and behavior during play |
| `Assets/Settings/`, `Assets/Scenes/`, input asset | URP settings, a foundation scene, and input; not a finished sample game |
| `Docs/`, `Tools/verify.ps1` | Architecture, coding guidelines, review standards, and local verification |

Dependencies flow one way: **Bootstrap → Features → Shared**. Features do not reference each other directly; Bootstrap connects them through Shared contracts. Rules do not reference UnityEngine or UnityEditor and receive shared types from Shared/Pure. See Architecture.md for details.

## License

The Lite template is distributed under the [MIT License](LICENSE). Retain the license text and copyright notice when using, modifying, or redistributing it. Unity itself and downloaded packages are subject to their respective terms. Pro-only files are not included in this Lite distribution.

## Pro edition

A Pro edition is in preparation. Lite compiles, tests, and supports the basic development workflow without the items its documents mark as not included.
