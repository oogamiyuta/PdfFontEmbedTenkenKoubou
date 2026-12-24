Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports PdfFontEmbedTenkenKoubou.Core
Namespace SelfTest
    Public Module SelfTestRunner
        Private _passed As Integer = 0
        Private _failed As Integer = 0
        Private ReadOnly _log As New StringBuilder()
        Public Function Run(outputFolder As String) As Integer
            _passed = 0 : _failed = 0 : _log.Clear()
            _log.AppendLine("PDFフォント埋め込み点検工房 自己テスト")
            _log.AppendLine("実行日時: " & DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
            Dim work As String = Path.Combine(outputFolder, "work")
            Try
                Directory.CreateDirectory(work)
                Dim samplePath As String = Path.Combine(work, "sample.pdf")
                File.WriteAllBytes(samplePath, SamplePdfFactory.BuildSamplePdf())
                Dim r As PdfFontReport = PdfFontParser.InspectFile(samplePath)
                Check("PDF解析: エラーなし", Not r.HasError, If(r.ErrorMessage, ""))
                Check("PDF解析: ページ数3", r.PageCount = 3, "実際 " & r.PageCount.ToString())
                Check("PDF解析: 集約フォント数3", r.Fonts.Count = 3, "実際 " & r.Fonts.Count.ToString())
                Dim emb As FontUsage = Find(r, "MyEmbeddedFont")
                Check("埋め込みフォント検出", emb IsNot Nothing, "MyEmbeddedFont")
                If emb IsNot Nothing Then
                    Check("埋め込み判定: サブセット埋め込み", emb.Status = FontEmbedStatus.SubsetEmbedded, emb.StatusLabel)
                    Check("埋め込み判定: FontFileあり", emb.HasFontFile, emb.HasFontFile.ToString())
                    Check("埋め込み判定: サブセット検出", emb.IsSubset, emb.IsSubset.ToString())
                    Check("埋め込みフォント使用ページ 1,3", emb.PagesText = "1, 3", emb.PagesText)
                End If
                Dim helv As FontUsage = Find(r, "Helvetica")
                Check("標準フォント検出", helv IsNot Nothing, "Helvetica")
                If helv IsNot Nothing Then
                    Check("標準フォント判定", helv.Status = FontEmbedStatus.StandardFont, helv.StatusLabel)
                    Check("標準フォント使用ページ 2", helv.PagesText = "2", helv.PagesText)
                End If
                Dim cust As FontUsage = Find(r, "MyCustomFont")
                Check("未埋め込みフォント検出", cust IsNot Nothing, "MyCustomFont")
                If cust IsNot Nothing Then
                    Check("未埋め込み判定", cust.Status = FontEmbedStatus.NotEmbedded, cust.StatusLabel)
                    Check("未埋め込みフォント使用ページ 3", cust.PagesText = "3", cust.PagesText)
                End If
                Check("要確認ファイル判定", r.HasProblem, r.HasProblem.ToString())
                ' フォルダ一括 (専用サブフォルダで件数を数える)
                Dim batchDir As String = Path.Combine(work, "batch")
                Directory.CreateDirectory(batchDir)
                File.WriteAllBytes(Path.Combine(batchDir, "sample.pdf"), SamplePdfFactory.BuildSamplePdf())
                Dim all As List(Of PdfFontReport) = PdfFontParser.InspectFolder(batchDir)
                Check("フォルダ一括: 1件", all.Count = 1, "実際 " & all.Count.ToString())
                ' レポート/CSV
                Dim reports As New List(Of PdfFontReport) From {r}
                Dim txt As String = ReportWriter.BuildTextReport(reports, work)
                Check("TXTレポート: 未埋め込みを含む", txt.Contains("未埋め込み"), "")
                Check("TXTレポート: 標準フォント依存を含む", txt.Contains("標準フォント依存"), "")
                Check("TXTレポート: サブセットを含む", txt.Contains("サブセット埋め込み"), "")
                Dim csv As String = ReportWriter.BuildCsv(reports)
                Check("CSV: ヘッダ", csv.StartsWith("ファイル名,ページ数,フォント名"), "")
                Check("CSV: MyCustomFont行", csv.Contains("MyCustomFont") AndAlso csv.Contains("未埋め込み"), "")
                Dim txtPath As String = Path.Combine(outputFolder, "sample-report.txt")
                Dim csvPath As String = Path.Combine(outputFolder, "sample-report.csv")
                File.WriteAllText(txtPath, txt, New UTF8Encoding(True))
                File.WriteAllText(csvPath, csv, New UTF8Encoding(True))
                Check("出力ファイル生成", File.Exists(txtPath) AndAlso File.Exists(csvPath), txtPath)
                ' 不正ファイル
                Dim badPath As String = Path.Combine(work, "bad.pdf")
                File.WriteAllText(badPath, "not a pdf")
                Dim bad As PdfFontReport = PdfFontParser.InspectFile(badPath)
                Check("不正ファイル: エラーとして報告", bad.HasError, If(bad.ErrorMessage, ""))
            Catch ex As Exception
                _failed += 1
                _log.AppendLine("[FAIL] 例外 - " & ex.ToString())
            End Try
            _log.AppendLine("")
            _log.AppendLine("結果: " & _passed.ToString() & " / " & (_passed + _failed).ToString() & " 通過")
            Try
                Directory.CreateDirectory(outputFolder)
                File.WriteAllText(Path.Combine(outputFolder, "selftest-report.txt"), _log.ToString(), New UTF8Encoding(True))
            Catch
            End Try
            Return If(_failed = 0, 0, 1)
        End Function
        Private Function Find(r As PdfFontReport, display As String) As FontUsage
            For Each f In r.Fonts
                If f.DisplayName = display Then Return f
            Next
            Return Nothing
        End Function
        Private Sub Check(name As String, condition As Boolean, detail As String)
            If condition Then
                _passed += 1 : _log.AppendLine("[PASS] " & name & " - " & detail)
            Else
                _failed += 1 : _log.AppendLine("[FAIL] " & name & " - " & detail)
            End If
        End Sub
    End Module
End Namespace
