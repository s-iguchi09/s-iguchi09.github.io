# 筆者のメモ（筆者の経験の書き方と題材の一覧）

記事に「筆者のメモ」として、筆者が自作のアプリケーションで同じ方法を使っていることや、開発で出会った場面を書くための決まりと、根拠にできる題材の一覧である。
経験は AI が作れないため、根拠のある内容だけを書く。

---

## 1. 根拠にできるもの

筆者のメモに書いてよいのは、次のどちらかで確かめた事実だけである。

- **自作のアプリケーションのコード:** 次の 4 つのリポジトリ（いずれも `s-iguchi09` の GitHub で公開）。
  - FlatFileList（ファイル一覧の DataGrid のアプリケーション）
  - TreePaste（タスクトレイに常駐するアプリケーション）
  - WPFMessageBoxSampleCreator（`MessageBox` の表示を試すアプリケーション）
  - WPFStandardControlDemoApp（本サイトの WPF 標準コントロールデモアプリ）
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

`wpf-tray-contextmenu-close-on-focus-loss` は、本文の「根拠: TreePaste での事象と実測」の節で TreePaste を扱っているため、メモを置いていない。

---

## 4. まだ記事の無い題材

自作のアプリケーションのコードにあり、まだ記事になっていない題材である（2026-12-14 に各リポジトリの main で確かめた）。
新しい記事の題材を選ぶときの候補にし、記事にするときは §2 に従って筆者のメモを置く。
記事にしたら、この表から §3 へ移す。

| 題材 | アプリと箇所 | メモに書ける事実 |
|---|---|---|
| `DataGrid` の並べ替えが遅いときに、型付きの比較器を `ListCollectionView.CustomSort` に渡す | FlatFileList `Behaviors/DataGridSortResetBehavior.cs` | 既定のソートが比較のたびにプロパティパスをリフレクションで解決するため、列ごとの型付きの比較器を `CustomSort` に設定している |
| `ObservableCollection` にまとめて追加し、変更通知を 1 回（`Reset`）にする | FlatFileList `Utilities/RangeObservableCollection.cs` | 検索結果のファイルを一括で追加するコレクションとして使っている |
| `DataGrid` の列やコンテキストメニューから ViewModel へバインドする（`Freezable` の BindingProxy） | FlatFileList `BindingProxy.cs`・`MainWindow.xaml` | セルのボタンのコマンドを BindingProxy 経由でバインドしている |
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
| 外側の `ScrollViewer` へマウスホイールを転送する | TreePaste `Views/MainWindow.xaml`・`Views/MainWindow.xaml.cs` | `TreeView` の `PreviewMouseWheel` を受けて、外側の `ScrollViewer` へ `MouseWheel` を送り直している |
| アクティブなエクスプローラーのフォルダーのパスを取得する（COM） | TreePaste `Services/ExplorerHelper.cs` | アクティブなエクスプローラーのフォルダーのパスを取得している。起動時に COM のウォームアップも行っている |
| `MessageBox.Show` のボタン・アイコン・オプションの組み合わせと戻り値 | WPFMessageBoxSampleCreator `Features/MessageBoxSampleCreator/` | 組み合わせを画面で選び、`MessageBox.Show` で表示を確かめるアプリを作っている |
| 選択した項目まで `ScrollIntoView` でスクロールする（`Dispatcher` の `Background` 優先度で遅らせる） | WPFStandardControlDemoApp `Common/Behaviors/ScrollIntoViewBehavior.cs` | `ListBox` と `DataGrid` の選択項目を表示範囲へスクロールしている |
| フォーカスを受けた `TextBox` の文字を全選択する | WPFStandardControlDemoApp `Common/Behaviors/TextBoxSelectAllBehavior.cs` | 添付プロパティで有効・無効を切り替えている |
| 数値だけを受け付ける `TextBox` を型付きのプロパティと同期する | WPFStandardControlDemoApp `Common/Behaviors/Bases/TextBoxNumberInputBehaviorBase.cs` と派生 | `int`・`long`・`float`・`double`・`decimal` ごとの Behavior を用意している |
| `DataGrid` の行をドラッグで移動する | WPFStandardControlDemoApp `Common/Behaviors/DataGridRowMoveBehavior.cs` | ドラッグの開始を `SystemParameters.MinimumHorizontalDragDistance` などで判定している |
| ViewModel からの通知でウィンドウを閉じる | WPFStandardControlDemoApp `Common/Behaviors/WindowCloseBehavior.cs` | 通知を受けて `Window` を閉じる Behavior を使っている |
| コンバーターをマークアップ拡張として書き、連結する | WPFStandardControlDemoApp `Common/MarkupConverterBase.cs`・`Common/Converters/ValueConverterGroup.cs` | `MarkupExtension` と `IValueConverter` を兼ねる基底クラスと、コンバーターを順に適用するクラスを作っている |
