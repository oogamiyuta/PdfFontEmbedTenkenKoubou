# PDFフォント埋め込み点検工房 (無料版)

フォルダ内の PDF を一括で読み取り専用に解析し、フォントごとに「埋め込みあり / サブセット埋め込み / 未埋め込み / 標準フォント依存」を判定して、そのフォントが使われているページ番号とあわせて日本語で診断する Windows ツール (VB.NET / WinForms / .NET 10)。PDF の修正は一切行いません。

既存の「PDF・TIFF入稿点検工房」(サイズ・解像度・塗り足しの印刷入稿点検) とは対象が違うため、別製品として分離しています。こちらはフォント埋め込み専用です。

## 検出できること (v1 実装済み)

- 指定フォルダ内の PDF を一括解析 (サブフォルダは対象外)
- フォント名 (BaseFont) ごとに集約し、Subtype とあわせて表示
- 埋め込み判定: FontDescriptor の /FontFile / /FontFile2 / /FontFile3 の有無で判定
- サブセット判定: BaseFont の接頭辞 (例 ABCDEF+フォント名) で判定し、接頭辞を除いた名前も表示
- 標準フォント依存: Helvetica / Times / Courier / Symbol / ZapfDingbats 系の標準14フォントで埋め込みがないものを区別
- Type0 フォントは DescendantFonts 先の CIDFont の FontDescriptor も確認
- ページの /Resources が親 (/Pages) から継承されている場合は親を辿る
- 使用ページ: /Pages の /Kids 順にページ番号 (1始まり) を特定
- 画面一覧表示、日本語レポート (TXT) 出力、CSV 出力

判定方法は /Font リソースと FontDescriptor を見る純粋な自前パーサです。外部ライブラリは使っていません (有料・OSS ともに不使用)。

## 判定できない・未実装の範囲

- 圧縮オブジェクトストリーム (ObjStm) や圧縮相互参照ストリーム内に格納されたフォント辞書は解析対象外で、見つからない場合は「判定不可」と表示します
- フォントプログラム自体の正当性 (壊れた埋め込み等) の検証はしません
- PDF の修正・フォントの後付け埋め込みはしません (点検専用)
- 暗号化 PDF、破損が大きい PDF はエラーとして報告します

## 使い方

1. 起動し、「フォルダ参照...」から PDF が入ったフォルダを選びます
2. 「点検する」を押すと、フォントごとの判定と使用ページが一覧表示され、下部に日本語レポートが出ます
3. 必要に応じて「レポート (TXT) を保存」「CSVを保存」で書き出します

## ビルドと自己テスト

```
dotnet build -c Release
bin\Release\net10.0-windows\PdfFontEmbedTenkenKoubou.exe --selftest
```

`--selftest` は、テストコード内で生成したサンプル PDF (3ページ: サブセット埋め込みフォント / 標準フォント Helvetica / FontDescriptor はあるが未埋め込みのフォント) でページ数・埋め込み判定・使用ページ・フォルダ一括・TXT/CSV出力を検証し、`selftest-output/selftest-report.txt` に結果を書きます (全通過で終了コード 0)。

## ライセンス

GPL-3.0 (LICENSE 参照)
