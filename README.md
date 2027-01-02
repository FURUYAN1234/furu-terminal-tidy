# FURU Terminal Tidy v1.0.1

**Keep the job running. Put the quiet window away. / 裏の処理を動かしたまま、静かな黒い窓を片づける。**

[![noteで読む / Read the article](docs/note-button.svg)](https://note.com/happy_duck780/n/n77bd4ec04e70) [![PDFマニュアル / Download the manual](docs/manual-button.svg)](https://raw.githubusercontent.com/FURUYAN1234/furu-terminal-tidy/main/docs/Manual.pdf)

[Download Windows ZIP (v1.0.1) / 配布用ZIP（v1.0.1）](https://github.com/FURUYAN1234/furu-terminal-tidy/releases/download/v1.0.1/FURU-Terminal-Tidy-v1.0.1-windows-x64.zip) · [GitHub / 配布元（GitHubトップ）](https://github.com/FURUYAN1234/furu-terminal-tidy) · [Guide / 使い方](docs/Guide.txt) · [Privacy / 保存情報](docs/Privacy.txt)

![A cat filing console windows into a tray / 黒い窓をトレイにしまう猫](docs/cover.png)

A companion app launches a helper. A black window appears. Can you close it? Tidy watches for likely background consoles and moves eligible windows to the notification area. It never sends a close command to the job. / アプリを起動するたびに黒い窓が増える。閉じてよいか分からない。そんなとき、補助処理と判断できた窓を通知領域に収納します。処理に終了命令は送りません。

## First minute / 最初の1分

**Distribution format / 配布形式:** Distributed as a Windows x64 ZIP package (`FURU-Terminal-Tidy-v1.0.1-windows-x64.zip`, SHA-256: `fe3fb94559195c50c35b9f657e20971a5a481c3060223db5662cef566068f32b`). There is no standalone `.exe` release download (the EXE tracked in the repository is only the payload for in-app updates). / 配布は Windows x64 版 ZIP（`FURU-Terminal-Tidy-v1.0.1-windows-x64.zip`）のみで、単体 EXE 配布はありません（リポジトリ上の EXE はアプリ内更新の取得用です）。

1. On Windows 11 x64 with .NET Framework 4.8 or later in the 4.x line, right-click `FURU-Terminal-Tidy-v1.0.1-windows-x64.zip`, choose **Extract All**, and extract the entire ZIP into a local folder you plan to keep. Keep the extracted files together. / Windows 11 x64・.NET Framework 4.8系で、配布用ZIPを右クリックして「すべて展開」を選び、保管用のローカルフォルダーへ丸ごと展開します。中身は一緒に保管してください。
2. Open **FURU-Terminal-Tidy/FuruTerminalTidy.exe** as a normal user. No installer or API key is required. / 展開先の **FURU-Terminal-Tidy/FuruTerminalTidy.exe** を管理者権限なしで起動します。インストーラーやAPIキーは不要です。
3. This app is unsigned. Windows may warn again after an update. Check the source and ZIP checksum. If a threat is detected or you are unsure, stop. Keep security protections on. / この版は未署名です。初回に許可しても、更新後などにWindowsの警告が再び表示されることがあります。配布元とZIPの照合値を確認し、脅威が検出された場合や判断に迷う場合は実行を中止してください。保護機能を無効にしたり、除外設定を追加したりしないでください。
4. Hover over the blue **i** near the clock to confirm the app name. Right-click it. Try **Show all** before enabling **Start at sign-in**. / 時計の横の青い **i** にマウスを重ねて名前を確認し、右クリック。まず「すべて表示」を試し、必要なら「サインイン時に起動」をオンにします。

| What you need / やりたいこと | Tray action / 操作 |
|---|---|
| Bring back one job / 1枚だけ戻す | Show + process ID / 表示＋プロセス番号 |
| Bring everything back / 全部戻す | Double-click the tray icon / アイコンをダブルクリック |
| Protect a particular program / 特定のプログラムを除外 | Always show → confirm the full path / 常に表示 → パスを確認 |
| Change your mind / 除外を取り消す | Clear exclusions for future windows / 除外を解除。次の窓から適用 |
| Troubleshoot / 状況を確認 | Pause and show all / 一時停止してすべて表示 |
| Remove the app / 削除 | Disable sign-in launch, return to taskbar and quit, remove the folder / 自動起動をオフにし、タスクバーに戻して終了後、フォルダーを削除 |

**Always show applies to an executable path.** Excluding node.exe can exclude many scripts. / **除外は実行ファイルのパス単位。** node.exeを除外すると同じ環境の別スクリプトも対象外です。

## Updates / アップデート

You can also open the included PDF from the tray menu. / トレイの「PDFマニュアル」から同梱版も開けます。

**Automatic updates** are on by default. Tidy checks GitHub shortly after launch and every 24 hours. It verifies the publisher's update signature and the new EXE before replacing the running file. Right-click the tray icon to turn off automatic updates or select **Check for updates now**. / **自動アップデート** は初期設定でオンです。起動直後と以降24時間ごとにGitHubを確認し、更新情報の署名と新版EXEの一致を確認してから本体を差し替えます。トレイを右クリックすると、自動更新をオフにしたり **今すぐ更新を確認** を選んだりできます。

With windows tucked away, while paused or with the menu open, the new version waits for the next launch. Choose **Restart to use** to apply it sooner. Otherwise Tidy restarts itself. Sign-in settings and exclusions stay in place. / 収納中の窓があるとき、一時停止中、メニューを開いているときは次回起動時に切り替わります。すぐ使うには **再起動して適用** を選びます。それ以外は本体が自動で再起動します。自動起動の設定と除外リストは引き継ぎます。

Coming from 1.0.0? Quit Tidy and replace the extracted folder once using the ZIP above. Keep the same path for sign-in launch. / 1.0.0の場合は初回だけ終了して上のZIPを展開し直してください。自動起動を使う場合は元の場所に置きます。

## Why a window stays visible / 残る窓には理由があります

![Decision flow / 判定の流れ](docs/decision.png)

Installed runtimes such as Node.js and Python, plus helpers such as workers and servers, are candidates under specific launch conditions. A filename alone is insufficient. Shell parents, shared consoles and unverified terminal layouts are skipped. / Node.jsやPython、workerやserverなどを、起動元や配置場所と組み合わせて判定。シェルから直接起動した場合や、複数プロセスで共有する窓、構成を確認できない端末は見送ります。

**The cursor is a hint.** A silent prompt can be hidden. Log output can bring a window back. If a job appears stuck, choose Show all. / **カーソル位置は手がかりの一つ。** 無表示の入力待ちは収納されることがあり、ログ出力でも窓が戻ります。処理が進まないときは「すべて表示」を選んでください。

## Experiment / 4窓の実験

![Observed states over time / 時系列で見た窓の状態](docs/trace.png)

| Test / 試験 | Visible / 表示 | Minimized / 最小化 | Hidden / 収納 |
|---|---:|---:|---:|
| Quiet helper / 無出力 | 3 | 1 | 22 |
| Output after 7 s / 約7秒後に出力 | 15 | 1 | 10 |
| Manual control / 手動相当 | 26 | 0 | 0 |
| Prompt from start / 最初から文字あり | 26 | 0 | 0 |

One Windows 11 run with four test consoles. Counts are samples, not success rates. / Windows 11で試験用コンソールを同時に動かした1回分。数字は状態の観測回数で、成功率ではありません。

[Technical paper / 技術解説](docs/Design.md) · [Test source / 試験コード](tools/Probe.cs) · [Security / セキュリティ](SECURITY.md) · [Changes / 更新履歴](CHANGELOG.md)

## Build and verify / ビルドと検証

Verify an untouched extracted tree first with Python 3.10+. To compile from source, run build.cmd in a separate working copy. The .NET Framework x64 compiler creates a new EXE. Compiler timestamps can change its hash. / 変更前の展開物をPython 3.10以上で検証できます。ソースから作る場合は別の作業コピーでbuild.cmdを実行します。.NET Framework x64のコンパイラがEXEを生成します。ビルド時刻などによりハッシュが変わる場合があります。

~~~cmd
python tools\verify_package.py
build.cmd
~~~

The manifest detects changes relative to the included list. It does not authenticate the publisher. / 同梱一覧との差異を調べる検査です。発行者の本人確認には使えません。

[Source-available under the FURU Application Terms / FURU アプリ利用条件](LICENSE)

## Related projects / 関連プロジェクト

[Suite overview / 総合案内](https://note.com/happy_duck780/n/nbdf826604ce7)

| Project / 名称 | Purpose / 用途 | Article / 解説 |
|---|---|---|
| [Super FURU AI 4-koma System](https://github.com/FURUYAN1234/nano-banana-pro) | Four-panel comics / 4コマ漫画 | [note](https://note.com/happy_duck780/n/ndf063558c1f5) |
| [AI Story Maker](https://github.com/FURUYAN1234/story-maker) | Script planning / 脚本 | [note](https://note.com/happy_duck780/n/nd3d972922868) |
| [AI Character Sheet Maker](https://github.com/FURUYAN1234/character-sheet-maker) | Character design / 人物設計 | [note](https://note.com/happy_duck780/n/neccbebd7d957) |
| [AI漫画翻訳ツール](https://github.com/FURUYAN1234/comic-translation) | Comic translation / 漫画翻訳 | [note](https://note.com/happy_duck780/n/ne462dfc55ec8) |
| [PanoForge](https://github.com/FURUYAN1234/panoforge) | Panoramas / パノラマ | [note](https://note.com/happy_duck780/n/nb53b121fef88) |
| [AI Voice Comic Maker](https://github.com/FURUYAN1234/ai-voice-comic-maker) | Voiced comics / ボイスコミック | [note](https://note.com/happy_duck780/n/ndc6533c1512f) |
| [物語バズメーカー](https://github.com/FURUYAN1234/viral-radar) | Story topics / 物語の題材 | [note](https://note.com/happy_duck780/n/ncc593101d77f) |
| [ナレーション動画メーカー](https://github.com/FURUYAN1234/gemini-narration-studio) | Narrated video / 解説動画 | [note](https://note.com/happy_duck780/n/n97d49c1c98b1) |
| [FURU Animation Studio / 漫画のアニメ制作](https://github.com/FURUYAN1234/furu-animation-studio) | Animation / アニメ | [note](https://note.com/happy_duck780/n/nf9a11835069c) |
| [FURU Voice Lens](https://github.com/FURUYAN1234/furu-voice-lens) | Voice comparison / 声の比較 | [note](https://note.com/happy_duck780/n/n500688eb2cb5) |
| [AI Image Bridge](https://github.com/FURUYAN1234/ai-image-bridge) | Image tools / 画像連携 | [note](https://note.com/happy_duck780/n/n6747a089fce7) |
| [AIトレーサー なぞり君](https://github.com/FURUYAN1234/ai-tracer-nazori-kun) | Line tracing / 線画トレース | [note](https://note.com/happy_duck780/n/n75301de9493a) |
| [MiniMax H3 Video](https://github.com/FURUYAN1234/comfyui-h3-workflows) | Video / 動画 | [note](https://note.com/happy_duck780/n/n15e732b3147b) |
| [MiniMax H3 MV](https://github.com/FURUYAN1234/comfyui-h3-workflows) | Music videos / MV | [note](https://note.com/happy_duck780/n/ne8a84cb6db37) |
| [KomaOrbit](https://github.com/FURUYAN1234/comfyui-h3-workflows) | Panel motion / コマ演出 | [note](https://note.com/happy_duck780/n/n3f68482d5edd) |
| [長尺動画AnimeSharpアップスケーラー](https://github.com/FURUYAN1234/comfyui-long-video-upscaler) | Video upscaling / 高解像度化 | [note](https://note.com/happy_duck780/n/n0f190160e307) |
| [日本語おまかせ作曲](https://github.com/FURUYAN1234/ComfyUI-YuE2-Japanese) | Music / 作曲 | [note](https://note.com/happy_duck780/n/n57df44cf7fd2) |
| [日本語おまかせナレーション](https://github.com/FURUYAN1234/ComfyUI-Local-Narration-Japanese) | Narration / 読み上げ | [note](https://note.com/happy_duck780/n/nda7ed302d544) |
| [MangaScreen JP](https://github.com/FURUYAN1234/ComfyUI-MangaScreen-JP) | Screen tones / トーン | [note](https://note.com/happy_duck780/n/n5c89a250fb82) |
| [Local Handoff MCP](https://github.com/FURUYAN1234/local-handoff-mcp) | Project handoff / 引き継ぎ | [note](https://note.com/happy_duck780/n/n806c7bc6de94) |
| [AI Usage / 残量（旧：Codex Usage）](https://github.com/FURUYAN1234/codex-usage-overlay) | Usage meter / 利用枠 | [note](https://note.com/happy_duck780/n/n75393114c6c7) |
| [CLIP Drop](https://github.com/FURUYAN1234/clip-drop) | CLIP file viewer / 原稿表示 | [note](https://note.com/happy_duck780/n/n8a38199a75db) |
