# アーキテクチャ

## 方針

Unity 6000.2.8f1を対象とする。機能単位でコードをまとめ、必要なゲームルールを通常のC#クラスに分離する。
全体をDomain / Application / Presentation / Infrastructureの4層には分割せず、DIフレームワークも必須にしない。

## 配置

| パス（Assets/_Project/以下） | 責務 |
| --- | --- |
| Runtime/Bootstrap | 起動・生成・接続・終了時の解除 |
| Runtime/Features/<機能名> | その機能のルール、入力、表示、設定型 |
| Runtime/Shared | 複数機能で実際に共有する型・イベント・インターフェース |
| Editor | UnityEditorを使う拡張 |
| Tests/EditMode | 通常のC#ルールなどのテスト |
| Tests/PlayMode | Unityのライフサイクル・コンポーネント連携のテスト |

Inventory / Combatなどの機能フォルダは必要になった時点で追加する。
新しいシーン・Prefab・画像などの配置は、そのタスクで決める。
Sharedを汎用置き場にせず、一機能でしか使わない型はその機能に残す。

## 依存方向

コードの参照は **Bootstrap → Features → Shared** とする。BootstrapからSharedへの参照も許可する。

- SharedはFeaturesとBootstrapを参照しない。
- FeaturesはBootstrapや他のFeaturesを直接参照しない。他機能の具象型・名前空間への依存も禁止する。
- 機能間通信の契約はSharedに置き、Bootstrapが実装を渡して接続する。
- 機能内ではMonoBehaviour側が通常のC#ルールを呼ぶ。ルール側はUnityEngine / UnityEditorを参照しない。
- EditorはRuntimeを参照できる。RuntimeからEditorやTestsは参照しない。

例：アイテム取得機能はSharedの取得通知インターフェースへ通知する。
Inventoryはその契約を受け取る入口を公開し、Bootstrapが通知元と入口を接続する。
両機能は互いの具象クラスを知らない。購読・解除の所有者もBootstrapで明示する。
グローバルなイベントバスやSingletonを前提にせず、C#イベント・引数・Inspector参照を用途に応じて選ぶ。

## 機能内の例

```text
Features/Inventory/
  Rules/Inventory.cs    # 純C#。所持数・追加可否のルールと実行中の状態
  InventoryController.cs # MonoBehaviour。Unityイベントとルールの接続
  InventoryView.cs      # MonoBehaviour。表示
  ItemDefinition.cs     # ScriptableObject。共有する設定データの型
```

これは配置例であり、全機能に同じクラスを作る義務はない。役割が明確な名前を使う。
ScriptableObjectの設定アセットをセーブデータや実行中の可変状態の代用にしない。
インターフェースは機能境界・差し替え・テスト上の必要がある箇所へ導入する。

## アセンブリ

asmdefは次の6つ。名前はasmdefの`name`と同じで、RulesとPureにはプロジェクトの接頭辞（`SupremeAgents.`）が付かない。

| 名前 | 参照 | 対象プラットフォーム・用途 |
| --- | --- | --- |
| SupremeAgents.Template.Runtime | Template.Rules、Template.Shared.Pure、Unity.InputSystem、UnityEngine.UI、Unity.TextMeshPro（すべてGUID指定） | 制限なし。Unity側の実行時コード |
| Template.Rules | Template.Shared.Pure（GUID指定）のみ | 制限なし。全Feature共通の純C#ルール |
| Template.Shared.Pure | なし | 制限なし。Unity非依存の共有契約・値型 |
| SupremeAgents.Template.Editor | SupremeAgents.Template.Runtime（名前指定） | Editorのみ |
| SupremeAgents.Template.Tests.EditMode | Runtime、UnityEngine.UI、Unity.TextMeshPro、UnityEngine.TestRunner、UnityEditor.TestRunner（名前指定）、Template.Rules・Template.Shared.Pure（GUID指定）、nunit.framework.dll | Editorのみ。テスト用 |
| SupremeAgents.Template.Tests.PlayMode | Runtime、Template.Shared.Pure、Unity.InputSystem、UnityEngine.TestRunner（いずれも名前指定）、nunit.framework.dll | 制限なし。テスト用 |

RuntimeはRules・Pure・InputSystem・UI・TextMeshProをGUIDで参照し、EditModeはRulesとPureをGUIDで参照する。これらのasmdefの.metaは再生成せずGUIDを変えない（変えると参照が外れる）。EditModeはUIとTMPの参照確認にも対応する。PlayModeは通常RuntimeのUnity接続を検証し、代替実装にShared/Pureの契約・値型を使ってよいが、Rulesは参照しない。機能ごとのRules asmdefは作らず、共通Rulesに所属させる。
テストasmdefはoverrideReferencesでnunit.framework.dllを参照し、autoReferencedを無効にして、defineConstraintsの`UNITY_INCLUDE_TESTS`により通常のPlayerビルドから除外する。
通常のRuntimeはUnityEngineを使えるが、RulesとShared/PureはnoEngineReferencesを有効にし、overrideReferencesでプラグインの自動参照も無効にする。純C#側から通常のRuntimeへ逆参照しない。Feature間の禁止参照と配置はソース検査も併用する。

### 機能を追加するときのRules設定

1. `Features/<機能名>/Rules/`を作り、そこに.asmrefを1つ置く。参照先は`Runtime/Rules/Template.Rules.asmdef`の.metaにあるGUID（`{"reference":"GUID:<そのGUID>"}`）。UnityのAssembly Definition Referenceでも指定できる。
2. Rulesの名前空間は従来どおりプロジェクトの共通接頭辞＋`.Features.<機能名>.Rules`。共通asmdefのフォルダであるRuntime/RulesにはC#ソースを置かない。
3. Rulesから共有したい純C#の契約・値型は`Shared/Pure/`へ置く（名前空間は接頭辞＋`.Shared.Pure`）。既存のShared直下やShared/Configuration等はUnity依存を許す通常Runtimeであり、Rulesから参照しない。
4. MonoBehaviour側がRulesを生成し、必要な数値等を渡す。純C#側へScriptableObject・Unity型・同FeatureのUnity接続クラスを渡さない。
5. 既存EditModeテストasmdefには共通RulesとPureへの参照も設定済みなので、機能追加ごとの更新は不要。別のテスト用asmdefを使う場合は必要な参照を明示する。.asmrefと新しいフォルダの.metaもコミットする。

機能追加ごとにRuntimeの参照先を増やす必要はない。共通RulesはPure以外のプロジェクトアセンブリを参照せず、Pureは他アセンブリを参照しない。noEngineReferencesだけでは手動参照経由の間接依存までは防げないため、RuleAssemblyTestsが参照の許可リスト・自動プラグイン参照無効・プリコンパイル参照なしを検査する。各Rulesファイルの実際の所属をUnityのCompilationPipelineで確認し、.asmrefの欠落や入れ替えも失敗させる。

## 名前空間とルールの識別

- `_Project`配下のC#ファイルは、フォルダに対応する完全な名前空間を1つ宣言する（入れ子のnamespace宣言は禁止）。
- `Runtime/Bootstrap/` → `SupremeAgents.Template.Bootstrap`、`Runtime/Shared/` → `SupremeAgents.Template.Shared`。
- `Runtime/Features/<機能名>/` → `SupremeAgents.Template.Features.<機能名>`。下位フォルダも名前空間へ追加する。
- 純C#ルールは `Features/<機能名>/Rules/` 配下に置き、名前空間も `.Features.<機能名>.Rules`（さらに下位ならその名前も追加）とする。Unityに接続するクラスはRulesの外に置く。
- `Editor/` → `SupremeAgents.Template.Editor`、`Tests/EditMode/` → `SupremeAgents.Template.Tests.EditMode`、`Tests/PlayMode/` → `SupremeAgents.Template.Tests.PlayMode`。下位フォルダも同様。
- Editor・テストasmdefのrootNamespaceはそれぞれ上記に合わせる。Runtimeは共通接頭辞 `SupremeAgents.Template` とし、生成時に配置先に合う名前空間を補う。rootNamespaceは既存コードを自動変更しない。

### 自動検査の方法と限界

- DependencyTestsは `_Project` 配下の全C#ファイルを読み、フォルダと名前空間の完全一致を確認する。RuntimeではShared→Features/Bootstrap、Feature→別Feature/Bootstrap、Rules→UnityEngine/UnityEditorを禁止する。
- コメント・通常文字列・逐語的文字列・文字リテラルを除き、using（static・別名・相対インポートを含む）、共通接頭辞から始まる完全修飾名、global::、明示した別名からの参照を走査する。共通接頭辞はRuntimeのasmdefから取得し、所有者名やリポジトリURLに依存しない。
- C#の意味解析ではないため、拡張メソッド・型推論・外部ファイルの別名・リフレクション経由など、修飾名がソースに現れない依存は保証しない。文字列補間内の式も検査対象外。プリプロセッサの無効分岐も検査する。
- Inventory等の機能名やFeatures／Bootstrapだけで始まる通常の式は、変数や型との区別がつかないので依存として推測しない。相対インポートや別名でない省略参照はソース検査の保証外。明示参照を優先しレビューも併用する。プロジェクトの共通接頭辞やUnityEngine自体と同名の変数を使う特殊な式までは意味解析しない。
- Rules→同FeatureのUnity接続・Unity依存Shared型は、別アセンブリかつ参照禁止なのでコンパイルで拒否される。参照設定を緩めても境界テストが拒否する。実行時のリフレクション等は隔離の保証対象外であり、これはセキュリティ用サンドボックスではない。
- 判定ロジックのテストはソース文字列を入力し、違反コードをRuntimeへ常設しない。

## テスト・検証

- ルールのテストはTests/EditMode/<機能名>/へ置く。NUnitで通常のC#クラスを直接生成し、公開動作を検証する。
- 部品を組み立て、参照の注入・明示的な呼び出し先を確認するだけなら、Tests/EditMode/<機能名>/でよい。GameObjectやMonoBehaviourを扱うだけで自動的にPlayMode必須とはしない。
- フレーム経過、Update、物理・当たり判定、コルーチン、Unityによるライフサイクル呼び出しが期待結果に必要なら、Tests/PlayMode/<機能名>/へ置く。明示呼び出しだけのEditMode成功で、再生中の動作まで確認済みにしない。
- 同じ接続でも、参照がつながるかと再生中に動くかは別のテストに分ける。入力機器・見た目・手触りはレビュアーの確認が必要な点も残す。
- VerificationSmokeTestsはUnityEngineを使わず、プロジェクトのEditModeテストアセンブリで実行されることを確認する。ゲームルールのテストは機能追加時に拡充する。
- PR前に対象プロジェクトのUnity Editorを閉じ、リポジトリルートで次を実行する（ローカル実行のみ）。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/verify.ps1
# Unityの場所を明示する場合（環境変数UNITY_EDITOR_PATHでも指定可能）
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/verify.ps1 -UnityPath 'C:\Program Files\Unity\Hub\Editor\6000.2.8f1\Editor\Unity.exe'
```

- Unityパスの優先順位は引数 → UNITY_EDITOR_PATH → Unity Hub標準配置の6000.2.8f1。
- スクリプトの場所を基準にプロジェクトを選ぶ。別コピーの検証には `-ProjectPath '<プロジェクトルート>'` を使う。
- コンパイル確認後にEditModeテストとPlayModeテストを順に実行し、両方の結果をまとめて判定する。最後にそれぞれの件数と成否を表示する。終了コードは **0=成功、1=テスト失敗・実行0件、2=コンパイルエラー・起動失敗・結果欠落などの実行エラー**。
- スキップだけの実行も成功扱いしない。既知のURP Shader警告やCurl error 42を単なる文字列一致で失敗判定しない。
- ログとNUnit XMLは `Artifacts/Verification/<実行日時-ID>/` に保存する（`editmode.log`・`editmode-results.xml`、`playmode.log`・`playmode-results.xml`）。生成物はGit管理しない。
- 各Unityプロセスの制限時間は既定15分。必要なら `-TimeoutMinutes 30` で変更する。
- PlayModeの `SceneSmokeTests` は、Build Settingsで有効なシーンを1つずつ読み込んで60フレーム再生し、Error・Exception・Assertのログがないことを確かめる。シーンが1つもなければIgnoreになる（シーン名には依存しない）。
- PRには終了コード・テスト件数・検証結果を記録し、実行できない場合は理由を明記する。

### PlayModeの実行例

既存のPlayMode asmdefに属する `Assets/_Project/Tests/PlayMode/FrameLifetimeTests.cs` は、Destroy直後はオブジェクトが残り、`yield return null`後には消えることを確認する。フレーム境界が必要なのでEditModeの参照確認とは区別する。実行中にオブジェクトを生成・破棄し、シーンやPrefabは保存しない。これは実行方法の例であり、個々の機能の動作を検証するものではない。

- EditorではWindow > General > Test RunnerのPlayModeタブでFrameLifetimeTestsを実行する。
- バッチ実行はEditorを閉じて次を実行する。ログとXMLはGit管理しない。
- Unityを別の場所にインストールしている場合は、同じPowerShellで先に `$env:UNITY_EDITOR_PATH = '<Unity.exeのフルパス>'` を設定する。
- 以下はUNITY_EDITOR_PATHを優先し、未設定ならverify.ps1と同じUnity Hub標準配置の6000.2.8f1を使う。

```powershell
$unity = $env:UNITY_EDITOR_PATH
if (!$unity) {
    $unity = Join-Path $env:ProgramFiles 'Unity/Hub/Editor/6000.2.8f1/Editor/Unity.exe'
}
$project = (Get-Location).Path
$output = Join-Path $project ('Artifacts/PlayMode/' + (Get-Date -Format 'yyyyMMdd-HHmmssfff'))
New-Item -ItemType Directory -Path $output -Force | Out-Null
$arguments = @('-batchmode', '-nographics', '-projectPath', ('"' + $project + '"'),
    '-runTests', '-testPlatform', 'PlayMode',
    '-testResults', ('"' + (Join-Path $output 'results.xml') + '"'),
    '-logFile', ('"' + (Join-Path $output 'unity.log') + '"'))
$process = Start-Process -FilePath $unity -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
$process.ExitCode
[xml]$results = Get-Content (Join-Path $output 'results.xml') -Raw
$results.'test-run' | Select-Object result, passed, failed
```

終了コード0に加えてXMLのPassed・1件以上の実行・失敗0件を確認する。結果欠落・0件・未実行は成功扱いしない。`-quit`は付けずTest Runnerに終了させる。verify.ps1がPlayModeも実行するので、通常は別実行は要らない。Test Runnerからの個別実行は、1つのテストを繰り返し確認したいときに使う。
