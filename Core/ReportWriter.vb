Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.Text
Namespace Core
    Public Module ReportWriter
        Public Function BuildTextReport(reports As List(Of PdfFontReport), folder As String) As String
            Dim sb As New StringBuilder()
            sb.AppendLine("PDFフォント埋め込み点検レポート")
            sb.AppendLine("対象フォルダ: " & folder)
            sb.AppendLine("作成日時: " & DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
            sb.AppendLine("対象PDF: " & reports.Count.ToString() & " 件")
            sb.AppendLine("※ 読み取り専用の点検です。PDFの修正は行いません。")
            sb.AppendLine("※ 圧縮オブジェクトストリーム (ObjStm) 内のフォント等、一部構造は判定不可となる場合があります。")
            sb.AppendLine("")
            Dim problemFiles As Integer = 0
            For Each r In reports
                sb.AppendLine("==================================================")
                sb.AppendLine("ファイル: " & r.FileName & " (ページ数: " & r.PageCount.ToString() & ")")
                If r.HasError Then
                    sb.AppendLine("  エラー: " & r.ErrorMessage)
                    Continue For
                End If
                If r.Fonts.Count = 0 Then sb.AppendLine("  フォント情報が見つかりませんでした (判定不可)")
                For Each f In r.Fonts
                    sb.AppendLine("  フォント: " & f.DisplayName & " (BaseFont: " & f.BaseFont & ", Subtype: " & f.Subtype & ")")
                    sb.AppendLine("    判定: " & f.StatusLabel & " / 使用ページ: " & If(f.PagesText = "", "不明", f.PagesText))
                    If f.Status = FontEmbedStatus.NotEmbedded Then sb.AppendLine("    注意: フォントが埋め込まれていません。閲覧環境によって表示が変わる可能性があります。")
                    If f.Status = FontEmbedStatus.StandardFont Then sb.AppendLine("    注意: 標準14フォント依存です。埋め込みはありませんが、一般的な閲覧ソフトでは代替表示されます。")
                Next
                If r.HasProblem Then problemFiles += 1
            Next
            sb.AppendLine("==================================================")
            sb.AppendLine("まとめ: 未埋め込み/標準フォント依存を含むファイル " & problemFiles.ToString() & " 件 / 全 " & reports.Count.ToString() & " 件")
            Return sb.ToString()
        End Function
        Public Function BuildCsv(reports As List(Of PdfFontReport)) As String
            Dim sb As New StringBuilder()
            sb.AppendLine("ファイル名,ページ数,フォント名,BaseFont,Subtype,判定,使用ページ")
            For Each r In reports
                If r.HasError Then
                    sb.AppendLine(Csv(r.FileName) & "," & r.PageCount.ToString() & ",,,,,エラー: " & CsvInner(r.ErrorMessage))
                    Continue For
                End If
                If r.Fonts.Count = 0 Then
                    sb.AppendLine(Csv(r.FileName) & "," & r.PageCount.ToString() & ",,,," & "判定不可,")
                    Continue For
                End If
                For Each f In r.Fonts
                    sb.AppendLine(Csv(r.FileName) & "," & r.PageCount.ToString() & "," & Csv(f.DisplayName) & "," & Csv(f.BaseFont) & "," & Csv(f.Subtype) & "," & Csv(f.StatusLabel) & "," & Csv(f.PagesText))
                Next
            Next
            Return sb.ToString()
        End Function
        Private Function CsvInner(s As String) As String
            If s Is Nothing Then Return ""
            Return s.Replace(","c, " ")
        End Function
        Private Function Csv(s As String) As String
            If s Is Nothing Then Return ""
            If s.Contains(",") OrElse s.Contains("""") OrElse s.Contains(vbLf) Then
                Return """" & s.Replace("""", """""") & """"
            End If
            Return s
        End Function
    End Module
End Namespace
