Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.Text
Namespace SelfTest
    Public Module SamplePdfFactory
        Public Function BuildSamplePdf() As Byte()
            Dim objs As New List(Of String)()
            objs.Add("<< /Type /Catalog /Pages 2 0 R >>") '1
            objs.Add("<< /Type /Pages /Kids [3 0 R 5 0 R 7 0 R] /Count 3 >>") '2
            objs.Add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 10 0 R >> >> /Contents 4 0 R >>") '3
            objs.Add("stream" & vbLf & "BT /F1 12 Tf (Hello) Tj ET" & vbLf & "endstream") '4
            objs.Add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F2 13 0 R >> >> /Contents 6 0 R >>") '5
            objs.Add("stream" & vbLf & "BT /F2 12 Tf (World) Tj ET" & vbLf & "endstream") '6
            objs.Add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 10 0 R /F3 14 0 R >> >> /Contents 8 0 R >>") '7
            objs.Add("stream" & vbLf & "BT /F3 12 Tf (Test) Tj ET" & vbLf & "endstream") '8
            objs.Add("<< /Type /Font /Subtype /Type1 /BaseFont /DummyUnused >>") '9 unused placeholder (not referenced)
            objs.Add("<< /Type /Font /Subtype /Type1 /BaseFont /ABCDEF+MyEmbeddedFont /Encoding /WinAnsiEncoding /FontDescriptor 11 0 R >>") '10
            objs.Add("<< /Type /FontDescriptor /FontName /ABCDEF+MyEmbeddedFont /Flags 4 /FontBBox [0 0 1000 1000] /Ascent 800 /Descent -200 /CapHeight 700 /StemV 80 /FontFile 12 0 R >>") '11
            objs.Add("stream" & vbLf & "dummyfontdata" & vbLf & "endstream") '12
            objs.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>") '13
            objs.Add("<< /Type /Font /Subtype /Type1 /BaseFont /MyCustomFont /Encoding /WinAnsiEncoding /FontDescriptor 15 0 R >>") '14
            objs.Add("<< /Type /FontDescriptor /FontName /MyCustomFont /Flags 4 /FontBBox [0 0 1000 1000] /Ascent 800 /Descent -200 /CapHeight 700 /StemV 80 >>") '15
            Dim enc As Encoding = Encoding.GetEncoding("ISO-8859-1")
            Dim sb As New StringBuilder()
            sb.Append("%PDF-1.4" & vbLf)
            Dim offsets As New List(Of Long)()
            For i As Integer = 0 To objs.Count - 1
                offsets.Add(enc.GetByteCount(sb.ToString()))
                sb.Append((i + 1).ToString() & " 0 obj" & vbLf & objs(i) & vbLf & "endobj" & vbLf)
            Next
            Dim xrefPos As Long = enc.GetByteCount(sb.ToString())
            sb.Append("xref" & vbLf & "0 " & (objs.Count + 1).ToString() & vbLf)
            sb.Append("0000000000 65535 f " & vbLf)
            For Each off In offsets
                sb.Append(off.ToString("0000000000") & " 00000 n " & vbLf)
            Next
            sb.Append("trailer" & vbLf & "<< /Size " & (objs.Count + 1).ToString() & " /Root 1 0 R >>" & vbLf & "startxref" & vbLf & xrefPos.ToString() & vbLf & "%%EOF")
            Return enc.GetBytes(sb.ToString())
        End Function
    End Module
End Namespace
