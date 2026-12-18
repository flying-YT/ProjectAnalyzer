# OneNote の変換サンプル

OneNote のノートブック（`.onepkg`）が、Project Analyzer でどのような Markdown になるかを確認するためのサンプルです。
架空の案件「備品貸出管理システム」の議事録と設計メモを想定しています。

*A sample showing how a OneNote notebook (`.onepkg`) is converted to Markdown by Project Analyzer.*

## ファイル

| パス | 内容 |
| --- | --- |
| [`案件フォルダ/備品貸出管理システム.onepkg`](案件フォルダ/備品貸出管理システム.onepkg) | 変換前のノートブック |
| [`output/00_ProjectTree.md`](output/00_ProjectTree.md) | 変換結果：フォルダ構成 |
| [`output/01_ProjectContext.md`](output/01_ProjectContext.md) | 変換結果：ノートブックの内容 |

## ノートブックの構成

```text
備品貸出管理システム（ノートブック）
├── 定例会（セクション）
│   ├── 第3回定例会 12/1（ページ）
│   │   └── 宿題事項（サブページ）
│   └── 第4回定例会 12/8（ページ）
└── 設計メモ（セクショングループ）
    └── 画面（セクション）
        └── 期限切れ一覧画面（ページ）
```

ページの中には、見出し（見出し1・見出し2）、入れ子の箇条書き、表があります。

## 変換結果の見どころ

- 各ページに `### セクション > ページ` の見出しが付きます。サブページは `### 定例会 > 第3回定例会 12/1 > 宿題事項`、セクショングループの中は `### 設計メモ > 画面 > 期限切れ一覧画面` になります。
- ページの中の見出しは、ページの見出しより下の `####`（見出し1）・`#####`（見出し2）で出力されます。
- 入れ子の箇条書きは字下げで、表は1行目を見出し行として出力されます。

要素ごとの扱い（画像、添付ファイル、削除済みのページ、パスワードで保護されたセクションなど）は、リポジトリの README の「[OneNoteの読み込みについて](../../README.md#onenoteの読み込みについて)」を参照してください。

## 自分で試すには

[Releases](https://github.com/flying-YT/ProjectAnalyzer/releases/latest) から zip をダウンロードして展開し、このサンプルの `案件フォルダ` を指定して実行します。

```cmd
ProjectAnalyzer.Cli.exe "C:\samples\onenote\案件フォルダ" "C:\samples\onenote\output" --enable-ocr --sanitize-html --no-codeblock
```

`output/` のファイルは、このオプションで実行した結果です。`--sanitize-html` を付けているため、折りたたみ用のタグは `＜details＞` のように全角で出力されています。

## 補足

- このノートブックは、説明用に [OfficeIMO.OneNote](https://github.com/EvotecIT/OfficeIMO) で生成したもので、OneNote 本体で作成したものではありません。
- OneNote がエクスポートした `.onepkg` と同じく、パッケージ内の日本語のファイル名に「名前は UTF-8」の属性を付けていません（Project Analyzer はこの形式も読み込めます）。
