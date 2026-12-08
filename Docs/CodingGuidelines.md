# コーディング方針

[English](#coding-guidelines)

C#を書くときに守る方針。配置・依存の規約は[Architecture.md](Architecture.md)にあり、この文書は書き方をそろえる。レビューでは[ReviewChecklist.md](ReviewChecklist.md)のRC-07で確認する。

この方針は出発点。プロジェクトの事情に合わせて変えてよい。変えたらRC-07も合わせる。

## 1. ハードコーディングをしない

- シーン名・アセットのパス・調整したい数値を、コードに直接書かない。ScriptableObject、Build Settings、Inspectorの参照から受け取る。
- 例外は、意味の決まった既定値（enumの初期値など）とテストの入力データ。

## 2. Find系で参照を取らない

- `GameObject.Find`、`FindObjectOfType`、`FindObjectsByType`、`FindFirstObjectByType`、`FindAnyObjectByType`、`transform.Find`などの検索を使わない。
- Inspectorの参照か、生成した側からの明示的な受け渡し（`Configure(...)`のような初期化メソッド）を使う。
- 例外はテストコード（`Tests/`内）だけ。

## 3. 参照は一方向にする

- asmdefもクラスも循環させない。層の向きはArchitecture.mdに従う。

## 4. 1クラス1役割

- データ（ScriptableObject）、判断（純C#）、Unityとの接続（MonoBehaviour）、差し替え口（interface）を分ける。
- 判断ロジックはUnityに依存させず、テストから直接呼べるようにする。
- 凝った仕組みより、読んですぐ分かる処理を選ぶ。

## 5. 呼び出し関係をコードで追えるようにする

- ButtonのOnClickなどをInspectorで登録しない。購読と解除はコードに書く。
- 自分のスクリプトにInspectorから登録する`UnityEvent`を置かない。通知にはC#の`event`や`Action`を使う。
- Inspectorには「どの部品を使うか」の参照だけを置く。

## 6. 処理は必要なときだけ動かす

- 毎フレームの`Update`での検索・メモリ確保・文字列生成を避ける。

## セルフチェック（PR前）

- [ ] パス・シーン名・調整値をコードに直接書いていない。
- [ ] テスト以外にFind系の呼び出しがない。
- [ ] 参照が一方向で、循環がない。
- [ ] 各スクリプトの役割を1行で説明できる。
- [ ] Inspectorでのイベント登録や自作の`UnityEvent`がない。

---

# Coding Guidelines

Rules for writing C#. Placement and dependency rules are in [Architecture.md](Architecture.md); this document keeps the coding style consistent. Reviews check it under RC-07 in [ReviewChecklist.md](ReviewChecklist.md).

These guidelines are a starting point. Adapt them to your project, and update RC-07 to match.

## 1. No hardcoding

- Do not write scene names, asset paths, or values you may want to tune directly in code. Get them from ScriptableObjects, Build Settings, or Inspector references.
- Exceptions: defaults with a fixed meaning (such as an enum's initial value) and test input data.

## 2. No Find-style lookups

- Do not use lookups such as `GameObject.Find`, `FindObjectOfType`, `FindObjectsByType`, `FindFirstObjectByType`, `FindAnyObjectByType`, or `transform.Find`.
- Use Inspector references or explicit hand-off from the creating side (an initialization method such as `Configure(...)`).
- The only exception is test code (inside `Tests/`).

## 3. References go one way

- Do not create cycles between asmdefs or between classes. Follow the layer direction in Architecture.md.

## 4. One role per class

- Separate data (ScriptableObject), decisions (pure C#), Unity wiring (MonoBehaviour), and replaceable seams (interfaces).
- Keep decision logic free of Unity so tests can call it directly.
- Prefer code that is obvious at a glance over clever mechanisms.

## 5. Keep call relationships traceable in code

- Do not register events such as a Button's OnClick in the Inspector. Subscribe and unsubscribe in code.
- Do not put Inspector-registered `UnityEvent` fields in your own scripts. Use C# `event` or `Action` for notifications.
- Put only "which component to use" references in the Inspector.

## 6. Run work only when needed

- Avoid lookups, allocations, and string building in per-frame `Update`.

## Self-check (before a PR)

- [ ] No paths, scene names, or tuning values written directly in code.
- [ ] No Find-style calls outside tests.
- [ ] References go one way, with no cycles.
- [ ] You can describe each script's role in one line.
- [ ] No Inspector event registration and no custom `UnityEvent`.
