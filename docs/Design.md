# Reversible console management on Windows / Windowsのコンソールを元に戻せる形で整理する

**FURU Terminal Tidy 1.0.1 · 2026-12-29 · FURU**

## Question / 問い

Can a desktop utility remove a quiet helper window without taking its job down or concealing an interactive session? We separate process classification, window identity and a reversible visibility change. / 補助窓を片づけながら、背後の処理と人が操作する端末を守れるか。処理の分類、窓の特定、元に戻せる表示変更を分けて考えます。

![Decision flow / 判定](decision.png)

## Method / 手法

1. A WinForms timer schedules scans at 400 ms. The timer stops during each scan. Only pending visible console hosts cause a WMI process snapshot. A known window gets up to six attempts. The scan duration adds to the interval. / タイマーの設定は400ミリ秒。走査中は停止し、新たに判定する端末がある場合だけWMIでプロセスを列挙します。同じ窓の候補探索は最大6回で、実際の間隔には走査時間も加わります。
2. A parent created later than its child is discarded. A missing parent alone is insufficient. Executable location, type, launch arguments for selected runtimes, shell exclusions and user exceptions constrain selection. The timestamp check has one-second resolution. / 子より新しい親は候補から外します。親が消えたことだけでは決めず、配置先・種類・一部の実行環境の引数・シェルや利用者の除外条件を照合します。生成時刻の比較は秒単位です。
3. AttachConsole temporarily joins the client. For a pseudoconsole the root owner of the returned window is a candidate. Recheck the client ID and window before minimizing. Windows Terminal must expose one tab and one document via UI Automation. Unknown layouts remain visible. / 一時的にコンソールに参加し、擬似コンソールでは得られた窓のルート所有者を候補にします。最小化前に再照合し、Windows TerminalではUI Automationでタブと文書が各1個と分かる場合に限定します。
4. A quiet console has only the client and the observer attached, and the cursor at (0,0). Recheck after asynchronous minimization, mark the window and request hiding. A queued request is not a visibility measurement. / 接続者が対象と観測側だけで、カーソルが原点にあることを調べます。非同期の最小化後に条件を再確認し、印を付けて非表示を要求します。要求の受理と実際の表示状態は別です。
5. Every third scan of a hidden helper rechecks the console. Loss of the quiet condition requests restoration. A user-restored window is considered handled. / 収納した窓は3走査ごとに再判定します。条件が崩れれば再表示し、利用者が戻した窓も処理済みとします。

## Observation / 観測

![Four traces / 4窓の観測](trace.png)

Windows 11 Pro x64, build 26300. Four independent classic console test processes, 26 nominal half-second observations each. The probe calls IsWindowVisible, IsIconic and GetProp in its own process. The helper with delayed output writes seven characters at sample 14. / Windows 11 Pro x64、ビルド26300。独立した従来型コンソール4個から、約0.5秒間隔で各26回、自分自身の可視状態・最小化・管理用の印を記録。途中出力の窓は14回目の観測直前に7文字を書き込みます。

The two helpers first reported hidden at sample 5. The delayed one returned at sample 15. Both controls stayed visible for 26 samples. Each job produced all 26 observations, including while hidden. / 2つの補助窓は5回目に初めて収納を記録し、途中出力の窓は15回目に表示に戻りました。対照の2窓は全26回で表示。収納中を含め4処理とも最後まで記録しました。

## Limits and replication / 限界と追試

One trace cannot estimate false-positive rates. Manual is a control executable, not a human session. A printed prompt models cursor movement, not a blocking read. The test does not cover every Windows Terminal version, split pane, elevated session or reboot. A program can redraw at the origin, and a background log can trigger restoration. / 1回の観測から誤判定率は求められません。手動相当は対照用の実行ファイルです。プロンプトは文字出力による移動を模擬し、入力待ちそのものは測っていません。各版のWindows Terminal、分割ペイン、管理者端末、再起動を網羅していません。原点への再描画を見逃す場合や、ログで復帰する場合があります。

To repeat in an isolated standard-user session, start Tidy, then run the following from the extracted root in cmd.exe. Use a fresh directory for each run. The test requires classic ConsoleWindowClass. Inspect the four text files after 15 seconds. / 隔離した標準ユーザー環境で本体を起動し、展開先からコマンドプロンプトで実行します。毎回新しいフォルダーを使用し、従来型コンソールで15秒後の4ファイルを確認してください。

~~~cmd
set "Q=%LOCALAPPDATA%\TidyTest-%RANDOM%"
mkdir "%Q%"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe /platform:x64 /out:"%Q%\Launch.exe" tools\Probe.cs
for %i in (QuietHelper PromptWorker Manual InputHelper) do copy "%Q%\Launch.exe" "%Q%\%i.exe"
"%Q%\Launch.exe" launcher QuietHelper PromptWorker Manual InputHelper
~~~

[Process policy / 判定コード](../src/Policy.cs) · [Window lifecycle / 表示制御](../src/Tidy.cs) · [Probe / 観測コード](../tools/Probe.cs)

## Applying updates / 本体の更新

[The updater](../src/Updates.cs) checks a fixed GitHub path in a background task. A pinned RSA public key verifies the product, three-part version and SHA-256 digest. Only a higher version can trigger an EXE download. The application checks the staged assembly version and digest, then replaces the executable in its own directory with File.Replace. The previous image remains available for recovery. / [更新処理](../src/Updates.cs)は固定したGitHubのパスをバックグラウンドで確認します。内蔵したRSA公開鍵で製品名・3要素の版番号・SHA-256の署名を検証します。新版のみ取得し、保存後の版とハッシュを照合して同じフォルダーで差し替え、旧版を復旧用に残します。

An idle instance waits for its successor to initialize before releasing the session mutex. If the successor cannot signal readiness, the running instance attempts to restore the previous file. With hidden windows the switch is deferred until restart. A Windows trial using a local feed advanced a test build to 1.0.1. [Checks](../tools/UpdateTests.cs) cover altered metadata, modified bytes, unavailable data and version ordering. / 自動再起動時は新版の初期化通知を受けてから旧版が終了し、新版が常駐を引き継ぎます。通知が届かなければ旧版ファイルの復旧を試みます。窓を収納中なら切替は次回起動時です。Windowsのローカル試験では試験版から1.0.1への移行を確認しました。改変、取得失敗、版の新旧は[試験コード](../tools/UpdateTests.cs)で判定します。

## Maintaining the feed / 更新情報の作成

Update VERSION and AssemblyVersion together, run build.cmd, then run tools/SignUpdate.ps1 on the signing machine. The script requires the existing non-exportable Windows user key matching the public key in the application. Regenerate SHA256SUMS.json last. Ship the EXE and update.txt in the same commit. Rebuilding changes the binary and invalidates the previous signature. / VERSION と AssemblyVersion をそろえて build.cmd を実行し、署名用PCで tools/SignUpdate.ps1 を実行します。本体の公開鍵と一致する、エクスポート不可の既存のWindowsユーザー鍵が必要です。最後に SHA256SUMS.json を作り直し、EXE と update.txt は同じコミットに入れます。再ビルドした場合は署名も作り直します。

Run the following from the root of a fresh package in cmd.exe before rebuilding. / 展開直後のフォルダーで、再ビルドする前に次のコマンドで署名と異常系を確認できます。

~~~cmd
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
"%FX%\csc.exe" /nologo /target:exe /platform:x64 /codepage:65001 /main:Tidy.UpdateTests /out:"%TEMP%\TidyChecks.exe" /r:"%FX%\WPF\UIAutomationClient.dll" /r:"%FX%\WPF\UIAutomationTypes.dll" /r:"%FX%\WPF\WindowsBase.dll" src\*.cs tools\UpdateTests.cs
"%TEMP%\TidyChecks.exe"
~~~
