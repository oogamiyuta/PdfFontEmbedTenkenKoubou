Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions
Namespace Core
    ''' <summary>
    ''' 純粋な自前PDFフォント解析。間接オブジェクトを読み、/Pages の /Kids 順にページを辿り、
    ''' 各ページの /Resources -> /Font -> フォント辞書 -> FontDescriptor の FontFile系有無で判定する。
    ''' 圧縮オブジェクトストリーム (ObjStm) 内のフォントは判定不可として扱う (READMEに明記)。
    ''' </summary>
    Public Module PdfFontParser
        Private ReadOnly Standard14 As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "Helvetica", "Helvetica-Bold", "Helvetica-Oblique", "Helvetica-BoldOblique",
            "Times-Roman", "Times-Bold", "Times-Italic", "Times-BoldItalic",
            "Courier", "Courier-Bold", "Courier-Oblique", "Courier-BoldOblique",
            "Symbol", "ZapfDingbats"}

        Private Class PdfObj
            Public Property Number As Integer
            Public Property Body As String = ""
        End Class

        Public Function InspectFile(path As String) As PdfFontReport
            Dim report As New PdfFontReport With {.FilePath = path, .FileName = IO.Path.GetFileName(path)}
            Try
                Dim bytes As Byte() = File.ReadAllBytes(path)
                Dim text As String = Encoding.GetEncoding("ISO-8859-1").GetString(bytes)
                If Not text.StartsWith("%PDF") Then
                    report.ErrorMessage = "PDFヘッダ (%PDF) がありません"
                    Return report
                End If
                Dim objs As Dictionary(Of Integer, PdfObj) = ParseObjects(text)
                Dim pageNumbers As List(Of Integer) = OrderedPageObjects(objs)
                report.PageCount = pageNumbers.Count
                ' フォント (BaseFont+Subtype) 単位で集約し、使用ページを集める
                Dim byKey As New Dictionary(Of String, FontUsage)(StringComparer.Ordinal)
                Dim order As New List(Of FontUsage)()
                Dim pageIndex As Integer = 0
                For Each pageObjNum In pageNumbers
                    pageIndex += 1
                    Dim fontsOnPage As Dictionary(Of String, FontUsage) = FontsForPage(objs, pageObjNum)
                    For Each kv In fontsOnPage
                        Dim key As String = kv.Value.BaseFont & "|" & kv.Value.Subtype & "|" & kv.Value.Status.ToString()
                        Dim agg As FontUsage = Nothing
                        If Not byKey.TryGetValue(key, agg) Then
                            agg = kv.Value
                            byKey(key) = agg
                            order.Add(agg)
                        End If
                        If Not agg.Pages.Contains(pageIndex) Then agg.Pages.Add(pageIndex)
                    Next
                Next
                report.Fonts = order
            Catch ex As Exception
                report.ErrorMessage = ex.Message
            End Try
            Return report
        End Function

        Public Function InspectFolder(folder As String) As List(Of PdfFontReport)
            Dim result As New List(Of PdfFontReport)()
            Dim files As String() = Directory.GetFiles(folder, "*.pdf", SearchOption.TopDirectoryOnly)
            Array.Sort(files, StringComparer.OrdinalIgnoreCase)
            For Each f In files : result.Add(InspectFile(f)) : Next
            Return result
        End Function

        Private Function ParseObjects(text As String) As Dictionary(Of Integer, PdfObj)
            Dim dict As New Dictionary(Of Integer, PdfObj)()
            Dim rx As New Regex("(\d+)\s+(\d+)\s+obj\b(.*?)endobj", RegexOptions.Singleline)
            For Each m As Match In rx.Matches(text)
                Dim num As Integer = Integer.Parse(m.Groups(1).Value)
                dict(num) = New PdfObj With {.Number = num, .Body = m.Groups(3).Value}
            Next
            Return dict
        End Function

        ' /Pages の /Kids を再帰的に辿ってページ順を決める。失敗時は /Type /Page をオブジェクト番号順。
        Private Function OrderedPageObjects(objs As Dictionary(Of Integer, PdfObj)) As List(Of Integer)
            Dim result As New List(Of Integer)()
            Dim root As Integer = -1
            For Each kv In objs
                If Regex.IsMatch(kv.Value.Body, "/Type\s*/Pages\b") Then root = kv.Key : Exit For
            Next
            If root >= 0 Then WalkPages(objs, root, result, New HashSet(Of Integer)())
            If result.Count = 0 Then
                Dim nums As New List(Of Integer)(objs.Keys)
                nums.Sort()
                For Each n In nums
                    If Regex.IsMatch(objs(n).Body, "/Type\s*/Page\b") AndAlso Not Regex.IsMatch(objs(n).Body, "/Type\s*/Pages\b") Then result.Add(n)
                Next
            End If
            Return result
        End Function

        Private Sub WalkPages(objs As Dictionary(Of Integer, PdfObj), objNum As Integer, result As List(Of Integer), seen As HashSet(Of Integer))
            If Not seen.Add(objNum) Then Return
            Dim o As PdfObj = Nothing
            If Not objs.TryGetValue(objNum, o) Then Return
            If Regex.IsMatch(o.Body, "/Type\s*/Page\b") AndAlso Not Regex.IsMatch(o.Body, "/Type\s*/Pages\b") Then
                result.Add(objNum) : Return
            End If
            Dim kids As String = ExtractArray(o.Body, "/Kids")
            If kids IsNot Nothing Then
                For Each m As Match In Regex.Matches(kids, "(\d+)\s+\d+\s+R")
                    WalkPages(objs, Integer.Parse(m.Groups(1).Value), result, seen)
                Next
            End If
        End Sub

        Private Function ExtractArray(body As String, key As String) As String
            Dim m As Match = Regex.Match(body, Regex.Escape(key) & "\s*\[(.*?)\]", RegexOptions.Singleline)
            If m.Success Then Return m.Groups(1).Value
            Return Nothing
        End Function

        ' 辞書内で key の直後にある間接参照番号を返す (なければ -1)。inline辞書の場合は空文字を返す用途と分ける。
        Private Function RefAfter(body As String, key As String) As Integer
            Dim m As Match = Regex.Match(body, Regex.Escape(key) & "\s+(\d+)\s+\d+\s+R")
            If m.Success Then Return Integer.Parse(m.Groups(1).Value)
            Return -1
        End Function

        Private Function FontsForPage(objs As Dictionary(Of Integer, PdfObj), pageObjNum As Integer) As Dictionary(Of String, FontUsage)
            Dim result As New Dictionary(Of String, FontUsage)()
            Dim resourcesBody As String = ResolveDictBody(objs, pageObjNum, "/Resources", True)
            If resourcesBody Is Nothing Then Return result
            Dim fontDictBody As String = DictValueBody(objs, resourcesBody, "/Font")
            If fontDictBody Is Nothing Then Return result
            For Each m As Match In Regex.Matches(fontDictBody, "/([A-Za-z0-9_.+-]+)\s+(\d+)\s+\d+\s+R")
                Dim resName As String = m.Groups(1).Value
                Dim fontObjNum As Integer = Integer.Parse(m.Groups(2).Value)
                Dim usage As FontUsage = AnalyzeFont(objs, fontObjNum)
                If usage IsNot Nothing Then
                    usage.FontResourceName = resName
                    result(resName) = usage
                End If
            Next
            Return result
        End Function

        ' page -> /Resources (参照 or インライン)。見つからなければ /Parent を辿る (継承)。
        Private Function ResolveDictBody(objs As Dictionary(Of Integer, PdfObj), startObj As Integer, key As String, inherit As Boolean) As String
            Dim cur As Integer = startObj
            Dim seen As New HashSet(Of Integer)()
            While cur > 0 AndAlso seen.Add(cur)
                Dim o As PdfObj = Nothing
                If Not objs.TryGetValue(cur, o) Then Return Nothing
                Dim body As String = DictValueBody(objs, o.Body, key)
                If body IsNot Nothing Then Return body
                If Not inherit Then Return Nothing
                cur = RefAfter(o.Body, "/Parent")
            End While
            Return Nothing
        End Function

        ' 辞書文字列 body の中で key の値 (参照先オブジェクト本文 or インライン辞書 <<...>>) を返す
        Private Function DictValueBody(objs As Dictionary(Of Integer, PdfObj), body As String, key As String) As String
            Dim refNum As Integer = RefAfter(body, key)
            If refNum > 0 Then
                Dim target As PdfObj = Nothing
                If objs.TryGetValue(refNum, target) Then Return target.Body
                Return Nothing
            End If
            Dim idx As Integer = body.IndexOf(key, StringComparison.Ordinal)
            If idx < 0 Then Return Nothing
            Dim rest As String = body.Substring(idx + key.Length)
            Dim start As Integer = rest.IndexOf("<<", StringComparison.Ordinal)
            If start < 0 Then Return Nothing
            Return ExtractBalancedDict(rest, start)
        End Function

        Private Function ExtractBalancedDict(s As String, start As Integer) As String
            Dim depth As Integer = 0
            Dim i As Integer = start
            While i < s.Length - 1
                If s(i) = "<"c AndAlso s(i + 1) = "<"c Then depth += 1 : i += 2 : Continue While
                If s(i) = ">"c AndAlso s(i + 1) = ">"c Then
                    depth -= 1 : i += 2
                    If depth = 0 Then Return s.Substring(start, i - start)
                    Continue While
                End If
                i += 1
            End While
            Return s.Substring(start)
        End Function

        Private Function AnalyzeFont(objs As Dictionary(Of Integer, PdfObj), fontObjNum As Integer) As FontUsage
            Dim o As PdfObj = Nothing
            If Not objs.TryGetValue(fontObjNum, o) Then Return Nothing
            Dim baseFont As String = NameAfter(o.Body, "/BaseFont")
            Dim subtype As String = NameAfter(o.Body, "/Subtype")
            Dim hasFile As Boolean = False
            Dim descBody As String = DictValueBody(objs, o.Body, "/FontDescriptor")
            If descBody IsNot Nothing Then hasFile = HasFontFile(descBody)
            ' Type0 の場合は DescendantFonts の CIDFont の FontDescriptor を見る
            If Not hasFile Then
                Dim descArr As String = ExtractArray(o.Body, "/DescendantFonts")
                If descArr IsNot Nothing Then
                    For Each m As Match In Regex.Matches(descArr, "(\d+)\s+\d+\s+R")
                        Dim child As PdfObj = Nothing
                        If objs.TryGetValue(Integer.Parse(m.Groups(1).Value), child) Then
                            Dim childDesc As String = DictValueBody(objs, child.Body, "/FontDescriptor")
                            If childDesc IsNot Nothing AndAlso HasFontFile(childDesc) Then hasFile = True
                            If baseFont = "" Then baseFont = NameAfter(child.Body, "/BaseFont")
                        End If
                    Next
                End If
            End If
            If baseFont = "" AndAlso subtype = "" Then Return Nothing
            Dim isSubset As Boolean = Regex.IsMatch(baseFont, "^[A-Z]{6}\+")
            Dim display As String = baseFont
            If isSubset AndAlso baseFont.Contains("+") Then display = baseFont.Substring(baseFont.IndexOf("+"c) + 1)
            Dim isStd As Boolean = Standard14.Contains(display)
            Dim status As FontEmbedStatus
            If hasFile AndAlso isSubset Then
                status = FontEmbedStatus.SubsetEmbedded
            ElseIf hasFile Then
                status = FontEmbedStatus.Embedded
            ElseIf isStd Then
                status = FontEmbedStatus.StandardFont
            ElseIf baseFont <> "" Then
                status = FontEmbedStatus.NotEmbedded
            Else
                status = FontEmbedStatus.Unknown
            End If
            Return New FontUsage With {.BaseFont = baseFont, .DisplayName = display, .Subtype = subtype,
                .IsSubset = isSubset, .HasFontFile = hasFile, .IsStandard14 = isStd, .Status = status}
        End Function

        Private Function HasFontFile(descBody As String) As Boolean
            Return Regex.IsMatch(descBody, "/FontFile3?\b") OrElse Regex.IsMatch(descBody, "/FontFile2\b")
        End Function

        Private Function NameAfter(body As String, key As String) As String
            Dim m As Match = Regex.Match(body, Regex.Escape(key) & "\s*/([^\s/<>\[\]\(\)]+)")
            If m.Success Then Return m.Groups(1).Value
            Return ""
        End Function
    End Module
End Namespace
