# Reversible console management on Windows / Windowsのコンソールを元に戻せる形で整理する

**FURU Terminal Tidy 1.0.0 · 2026-12-29 · FURU**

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
