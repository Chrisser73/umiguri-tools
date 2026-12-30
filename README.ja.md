<p align="center">
  <a href="README.md">English</a> · <b>日本語</b>
</p>

<p align="center">
  <img src="docs/images/banner.png" alt="Umiguri Tools" width="880">
</p>

<p align="center">
  <b><a href="https://umgr.inonote.jp/">UMIGURI NEXT</a> の楽曲フォルダーにある譜面をチェック・修復・変換するツールです。</b><br>
  Windows 用の小さな EXE ひとつだけ。インストール不要で、変更はすべて元に戻せます。
</p>

<div align="center">

[![Buy Me a Coffee](https://img.shields.io/badge/Buy_Me_a_Coffee-Ko--fi-967B69?style=for-the-badge&logo=ko-fi&logoColor=white&labelColor=4F3727&color=F6D55C)](https://ko-fi.com/crysercore)

### [⬇ UmiguriTools.exe をダウンロード](https://github.com/Chrisser73/umiguri-tools/releases/latest/download/UmiguriTools.exe)

[主な機能](#features) · [使い方](#getting-started) · [難易度](#difficulties) · [補足](#good-to-know) · [ビルド](#build) · [ライセンス](#license)

</div>

<p align="center">
  <img src="docs/images/screenshot.ja.png" alt="形式・状態・不足・レベルを表示する楽曲リスト" width="880">
</p>

<p align="center">
  <img src="docs/images/repair.ja.png" alt="修復の内容を表示した曲の詳細" width="880"><br>
  <sub>修復で行われる内容は、実行前に確認できます。画像の曲は架空のものです。</sub>
</p>

<h2 id="features">主な機能</h2>

- 🔍 **スキャン:** ゲームを自動で見つけ、各曲の形式・状態・レベル・不足している内容を表示します。
- 🎯 **難易度を修正:** 番号の誤りで WORLD'S END に入った譜面を ULTIMA に直し、すべての難易度を選べるようにします。
- 🔧 **修復:** 不足している音源・ジャケット・譜面を補い、誤った指定を直します。ジャンルは変わりません。
- 🔄 **SUS を UGC に変換:** 複数の曲を正しい難易度でまとめて変換します。
- 🎤 **音源を切り替え:** 曲のすべての譜面で使う音源を変更します。別ボーカル版への切り替えなどに使えます。
- 📦 **破損曲を隔離:** 音源のない曲を、そろうまで music フォルダーの外に移します。
- 👻 **隔離済みを表示:** 隔離した曲を灰色でリストに表示します。**music に戻す** で元の場所に戻し、もう一度チェックします。
- 🗑️ **削除:** 選択した曲をライブラリーから取り除きます。実行前に「はい」「いいえ」で確認します。
- 👯 **重複を検出:** 重複している曲に印を付けます。自動で削除することはありません。
- ↩️ **元に戻す:** 最後の処理を取り消します。元のファイルはバックアップに残ります。
- 🌐 **6 言語対応:** English、日本語、Deutsch、한국어、简体中文、Français。

<h2 id="getting-started">使い方</h2>

1. [UmiguriTools.exe](https://github.com/Chrisser73/umiguri-tools/releases/latest/download/UmiguriTools.exe) をダウンロードして起動します。64 ビット版の Windows 10 または 11 が必要です。
2. ゲームは自動で検索されます。見つからない場合は **フォルダーを選択** から指定してください。
3. 変更したい曲にチェックを入れ、実行する処理のボタンを押します。開始前に説明と確認が表示されます。
4. UMIGURI を再起動します。

> [!NOTE]
> EXE には署名がないため、初回起動時に Windows の SmartScreen の警告が表示されることがあります。

すべてのバージョンは[リリースページ](https://github.com/Chrisser73/umiguri-tools/releases)にあります。

<h2 id="difficulties">難易度</h2>

Easy から Master までの難易度を持つ SUS 譜面の多くは、Master を `#DIFFICULTY 4` として保存しています。UMIGURI は 4 を WORLD'S END と解釈し、曲全体をそこに表示します。**難易度を修正** を使うと 5 に変更されます。

| 譜面 | Easy | Normal | Hard | Expert | Master |
|---|---|---|---|---|---|
| UMIGURI | BASIC (0) | ADVANCED (1) | EXPERT (2) | MASTER (3) | ULTIMA (5) |

本物の WORLD'S END 譜面は変更しません。判断できないものは **要確認** と表示され、自分でチェックを入れた場合にのみ変更されます。

<h2 id="good-to-know">補足</h2>

- **変換** は Margrete 1.9.3 の出力に準拠しています。曲ごとに全部変換するか、まったく変換しないかのどちらかです。ノーツが失われる可能性がある場合、SUS はそのまま残ります。
- **音源の切り替え** ではオフセットは変わりません。両方の音源のタイミングが同じ場合にのみノーツが合います。
- **バックアップ** は `data\_umiguri-tools-backup`、隔離した曲は `data\_broken-songs` にあります。
- **削除した曲** は、自分でバックアップフォルダーを削除するまでそこに残ります。それまではディスク容量を使用します。
- **楽曲** は `data\music\ジャンル\曲` に置きます。別の場所にあるフォルダーは修復で移動されます。

<h2 id="build">ビルド</h2>

必要なのは Windows だけです。C# コンパイラーは Windows に含まれています。

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

`dist\UmiguriTools.exe` が作成されます。ツールの文言はすべて `src/Lang.cs` にあります。

<h2 id="license">ライセンス</h2>

[MIT](LICENSE)

Umiguri Tools は非公式のファンプロジェクトであり、UMIGURI の制作者とは関係ありません。ゲーム本体や楽曲は含まれていません。
