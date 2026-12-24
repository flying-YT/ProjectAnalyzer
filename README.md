# **Project Analyzer**

[![NuGet Version](https://img.shields.io/nuget/v/ProjectAnalyzer.Core.svg)](https://www.nuget.org/packages/ProjectAnalyzer.Core)
[![NuGet Downloads](https://img.shields.io/nuget/dt/ProjectAnalyzer.Core.svg)](https://www.nuget.org/packages/ProjectAnalyzer.Core)

**日本語** | [English](https://github.com/flying-YT/ProjectAnalyzer/blob/master/README_EN.md)

📥 **[最新版をダウンロード (Releases)](https://github.com/flying-YT/ProjectAnalyzer/releases/latest)** ｜ 📦 **[NuGet パッケージ](https://www.nuget.org/packages/ProjectAnalyzer.Core)**

### **設計書フォルダを、まるごと社内AIへ。**

Excel・Word・PowerPointの設計書、議事録、ソースコードが混在したフォルダを、**NotebookLMなどのAIにそのまま渡せるMarkdown**に変換するツールです。
資料に貼り付けられた画面キャプチャの文字も、OCRでテキストとして取り込みます。

![設計書フォルダを変換してNotebookLMに読ませ、設計書とソースコードの食い違いを質問した例](https://raw.githubusercontent.com/flying-YT/ProjectAnalyzer/master/docs/images/before-after.png)

*左：変換したデモ用設計書フォルダの構成（Excel・Word・PowerPoint・ソース）／右：NotebookLMが設計書・議事録・ソースコードをまたいで食い違いを指摘している画面*

## **こんな方に向いています**

* 会社で使ってよいAIが **NotebookLM**（あるいはCopilotなど特定のサービス）に限られている
* 新しいツールのインストールに申請や承認が必要で、気軽に入れられない
* 引き継いだ案件に、Excel設計書・Word仕様書・議事録・ソースが大量にあり、全体を把握したい
* AIに渡す前に、**何が渡るのかを自分の目で確認**したい

一方で、Claude Code や Cursor などのAIツールを自由に使え、AIが直接ファイルを読める環境であれば、このツールは不要かもしれません。

## **3ステップで試す**

1. [Releases ページ](https://github.com/flying-YT/ProjectAnalyzer/releases/latest) から zip をダウンロードして展開します（.NETランタイム同梱のため、インストールは不要です）。
2. 変換したいフォルダを指定して実行します。

   ```cmd
   ProjectAnalyzer.Cli.exe "C:\資料\備品貸出管理システム" "C:\資料\output" --enable-ocr --sanitize-html --no-codeblock
   ```

3. 出力された `00_ProjectTree.md` と `01_ProjectContext.md` を NotebookLM のソースに追加し、質問します。

> [!TIP]
> 上記の3つのオプション（`--enable-ocr --sanitize-html --no-codeblock`）が **NotebookLM向けの推奨設定**です。`--no-codeblock` を付けると、ファイルの内容が1回だけ出力されるため、出力サイズを約半分に抑えられます。

<!-- TODO: デモGIF（docs/images/demo.gif）：コマンド実行 → 出力ファイル → NotebookLMで質問 -->

## **なぜ「変換してから」渡すのか**

ファイルを1つ2つ読ませるだけなら、多くのAIサービスはWordなどのファイルを直接アップロードできます。ただし、たとえば **NotebookLM は Word・PowerPoint・PDF は直接追加できますが、Excel（.xlsx）には対応していません**（2026年11月時点。Googleスプレッドシートへの変換などが必要）。Project Analyzer が役に立つのは、**Excelを含む資料が多いとき**と、**中身を確認してから渡したいとき**です。

| 観点 | ファイルを直接アップロード | Project Analyzer で変換 |
| --- | --- | --- |
| ファイル数 | サービスごとのアップロード数・ソース数の上限に当たりやすい | 数百ファイルでも、数個のMarkdownにまとめられる |
| フォルダ構成 | 失われやすい（どの階層の資料か伝わらない） | ツリーと相対パス付きで保持 |
| 資料に貼られた画像の文字 | サービスによっては読まれない | OCRでテキスト化して取り込める |
| 渡す前の確認 | AI側でどう解釈されたか見えない | 出力されたMarkdownを確認し、必要なら修正してから渡せる |
| 繰り返し利用 | 資料が更新されるたびに手作業でアップロード | 同じコマンドで再生成でき、チームで共有もできる |
| 実行環境 | — | 単体の実行ファイルで動作し、変換処理はローカルで完結 |

## **概要**

**Project Analyzer** は、指定されたプロジェクトフォルダ**またはGitHubリポジトリ**の構造と内容を分析し、AI (LLM) のコンテキストとして利用しやすいように、Markdownファイルとして出力する.NET製のコマンドラインツールおよびクラスライブラリです。

ソースコードだけでなく**Word・Excel・PowerPoint・OneNoteの読み込みに対応**しており、仕様書や設計データも含めたプロジェクト全体のコンテキストをAIに提供できます。CLIとして単体で使えるほか、NuGetパッケージ（ProjectAnalyzer.Core）として自作のアプリケーションに組み込むこともできます。

## **活用例**

このライブラリを使ったWebアプリケーションのソースコードを公開しています。実際の組み込み例として参考にできます。

**[ProjectAnalyzer Web Service](https://github.com/flying-YT/ProjectAnalyzerWebService)**

## **主な機能**

* **🐙 GitHubリポジトリの直接分析** GitHubのリポジトリURLを指定するだけで、自動的に一時フォルダへクローンして分析を実行できます。手動で `git clone` する手間を省き、リモートのリポジトリを素早くコンテキスト化できます。
* **📁 フォルダツリーの生成** プロジェクトのフォルダとファイルの階層構造をツリー形式で 00\_ProjectTree.md に出力します。  
* **📄 統合されたコンテキストの生成** プロジェクト内の全ソースファイルの内容を、シンタックスハイライトと折りたたみ機能付きで Markdownファイル (01\_ProjectContext.md) に集約して出力します。大規模なプロジェクトの場合は自動的に複数ファイルに分割出力されます。  
* **⚙️ 柔軟な除外設定** .projectanalyzerignore ファイルを使用して、分析から除外したいファイルやフォルダを簡単に指定できます。また、bin obj .git などの一般的なフォルダや、OneNoteのごみ箱（OneNote\_RecycleBin）はデフォルトで除外されます。  
* **💻 柔軟な利用形態 (CLI / DLL)** CLIツール（EXEファイル）としてスタンドアロンで実行できるほか、コアロジック（ProjectAnalyzer.Core）をDLLやNuGetパッケージとして自作のプロジェクトに組み込んで利用することも可能です。  
* **🧠 メモリ上での結果取得 (DLL利用時)** ファイルへの書き出しを行わず、分析結果のテキストデータをプログラム内で直接受け取ることができます。Markdownのコードブロック記号（\`\`\`）を省略するオプションも備えており、他のシステムとの連携が容易です。
* **🛡️ NotebookLM向けのHTML無害化機能**  --sanitize-html オプションを指定することで、出力結果に含まれるHTMLタグ（&lt;details>, &lt;div>など）を ＜details＞ のような無害な形式（全角）に変換し、AIが誤ってコードを解釈してしまうのを防ぎます。
* **⚡ ファイル単位の並列処理** 各ファイルのコンテンツ生成をファイル単位で並列実行し、マルチコアCPUを活用して分析を高速化します。特にOCR（--enable-ocr）のような重い処理を含む大量のファイルで効果が大きくなります。並列度は論理プロセッサ数に自動制限され、出力の順序・内容は逐次実行時と完全に一致します。
* **📎 非対応形式ファイルの自動スキップとコピー** PDFや画像などテキストとして読み込めないファイルは、文字化けした内容が出力へ混ざらないよう内容の抽出対象から自動的に除外し、原本を出力先の 02\_SkippedFiles/ フォルダへ元の階層構造のままコピーします。PDFなどはコピーされたファイルをそのままAIツールへアップロードできます。
* **🔗 シンボリックリンクを辿らない** シンボリックリンク（Windowsのジャンクションを含む）は内容の読み込み対象から除外します。リンク先が解析対象フォルダの外にあっても内容が出力へ混入せず、ループするリンクがあっても走査が終わらなくなることはありません。リンク自体はフォルダツリーに `[symbolic link, not followed]` の注記付きで表示されます。
* **📊 Wordの表の構造保持** Wordの表はMarkdownのテーブルとして抽出します。テキストボックスや図形の中に置かれた表も対象です。Markdownでは表現できない入れ子の表（表の中の表）は、参照を残したうえで外側の表の直後に独立したテーブルとして出力し、行と列の対応が失われないようにします。
* **📓 OneNoteのノートブックの読み込み** OneNoteのセクションファイル（.one）とノートブックのエクスポート（.onepkg）を読み込み、ページごとに `### セクション > ページ` の見出しを付けて出力します。表・箇条書き・ページ内の見出しを保ち、画像はOneNote自身が付けたOCRテキストを取り込みます。OneNote本体のインストールは不要で、Windows / Linux / macOS で動作します。
* **✂️ 容量によるセクション単位の分割** NotebookLMなどのアップロード上限に対応するため、出力Markdownを --max-size で指定したしきい値に収まるよう分割します。分割はExcelのシート、PowerPointのスライド、Wordの見出し、OneNoteのページといったセクションの境界でのみ行われ、セクションの途中で内容が途切れることはありません。分割された各ファイルにはファイル名と相対パスが共通ヘッダとして再掲されます。

## **必要なもの**

* **.NET ランタイム または SDK** (**バージョン 8.0 以降**。v1.4.0 から .NET 6 / 7 はサポート対象外です / 開発やソースコードからの実行にはSDKが必要です)

### 📷 OCR機能（--enable-ocr）について

![Excelに貼られた画面イメージの文字が、OCRでテキストとして取り込まれている例](https://raw.githubusercontent.com/flying-YT/ProjectAnalyzer/master/docs/images/ocr-comparison.png)

*右：Excelの画面設計書に貼られた画像／左：変換後のMarkdown。画像の中のエラーメッセージまでテキストとして取り込まれています。*

v1.4.0 から、画像内の文字抽出には [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) の **PP-OCRv6 small** モデル（ONNX形式、約31MB）を [ONNX Runtime](https://onnxruntime.ai/) 上で実行します（.NETからの呼び出しには [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) を使用）。日本語・英語を含む多言語を1つのモデルで認識します。

* **OS側への追加インストールは不要です。** Windows / Linux / macOS のいずれも、NuGetパッケージに含まれるライブラリとモデルだけで動作します。
* v1.3.2 以前で使用していた Tesseract は使用しなくなりました。以前のバージョンで必要だった Tesseract のインストール（apt / brew）や tessdata の配置は不要です。
* EMF/WMF などのベクター画像はOCRの対象外です（出力には `[OCR Skipped: unsupported image format]` と表示されます）。

> 💡 **パフォーマンスについて:** OCRはCPUを多く消費する処理ですが、本ツールはファイル単位で並列処理を行うため、マルチコア環境では処理時間を大幅に短縮できます（並列度は論理プロセッサ数に自動制限されます）。OCRエンジン内部のスレッドは1本に固定しているため、並列処理が二重になってかえって低速化することはありません。この設定はONNX Runtimeのセッション単位で行っており、プロセス全体の環境変数は変更しません。

#### ソースコードからビルドする場合
モデルファイル（`src/ProjectAnalyzer.Core/ocr-models/`）はリポジトリに含めていません。初回ビルド時に自動でダウンロードされ、SHA256ハッシュで検証されます（インターネット接続が必要です）。

## **⚠️ 制限事項**

* OCRモデル（ONNXファイル）は実行ファイルと同じ場所の `ocr-models/` フォルダから読み込みます。.NETの単一ファイル発行 (PublishSingleFile=true) を使う場合は、モデルとネイティブライブラリも1ファイルに含めるため、次のプロパティを併せて指定してください。
  ```bash
  dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true
  ```
* 縦書きの日本語は、文字は認識できますが列の読み順が正しく出力されない場合があります。

## **使い方**

### **1\. セットアップ**

CLIツールとして使用する場合は、[**Releases ページ**](https://github.com/flying-YT/ProjectAnalyzer/releases/latest) から実行ファイルをダウンロードするか、ソースコードをローカル環境に準備します。

| ダウンロードするファイル | 対象環境 |
| --- | --- |
| `ProjectAnalyzer-vX.Y.Z-win-x64.zip` | Windows (x64) |
| `ProjectAnalyzer-vX.Y.Z-linux-x64.zip` | Linux (x64) |

zipを展開し、中の `ProjectAnalyzer.Cli.exe`（Linuxでは `ProjectAnalyzer.Cli`）を実行します。.NETランタイムを同梱しているため、別途インストールは不要です。

ご自身のプロジェクトに組み込んで利用する場合は、ProjectAnalyzer.Core をNuGetパッケージ等から追加してください。

### **2\. 除外設定（任意）**

分析したくないファイルやフォルダがある場合は、分析対象プロジェクトのルートディレクトリに .projectanalyzerignore ファイルを作成し、除外対象を1行に1つずつ記述します。

* \# で始まる行はコメントとして無視されます。  
* `.gitignore` に近い書き方ができます。大文字・小文字は区別しません。  
  * `node_modules` や `*.log` のように `/` を含まない指定は、**どの階層にあっても**名前が一致したものを除外します。  
  * `wwwroot/lib` のように `/` を含む指定は、**解析対象フォルダからの相対パス**として扱います（`src/lib` などほかの場所の `lib` は除外されません）。先頭の `/` でルート直下に限定できます（例: `/docs`）。  
  * 末尾に `/` を付けるとフォルダだけに一致します（例: `build/`）。  
  * `*` は任意の文字列、`?` は任意の1文字に一致します（どちらもフォルダの区切りはまたぎません）。`**` は任意の階層に一致します（例: `**/temp`、`logs/**`）。  
  * 先頭に `!` を付けると、それより前の行で除外したものを対象に戻せます（最後に一致した行が優先されます）。ただし、フォルダごと除外したものの中身は戻せないため、その場合は `old/*` のように「フォルダの中身」を除外してください。  
  * 区切り文字は `\` でも書けます。名前が `!` や `#` で始まるものは `\!`、`\#` と書きます。`[ ]` はワイルドカードではなく文字として扱います。  
* **デフォルトで除外される主な項目:** bin, obj, .vs, .git, OneNote\_RecycleBin, 出力フォルダ, .projectanalyzerignore

**.projectanalyzerignore の記述例:**

```text
# IDE/Editor specific
.vscode
.idea
.DS_Store

# Dependencies
node_modules
packages

# Build output
dist

# Logs and Office lock files (~$設計書.xlsx など)
*.log
~$*

# Exclude a specific path only
wwwroot/lib

# Exclude old Excel files but keep the latest one
*.xlsx
!設計書_最新.xlsx
```

### **開発環境別のおすすめ設定**

プロジェクトの種類に合わせて、以下の設定例を参考にしてください。

**設計書・ドキュメント中心のフォルダ（NotebookLM向け）**

Excel・Word・PowerPointの設計書や議事録が中心のフォルダでは、画像内の文字も取り込めるよう OCR を有効にします。
ファイルを開いている間に作られるロックファイル（`~$設計書.xlsx` など）も除外しておくと安心です。

```text
# Office のロックファイル
~$*
# 旧版フォルダの中身は除外し、変更履歴だけ残す
old/*
!old/変更履歴.docx
```

実行例:
```cmd
ProjectAnalyzer.Cli.exe "C:\資料\案件フォルダ" "C:\資料\output" --enable-ocr --sanitize-html --no-codeblock
```

---

**Webフロントエンド（React / Vue / Next.js など）**

```text
node_modules
.next
.nuxt
dist
build
.cache
coverage
```

実行例（NotebookLM向け）:
```cmd
ProjectAnalyzer.Cli.exe --sanitize-html --no-codeblock
```

---

**ASP.NET Core / Webバックエンド**

```text
bin
obj
.vs
wwwroot/lib
Migrations
```

実行例:
```cmd
ProjectAnalyzer.Cli.exe "C:\MyApp" "C:\MyApp\output"
```

---

**Python プロジェクト**

> **注意:** Pythonはインデントが構文上重要なため、`--remove-indent` を使用するとNotebookLMでコードが正常に解釈されなくなる可能性があります。

```text
__pycache__
.venv
venv
.pytest_cache
*.egg-info
dist
build
```

実行例:
```cmd
ProjectAnalyzer.Cli.exe --sanitize-html --no-codeblock
```

---

**Node.js / TypeScript バックエンド**

```text
node_modules
dist
build
coverage
.nyc_output
```

実行例:
```cmd
ProjectAnalyzer.Cli.exe --sanitize-html --no-codeblock --remove-indent
```

---

### **3\. CLIツールとしての実行**

実行環境に合わせて、以下のいずれかの方法でコマンドを実行します。

引数を指定しない場合は、カレントディレクトリが分析対象となり、カレントディレクトリ内の output フォルダに出力されます。

**オプション:**
* `--no-codeblock`: 出力されるMarkdownファイル内のコードブロック記号（\`\`\`）を省略します。
* `--sanitize-html`: NotebookLMなどでコード内のHTMLタグが誤動作するのを防ぐため、&lt;details> などのタグを ＜details＞ に置換して出力します。ソースコード内の if (a < b) などは影響を受けません。
* `--remove-indent`: 行頭にあるインデント（スペースやタブ）をすべて削除します。インデントによるMarkdownコードブロックの誤解釈を防ぐために利用します（※Pythonなどインデントに意味がある言語の構造が壊れる可能性があるため注意してください）。
* `--per-file`: ファイルごとに個別のMarkdownファイルを出力します。
* `--enable-ocr`: このオプションを利用することで、Officeファイル内の画像もOCRを用いてテキストとして抽出することが可能になります。OneNoteの画像は、OneNote自身が付けたOCRテキストがあればこのオプションに関わらず取り込み、無い場合にこのオプションでOCRを行います。
* `--max-size <MB>`: 出力Markdown 1ファイルあたりのサイズのしきい値をMB単位で指定します（既定値は 4）。`--max-size 8` と `--max-size=8` のどちらの書き方でも指定できます。詳細は後述の「容量による分割について」を参照してください。

### **Wordの表の抽出について**

Wordの表は、行と列の対応が保たれるようMarkdownのテーブル記法へ変換します。本文中の表のほか、**テキストボックスや図形の中に置かれた表**、コンテンツコントロール内の表も対象です。

**入れ子の表（表の中の表）** はMarkdownのテーブル記法では表現できないため、次の形で出力します。

* セルには `[Nested Table 1]` という**参照だけ**を残します。
* 表の本体は、**外側の表の直後**に独立したテーブルとして出力し、`**[Nested Table 1]** (row 2, column 2)` という見出しでどのセルの中身かを示します。
* 番号は文書内の通し番号です。入れ子が3階層以上ある場合も、同じ規則で順に出力されます。
* 入れ子の表が無い文書の出力は、従来と変わりません。

**出力例:**

```text
| 機能ID | 機能名 | 入力項目 |
| --- | --- | --- |
| F-001 | 受注登録 | ※任意項目を含む<br>[Nested Table 1] |

**[Nested Table 1]** (row 2, column 3)

| 項目名 | 型 | 必須 |
| --- | --- | --- |
| 受注番号 | string | ○ |
| 受注日 | date | ○ |
```

> **補足:** ヘッダー・フッターに置かれた表は現在のところ抽出対象外です。

### **OneNoteの読み込みについて**

OneNoteのファイルは、[OfficeIMO.OneNote](https://github.com/EvotecIT/OfficeIMO) を使って読み込みます。OneNote本体のインストールやMicrosoftアカウントへのログインは不要です。

| ファイル | 内容 | 扱い |
| --- | --- | --- |
| `.one` | 1つのセクション（複数のページ） | 読み込みます |
| `.onepkg` | ノートブック全体のエクスポート | 読み込みます |
| `.onetoc2` | ノートブックの目次（本文なし） | 内容を抽出しません |

* **1ページを1つのセクションとして出力します。** 見出しは常に `###` で、階層を ` > ` でつないで表します。サブページは親ページのタイトルとつながります。
  * `.one`：`### セクション > ページ > サブページ`（セクション名はファイル名です。OneNote本体と同じ扱いです）
  * `.onepkg`：`### セクショングループ > セクション > ページ`
* **ファイルから読み取れる内容だけを使います。** ノートブック名は `.one` にも `.onepkg` にも記録されていないため、見出しには含めません（ファイル名は `##` の見出しに表示されます）。
* **ページ内の見出しは、ページの見出しより下の階層に下げて出力します。** 見出し1は `####`、見出し2は `#####`、見出し3以降は `######` になります。ページ内の見出しでは分割しません。
* **箇条書き・番号付きリスト・表・リンク・太字などの書式はMarkdownに変換します。** 入れ子の箇条書きは字下げで表します。OneNoteの表には見出し行の区別が無いため、表の1行目を見出し行として出力します。
* **画像は `--- Embedded Image N ---` の形式で出力します。** OneNote自身が付けたOCRテキストがあればそれを取り込み、無い場合は `--enable-ocr` 指定時にOCRを行います。表の中の画像は `[Image: OCRテキスト]` と表示されます。
* **埋め込みファイルは `[Attached File: ファイル名]` とファイル名だけを示します。** 埋め込みファイルの中身は抽出しません。
* **削除済みのページ（OneNote\_RecycleBin フォルダ・`.onepkg` 内のごみ箱）、同期の競合で残ったコピー、ページの変更履歴は出力しません。**
* **パスワードで保護されたセクションは読み込めません。** `.one` の場合は警告を出してファイルごとスキップします。`.onepkg` の場合は警告を出してそのセクションだけをスキップし、出力にはセクションの見出しと `[Skipped: The section is password-protected and cannot be read.]` を残します。なお、保護されたセクションを OneNote で単体の `.one` としてエクスポートすると、保護が外れた状態で保存されるため、通常どおり読み込まれます。

**出力例:**

```text
## 議事録.one

### 議事録 > 定例会 12/1

#### 決定事項

- リリース日を12/20に確定
  - 告知は12/15

### 議事録 > 定例会 12/1 > 宿題事項

| 担当 | 内容 |
| --- | --- |
| 田中 | 手順書の更新 |
```

ノートブック全体の変換例（変換前の `.onepkg` と変換結果）は、[samples/onenote](samples/onenote/) にあります。ダウンロードして、そのまま試すこともできます。

> **OneNoteのファイルを用意するには:** 現在のOneNoteは、ノートブックをOneDriveやSharePointに保存するのが標準のため、手元に `.one` ファイルが無いことがあります。OneNoteの「ファイル」→「エクスポート」で、ノートブックを `.onepkg` 形式でエクスポートしてください。デスクトップ版OneNoteでパソコン上に保存しているノートブックは、そのフォルダを指定すれば `.one` ファイルがそのまま読み込まれます。

### **非対応形式のファイルの扱い**

PDFや画像などテキストとして読み込めないファイルは、そのまま読み込むと文字化けした内容が出力へ混ざり、AIへ渡すコンテキストを汚してしまいます。
そのため、これらのファイルは**内容の抽出対象から自動的に除外**したうえで、**原本を出力先へコピー**します。

| 種別 | 挙動 |
| --- | --- |
| ソースコード・テキスト | 従来どおり内容を抽出します |
| Word (.docx / .docm)・Excel (.xlsx / .xlsm / .xls)・PowerPoint (.pptx)・OneNote (.one / .onepkg) | 専用の処理で内容を抽出します |
| 上記以外（PDF・画像・書庫・実行ファイルなど） | 内容を抽出せず、原本を 02\_SkippedFiles/ へコピーします |

* **原本は 02\_SkippedFiles/ フォルダへ、元の階層構造を保ったままコピーされます。** 同名のファイルが別のフォルダにあっても衝突せず、生成されたMarkdownとも混ざりません。
  *(例: docs/設計書.pdf → output/02\_SkippedFiles/docs/設計書.pdf)*
* **PDFなどはコピーされたファイルをそのままNotebookLMなどのAIツールへアップロードできます。** 本ツールはPDFの内容をテキスト化しませんが、AIツール側が対応していれば内容を読み取れます。
* **フォルダツリー (00\_ProjectTree.md) には従来どおり掲載されます。** また、コンテキスト側にも `[Skipped: unsupported binary file ...]` という1行のプレースホルダが出力されるため、AIが「ファイルは存在するが内容は渡されていない」ことを認識できます。
* **判定は拡張子と内容の両方で行われます。** 既知の拡張子（.pdf .png .zip .exe など）に加え、拡張子から判断できないファイルも先頭の内容を調べ、NULバイトを含む場合はバイナリと判定します。BOM付きのUTF-16/UTF-32のテキストは、NULバイトを含んでいてもテキストとして扱われます。
* **旧形式のOfficeファイル（.doc / .ppt）やRTFは非対応形式として扱われます。** 内容の抽出は行わず、原本のコピーのみを行います。
* **ファイル出力を行わない場合（DLL利用時の outputToFile: false）はコピーされません。** スキップされたファイルの相対パスは `AnalyzerResult.SkippedFiles` から取得できます。
* 特定のファイルを最初から対象外にしたい場合は、従来どおり .projectanalyzerignore に記述してください。

### **容量による分割について**

出力MarkdownをNotebookLMなどへアップロードする際、1ソースあたりの上限に引っかかることがあります。
これを避けるため、しきい値を超えた場合にファイルを分割して出力します。

分割は以下の**両方**を満たしたときにだけ行われます。

1. レンダリング後の容量が `--max-size` のしきい値を超える
2. セクションが2つ以上ある

| 種別 | 分割の単位 |
| --- | --- |
| Excel (.xlsx / .xlsm / .xls) | シート |
| PowerPoint (.pptx) | スライド |
| OneNote (.one / .onepkg) | ページ |
| Word (.docx / .docm) | 見出し1（H1） |
| Word（見出しスタイル未使用）・テキスト・ソースコード | 分割しません |

* **セクションの途中では分割しません。** 1つのシートやスライドだけでしきい値を超える場合は、途中で切らずにそのまま出力します。そのため、しきい値は保証ではなく努力目標です。
* **プレーンテキストやソースコードは分割対象外です。** 構造を推測して分割すると、ソースコード中の `### コメント` のような行を見出しと誤検出してしまうためです。
* **分割された各ファイルには、ファイル名と相対パス、`**Part:** 2/3` のようなパート表記が共通ヘッダとして再掲されます。** また `<details>` タグとコードブロック記号は各パート内で必ず開いて閉じられるため、開始タグだけ・終了タグだけのファイルは生成されません。
* `--per-file` と併用した場合、分割されたファイルは `Book.xlsx.1.md` `Book.xlsx.2.md` のように連番が付きます。分割されなかったファイルの名前は `Book.xlsx.md` のまま変わりません。
* コードブロック記号を省略しない場合、同じ内容が `<details>` 内とコードブロック内に2回出力されるため、しきい値に対して実質半分の内容しか入りません。分割を利用する際は `--no-codeblock` の併用をおすすめします。

*   **A. EXEファイルから実行する場合 (Windows)**

    配布されている ProjectAnalyzer.Cli.exe を使用します。

    ```cmd
    # 基本的な使い方 (カレントディレクトリを分析)
    ProjectAnalyzer.Cli.exe

    # コードブロック記号を省略する場合
    ProjectAnalyzer.Cli.exe --no-codeblock

    # コードブロック記号を省略し、AIツール向けに記号とインデントを取り除く場合
    ProjectAnalyzer.Cli.exe --no-codeblock --sanitize-html --remove-indent

    # パスを指定して実行
    ProjectAnalyzer.Cli.exe "[分析したいプロジェクトのパス]" "[出力先のパス]"

    # GitHubリポジトリを直接分析
    ProjectAnalyzer.Cli.exe "https://github.com/username/repository.git"

    # プライベートリポジトリの場合 (アクセストークンは環境変数 GITHUB_PAT で渡す)
    set GITHUB_PAT=<YOUR_TOKEN>
    ProjectAnalyzer.Cli.exe "https://github.com/username/repository.git"
    ```

*   **B. ソースコードから実行する場合 (.NET SDK環境 / クロスプラットフォーム)**

    ターミナルを開き、このツールの ProjectAnalyzer.Cli プロジェクトディレクトリ内で以下のコマンドを実行します。

    ```bash
    # 基本的な使い方
    dotnet run

    # コードブロック記号を省略する場合
    dotnet run -- --no-codeblock

    # コードブロック記号を省略し、AIツール向けに記号とインデントを取り除く場合
    dotnet run -- --no-codeblock --sanitize-html --remove-indent

    # パスを指定して実行
    dotnet run -- "[分析したいプロジェクトのパス]" "[出力先のパス]"

    # GitHubリポジトリを直接分析
    dotnet run -- "https://github.com/username/repository.git"

    # プライベートリポジトリの場合 (アクセストークンは環境変数 GITHUB_PAT で渡す)
    GITHUB_PAT=<YOUR_TOKEN> dotnet run -- "https://github.com/username/repository.git"
    ```

    **パス指定の実行例:**

    ```bash
    dotnet run -- "C:\path\to\your\project" "C:\path\to\output"
    ```

### **GitHubリポジトリの分析について**

`https://github.com/` で始まるURLを指定すると、リポジトリを一時フォルダへクローンしてから分析し、終了後に一時フォルダを削除します。

* **実行する環境に `git` コマンドが必要です。** クローンには、このツールを実行するマシンにインストールされている `git` を使用します（PATHが通っている必要があります）。
* **ブランチを指定する場合**は、`https://github.com/username/repository/tree/ブランチ名` のように、GitHubで表示しているURLをそのまま指定できます。
* **プライベートリポジトリ**を分析する場合は、アクセストークンを環境変数 `GITHUB_PAT` に設定してください。
  * トークンを使う場合は **git 2.31 以降**が必要です（トークンは環境変数経由で git に渡し、コマンドラインやクローンしたフォルダには残しません）。git が古い場合は、クローンの前にその旨をエラーで表示して終了します。
  * URLにトークンを含める書き方（`https://<YOUR_TOKEN>@github.com/...`）には対応していません。コマンドラインに書いたトークンは同じマシンの他のユーザーからも見えるため、環境変数を使ってください。
  * トークンは、対象のリポジトリだけを読み取れる **Fine-grained personal access token**（Contents: Read-only）をおすすめします。
* 認証が必要なのにトークンが無い場合は、入力を待たずにエラーで終了します。また、クローンが10分以内に終わらない場合は中断します。

### **4\. 自作プロジェクトへの組み込み (ProjectAnalyzer.Core の利用)**

ProjectAnalyzer.Core はクラスライブラリ（DLL）として提供されています。NuGetパッケージ等から自身のプロジェクトに追加することで、C\#のコード内から直接アナライザーを呼び出して利用することができます。

**基本的な実装例 (ファイルへ出力する場合):**

```csharp
using ProjectAnalyzer.Core;

// 1. 設定の読み込み (分析対象のパスと出力先のパスを指定)
var settings = SettingsLoader.Load("C:\\path\\to\\your\\project", "C:\\path\\to\\output");

// 2. 分析処理の実行
using var analyzer = new Analyzer(settings);
AnalyzerResult result = analyzer.Analyze(); // ファイル出力と同時に結果オブジェクトも返ります
```

**高度な実装例 (ファイル出力せず、メモリ上でテキストを受け取る場合):**

DLLとして組み込む際、ファイルI/Oを発生させずに分析結果の文字列だけを取得し、Markdownのコードブロック（\`\`\`）も不要な場合は、引数でフラグを指定します。

````csharp
using ProjectAnalyzer.Core;

// outputToFile: false にするとファイル出力をスキップします。
// omitCodeBlockTicks: true にすると Markdownの ``` プログラムコード ``` の部分を省略します。
var settings = SettingsLoader.Load(
    projectPath: "C:\\path\\to\\your\\project",
    outputPath: "", // 出力しない場合は空で構いません
    outputToFile: false,
    omitCodeBlockTicks: true,
    sanitizeHtmlTags: true,
    removeIndent: true,
    // 1ファイルあたりのサイズのしきい値（バイト単位／既定は 4MB）。
    // 超えた場合はセクション単位で分割されます。
    maxOutputSize: 8 * 1024 * 1024
);

using var analyzer = new Analyzer(settings);
AnalyzerResult result = analyzer.Analyze();

// 結果をプログラム内で自由に利用できます
Console.WriteLine(result.ProjectTree); // ツリー構造の文字列

foreach (var context in result.ProjectContexts)
{
    // 各ファイルの内容をまとめた文字列（分割されている場合は複数要素）
    Console.WriteLine(context);
}
````

## **出力結果 (ファイル出力有効時)**

実行後、指定した出力先フォルダ（デフォルトでは output）に以下のファイルが生成されます。

* 00\_ProjectTree.md: プロジェクト全体のフォルダ構成をツリー形式で示します。  
* 01\_ProjectContext.md: プロジェクト内のすべてのファイルの内容を一つにまとめたMarkdownファイルです。各ファイルは相対パスと共に記載され、コードブロックはシンタックスハイライト付きで表示されます。  
  *(※プロジェクトのファイルサイズが大きい場合、自動的に 01\_ProjectContext\_1.md, 01\_ProjectContext\_2.md ... のように分割して出力されます)*
* `--per-file` を指定した場合は、01\_ProjectContexts/ フォルダ以下に元の階層構造を保ったまま、ファイルごとのMarkdownが出力されます。  
  *(※しきい値を超えたファイルは Book.xlsx.1.md, Book.xlsx.2.md ... のように連番付きで分割されます)*
* 02\_SkippedFiles/: PDFや画像など、内容をテキストとして抽出できなかったファイルの原本が、元の階層構造を保ったままコピーされます。該当するファイルが無い場合はフォルダ自体が作成されません。詳細は「非対応形式のファイルの扱い」を参照してください。

## **プロジェクトの構造**

このツールは、責務の分離原則に基づいたシンプルなアーキテクチャで構成されており、コアロジック（Core）とコンソールアプリ（Cli）に分かれています。

### **ProjectAnalyzer.Cli (エントリーポイント)**

* Program.cs: アプリケーションのエントリーポイント。コマンドライン引数を解釈し、分析処理を起動します。

### **ProjectAnalyzer.Core (コアロジック)**

* Analyzer.cs: 分析処理全体を統括するオーケストレーターです。  
* AnalyzerResult.cs: 分析結果（ツリーテキストやコンテキストテキストのリスト）を保持するクラスです。  
* AnalyzerSettings.cs: 分析対象のパス情報、除外リスト、出力制御フラグなどの設定を保持します。  
* SettingsLoader.cs: .projectanalyzerignore ファイルを読み込み、デフォルト設定とマージして設定オブジェクトを生成します。  
* IgnoreMatcher.cs: .projectanalyzerignore の除外パターン（ワイルドカード・パス指定・否定パターン）を照合します。  
* TreeGenerator.cs: 00\_ProjectTree.md 用のフォルダ構成ツリーを生成します。  
* FileContentGenerator.cs: 全てのファイルの内容を読み込み、01\_ProjectContext.md 用のコンテンツを生成します。  
* FileContentGenerator.OneNote.cs: OneNoteファイル（.one / .onepkg）をページ単位のMarkdownに変換します。  
* LanguageMapper.cs: ファイルの拡張子を、Markdownのシンタックスハイライトで使われる言語識別子にマッピングします。
* BinaryFileDetector.cs: PDFや画像など、テキストとして読み込めないファイルを判定します。

## **更新情報**

各バージョンの詳細は [Releases](https://github.com/flying-YT/ProjectAnalyzer/releases) を参照してください。

> [!IMPORTANT]
> **v1.4.0 での主な変更点**
> * **OCRエンジンを変更しました。** Tesseract から、[PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) の **PP-OCRv6 small** モデル（ONNX Runtime で実行）へ移行しました。OS側へのTesseractのインストールや学習データ（tessdata）の配置は不要になり、Windows / Linux / macOS のいずれもNuGetパッケージだけで動作します。日本語の画面キャプチャ・小さい文字・表などの認識精度も大きく向上しています。
> * **対応する .NET のバージョンを .NET 8 以降に変更しました。** .NET 6 / .NET 7 はサポート対象外となりました（いずれもマイクロソフトのサポートが終了しています）。引き続き .NET 6 / 7 で利用する場合は v1.3.2 以前をご利用ください。

## **ライセンス**

このプロジェクトは **MITライセンス** の下で公開されています。

## **謝辞**

* **[ExcelDataReader](https://github.com/ExcelDataReader/ExcelDataReader)** (MIT License)
* **[DocumentFormat.OpenXml](https://github.com/dotnet/Open-XML-SDK)** (MIT License)
* **[OfficeIMO](https://github.com/EvotecIT/OfficeIMO)** (MIT License) ※OfficeIMO.OneNote / OfficeIMO.OneNote.Markdown を使用
* **[PaddleOCR / PP-OCRv6](https://github.com/PaddlePaddle/PaddleOCR)** (Apache License 2.0) ※OCRモデルはNuGetパッケージに同梱して再配布しています
* **[RapidOcrNet](https://github.com/BobLd/RapidOcrNet)** (Apache License 2.0)
* **[RapidOCR](https://github.com/RapidAI/RapidOCR)** (Apache License 2.0)
* **[ONNX Runtime](https://github.com/microsoft/onnxruntime)** (MIT License)
* **[SkiaSharp](https://github.com/mono/SkiaSharp)** (MIT License)

---

このツールが役に立ったら、GitHub の ⭐ **Star** で応援していただけると励みになります。不具合の報告や機能の要望は [Issues](https://github.com/flying-YT/ProjectAnalyzer/issues) からお気軽にどうぞ。
