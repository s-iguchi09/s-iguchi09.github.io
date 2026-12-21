# 筆者のメモ（筆者の経験の書き方と題材の一覧）

記事に「筆者のメモ」として、筆者が自作のアプリケーションで同じ方法を使っていることや、開発で出会った場面を書くための決まりと、根拠にできる題材の一覧である。
経験は AI が作れないため、根拠のある内容だけを書く。

---

## 1. 根拠にできるもの

筆者のメモに書いてよいのは、次のどちらかで確かめた事実だけである。

- **自作のアプリケーションのコード:** 次の 5 つのリポジトリ（どれも `s-iguchi09` の GitHub で公開）。
  - FlatFileList（ファイル一覧の DataGrid のアプリケーション）
  - TreePaste（タスクトレイに常駐するアプリケーション）
  - WPFMessageBoxSampleCreator（`MessageBox` の表示を試すアプリケーション）
  - WPFStandardControlDemoApp（本サイトの WPF 標準コントロールデモアプリ）
  - StashLaunch（タスクトレイに常駐し、ホットキーで呼び出すランチャー）。2026-12-21 に公開し、常駐の部分を `main` に入れた（§5.10 と §5.11 の試作は入っていない）。まだ開発の途中で、ランチャーとしての機能はこれから作る
- **筆者の答え:** 筆者に聞いて得た、開発で出会った場面。

コードを根拠にするときは、書く時点のコードを読み、記事が扱う方法と同じであることを確かめる。
下の一覧は確かめた時点のものであり、コードが変わっていることがある。

---

## 2. 書き方

- **置き場所:** 最初の `##` 見出しの直後に、引用で置く（導入文に入れると文の数の上限を超えるため。HTML の囲みは lint と記事の検査に掛かる）。
- **書式:** 日本語は `> **筆者のメモ：**`、英語は `> **Author's note:**` の行で始め、本文の行も `>` と空白 1 つで始める。
- **文体:** 日本語は主語「筆者は」を付けない常体にする（例: 「自作の FlatFileList では、…している。」）。英語は「FlatFileList, the author's own app, …」の形にし、ran into のような会話的な表現を避ける。
- **範囲:** 記事が扱う方法と同じものだけを書く。アプリが記事の扱わない方法を使っている部分は書かない。
- **膨らませない:** 根拠に無い失敗談・時期・効果を足さない。アプリの名前と、そこで何をしているかの 1〜2 文にとどめる。

---

## 3. メモを入れた記事

| 記事（slug） | 根拠 |
|---|---|
| `wpf-fluent-design-with-systemcolors` | 筆者の答え（TreePaste と FlatFileList に Fluent を当てた） |
| `wpf-datatemplate-parent-datacontext-binding` | 筆者の答えと FlatFileList のコード |
| `wpf-combobox-itemssource-patterns` | 筆者の答え |
| `wpf-datagrid-sorting` | 筆者の答え |
| `wpf-selectable-readonly-text-display` | 筆者の答え |
| `csharp-natural-sort-strcmplogicalw-icomparer` | FlatFileList のコード |
| `wpf-datagrid-sort-reset` | FlatFileList のコード |
| `wpf-fluent-textbox-hide-clear-button` | FlatFileList のコード |
| `wpf-fluent-theme-custom-style-not-applied` | FlatFileList のコード |
| `wpf-application-not-exiting-shutdownmode-threads` | TreePaste と FlatFileList のコード |
| `wpf-relaycommand-canexecute-not-updating` | TreePaste のコード |
| `wpf-observablecollection-cross-thread-update` | FlatFileList のコード |
| `wpf-collectionviewsource-filter-not-refreshing` | FlatFileList のコード |
| `wpf-radiobutton-enum-binding` | FlatFileList のコード |
| `wpf-textbox-updatesourcetrigger-binding-timing` | FlatFileList のコード |
| `wpf-staticresource-vs-dynamicresource` | FlatFileList のコード |
| `wpf-fluent-thememode-runtime-switch` | FlatFileList と TreePaste のコード |
| `wpf-datagridcolumn-binding-not-working-bindingproxy` | FlatFileList のコード |
| `wpf-unhandled-exception-dispatcher-task-thread` | TreePaste と FlatFileList のコード（修正前に終了したことは FlatFileList の PR #8 で再現） |
| `wpf-validation-error-not-displayed` | FlatFileList のコード |
| `wpf-nested-scrollviewer-mousewheel` | TreePaste のコード |

`wpf-tray-contextmenu-close-on-focus-loss` は、本文の「根拠: TreePaste での事象と実測」の節で TreePaste を扱っているため、メモを置いていない。

---

## 4. まだ記事の無い題材

自作のアプリケーションのコードにあり、まだ記事になっていない題材である（2026-12-14 に各リポジトリの main で確かめた）。
新しい記事の題材を選ぶときの候補にし、記事にするときは §2 に従って筆者のメモを置く。
記事にしたら、この表から §3 へ移す。

| 題材 | アプリと箇所 | メモに書ける事実 |
|---|---|---|
| `TextBox` のプレースホルダーを添付プロパティで出す | FlatFileList `Helpers/TextBoxHelper.Placeholder.cs` | 日時で絞り込む入力欄に、入力の形式をプレースホルダーとして出している |
| マウスホイール 1 回で `ItemsControl` を 1 行ずつスクロールする | FlatFileList `Behaviors/LineWheelScrollBehavior.cs`・`AboutWindow.xaml` | ホイールの向きに応じて `ScrollViewer.LineUp` と `LineDown` を呼ぶ Behavior を、ライセンス一覧の `ListBox` に付けている |
| `DataGrid` で表示中の行を求め、その行を優先して処理する | FlatFileList `Behaviors/DataGridVisibleItemsBehavior.cs`・`Datas/LastSaveTimeLoader.cs` | 表示中の行の前回保存日時を優先して読み込んでいる |
| Behavior でフォルダー選択ダイアログを開き、選んだパスをバインドする | FlatFileList `Behaviors/FolderSelectBehavior.cs` | 検索するフォルダーを選ぶボタンに付けている |
| ドキュメントの「前回保存日時」を Windows プロパティシステム（`IPropertyStore`）から読む | FlatFileList `Utilities/Shell32/DocumentDateSavedReader.cs` | `System.Document.DateSaved` を読み出している |
| エクスプローラーのプロパティダイアログを開く（`SHObjectProperties`） | FlatFileList `Utilities/Shell32/ShellObjectProperties.cs` | 一覧のファイルやフォルダーのプロパティを開くのに使っている |
| ユーザー設定を JSON で、一時ファイルに書いてから置き換えて保存する | FlatFileList `Utilities/UserSettingsStore.cs` | 書き込み途中の異常終了でファイルが壊れないようにしている |
| `Popup` の開閉を Behavior で操作する | FlatFileList `Behaviors/PopupBehavior.cs` | 日時の比較条件を選ぶポップアップを、選んだときに閉じている |
| グローバルホットキーを `RegisterHotKey` で登録する | TreePaste `Infrastructure/Win32Api.cs`・`Views/MainWindow.xaml.cs` | ホットキーを登録し、ウィンドウメッセージのフックで `WM_HOTKEY` を受けている |
| `Mutex` で多重起動を防ぐ | TreePaste `App.xaml.cs` | 名前付きの `Mutex` で 2 つ目の起動を止めている |
| `TreeView` のチェックボックスを親子で連動させる | TreePaste `Models/FileTreeItem.cs` | 子へ同じ値を伝え、親の値を子から決め直している（`bool?`） |
| アクティブなエクスプローラーのフォルダーのパスを取得する（COM） | TreePaste `Services/ExplorerHelper.cs` | アクティブなエクスプローラーのフォルダーのパスを取得している。起動時に COM のウォームアップも行っている |
| `MessageBox.Show` のボタン・アイコン・オプションの組み合わせと戻り値 | WPFMessageBoxSampleCreator `Features/MessageBoxSampleCreator/` | 組み合わせを画面で選び、`MessageBox.Show` で表示を確かめるアプリを作っている |
| 選択した項目まで `ScrollIntoView` でスクロールする（`Dispatcher` の `Background` 優先度で遅らせる） | WPFStandardControlDemoApp `Common/Behaviors/ScrollIntoViewBehavior.cs` | `ListBox` と `DataGrid` の選択項目を表示範囲へスクロールしている |
| フォーカスを受けた `TextBox` の文字を全選択する | WPFStandardControlDemoApp `Common/Behaviors/TextBoxSelectAllBehavior.cs` | 添付プロパティで有効・無効を切り替えている |
| 数値だけを受け付ける `TextBox` を型付きのプロパティと同期する | WPFStandardControlDemoApp `Common/Behaviors/Bases/TextBoxNumberInputBehaviorBase.cs` と派生 | `int`・`long`・`float`・`double`・`decimal` ごとの Behavior を用意している |
| `DataGrid` の行をドラッグで移動する | WPFStandardControlDemoApp `Common/Behaviors/DataGridRowMoveBehavior.cs` | ドラッグの開始を `SystemParameters.MinimumHorizontalDragDistance` などで判定している |
| ViewModel からの通知でウィンドウを閉じる | WPFStandardControlDemoApp `Common/Behaviors/WindowCloseBehavior.cs` | 通知を受けて `Window` を閉じる Behavior を使っている |
| `Alt` を含むホットキーで呼び出した直後の 1 文字目が消える（`SC_KEYMENU`） | StashLaunch `Shell/LauncherWindowService.cs`・§5.1 | `WM_SYSCOMMAND` の `SC_KEYMENU` を握りつぶし、呼び出し直後の英字と日本語 IME の 1 文字目が消えないようにしている |
| WPF のウィンドウに Acrylic を付ける（`DWMWA_SYSTEMBACKDROP_TYPE`）と、単色になる条件 | StashLaunch `Shell/MainWindow.xaml`・`Shared/Interop/Dwmapi.cs`・§5.2 | 枠なしのウィンドウに Acrylic と角丸を付けている。`ResizeMode` は `CanResize` のまま枠の幅を 0 にしている |
| 隠したウィンドウを DWM の cloak で見えなくしたまま表示しておき、呼び出しを速くする | StashLaunch `Shell/LauncherWindowService.cs`・§5.3 | 起動時に見えない状態で一度表示し、呼び出しでは cloak を外して前面に出すだけにしている |
| ホットキーからウィンドウが画面に出るまでを、外から実際の入力で測る | StashLaunch `tests/StashLaunch.ShellVerifier`・§5.4 | `SendInput` でホットキーを押し、前面の窓と画面の色の変化を見て時間を測っている |
| 別の仮想デスクトップで呼び出すと、ウィンドウのあるデスクトップへ切り替わる（`WS_EX_APPWINDOW`） | StashLaunch `Shell/LauncherWindowService.cs`・§5.5 | `ShowInTaskbar` を使わず、`WS_EX_TOOLWINDOW` を付けて `WS_EX_APPWINDOW` を外している |
| 窓のフックで `WM_CLOSE` を握りつぶすと、`Application.Shutdown` で終了できない | StashLaunch `Shell/LauncherWindowService.cs`・§5.13 | `Alt + F4` で隠す処理を `Closing` イベントで行い、終了時は WPF に閉じさせている |
| 2 つ目の起動で、1 つ目のウィンドウを前面に出す（`AllowSetForegroundWindow`） | StashLaunch `Shell/SingleInstanceGuard.cs`・§5.6 | 名前付きの `Mutex` で判定し、2 つ目が 1 つ目に前面に出る権利を譲ってからメッセージを送っている |
| `RegisterHotKey` の失敗を知らせ、設定ファイルでキーを変えられるようにする | StashLaunch `Shell/ShellController.cs`・`Shell/HotkeyGesture.cs`・§5.7 | 登録できないときはトレイのお知らせで知らせ、`settings.json` のキーを読み直す |
| `Enum.TryParse` が数字の文字列や未定義の値、カンマ区切りの名前でも成功する | StashLaunch `Shell/HotkeyGesture.cs`・§5.14 | 「Alt+5」の「5」を `Key.D5` へ直し、数字だけの名前、未定義の値、カンマを含む名前を断っている |
| 日付を書式に埋め込むと、利用者の暦でファイル名が変わる（`InvariantCulture`） | StashLaunch `Shared/Logging/FileLoggerProvider.cs`・§5.14 | ログのファイル名の日付を `CultureInfo.InvariantCulture` で作り、古いログを消す側の解析と揃えている |
| `StreamWriter.Dispose` が書き出しの失敗で例外を投げる | StashLaunch `Shared/Logging/FileLoggerProvider.cs`・§5.14 | 閉じる前に参照を手放し、終了時の `IOException` を握りつぶしている |
| 窓のタイトルで探した相手に `AllowSetForegroundWindow` を渡す危うさ | StashLaunch `Shell/SingleInstanceGuard.cs`・§5.14 | 同じタイトルの窓を `FindWindowExW` で順に調べ、実行ファイルの名前が自分と同じプロセスの窓にだけ、前面に出る権利を渡している |
| `Win + Ctrl + F4` で仮想デスクトップを閉じると左隣へ移り、元のデスクトップへ戻れない | StashLaunch `tests/StashLaunch.ShellVerifier/VerifierWindow.cs`・§5.15 | 閉じた後に戻れていなければ、検証窓を前面に出して元のデスクトップへ切り替えている |
| エクスプローラーの UI スレッドで名前付きパイプへ同期で書くと止まる（`IExplorerCommand.Invoke`） | StashLaunch `StashLaunch.ShellExtension/StashCommand.cs`・§5.14 | パスへの変換だけを呼び出し元で行い、接続と送信は `Task.Run` で別のスレッドへ移して 3 秒の期限を付けている |
| トレイのアイコンを置けていないときのお知らせを取りこぼさない（`Shell_NotifyIcon` の `NIM_MODIFY`） | StashLaunch `Shell/TrayIconService.cs`・§5.14 | 出せなかったお知らせを保持し、`TaskbarCreated` でアイコンを置けたときに出し直している |
| `SendInput` の `INPUT` 構造体を 32 ビットと 64 ビットで正しく宣言する | StashLaunch `tests/StashLaunch.ShellVerifier/Native.cs`・§5.14 | 共用体だけを `LayoutKind.Explicit` にし、大きさと並びを実行環境に任せている |
| JSON の `null` がプロパティの既定値を上書きする（`System.Text.Json`） | StashLaunch `Features/Settings/SettingsStore.cs` | `null` と書かれた項目と、中身が `null` だけのファイルを既定値に戻している。壊れたファイルは消さずに残す |
| Windows Forms を使わずに `Shell_NotifyIcon` でトレイアイコンとお知らせを出す | StashLaunch `Shell/TrayIconService.cs`・§5.8 | `NOTIFYICON_VERSION_4` で選択と右クリックを受け、`TaskbarCreated` でアイコンを置き直している |
| WPF アプリで `Host.CreateEmptyApplicationBuilder` を使い、自作のファイルロガーをつなぐ | StashLaunch `Shell/ShellHost.cs`・`Shared/Logging/FileLoggerProvider.cs` | ホスト既定の構成とコンソールのログを使わず、1 日 1 ファイルのログを 14 日分残している |
| Native AOT のコンパイラーの版を上げる（NU1903） | StashLaunch `StashLaunch.ShellExtension.csproj`・§5.9 | `RuntimeFrameworkVersion` で 10.0.16 にし、脆弱性の警告を消している |
| C# だけでエクスプローラーの右クリックメニュー（`IExplorerCommand`）を作る | StashLaunch `StashLaunch.ShellExtension/`・§5.10 | `GeneratedComInterface` で書いた DLL を Native AOT で出力している |
| ウィンドウの外へのドラッグを、受け側にデータを渡さずに検出する | StashLaunch の試作・§5.11 | アプリ専用のデータ形式でドラッグし、離した位置で外かどうかを判定している |
| 別のプロセスのウィンドウの IME を切り替える（`WM_IME_CONTROL`） | StashLaunch `tests/StashLaunch.ShellVerifier`・§5.12 | 検証で、ランチャーと検証窓の IME をひらがな入力に切り替えている |
| コンバーターをマークアップ拡張として書き、連結する | WPFStandardControlDemoApp `Common/MarkupConverterBase.cs`・`Common/Converters/ValueConverterGroup.cs` | `MarkupExtension` と `IValueConverter` を兼ねる基底クラスと、コンバーターを順に適用するクラスを作っている |

---

## 5. StashLaunch で確かめた事象

StashLaunch の開発で、実際に確かめた事象である（2026-12-20〜2026-12-21）。
数字はこの PC で測ったもので、記事に使うときは同じ条件を書き添える。

- **環境:** Windows 11 Pro 10.0.26300、.NET SDK 10.0.402（ランタイム 10.0.13）、Intel UHD Graphics 620（60Hz）、画面 2 枚（2560×1440 と 1920×1080、どちらも拡大率 100%）。
- **未確認の点**は、そのまま「未確認」と書く。記事にする前に確かめ直す。

### 5.1 `Alt` を含むホットキーの直後に 1 文字目が消える

- `RegisterHotKey` で `Alt + Space` を登録し、押した直後に英字や日本語を打つと 1 文字目が消えた。キーを離すときに `Alt` 単独の操作とみなされ、システムメニューを開く `WM_SYSCOMMAND`（`SC_KEYMENU`）が届くため。
- 試作での実測: 対策前は英字「abc」を打って「bc」になり、成功 2/10。日本語 IME で「か」を打つと「あ」になり、0/10（打つまでの待ち 0ms・50ms・150ms のどれでも 0/10）。
- 対策: 窓のフックで `WM_SYSCOMMAND` のうち `(wParam & 0xFFF0) == 0xF100` を処理済みにする。対策後は英字 10/10、日本語 IME 10/10（待ち 0ms と 150ms）。
- StashLaunch（`Alt + Shift + Space`）での実測: 英字 10/10、日本語 IME 20/20。ときどき 1 回だけ失敗し、文字が元の窓に入っていた。ホットキーと文字を 1 回の `SendInput` でまとめて送ったため、ランチャーが前面になる前に届いたもので、`SC_KEYMENU` とは別の原因である。前面が切り替わってから打つよう道具を直した後は、2 回とも英字 10/10、日本語 IME 20/20。

### 5.2 Acrylic が単色になる条件

- `DwmSetWindowAttribute` で `DWMWA_SYSTEMBACKDROP_TYPE`（38）を 3（Acrylic）にしても、`ResizeMode="NoResize"` だと単色になった（試作で確認）。
- 効いた組み合わせ: `WindowStyle="None"`、`ResizeMode="CanResize"`、`WindowChrome`（`GlassFrameThickness="-1"`、`ResizeBorderThickness="0"`、`CaptionHeight="0"`）、`Background="Transparent"`、`HwndSource.CompositionTarget.BackgroundColor` を透明。角丸は `DWMWA_WINDOW_CORNER_PREFERENCE`（33）を 2。
- ウィンドウが非アクティブの間は単色になる。Windows の仕様である。
- `WS_EX_TOOLWINDOW` を付けても Acrylic と角丸は効いた（スクリーンショットで確認）。

### 5.3 cloak で見えなくしたまま表示しておく

- 試作: 起動時に `DWMWA_CLOAK`（13）で見えない状態のまま一度表示しておくと、初回の表示が 449ms から 193ms に縮んだ。
- StashLaunch: 隠すときは cloak を掛けてからいったん `Hide` し（フォーカスが元の窓へ戻る）、すぐ見えないまま `Show` し直す。呼び出しは cloak を外して前面に出すだけにした。初回の表示は 98〜116ms。
- 起動から窓の用意ができるまで 1.2〜1.4 秒（Release ビルド）。

### 5.4 ホットキーから画面に出るまでの時間と、その測り方

- 測り方: 検証窓を縞模様にして背後に置き、`SendInput` でホットキーを押してから、①前面の窓がランチャーになるまで、②検証窓の中央の色が変わるまで（`GetPixel`）を測った。50 回連続で、隠し方はホットキー・`Esc`・ほかの窓のクリックを順に使った。
- 結果（最後の修正の後に 3 回）: 前面になるまで中央値 39〜40ms、95% 値 52〜67ms。画面に出るまで中央値 81〜85ms、95% 値 93〜101ms。100ms 以内は 50/50、47/50、49/50。フォーカス失敗と、隠したあと元の窓へ戻らなかったのは 3 回とも 0/50。
- PR のレビューへの対応の後（2026-12-21、2 回）: 前面になるまで中央値 41〜42ms、95% 値 54〜97ms。画面に出るまで中央値 87〜92ms、95% 値 100〜107ms。100ms 以内は 47/50 と 43/50。フォーカス失敗と元の窓へ戻らなかったのは 2 回とも 0/50。較正の中央値は 2 回とも 41ms。
- 本体のログで見た内訳: 押してから `WM_HOTKEY` を受けるまで中央値 7ms、表示の処理 20ms（うち `Activate` が 17ms）、処理を終えるまで 28ms 前後。
- 較正: 検証窓が自分の四角の色を変えてから `GetPixel` で読み取れるまで、中央値 41ms、95% 値 53〜63ms。画面に出るまでの数字のうち、この程度は WPF の描画・DWM の合成・読み取りの遅れである。
- 落とし穴: 画面の 1 点を `GetPixel` で読むと 1 回ごとに 1 フレーム近く待たされる。ランチャーが自分で「表示した」と報告する測り方より、数字が大きく出る。
- 落とし穴: ホットキーと文字を 1 回の `SendInput` で送ると、前面が切り替わる前に文字が元の窓へ届くことがある（§5.1）。
- 試して戻したこと: cloak を外すのを `Activate` より先にしても、画面に出るまでの時間は変わらず（中央値 76ms、95% 値 119ms）、1 文字目の取りこぼしと、元の窓へ戻らない 1 回が出た。
- 修正前（`WS_EX_APPWINDOW` が残り、呼び出しのたびに Acrylic を設定し直していた頃）の 2 回は、画面に出るまで中央値 79〜95ms、95% 値 100〜113ms だった。

### 5.5 別の仮想デスクトップで呼び出すと、ウィンドウのあるデスクトップへ切り替わる

- 事象: 隠している間も表示したままの窓を、新しく作った仮想デスクトップで呼び出すと、窓のある元のデスクトップへ切り替わった。
- 1 回目: `ShowInTaskbar="False"` の窓（WPF が隠れた親の窓を付ける）で、`Hide` と `Show` をし直しても移らなかった。
- 2 回目: `ShowInTaskbar` を使わず、`WS_EX_TOOLWINDOW` を足して `IVirtualDesktopManager.MoveWindowToDesktop` で移そうとしたが、移せず切り替わった。作ったばかりの空のデスクトップでは、前面の窓がどのデスクトップにも属さず、移す先の ID を得られなかった。
- 原因: 拡張スタイルに WPF が付ける `WS_EX_APPWINDOW`（`0x40000`）が残っていた（実際の値は `0x40188`）。`WS_EX_TOOLWINDOW` を足しても、`WS_EX_APPWINDOW` があると窓はデスクトップに属する。
- 対策: `WS_EX_APPWINDOW` を外した（`0x188`）。新しいデスクトップで呼び出しても切り替わらずに出て、フォーカスが入った（3 回とも）。
- `IsWindowOnCurrentVirtualDesktop` は初回 21.9ms、2 回目から平均 0.125ms だった。

### 5.6 2 つ目の起動で 1 つ目のウィンドウを前面に出す

- 名前付きの `Mutex`（`Local\` 付き）で判定し、2 つ目は 1 つ目の受信用の窓をタイトルで探して、`AllowSetForegroundWindow` で前面に出る権利を譲ってから、`RegisterWindowMessage` のメッセージを送る。
- 窓はタイトルだけでなく、窓のプロセスの実行ファイルの名前が自分と同じかでも確かめる（§5.14）。フォルダーまで比べると、置き場所の違う StashLaunch.exe（更新の前後など）どうしで頼めなくなるため、名前だけにした。同じ名前の偽物は見分けられない。
- 1 つ目に頼めなかったとき（1 つ目が終わる途中など）は、もう一度だけ自分が 1 つ目になれるかを試す。
- 実測: 1 つ目の窓が前面に出て検索欄にフォーカスが入り、2 つ目は終了した。
- 受信用の窓は `HwndSource` で作った見えない窓。`TaskbarCreated` のようなブロードキャストを受けるため、メッセージ専用（`HWND_MESSAGE`）にはしていない（`TaskbarCreated` の受信は未確認）。

### 5.7 ホットキーの競合

- `RegisterHotKey` に窓を渡さず（0）登録を試すと、そのキーが空いているかを確かめられる。この PC では `Ctrl + Alt + Space` と `Win + Alt + Space` が使用中、`Alt + Space` と `Alt + Shift + Space` は空きだった。
- PowerToys の既定キー（設定ファイルで確認）: PowerToys Run が `Alt + Space`、コマンドパレットが `Win + Alt + Space`。PowerToys Run を有効にしていると `Alt + Space` が競合する。
- 使用中のキーを設定したときは、`RegisterHotKey` が `false` を返し、ログとトレイのお知らせで知らせることを確かめた。

### 5.8 `Shell_NotifyIcon` で作るトレイアイコン

- `NOTIFYICON_VERSION_4` にすると、左クリックが `NIN_SELECT`、右クリックが `WM_CONTEXTMENU`（`wParam` にカーソルの座標）で届く。
- メニューは `TrackPopupMenuEx` の `TPM_RETURNCMD` で出す。出す前に `SetForegroundWindow` を呼ばないと、メニューの外をクリックしても閉じない（既存記事 `wpf-tray-contextmenu-close-on-focus-loss` と同じ理屈）。
- 実測: 選択の通知を送ると窓が出た。メニューの「終了」で、終了コード 0 で終わった（§5.13 の修正の後）。
- 落とし穴: 検証でメニューの窓を `#32768` で探すと、見えないメニュー窓を拾う。このクラスの窓は常に 1 つ隠れて存在するため、`IsWindowVisible` で絞る。

### 5.9 Native AOT のコンパイラーの版を上げる

- .NET SDK 10.0.402 は Native AOT のコンパイラーに 10.0.13 を選び、既知の脆弱性の警告（NU1903）が出る。
- `<PackageReference Include="Microsoft.DotNet.ILCompiler" Version="10.0.16" />` を足すと、publish が「The PrivateSdkAssemblies ItemGroup is required for _ComputeAssembliesToCompileToNative」で失敗し、明示の参照を消すよう警告も出た。
- `<RuntimeFrameworkVersion>10.0.16</RuntimeFrameworkVersion>` にすると、コンパイラーとランタイムのパックが 10.0.16 になり、警告なしで DLL の出力まで成功した。publish には Visual Studio の C++ ビルドツールが要り、`vswhere.exe` のあるフォルダーを PATH に足して成功した。

### 5.10 C# だけで作るエクスプローラーの右クリックメニュー

- `IExplorerCommand` と `IClassFactory` を `GeneratedComInterface` / `GeneratedComClass` で書き、`DllGetClassObject` と `DllCanUnloadNow` を `UnmanagedCallersOnly` で公開した DLL を Native AOT で出力する。C++ のコードは要らなかった。
- 試作: パッケージ（`windows.fileExplorerContextMenus` と `windows.comServer`）を開発者モードで署名なしで登録し、Windows 11 の最初のメニューに項目が出た。ファイル、フォルダー、複数選択のパスが名前付きパイプで届いた。
- Native AOT の DLL は途中で外せないため、`DllCanUnloadNow` は常に `S_FALSE` を返す。

### 5.11 ウィンドウの外へのドラッグを検出する

- 試作: アプリ専用のデータ形式（`new DataObject("StashLaunch.Item", ...)`）で `DoDragDrop` すると、外で離しても受け側にはファイルも文字列も渡らなかった（受け側の `DragEnter` では `FileDrop` も `UnicodeText` も `False`）。
- `DoDragDrop` が返ったあとにカーソルの位置と窓の範囲を比べ、外で離したか、窓の中で離したかを区別できた。`QueryContinueDrag` の `EscapePressed` で、`Esc` での取り消しも区別できた。3 つとも戻り値の効果は `None`。

### 5.12 別のプロセスのウィンドウの IME を切り替える

- `ImmGetDefaultIMEWnd` で得た IME の窓へ `WM_IME_CONTROL`（`0x0283`）を送る。`IMC_SETOPENSTATUS`（6）でオンとオフ、`IMC_SETCONVERSIONMODE`（2）に `0x19` でローマ字入力のひらがな、`IMC_GETOPENSTATUS`（5）で状態を読む。
- 実測: 検証の 30 回で、ランチャー側の IME の状態が狙いと食い違ったのは 0 回。

### 5.13 窓のフックで `WM_CLOSE` を握りつぶすと、`Application.Shutdown` で終了できない

- 事象: `Alt + F4` で窓を閉じずに隠すため、`HwndSource` のフックで `WM_CLOSE` を処理済みにしていた。トレイのメニューで「終了」を選び `Application.Shutdown` を呼ぶと、アプリが終わらなかった。
- 原因: `Application.Shutdown` は開いている窓を閉じるときに `WM_CLOSE` を送る。フックが握りつぶすため窓が閉じず、`WM_CLOSE` が 1ms ほどの間に何度も届き続けた（ログで確認）。
- 対策: フックをやめ、`Window.Closing` で `e.Cancel = true` にして隠す。`Application.Shutdown` で閉じるときは WPF が取り消しを無視するため、終了は妨げない（ログオフでの終了は未確認）。
- 実測: `Alt + F4` で隠れるだけでアプリは残り、もう一度呼び出せた。トレイの「終了」では終了コード 0 で終わった。

### 5.14 コードレビューで見つかった落とし穴と、その再現

CodeRabbit のレビュー（CLI と PR、2026-12-21）で指摘され、コードで対処したもの。別の小さなプログラムで再現を確かめた（.NET 10、Windows 11 10.0.26300。32 ビットは .NET 9 の x86 で実行）。

- **`Enum.TryParse` とカンマ（再現した）:** `Enum.TryParse<Key>("A,B", true, out var key)` は成功し、`key` は `Key.B`（45）になった。`Key.A` は 44、`Key.B` は 45 で、OR した 45 が定義済みのため `Enum.IsDefined` も `true`。設定の「Ctrl+A,B」が「Ctrl+B」と読まれる。カンマを含む名前を先に断った（単体テストを追加）。
- **暦とファイル名（再現した）:** `$"stashlaunch-{date:yyyyMMdd}.log"` は、`th-TH` で `stashlaunch-25691221.log`（仏暦 2569 年）になった。`ja-JP` に `JapaneseCalendar` を設定すると `stashlaunch-081221.log`（令和 8 年）になり、`InvariantCulture` の `yyyyMMdd` では読み直せなかった。`ja-JP` の既定（西暦）では `20261221`。作る側も `InvariantCulture` にした。
- **`StreamWriter.Dispose` の例外（模擬で再現した）:** 書き込みはためて、書き出しで `IOException` を投げるストリーム（ディスクが一杯の `FileStream` の模擬）で、`StreamWriter.Dispose` も `IOException` を投げた。そのあと同じ `StreamWriter` に書くと `ObjectDisposedException` になった。`_writer = null` を `Dispose` の後に書いていると、閉じたものが残る。実際のディスクが一杯の状態では未確認。
- **`FindWindow` と `AllowSetForegroundWindow`（再現した）:** 同じタイトルの窓が 2 つあるとき、`FindWindow` は後から作った方を返した。本物の窓の後に別のプロセスが同じタイトルの窓を作ると、その別のプロセスの窓が返り、前面に出る権利をそちらへ渡すことになる。窓を `FindWindowExW` で順に調べ、プロセスの実行ファイルが自分と同じかを確かめるようにした（初めはパス全体で比べたが、PR のレビューで置き場所の違う StashLaunch.exe どうしで頼めなくなると指摘され、名前だけで比べるようにした）。1 つ目に頼めなかったときに、もう一度だけ自分が 1 つ目になれるかを試すことも足した（1 つ目の終了後の起動で常駐することは確認した）。
- **`TrackPopupMenu` の後の `WM_NULL`（再現しなかった）:** `SetForegroundWindow` の後にメニューを出し、1 回目を閉じて 2 回目を出した。閉じ方は `WM_CANCELMODE`（各 1 回）とメニューの外の実際のクリック（各 2 回）。`WM_NULL` の有無にかかわらず、2 回目のメニューはすぐには閉じなかった。Microsoft の文書の手順に従って `WM_NULL` は送っている。
- **`INPUT` 構造体（再現した）:** `[StructLayout(LayoutKind.Explicit, Size = 40)]` と `FieldOffset(8)` の宣言は、64 ビットでは大きさ 40 で `SendInput` が成功した。32 ビットでは大きさ 40 のまま `SendInput` が 0 を返し、エラーは 87（`ERROR_INVALID_PARAMETER`）。外側を `Sequential`、共用体だけを `Explicit` にすると、32 ビットで大きさ 28 になり成功した（0 ピクセルのマウス移動で確認）。
- **名前付きパイプの同期の書き込み（再現した）:** 相手（バッファー 4096 バイト）が読まないパイプへ 1MB を同期の `Write` で送ると、3 秒たっても戻らなかった。`Connect` の期限（1 秒）は効かない。相手が読み始めると戻った。`IExplorerCommand.Invoke` はエクスプローラーの UI スレッドで呼ばれるので、そこで書くとエクスプローラーが止まる。パスへの変換だけを呼び出し元のスレッドで行い、接続と送信は期限付きで別のスレッドへ移した。
- **トレイのお知らせの取りこぼし（一部を再現した）:** アイコンを置く前に `NIM_MODIFY` でお知らせを出すと、`Shell_NotifyIcon` は `false`（`E_FAIL`）を返した。出せなかったお知らせを保持し、`TaskbarCreated` でアイコンを置けたときに出し直すようにした。出し直しの動きは、エクスプローラーを再起動する必要があるため未確認。

### 5.15 `Win + Ctrl + F4` で仮想デスクトップを閉じると、左隣へ移る

- 検証の道具は `Win + Ctrl + D` で新しいデスクトップを作り、確かめた後に `Win + Ctrl + F4` で閉じる。新しいデスクトップは一番右にでき、閉じると左隣へ移る。
- 元のデスクトップの右に別のデスクトップがあると、閉じた後にその別のデスクトップへ移り、元のデスクトップへ戻れなかった（検証が待ち時間切れで中断した）。
- 対策: 閉じた後に元のデスクトップへ戻れていなければ、検証窓に `SetForegroundWindow` を呼ぶ。窓のあるデスクトップへ切り替わり、元に戻った（右に空のデスクトップを置いた状態で確認）。
- 落とし穴: 作ったデスクトップを閉じる前に、元のデスクトップへ戻されてしまう不具合があると、閉じる処理が走らずに空のデスクトップが残る。`Win + Ctrl + F4` は今のデスクトップを閉じるので、元のデスクトップで送ってはいけない。デスクトップごとの窓は `IVirtualDesktopManager.GetWindowDesktopId` で数えられ、窓の無いデスクトップだけを閉じて片付けた。

### 5.16 CodeRabbit の無料枠（公開リポジトリ）で、レビューを繰り返すときの動き

2026-12-20〜21 に、公開リポジトリの PR で `@coderabbitai review` を繰り返したときに確かめたこと。

- 回数の上限: 1 回レビューを終えると、次の依頼には「Review limit reached」と「Next included review available in N minutes」が返った。N は 36〜53 分。レビュー本文には「Your plan provides up to 1 included review per hour」とあった。上限は同じリポジトリの PR どうしで共通だった（別の PR に依頼しても上限のお知らせが返った）。
- 上限のお知らせは、PR に 1 つあるコメントを書き換えて出る（新しいコメントは増えない）。待つ処理では、作成時刻ではなく更新時刻（`updated_at`）で探す必要がある。
- `auto_incremental_review: false` のリポジトリで push すると、「Review skipped」「Auto incremental reviews are disabled」というコメントが付く。依頼への返事と取り違えないように除く必要がある。
- 上限のときに、「Your included review limit is currently reached under our Fair Usage Limits Policy. This review may still proceed …」という別のお知らせが出たこともあった（このときは続けて「Review limit reached」も出て、レビューはされなかった）。
- 待ち時間が過ぎた直後の依頼に、反応が無いことが 1 回あった（約 25 分たってもレビューも上限のお知らせも出なかった）。同じ依頼をもう一度書くと、すぐにレビューが始まった。原因は未確認。
- ローカルの CLI（`coderabbit review --agent`）は、PR の上限とは別に動いた（PR が上限のときにも実行できた）。CLI の上限は未確認。
- 手順書（エージェント向けの Markdown）をレビューさせると、直した箇所のさらに細かい場合分けを指摘される流れが続いた（2 つの PR で 7 回のレビューに、毎回 1〜4 件。ローカルの CLI でも毎回 1〜2 件）。どこで止めるかは人が決める必要がある。
- 宛先が `main` 以外の PR（積み重ねた PR）は、`base_branches` に `main` だけを書いた設定では自動ではレビューされなかったが、明示の依頼ではレビューされた。下の PR をマージした後に、宛先を `main` に変えると、差分は上の PR の分だけになった（下の PR をマージコミットでマージした場合）。

